using NPoco;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Factories;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <inheritdoc cref="ILastSyncedRepository"/>
public class LastSyncedRepository : RepositoryBase, ILastSyncedRepository
{
    private readonly IMachineInfoFactory _machineInfoFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="LastSyncedRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    /// <param name="appCaches">The cache manager used for caching repository data.</param>
    /// <param name="machineInfoFactory">Factory for obtaining information about the current machine instance.</param>
    public LastSyncedRepository(IScopeAccessor scopeAccessor, AppCaches appCaches, IMachineInfoFactory machineInfoFactory)
        : base(scopeAccessor, appCaches)
    {
        _machineInfoFactory = machineInfoFactory;
    }


    /// <inheritdoc />
    public async Task<int?> GetInternalIdAsync()
    {
        string machineName = _machineInfoFactory.GetMachineIdentifier();

        Sql<ISqlContext> sql = Database.SqlContext.Sql()
            .Select<LastSyncedDto>(x => x.LastSyncedInternalId)
            .From<LastSyncedDto>()
            .Where<LastSyncedDto>(x => x.MachineId == machineName);

        return await Database.ExecuteScalarAsync<int?>(sql);
    }

    /// <inheritdoc />
    public async Task<int?> GetExternalIdAsync()
    {
        string machineName = _machineInfoFactory.GetMachineIdentifier();

        Sql<ISqlContext> sql = Database.SqlContext.Sql()
            .Select<LastSyncedDto>(x => x.LastSyncedExternalId)
            .From<LastSyncedDto>()
            .Where<LastSyncedDto>(x => x.MachineId == machineName);

        return await Database.ExecuteScalarAsync<int?>(sql);
    }

    /// <inheritdoc />
    public async Task SaveInternalIdAsync(int id)
    {
        LastSyncedDto dto = new LastSyncedDto()
        {
            MachineId = _machineInfoFactory.GetMachineIdentifier(),
            LastSyncedInternalId = id,
            LastSyncedDate = DateTime.Now,
        };

        await Database.InsertOrUpdateAsync(
            dto,
            $"SET {QuoteColumnName("lastSyncedInternalId")}=@LastSyncedInternalId, {QuoteColumnName("lastSyncedDate")}=@LastSyncedDate WHERE {QuoteColumnName("machineId")}=@MachineId",
            new
            {
                dto.LastSyncedInternalId,
                dto.LastSyncedDate,
                dto.MachineId,
            });
    }

    /// <inheritdoc />
    public async Task SaveExternalIdAsync(int id)
    {
        LastSyncedDto dto = new LastSyncedDto()
        {
            MachineId = _machineInfoFactory.GetMachineIdentifier(),
            LastSyncedExternalId = id,
            LastSyncedDate = DateTime.Now,
        };

        await Database.InsertOrUpdateAsync(
            dto,
            $"SET {QuoteColumnName("lastSyncedExternalId")}=@LastSyncedExternalId, {QuoteColumnName("lastSyncedDate")}=@LastSyncedDate WHERE {QuoteColumnName("machineId")}=@MachineId",
            new
            {
                dto.LastSyncedExternalId,
                dto.LastSyncedDate,
                dto.MachineId,
            });
    }

    /// <inheritdoc />
    public async Task DeleteEntriesOlderThanAsync(DateTime pruneDate)
    {
        Sql<ISqlContext> maxIdSql = Database.SqlContext.Sql()
                .SelectMax<CacheInstructionDto>(x => x.Id)
                .From<CacheInstructionDto>();
        var maxId = await Database.ExecuteScalarAsync<int>(maxIdSql);

        // An old entry that points to the newest instruction belongs to an idle server that is up to date, so it's kept.
        Sql sql =
            new Sql().Append(
                @$"DELETE FROM {QuoteTableName("umbracoLastSynced")} WHERE {QuoteColumnName("lastSyncedDate")} < @pruneDate AND ({QuoteColumnName("lastSyncedExternalId")} IS NULL OR {QuoteColumnName("lastSyncedExternalId")} <> @maxId) AND ({QuoteColumnName("lastSyncedInternalId")} IS NULL OR {QuoteColumnName("lastSyncedInternalId")} <> @maxId) OR ({QuoteColumnName("lastSyncedInternalId")} > @maxId AND {QuoteColumnName("lastSyncedExternalId")} > @maxId);",
                new { pruneDate, maxId });

        await Database.ExecuteAsync(sql);
    }
}
