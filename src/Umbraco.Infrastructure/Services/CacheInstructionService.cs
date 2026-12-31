using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Extensions;

namespace Umbraco.Cms
{
    namespace Infrastructure.Services
    {
        /// <summary>
        ///     Implements <see cref="ICacheInstructionService" /> providing a service for retrieving and saving cache
        ///     instructions.
        /// </summary>
        public class CacheInstructionService : RepositoryService, ICacheInstructionService
        {
            private readonly ICacheInstructionRepository _cacheInstructionRepository;
            private readonly GlobalSettings _globalSettings;
            private readonly ILogger<CacheInstructionService> _logger;
            private readonly ILastSyncedManager _lastSyncedManager;
            private readonly IRepositoryCacheVersionService _repositoryCacheVersionService;
            private readonly IProfilingLogger _profilingLogger;
            private readonly Lock _syncLock = new();
            private readonly ConcurrentDictionary<Guid, byte> _unregisteredRefresherIds = new();

            /// <summary>
            /// Initializes a new instance of the <see cref="CacheInstructionService"/> class.
            /// </summary>
            /// <param name="provider">The <see cref="ICoreScopeProvider"/> used for managing database scopes.</param>
            /// <param name="loggerFactory">The <see cref="ILoggerFactory"/> used to create logger instances.</param>
            /// <param name="eventMessagesFactory">The <see cref="IEventMessagesFactory"/> for creating event messages.</param>
            /// <param name="cacheInstructionRepository">The <see cref="ICacheInstructionRepository"/> for accessing cache instructions.</param>
            /// <param name="profilingLogger">The <see cref="IProfilingLogger"/> for profiling and logging operations.</param>
            /// <param name="logger">The <see cref="ILogger{CacheInstructionService}"/> instance for logging.</param>
            /// <param name="globalSettings">The <see cref="IOptions{GlobalSettings}"/> providing global configuration settings.</param>
            [Obsolete("Use the overload that requires ILastSyncedManager and IRepositoryCacheVersionService. Scheduled for removal in Umbraco 18.")]
            public CacheInstructionService(
                ICoreScopeProvider provider,
                ILoggerFactory loggerFactory,
                IEventMessagesFactory eventMessagesFactory,
                ICacheInstructionRepository cacheInstructionRepository,
                IProfilingLogger profilingLogger,
                ILogger<CacheInstructionService> logger,
                IOptions<GlobalSettings> globalSettings)
                 : this(
                     provider,
                     loggerFactory,
                     eventMessagesFactory,
                     cacheInstructionRepository,
                     profilingLogger,
                     logger,
                     globalSettings,
                     StaticServiceProvider.Instance.GetRequiredService<ILastSyncedManager>(),
                     StaticServiceProvider.Instance.GetRequiredService<IRepositoryCacheVersionService>())
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="CacheInstructionService"/> class.
            /// </summary>
            /// <param name="provider">Provides access to core database scopes.</param>
            /// <param name="loggerFactory">The factory used to create logger instances.</param>
            /// <param name="eventMessagesFactory">Factory for creating event message collections.</param>
            /// <param name="cacheInstructionRepository">Repository for managing cache instructions.</param>
            /// <param name="profilingLogger">Logger used for profiling and diagnostics.</param>
            /// <param name="logger">The typed logger instance for this service.</param>
            /// <param name="globalSettings">The global settings for the application.</param>
            /// <param name="lastSyncedManager">Manages the last synchronization state.</param>
            /// <param name="repositoryCacheVersionService">Service for managing repository cache versions.</param>
            public CacheInstructionService(
                ICoreScopeProvider provider,
                ILoggerFactory loggerFactory,
                IEventMessagesFactory eventMessagesFactory,
                ICacheInstructionRepository cacheInstructionRepository,
                IProfilingLogger profilingLogger,
                ILogger<CacheInstructionService> logger,
                IOptions<GlobalSettings> globalSettings,
                ILastSyncedManager lastSyncedManager,
                IRepositoryCacheVersionService repositoryCacheVersionService)
                : base(provider, loggerFactory, eventMessagesFactory)
            {
                _cacheInstructionRepository = cacheInstructionRepository;
                _profilingLogger = profilingLogger;
                _logger = logger;
                _lastSyncedManager = lastSyncedManager;
                _repositoryCacheVersionService = repositoryCacheVersionService;
                _globalSettings = globalSettings.Value;
            }

