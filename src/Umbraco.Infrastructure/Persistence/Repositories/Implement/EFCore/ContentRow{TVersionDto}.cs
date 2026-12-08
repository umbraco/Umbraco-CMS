using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The materialized row of a content kind with a per-version table: <see cref="ContentRow" /> plus the
///     entity-specific row of the version.
/// </summary>
/// <typeparam name="TVersionDto">The EF Core DTO type for the entity-specific version rows.</typeparam>
/// <param name="Node">The node row.</param>
/// <param name="Content">The content row.</param>
/// <param name="ContentVersion">The selected content version row.</param>
/// <param name="EntityVersion">The entity-specific row of the selected version.</param>
/// <param name="ParentUniqueId">The parent node's key, or <c>null</c> at the root.</param>
internal record ContentRow<TVersionDto>(
    NodeDto Node,
    ContentDto Content,
    ContentVersionDto ContentVersion,
    TVersionDto EntityVersion,
    Guid? ParentUniqueId)
    : ContentRow(Node, Content, ContentVersion, ParentUniqueId)
    where TVersionDto : class, IEntityVersionDto;
