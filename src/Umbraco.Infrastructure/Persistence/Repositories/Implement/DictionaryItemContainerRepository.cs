using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
///     Represents a repository for dictionary item containers (folders).
/// </summary>
internal sealed class DictionaryItemContainerRepository : EntityContainerRepository, IDictionaryItemContainerRepository
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryItemContainerRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope.</param>
    /// <param name="cache">The application-level caches.</param>
    /// <param name="logger">The logger used by the repository.</param>
    /// <param name="repositoryCacheVersionService">Service for managing repository cache versions.</param>
    /// <param name="cacheSyncService">Service for synchronizing cache across distributed environments.</param>
    public DictionaryItemContainerRepository(
        IScopeAccessor scopeAccessor,
        AppCaches cache,
        ILogger<DictionaryItemContainerRepository> logger,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        ICacheSyncService cacheSyncService)
        : base(
            scopeAccessor,
            cache,
            logger,
            Constants.ObjectTypes.DictionaryItemContainer,
            repositoryCacheVersionService,
            cacheSyncService)
    {
    }
}
