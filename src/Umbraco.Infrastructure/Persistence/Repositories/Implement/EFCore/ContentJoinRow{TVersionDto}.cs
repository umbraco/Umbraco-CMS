using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The join shape of a content kind with a per-version table: <see cref="ContentJoinRow" /> plus the selected
///     version's entity-specific row.
/// </summary>
/// <typeparam name="TVersionDto">The EF Core DTO type for the entity-specific version rows.</typeparam>
internal class ContentJoinRow<TVersionDto> : ContentJoinRow
    where TVersionDto : class, IEntityVersionDto
{
    /// <summary>
    ///     Gets or sets the entity-specific row of the selected version.
    /// </summary>
    public TVersionDto EntityVersion { get; set; } = null!;
}
