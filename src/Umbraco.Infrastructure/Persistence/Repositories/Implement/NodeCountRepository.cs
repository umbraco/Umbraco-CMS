using Microsoft.Extensions.DependencyInjection;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
/// Repository responsible for managing and persisting node count data within the Umbraco CMS.
/// Provides methods for retrieving and updating the count of content nodes.
/// </summary>
public class NodeCountRepository : RepositoryBase, INodeCountRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NodeCountRepository"/> class with the specified scope accessor.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    /// <param name="appCaches">The application caches.</param>
    public NodeCountRepository(IScopeAccessor scopeAccessor, AppCaches appCaches)
        : base(scopeAccessor, appCaches)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NodeCountRepository"/> class with the specified scope accessor.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 22.")]
    public NodeCountRepository(IScopeAccessor scopeAccessor)
        : this(
            scopeAccessor,
            StaticServiceProvider.Instance.GetRequiredService<AppCaches>())
    {
    }

    /// <inheritdoc />
    public int GetNodeCount(Guid nodeType)
    {
        Sql<ISqlContext> query = Sql()
            .SelectCount()
            .From<NodeDto>()
            .Where<NodeDto>(x => x.NodeObjectType == nodeType && x.Trashed == false);

        return Database.ExecuteScalar<int>(query);
    }

    /// <summary>
    /// Gets the count of media nodes that are not trashed and are not of the folder media type.
    /// </summary>
    /// <returns>
    /// The total number of media nodes that are not in the recycle bin and are not folders.
    /// </returns>
    public int GetMediaCount()
    {
        Sql<ISqlContext> query = Sql()
            .SelectCount()
            .From<NodeDto>()
            .InnerJoin<ContentDto>()
            .On<NodeDto, ContentDto>(left => left.NodeId, right => right.NodeId)
            .InnerJoin<ContentTypeDto>()
            .On<ContentDto, ContentTypeDto>(left => left.ContentTypeId, right => right.NodeId)
            .Where<NodeDto>(x => x.NodeObjectType == Constants.ObjectTypes.Media)
            .Where<NodeDto>(x => !x.Trashed)
            .Where<ContentTypeDto>(x => x.Alias != Constants.Conventions.MediaTypes.Folder);

        return Database.ExecuteScalar<int>(query);
    }
}
