using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The final shape a content read query materializes: one row per entity version, carrying the DTOs entity
///     assembly needs plus the parent node's key. Entity kinds with more tables extend it; a kind with a
///     per-version table extends <see cref="ContentRow{TVersionDto}" />.
/// </summary>
/// <remarks>
///     A positional record is fine here because nothing orders or filters after the projection; see
///     <see cref="ContentJoinRow" /> for the shape that must stay composable.
/// </remarks>
/// <param name="Node">The node row.</param>
/// <param name="Content">The content row.</param>
/// <param name="ContentVersion">The selected content version row.</param>
/// <param name="ParentUniqueId">The parent node's key, or <c>null</c> at the root.</param>
internal record ContentRow(
    NodeDto Node,
    ContentDto Content,
    ContentVersionDto ContentVersion,
    Guid? ParentUniqueId);
