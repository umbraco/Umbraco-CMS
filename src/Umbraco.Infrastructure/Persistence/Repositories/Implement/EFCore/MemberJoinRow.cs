using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The join shape of the member repository: <see cref="ContentJoinRow" /> plus the member row, which holds one
///     row per node rather than one per version.
/// </summary>
internal sealed class MemberJoinRow : ContentJoinRow
{
    /// <summary>
    ///     Gets or sets the member row.
    /// </summary>
    public MemberDto Member { get; set; } = null!;
}
