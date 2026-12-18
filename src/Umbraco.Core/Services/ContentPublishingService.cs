using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Provides services for publishing and unpublishing content, including scheduled publishing and branch publishing.
/// </summary>
internal sealed class ContentPublishingService : ContentPublishingServiceBase<IContent, IContentService>, IContentPublishingService
{
    private const string PublishBranchOperationType = "ContentPublishBranch";

    private readonly ICoreScopeProvider _coreScopeProvider;
    private readonly IContentService _contentService;
    private readonly IUserIdKeyResolver _userIdKeyResolver;
    private readonly ILanguageService _languageService;
    private readonly ILogger<ContentPublishingService> _logger;
    private readonly ILongRunningOperationService _longRunningOperationService;
    private readonly IUmbracoContextFactory _umbracoContextFactory;

    protected override int WriteLockId => Constants.Locks.ContentTree;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentPublishingService"/> class.
    /// </summary>
    /// <param name="coreScopeProvider">The core scope provider.</param>
    /// <param name="contentService">The content service.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    /// <param name="contentValidationService">The content validation service.</param>
    /// <param name="contentTypeService">The content type service.</param>
    /// <param name="languageService">The language service.</param>
    /// <param name="optionsMonitor">The content settings options monitor.</param>
    /// <param name="relationService">The relation service.</param>
    /// <param name="userService">The user service.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="longRunningOperationService">The long running operation service.</param>
    /// <param name="umbracoContextFactory">The Umbraco context factory.</param>
    public ContentPublishingService(
        ICoreScopeProvider coreScopeProvider,
        IContentService contentService,
        IUserIdKeyResolver userIdKeyResolver,
        IContentValidationService contentValidationService,
        IContentTypeService contentTypeService,
        ILanguageService languageService,
        IOptionsMonitor<ContentSettings> optionsMonitor,
        IRelationService relationService,
        IUserService userService,
        ILogger<ContentPublishingService> logger,
        ILongRunningOperationService longRunningOperationService,
        IUmbracoContextFactory umbracoContextFactory)
        : base(
            coreScopeProvider,
            contentService,
            userIdKeyResolver,
            contentValidationService,
            contentTypeService,
            languageService,
            optionsMonitor,
            relationService,
            userService,
            logger)
    {
        _coreScopeProvider = coreScopeProvider;
        _contentService = contentService;
        _userIdKeyResolver = userIdKeyResolver;
        _languageService = languageService;
        _logger = logger;
        _longRunningOperationService = longRunningOperationService;
        _umbracoContextFactory = umbracoContextFactory;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Documents are admitted one request per process into the content write path; see <see cref="ContentWriteGate"/>.
    /// Elements write under their own lock and are not gated.
    /// </remarks>
    protected override Task<Attempt<ContentPublishingResult, ContentPublishingOperationStatus>> RunInWritePathAsync(
        Func<Task<Attempt<ContentPublishingResult, ContentPublishingOperationStatus>>> publish,
        bool callerIsInScope)
        => ContentWriteGate.Shared.RunAsync(publish, callerIsInScope);

    /// <inheritdoc />
    public async Task<Attempt<ContentPublishingBranchResult, ContentPublishingOperationStatus>> PublishBranchAsync(
        Guid key,
        IEnumerable<string> cultures,
        PublishBranchFilter publishBranchFilter,
        Guid userKey,
        bool useBackgroundThread)
    {
        if (useBackgroundThread is false)
        {
            Attempt<ContentPublishingBranchInternalResult, ContentPublishingOperationStatus> minimalAttempt
                = await PerformPublishBranchAsync(key, cultures, publishBranchFilter, userKey, returnContent: true);
            return MapInternalPublishingAttempt(minimalAttempt);
        }

        _logger.LogDebug("Starting long running operation for publishing branch {DocumentKey} on background thread.", key);
        Attempt<Guid, LongRunningOperationEnqueueStatus> enqueueAttempt = await _longRunningOperationService.RunAsync(
            PublishBranchOperationType,
            async _ => await PerformPublishBranchAsync(key, cultures, publishBranchFilter, userKey, returnContent: false),
            allowConcurrentExecution: true);
        if (enqueueAttempt.Success)
        {
            return Attempt.SucceedWithStatus(
                ContentPublishingOperationStatus.Accepted,
                new ContentPublishingBranchResult { AcceptedTaskId = enqueueAttempt.Result });
        }

        return Attempt.FailWithStatus(
            ContentPublishingOperationStatus.Unknown,
            new ContentPublishingBranchResult
            {
                FailedItems =
                [
                    new ContentPublishingBranchItemResult
                    {
                        Key = key,
                        OperationStatus = ContentPublishingOperationStatus.Unknown,
                    }
                ],
            });
    }

    private async Task<Attempt<ContentPublishingBranchInternalResult, ContentPublishingOperationStatus>> PerformPublishBranchAsync(
        Guid key,
        IEnumerable<string> cultures,
        PublishBranchFilter publishBranchFilter,
        Guid userKey,
        bool returnContent)
    {
        // Ensure we have an UmbracoContext in case running on a background thread so operations that run in the published notification handlers
        // have access to this (e.g. webhooks).
        using UmbracoContextReference umbracoContextReference = _umbracoContextFactory.EnsureUmbracoContext();

        await using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
        IContent? content = _contentService.GetById(key);
        if (content is null)
        {
            return Attempt.FailWithStatus(
                ContentPublishingOperationStatus.ContentNotFound,
                new ContentPublishingBranchInternalResult
                {
                    FailedItems =
                    [
                        new ContentPublishingBranchItemResult
                        {
                            Key = key,
                            OperationStatus = ContentPublishingOperationStatus.ContentNotFound,
                        }
                    ],
                });
        }

        var culturesToPublish = cultures.ToArray();
        var rootCulturesToValidate = await GetRootCulturesToValidateAsync(content, culturesToPublish, publishBranchFilter);
        if (rootCulturesToValidate.Length > 0)
        {
            ContentValidationResult validationResult = await ValidateCurrentContentAsync(content, rootCulturesToValidate, userKey);
            if (validationResult.ValidationErrors.Any())
            {
                scope.Complete();
                return Attempt.FailWithStatus(
                    ContentPublishingOperationStatus.FailedBranch,
                    new ContentPublishingBranchInternalResult
                    {
                        ContentKey = content.Key,
                        Content = returnContent ? content : null,
                        FailedItems =
                        [
                            new ContentPublishingBranchItemResult
                            {
                                Key = content.Key,
                                OperationStatus = ContentPublishingOperationStatus.ContentInvalid,
                            }
                        ],
                    });
            }
        }

        var userId = await _userIdKeyResolver.GetAsync(userKey);
        IEnumerable<PublishResult> result = _contentService.PublishBranch(content, publishBranchFilter, culturesToPublish, userId);
        scope.Complete();

        var itemResults = result.ToDictionary(r => r.Content.Key, r => r.ToContentPublishingOperationStatus());
        var branchResult = new ContentPublishingBranchInternalResult
        {
            ContentKey = content.Key,
            Content = returnContent ? content : null,
            SucceededItems = itemResults
                .Where(i => i.Value is ContentPublishingOperationStatus.Success)
                .Select(i => new ContentPublishingBranchItemResult { Key = i.Key, OperationStatus = i.Value })
                .ToArray(),
            FailedItems = itemResults
                .Where(i => i.Value is not ContentPublishingOperationStatus.Success)
                .Select(i => new ContentPublishingBranchItemResult { Key = i.Key, OperationStatus = i.Value })
                .ToArray(),
        };

        Attempt<ContentPublishingBranchInternalResult, ContentPublishingOperationStatus> attempt = branchResult.FailedItems.Any() is false
            ? Attempt.SucceedWithStatus(ContentPublishingOperationStatus.Success, branchResult)
            : Attempt.FailWithStatus(ContentPublishingOperationStatus.FailedBranch, branchResult);

        return attempt;
    }

    /// <summary>
    /// Determines the cultures of the branch root that a branch publish will (re)publish, mirroring the
    /// selection made by <see cref="IContentService.PublishBranch"/> so that unchanged, already published
    /// cultures do not block the operation.
    /// </summary>
    private async Task<string[]> GetRootCulturesToValidateAsync(IContent content, string[] cultures, PublishBranchFilter publishBranchFilter)
    {
        var forceRepublish = publishBranchFilter.HasFlag(PublishBranchFilter.ForceRepublish);

        if (content.ContentType.VariesByCulture() is false)
        {
            return content.Published && content.Edited is false && forceRepublish is false
                ? []
                : [Constants.System.InvariantCulture];
        }

        if (content.Published is false)
        {
            return cultures.Contains(Constants.System.InvariantCulture)
                ? content.AvailableCultures.ToArray()
                : cultures;
        }

        var defaultCulture = await _languageService.GetDefaultIsoCodeAsync();
        return cultures
            .Select(culture => culture == Constants.System.InvariantCulture ? defaultCulture : culture)
            .Where(culture => forceRepublish || content.IsCulturePublished(culture) is false || content.IsCultureEdited(culture) || content.InvariantEdited)
            .Distinct(StringComparer.InvariantCultureIgnoreCase)
            .ToArray();
    }

    /// <inheritdoc/>
    public async Task<bool> IsPublishingBranchAsync(Guid taskId)
        => await _longRunningOperationService.GetStatusAsync(taskId) is LongRunningOperationStatus.Enqueued or LongRunningOperationStatus.Running;

    /// <inheritdoc/>
    public async Task<Attempt<ContentPublishingBranchResult, ContentPublishingOperationStatus>> GetPublishBranchResultAsync(Guid taskId)
    {
        Attempt<Attempt<ContentPublishingBranchInternalResult, ContentPublishingOperationStatus>, LongRunningOperationResultStatus> result =
            await _longRunningOperationService
                .GetResultAsync<Attempt<ContentPublishingBranchInternalResult, ContentPublishingOperationStatus>>(taskId);

        if (result.Success is false)
        {
            return Attempt.FailWithStatus(
                result.Status switch
                {
                    LongRunningOperationResultStatus.OperationNotFound => ContentPublishingOperationStatus.TaskResultNotFound,
                    LongRunningOperationResultStatus.OperationFailed => ContentPublishingOperationStatus.Failed,
                    _ => ContentPublishingOperationStatus.Unknown,
                },
                new ContentPublishingBranchResult());
        }

        return MapInternalPublishingAttempt(result.Result);
    }

    private Attempt<ContentPublishingBranchResult, ContentPublishingOperationStatus> MapInternalPublishingAttempt(
        Attempt<ContentPublishingBranchInternalResult, ContentPublishingOperationStatus> minimalAttempt) =>
        minimalAttempt.Success
            ? Attempt.SucceedWithStatus(minimalAttempt.Status, MapMinimalPublishingBranchResult(minimalAttempt.Result))
            : Attempt.FailWithStatus(minimalAttempt.Status, MapMinimalPublishingBranchResult(minimalAttempt.Result));

    private ContentPublishingBranchResult MapMinimalPublishingBranchResult(ContentPublishingBranchInternalResult internalResult) =>
        new()
        {
            Content = internalResult.Content
                      ?? (internalResult.ContentKey is null ? null : _contentService.GetById(internalResult.ContentKey.Value)),
            SucceededItems = internalResult.SucceededItems,
            FailedItems = internalResult.FailedItems,
        };
}