            private enum RefreshTarget
            {
                AllCaches,
                IsolatedCachesOnly,
            }

            /// <inheritdoc />
            public bool IsColdBootRequired(int lastId)
            {
                using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
                if (lastId <= 0)
                {
                    var count = _cacheInstructionRepository.CountAll();

                    // If there are instructions but we haven't synced, then a cold boot is necessary.
                    if (count > 0)
                    {
                        return true;
                    }
                }
                else
                {
                    // If the last synced instruction is not found in the db, then a cold boot is necessary.
                    if (!_cacheInstructionRepository.Exists(lastId))
                    {
                        return true;
                    }
                }

                return false;
            }

            /// <inheritdoc />
            public bool IsInstructionCountOverLimit(int lastId, int limit, out int count)
            {
                using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
                // Check for how many instructions there are to process, each row contains a count of the number of instructions contained in each
                // row so we will sum these numbers to get the actual count.
                count = _cacheInstructionRepository.CountPendingInstructions(lastId);
                return count > limit;
            }

            /// <inheritdoc />
            public int GetMaxInstructionId()
            {
                using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
                return _cacheInstructionRepository.GetMaxId();
            }

            /// <inheritdoc />
            public void DeliverInstructions(IEnumerable<RefreshInstruction> instructions, string localIdentity)
            {
                CacheInstruction entity = CreateCacheInstruction(instructions, localIdentity);

                using (ICoreScope scope = ScopeProvider.CreateCoreScope())
                {
                    _cacheInstructionRepository.Add(entity);
                    scope.Complete();
                }
            }

            /// <inheritdoc />
            public void DeliverInstructionsInBatches(IEnumerable<RefreshInstruction> instructions, string localIdentity)
            {
                // Write the instructions but only create JSON blobs with a max instruction count equal to MaxProcessingInstructionCount.
                using (ICoreScope scope = ScopeProvider.CreateCoreScope())
                {
                    foreach (IEnumerable<RefreshInstruction> instructionsBatch in instructions.InGroupsOf(
                                 _globalSettings.DatabaseServerMessenger.MaxProcessingInstructionCount))
                    {
                        CacheInstruction entity = CreateCacheInstruction(instructionsBatch, localIdentity);
                        _cacheInstructionRepository.Add(entity);
                    }

                    scope.Complete();
                }
            }

            /// <summary>
            /// Processes cache instructions from the database using the provided cache refreshers.
            /// </summary>
            /// <param name="cacheRefreshers">A collection of cache refreshers used to process the instructions.</param>
            /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
            /// <param name="localIdentity">A string identifying the local instance or caller.</param>
            /// <param name="lastId">The last processed instruction ID; this value is updated to reflect the most recent processed instruction.</param>
            /// <returns>A <see cref="ProcessInstructionsResult"/> representing the result of the processing operation.</returns>
            [Obsolete("Please use ProcessAllInstructions instead. Scheduled for removal in Umbraco 19.")]
            public ProcessInstructionsResult ProcessInstructions(
                CacheRefresherCollection cacheRefreshers,
                CancellationToken cancellationToken,
                string localIdentity,
                int lastId)
            {
                using (!_profilingLogger.IsEnabled(Core.Logging.LogLevel.Debug) ? null : _profilingLogger.DebugDuration<CacheInstructionService>("Syncing from database..."))
                {
                    var numberOfInstructionsProcessed = ProcessDatabaseInstructions(cacheRefreshers, cancellationToken, localIdentity, RefreshTarget.AllCaches, ref lastId, out _);
                    return ProcessInstructionsResult.AsCompleted(numberOfInstructionsProcessed, lastId);
                }
            }

