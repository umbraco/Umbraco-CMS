using NPoco;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
///     Represents the NPoco implementation of <see cref="ICacheInstructionRepository" />.
/// </summary>
internal sealed class CacheInstructionRepository : RepositoryBase, ICacheInstructionRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.CacheInstructionRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    /// <param name="appCaches">The application caches.</param>
    public CacheInstructionRepository(IScopeAccessor scopeAccessor, AppCaches appCaches)
        : base(scopeAccessor, appCaches)
    {
    }

    /// <inheritdoc />
    public int CountAll()
    {
        Sql<ISqlContext> sql = Sql().SelectCount()
            .From<CacheInstructionDto>();

        return Database.ExecuteScalar<int>(sql);
    }

    /// <inheritdoc />
    public int CountPendingInstructions(int lastId)
    {
        Sql<ISqlContext> sql = Sql()
            .SelectSum<CacheInstructionDto>(c => c.InstructionCount)
            .From<CacheInstructionDto>()
            .Where<CacheInstructionDto>(dto => dto.Id > lastId);

        return Database.ExecuteScalar<int>(sql);
    }

    /// <inheritdoc />
    public int GetMaxId()
    {
        Sql<ISqlContext> sql = Sql()
            .SelectMax<CacheInstructionDto>(c => c.Id)
            .From<CacheInstructionDto>();

        return Database.ExecuteScalar<int>(sql);
    }

    /// <inheritdoc />
    public bool Exists(int id) => Database.Exists<CacheInstructionDto>(id);

    /// <inheritdoc />
    public void Add(CacheInstruction cacheInstruction)
    {
        CacheInstructionDto dto = CacheInstructionFactory.BuildDto(cacheInstruction);
        Database.Insert(dto);
    }

    /// <inheritdoc />
    public IEnumerable<CacheInstruction> GetPendingInstructions(int lastId, int maxNumberToRetrieve)
    {
        Sql<ISqlContext> sql = Sql().SelectAll()
            .From<CacheInstructionDto>()
            .Where<CacheInstructionDto>(dto => dto.Id > lastId)
            .OrderBy<CacheInstructionDto>(dto => dto.Id);
        Sql<ISqlContext> topSql = sql.SelectTop(maxNumberToRetrieve);
        return Database.Fetch<CacheInstructionDto>(topSql).Select(CacheInstructionFactory.BuildEntity);
    }

    /// <inheritdoc />
    public void DeleteInstructionsOlderThan(DateTime pruneDate)
    {
        // Using 2 queries is faster than convoluted joins.
        Sql<ISqlContext> sql = Sql()
            .SelectMax<CacheInstructionDto>(c => c.Id)
            .From<CacheInstructionDto>();
        var maxId = Database.ExecuteScalar<int>(sql);
        if (maxId == 0)
        {
            return; // No instructions to delete.
        }

        Sql<ISqlContext> deleteSql = Sql()
            .Delete<CacheInstructionDto>()
            .Where<CacheInstructionDto>(dto => dto.UtcStamp < pruneDate && dto.Id < maxId);

        Database.Execute(deleteSql);
    }
}
