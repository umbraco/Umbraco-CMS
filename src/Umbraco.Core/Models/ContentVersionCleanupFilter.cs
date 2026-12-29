namespace Umbraco.Cms.Core.Models;

/// <summary>
///     Selects the content items that have versions which may have become deletable since a previous cleanup.
/// </summary>
/// <param name="ContentTypeIds">The ids of the content types of the items.</param>
/// <param name="VersionDates">The version dates to look for; an item matches when any of its versions is dated in one of the ranges.</param>
public sealed record ContentVersionCleanupFilter(IReadOnlyCollection<int> ContentTypeIds, IReadOnlyCollection<ContentVersionDateRange> VersionDates);