            /// <inheritdoc />
            public ProcessInstructionsResult ProcessAllInstructions(
                CacheRefresherCollection cacheRefreshers,
                CancellationToken cancellationToken,
                string localIdentity)
            {
                lock (_syncLock)
                {
                    using (!_profilingLogger.IsEnabled(Core.Logging.LogLevel.Debug) ? null : _profilingLogger.DebugDuration<CacheInstructionService>("Syncing from database..."))
                    {
                        IReadOnlyCollection<RepositoryCacheVersion> cacheVersions = _repositoryCacheVersionService.GetCacheVersions();
                        var lastId = _lastSyncedManager.GetLastSyncedExternalAsync().GetAwaiter().GetResult() ?? 0;
                        var previousLastId = lastId;
                        var numberOfInstructionsProcessed = ProcessDatabaseInstructions(cacheRefreshers, cancellationToken, localIdentity, RefreshTarget.AllCaches, ref lastId, out var processedAllPending);

                        if (lastId > 0 && lastId != previousLastId)
                        {
                            _lastSyncedManager.SaveLastSyncedExternalAsync(lastId).GetAwaiter().GetResult();
                            _lastSyncedManager.SaveLastSyncedInternalAsync(lastId).GetAwaiter().GetResult();
                        }

                        if (processedAllPending)
                        {
                            _repositoryCacheVersionService.SetCachesSyncedAsync(cacheVersions).GetAwaiter().GetResult();
                        }

                        return ProcessInstructionsResult.AsCompleted(numberOfInstructionsProcessed, lastId);
                    }
                }
            }

            /// <inheritdoc />
            /// <remarks>
            ///     Runs inline in repository reads, inside a scope that may hold distributed locks such as ContentTree, while
            ///     <see cref="ProcessAllInstructions" /> holds <c>_syncLock</c> and takes those same locks. So this must never
            ///     wait for <c>_syncLock</c>, take distributed locks or write to the database: payload instructions run only
            ///     <see cref="IJsonCacheRefresher.RefreshInternal(string)" />, id-based instructions run their in-memory
            ///     refresh, and <see cref="ILastSyncedManager" /> keeps the internal checkpoint in memory. Whether the whole
            ///     call stays lock-free depends on each refresher honouring that contract in its own
            ///     <c>RefreshInternal</c>; the in-tree refreshers do. The cache versions are read before the instructions
            ///     and adopted only once every pending instruction has been processed, so a read arriving while
            ///     instructions are being processed still finds its cache out of date and syncs itself; a full page of
            ///     pending instructions leaves the versions unadopted until the remainder is processed.
            /// </remarks>
            public ProcessInstructionsResult ProcessInternalInstructions(
                CacheRefresherCollection cacheRefreshers,
                CancellationToken cancellationToken,
                string localIdentity)
            {
                using (!_profilingLogger.IsEnabled(Core.Logging.LogLevel.Debug) ? null : _profilingLogger.DebugDuration<CacheInstructionService>("Syncing isolated caches from database..."))
                {
                    IReadOnlyCollection<RepositoryCacheVersion> cacheVersions = _repositoryCacheVersionService.GetCacheVersions();
                    var lastId = _lastSyncedManager.GetLastSyncedInternalAsync().GetAwaiter().GetResult() ?? 0;
                    var previousLastId = lastId;
                    var numberOfInstructionsProcessed = ProcessDatabaseInstructions(cacheRefreshers, cancellationToken, localIdentity, RefreshTarget.IsolatedCachesOnly, ref lastId, out var processedAllPending);

                    if (lastId > 0 && lastId != previousLastId)
                    {
                        _lastSyncedManager.SaveLastSyncedInternalAsync(lastId).GetAwaiter().GetResult();
                    }

                    if (processedAllPending)
                    {
                        _repositoryCacheVersionService.SetCachesSyncedAsync(cacheVersions).GetAwaiter().GetResult();
                    }

                    return ProcessInstructionsResult.AsCompleted(numberOfInstructionsProcessed, lastId);
                }
            }

