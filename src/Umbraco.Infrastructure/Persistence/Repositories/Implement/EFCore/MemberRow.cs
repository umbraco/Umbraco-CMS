using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The row a member read query materializes: <see cref="ContentRow" /> plus the member row.
/// </summary>
/// <param name="Node">The node row.</param>
/// <param name="Content">The content row.</param>
/// <param name="ContentVersion">The selected content version row.</param>
/// <param name="Member">The member row.</param>
/// <param name="ParentUniqueId">The parent node's key, or <c>null</c> at the root.</param>
internal sealed record MemberRow(
    NodeDto Node,
    ContentDto Content,
    ContentVersionDto ContentVersion,
    MemberDto Member,
    Guid? ParentUniqueId)
    : ContentRow(Node, Content, ContentVersion, ParentUniqueId);
