namespace Umbraco.Cms.Api.Management.ViewModels.DocumentType;

/// <summary>
///     History cleanup rules; a <c>null</c> rule is not set.
/// </summary>
public sealed class DocumentTypeCleanupRulesModel
{
    /// <summary>Gets a value indicating whether cleanup is prevented.</summary>
    public bool? PreventCleanup { get; init; }

    /// <summary>Gets the number of newest versions to keep; <c>-1</c> keeps all.</summary>
    public int? KeepLast { get; init; }

    /// <summary>Gets the number of hours to keep the newest version of.</summary>
    public int? KeepHourly { get; init; }

    /// <summary>Gets the number of days to keep the newest version of.</summary>
    public int? KeepDaily { get; init; }

    /// <summary>Gets the number of ISO weeks to keep the newest version of.</summary>
    public int? KeepWeekly { get; init; }

    /// <summary>Gets the number of months to keep the newest version of.</summary>
    public int? KeepMonthly { get; init; }

    /// <summary>Gets the number of years to keep the newest version of.</summary>
    public int? KeepYearly { get; init; }

    /// <summary>Gets the window, as an ISO 8601 duration, in which every version is kept.</summary>
    public string? KeepWithin { get; init; }

    /// <summary>Gets the window in which the newest version of each hour is kept.</summary>
    public string? KeepWithinHourly { get; init; }

    /// <summary>Gets the window in which the newest version of each day is kept.</summary>
    public string? KeepWithinDaily { get; init; }

    /// <summary>Gets the window in which the newest version of each ISO week is kept.</summary>
    public string? KeepWithinWeekly { get; init; }

    /// <summary>Gets the window in which the newest version of each month is kept.</summary>
    public string? KeepWithinMonthly { get; init; }

    /// <summary>Gets the window in which the newest version of each year is kept.</summary>
    public string? KeepWithinYearly { get; init; }
}