            private CacheInstruction CreateCacheInstruction(IEnumerable<RefreshInstruction> instructions, string localIdentity)
                => new(
                    0,
                    DateTime.UtcNow,
                    JsonSerializer.Serialize(instructions, new JsonSerializerOptions
                    {
                        WriteIndented = false,
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
                    }),
                    localIdentity,
                    instructions.Sum(x => x.JsonIdCount));

            /// <summary>
            ///     Process instructions from the database.
            /// </summary>
            /// <remarks>
            ///     All state is per call; concurrent calls re-run the same idempotent refreshes.
            /// </remarks>
            /// <param name="processedAllPending">
            ///     Whether every instruction pending at the time of the read was processed: false when the page of pending
            ///     instructions was full, so more may remain, or when processing was interrupted.
            /// </param>
            /// <returns>Number of instructions processed.</returns>
            private int ProcessDatabaseInstructions(CacheRefresherCollection cacheRefreshers, CancellationToken cancellationToken, string localIdentity, RefreshTarget target, ref int lastId, out bool processedAllPending)
            {
                // NOTE:
                // We 'could' recurse to ensure that no remaining instructions are pending in the table before proceeding but I don't think that
                // would be a good idea since instructions could keep getting added and then all other threads will probably get stuck from serving requests
                // (depending on what the cache refreshers are doing). I think it's best we do the one time check, process them and continue, if there are
                // pending requests after being processed, they'll just be processed on the next poll.
                //
                // TODO: not true if we're running on a background thread, assuming we can?

                // Only retrieve the top 100 (just in case there are tons).
                // Even though MaxProcessingInstructionCount is by default 1000 we still don't want to process that many
                // rows in one request thread since each row can contain a ton of instructions (until 7.5.5 in which case
                // a row can only contain MaxProcessingInstructionCount).
                const int MaxInstructionsToRetrieve = 100;

                // Only process instructions coming from a remote server, and ignore instructions coming from
                // the local server as they've already been processed. We should NOT assume that the sequence of
                // instructions in the database makes any sense whatsoever, because it's all async.

                // Tracks which ones have already been processed to avoid duplicates
                var processed = new HashSet<RefreshInstruction>();
                var numberOfInstructionsProcessed = 0;

                // Outside an ambient scope (the periodic sync) the read gets a transaction of its own, so it is committed
                // before the cache refreshers run. Refreshing the caches for a large batch can take minutes, and holding
                // a read transaction open on umbracoCacheInstruction for that long blocks writing new instructions -
                // which is what every content or schema change on this server has to do. Inside an ambient scope the
                // read joins the caller's transaction.
                List<CacheInstruction> pendingInstructions;
                using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
                {
                    pendingInstructions = _cacheInstructionRepository
                        .GetPendingInstructions(lastId, MaxInstructionsToRetrieve)
                        .ToList();
                }

                var pageIsFull = pendingInstructions.Count == MaxInstructionsToRetrieve;
                var interrupted = false;

                lastId = 0;
                foreach (CacheInstruction instruction in pendingInstructions)
                {
                    // If this flag gets set it means we're shutting down! In this case, we need to exit asap and cannot
                    // continue processing anything otherwise we'll hold up the app domain shutdown.
                    if (cancellationToken.IsCancellationRequested)
                    {
                        interrupted = true;
                        break;
                    }

                    if (instruction.OriginIdentity == localIdentity)
                    {
                        // Just skip that local one but update lastId nevertheless.
                        lastId = instruction.Id;
                        continue;
                    }

                    // Deserialize remote instructions & skip if it fails.
                    if (TryDeserializeInstructions(instruction, out JsonDocument? jsonInstructions) is false && jsonInstructions is null)
                    {
                        lastId = instruction.Id; // skip
                        continue;
                    }

                    // Dispose the JsonDocument once we've extracted instructions from its RootElement.
                    // Use try/finally to ensure pooled buffers are returned even if retrieving the instructions throws.
                    List<RefreshInstruction> instructionBatch;
                    try
                    {
                        instructionBatch = GetAllInstructions(jsonInstructions?.RootElement);
                    }
                    finally
                    {
                        jsonInstructions?.Dispose();
                    }

                    // Process as per-normal.
                    var success = ProcessDatabaseInstructions(cacheRefreshers, instructionBatch, instruction, processed, cancellationToken, target, ref lastId);

                    // If they couldn't be all processed (i.e. we're shutting down) then exit.
                    if (success == false)
                    {
                        _logger.LogInformation(
                            "The current batch of instructions was not processed, app is shutting down");
                        interrupted = true;
                        break;
                    }

                    numberOfInstructionsProcessed++;
                }

                processedAllPending = pageIsFull is false && interrupted is false;
                return numberOfInstructionsProcessed;
            }

