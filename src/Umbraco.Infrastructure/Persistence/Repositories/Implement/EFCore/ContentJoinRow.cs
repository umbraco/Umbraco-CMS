using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The join shape every read query of a content repository is built on: the node and content rows, the
///     selected content version, and the LEFT JOINed content type and parent node. Entity kinds with more tables
///     extend it; a kind with a per-version table extends <see cref="ContentJoinRow{TVersionDto}" />.
/// </summary>
/// <remarks>
///     Built via object-initializer syntax only, never a positional constructor call: EF Core cannot translate
///     member access into a type built from a constructor call when a subsequent OrderBy targets it, but
///     member-init projections translate and order correctly.
/// </remarks>
internal class ContentJoinRow
{
    /// <summary>
    ///     Gets or sets the node row.
    /// </summary>
    public NodeDto Node { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the content row.
    /// </summary>
    public ContentDto Content { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the selected content version row.
    /// </summary>
    public ContentVersionDto ContentVersion { get; set; } = null!;

    /// <summary>
    ///     Gets or sets the content type row, or <c>null</c> when none resolves.
    /// </summary>
    /// <remarks>
    ///     No FK is declared from the content row's content type id to the content type table in the EF model, so
    ///     nothing guarantees every row resolves one: LEFT JOINed and nullable rather than assumed present.
    /// </remarks>
    public ContentTypeDto? ContentType { get; set; }

    /// <summary>
    ///     Gets or sets the parent node row, or <c>null</c> at the root.
    /// </summary>
    public NodeDto? ParentNode { get; set; }
}
