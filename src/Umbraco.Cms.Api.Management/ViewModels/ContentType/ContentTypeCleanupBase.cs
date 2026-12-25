using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Api.Management.ViewModels.ContentType;

/// <summary>
/// Serves as the base class for view models related to content type cleanup operations in the management API.
/// </summary>
public abstract class ContentTypeCleanupBase
{
    /// <summary>
    /// Gets a value indicating whether cleanup should be prevented.
    /// </summary>
    public bool PreventCleanup { get; init; }

    /// <summary>
    /// Gets or sets the number of days; all content versions newer than this value will be retained.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int? KeepAllVersionsNewerThanDays { get; init; }

    /// <summary>
    /// Gets or sets the number of days to keep the latest version per day.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int? KeepLatestVersionPerDayForDays { get; init; }

    /// <summary>Gets the number of newest versions to keep; <c>-1</c> keeps all, <c>null</c> uses the global setting.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepLast { get; init; }

    /// <summary>Gets the number of hours to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepHourly { get; init; }

    /// <summary>Gets the number of days to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepDaily { get; init; }

    /// <summary>Gets the number of ISO weeks to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepWeekly { get; init; }

    /// <summary>Gets the number of months to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepMonthly { get; init; }

    /// <summary>Gets the number of years to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepYearly { get; init; }

    /// <summary>Gets the window, such as <c>P30D</c>, counted back from the date the cleanup runs at, in which every version is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public string? KeepWithin { get; init; }

    /// <summary>Gets the window in which the newest version of each hour is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public string? KeepWithinHourly { get; init; }

    /// <summary>Gets the window in which the newest version of each day is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public string? KeepWithinDaily { get; init; }

    /// <summary>Gets the window in which the newest version of each ISO week is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public string? KeepWithinWeekly { get; init; }

    /// <summary>Gets the window in which the newest version of each month is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public string? KeepWithinMonthly { get; init; }

    /// <summary>Gets the window in which the newest version of each year is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public string? KeepWithinYearly { get; init; }
}