            /// <summary>
            ///     Attempts to deserialize the instructions to a JArray.
            /// </summary>
            private bool TryDeserializeInstructions(CacheInstruction instruction, out JsonDocument? jsonInstructions)
            {
                if (instruction.Instructions is null)
                {
                    _logger.LogError("Failed to deserialize instructions ({DtoId}: 'null').", instruction.Id);
                    jsonInstructions = null;
                    return false;
                }

                try
                {
                    jsonInstructions = JsonDocument.Parse(instruction.Instructions);
                    return true;
                }
                catch (System.Text.Json.JsonException ex)
                {
                    _logger.LogError(ex, "Failed to deserialize instructions ({DtoId}: '{DtoInstructions}').", instruction.Id, instruction.Instructions);
                    jsonInstructions = null;
                    return false;
                }
            }

            /// <summary>
            ///     Parses out the individual instructions to be processed.
            /// </summary>
            private static List<RefreshInstruction> GetAllInstructions(JsonElement? jsonInstructions)
            {
                var result = new List<RefreshInstruction>();
                if (jsonInstructions is null)
                {
                    return result;
                }

                foreach (JsonElement jsonItem in jsonInstructions.Value.EnumerateArray())
                {
                    // Could be a JObject in which case we can convert to a RefreshInstruction.
                    // Otherwise it could be another JArray - in which case we'll iterate that.
                    if (jsonItem.ValueKind is JsonValueKind.Object)
                    {
                        RefreshInstruction? instruction = jsonItem.Deserialize<RefreshInstruction>();
                        if (instruction is not null)
                        {
                            result.Add(instruction);
                        }
                    }
                    else
                    {
                        result.AddRange(GetAllInstructions(jsonItem)); // recurse
                    }
                }

                return result;
            }

            /// <summary>
            ///     Processes the instruction batch and checks for errors.
            /// </summary>
            /// <param name="cacheRefreshers">The collection of cache refreshers to notify.</param>
            /// <param name="instructionBatch">The batch of refresh instructions to process.</param>
            /// <param name="instruction">The current instruction being processed.</param>
            /// <param name="processed">
            ///     Tracks which instructions have already been processed to avoid duplicates
            /// </param>
            /// <param name="cancellationToken">Cancellation token.</param>
            /// <param name="target">Which caches the refreshers should refresh.</param>
            /// <param name="lastId">The last processed instruction ID, updated when processing completes.</param>
            /// <returns>
            /// Returns true if all instructions in the batch were processed, otherwise false if they could not be due to the app being shut down
            /// </returns>
            private bool ProcessDatabaseInstructions(
                CacheRefresherCollection cacheRefreshers,
                IReadOnlyCollection<RefreshInstruction> instructionBatch,
                CacheInstruction instruction,
                HashSet<RefreshInstruction> processed,
                CancellationToken cancellationToken,
                RefreshTarget target,
                ref int lastId)
            {
                // Execute remote instructions & update lastId.
                try
                {
                    var result = NotifyRefreshers(cacheRefreshers, instructionBatch, instruction.Id, processed, target, cancellationToken);
                    if (result)
                    {
                        // If all instructions were processed, set the last id.
                        lastId = instruction.Id;
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "DISTRIBUTED CACHE IS NOT UPDATED. Failed to execute instructions ({DtoId}: '{DtoInstructions}'). Instruction is being skipped/ignored",
                        instruction.Id,
                        instruction.Instructions);

                    // We cannot throw here because this invalid instruction will just keep getting processed over and over and errors
                    // will be thrown over and over. The only thing we can do is ignore and move on.
                    lastId = instruction.Id;
                    return true;
                }
            }

            /// <summary>
            ///     Executes the instructions against the cache refresher instances.
            /// </summary>
            /// <returns>
            ///     Returns true if all instructions were processed, otherwise false if the processing was interrupted (i.e. by app
            ///     shutdown).
            /// </returns>
            private bool NotifyRefreshers(
                CacheRefresherCollection cacheRefreshers,
                IEnumerable<RefreshInstruction> instructions,
                int dtoId,
                HashSet<RefreshInstruction> processed,
                RefreshTarget target,
                CancellationToken cancellationToken)
            {
                foreach (RefreshInstruction instruction in instructions)
                {
                    // Check if the app is shutting down, we need to exit if this happens.
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return false;
                    }

                    // This has already been processed.
                    if (processed.Contains(instruction))
                    {
                        continue;
                    }

                    // Each instruction is handled on its own, so one that can't be executed doesn't cost the rest of the
                    // batch their cache refresh. It can never succeed on this server, so it's skipped rather than retried.
                    if (cacheRefreshers[instruction.RefresherId] is null)
                    {
                        LogUnregisteredRefresher(instruction.RefresherId);
                    }
                    else
                    {
                        try
                        {
                            ExecuteInstruction(cacheRefreshers, instruction, target);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(
                                ex,
                                "DISTRIBUTED CACHE IS NOT UPDATED. Failed to execute a {RefreshType} instruction for cache refresher {RefresherId} in instructions {DtoId}. The instruction is being skipped.",
                                instruction.RefreshType,
                                instruction.RefresherId,
                                dtoId);
                        }
                    }

                    processed.Add(instruction);
                }

                return true;
            }

            private void LogUnregisteredRefresher(Guid refresherId)
            {
                if (_unregisteredRefresherIds.TryAdd(refresherId, 0))
                {
                    _logger.LogWarning(
                        "Skipping cache instructions for cache refresher {RefresherId}, which isn't registered. A newer release sharing the cache instructions may have added it, for example during a rolling upgrade.",
                        refresherId);
                }
            }

            private void ExecuteInstruction(CacheRefresherCollection cacheRefreshers, RefreshInstruction instruction, RefreshTarget target)
            {
                switch (instruction.RefreshType)
                {
                    case RefreshMethodType.RefreshAll:
                        RefreshAll(cacheRefreshers, instruction.RefresherId);
                        break;
                    case RefreshMethodType.RefreshByGuid:
                        RefreshByGuid(cacheRefreshers, instruction.RefresherId, instruction.GuidId);
                        break;
                    case RefreshMethodType.RefreshById:
                        RefreshById(cacheRefreshers, instruction.RefresherId, instruction.IntId);
                        break;
                    case RefreshMethodType.RefreshByIds:
                        RefreshByIds(cacheRefreshers, instruction.RefresherId, instruction.JsonIds);
                        break;
                    case RefreshMethodType.RefreshByJson:
                        RefreshByJson(cacheRefreshers, instruction.RefresherId, instruction.JsonPayload, target);
                        break;
                    case RefreshMethodType.RemoveById:
                        RemoveById(cacheRefreshers, instruction.RefresherId, instruction.IntId);
                        break;
                }
            }

            private void RefreshAll(CacheRefresherCollection cacheRefreshers, Guid uniqueIdentifier)
            {
                ICacheRefresher refresher = GetRefresher(cacheRefreshers, uniqueIdentifier);
                refresher.RefreshAll();
            }

            private void RefreshByGuid(CacheRefresherCollection cacheRefreshers, Guid uniqueIdentifier, Guid id)
            {
                ICacheRefresher refresher = GetRefresher(cacheRefreshers, uniqueIdentifier);
                refresher.Refresh(id);
            }

            private void RefreshById(CacheRefresherCollection cacheRefreshers, Guid uniqueIdentifier, int id)
            {
                ICacheRefresher refresher = GetRefresher(cacheRefreshers, uniqueIdentifier);
                refresher.Refresh(id);
            }

            private void RefreshByIds(CacheRefresherCollection cacheRefreshers, Guid uniqueIdentifier, string? jsonIds)
            {
                ICacheRefresher refresher = GetRefresher(cacheRefreshers, uniqueIdentifier);
                if (jsonIds is null)
                {
                    return;
                }

                var ids = JsonSerializer.Deserialize<int[]>(jsonIds);
                if (ids is not null)
                {
                    foreach (var id in ids)
                    {
                        refresher.Refresh(id);
                    }
                }
            }

            private void RefreshByJson(CacheRefresherCollection cacheRefreshers, Guid uniqueIdentifier, string? jsonPayload, RefreshTarget target)
            {
                IJsonCacheRefresher refresher = GetJsonRefresher(cacheRefreshers, uniqueIdentifier);
                if (jsonPayload is null)
                {
                    return;
                }

                try
                {
                    RefreshByJson(refresher, jsonPayload, target);
                }
                catch (JsonException ex)
                {
                    var refreshAllPayload = refresher.GetRefreshAllPayload();
                    if (refreshAllPayload is null)
                    {
                        throw;
                    }

                    _logger.LogWarning(
                        ex,
                        "Could not read a payload for cache refresher {RefresherId}, so everything it covers is being refreshed instead. A newer release sharing the cache instructions may have extended the payload, for example during a rolling upgrade.",
                        refresher.RefresherUniqueId);
                    RefreshByJson(refresher, refreshAllPayload, target);
                }
            }

            private static void RefreshByJson(IJsonCacheRefresher refresher, string jsonPayload, RefreshTarget target)
            {
                refresher.RefreshInternal(jsonPayload);
                if (target == RefreshTarget.AllCaches)
                {
                    refresher.Refresh(jsonPayload);
                }
            }

            private void RemoveById(CacheRefresherCollection cacheRefreshers, Guid uniqueIdentifier, int id)
            {
                ICacheRefresher refresher = GetRefresher(cacheRefreshers, uniqueIdentifier);
                refresher.Remove(id);
            }

            private ICacheRefresher GetRefresher(CacheRefresherCollection cacheRefreshers, Guid id)
            {
                ICacheRefresher? refresher = cacheRefreshers[id];
                if (refresher == null)
                {
                    throw new InvalidOperationException("Cache refresher with ID \"" + id + "\" does not exist.");
                }

                return refresher;
            }

            private IJsonCacheRefresher GetJsonRefresher(CacheRefresherCollection cacheRefreshers, Guid id) =>
                GetJsonRefresher(GetRefresher(cacheRefreshers, id));

            private static IJsonCacheRefresher GetJsonRefresher(ICacheRefresher refresher)
            {
                if (refresher is not IJsonCacheRefresher jsonRefresher)
                {
                    throw new InvalidOperationException("Cache refresher with ID \"" + refresher.RefresherUniqueId +
                                                        "\" does not implement " + typeof(IJsonCacheRefresher) + ".");
                }

                return jsonRefresher;
            }
        }
    }
}
