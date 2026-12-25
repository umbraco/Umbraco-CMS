namespace Umbraco.Cms.Core.Models;

/// <summary>
///     Represents the content version cleanup policy settings for a specific content type.
/// </summary>
/// <remarks>
///     These settings control how historical content versions are cleaned up to manage database size.
///     Each content type can have its own cleanup policy.
/// </remarks>
public class ContentVersionCleanupPolicySettings
{
    private ContentVersionRetentionRules _rules = ContentVersionRetentionRules.None;

    /// <summary>
    ///     Gets or sets the identifier of the content type these settings apply to.
    /// </summary>
    public int ContentTypeId { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether version cleanup should be prevented for this content type.
    /// </summary>
    /// <value>
    ///     <c>true</c> to prevent automatic cleanup of versions; <c>false</c> to allow cleanup.
    /// </value>
    public bool PreventCleanup { get; set; }

    /// <summary>
    ///     Gets or sets the retention rules for this content type; rules left <c>null</c> use the global settings.
    /// </summary>
    public ContentVersionRetentionRules Rules
    {
        get => _rules;
        set => _rules = value ?? ContentVersionRetentionRules.None;
    }

    /// <summary>
    ///     Gets or sets the number of days to keep all versions.
    /// </summary>
    /// <value>
    ///     The number of days during which all versions are retained, or <c>null</c> or a negative value to use the global default.
    /// </value>
    /// <remarks>
    ///     All versions created within this time period will be kept regardless of other settings.
    /// </remarks>
    [Obsolete("Use Rules.KeepWithin instead. Scheduled for removal in Umbraco 21.")]
    public int? KeepAllVersionsNewerThanDays
    {
        get => Rules.KeepWithin?.ToWholeDays();
        set => Rules = Rules with { KeepWithin = ContentVersionRetentionRules.DurationFromLegacyDays(value) };
    }

    /// <summary>
    ///     Gets or sets the number of days to keep the latest version per day.
    /// </summary>
    /// <value>
    ///     The number of days during which only the latest version per day is retained, or <c>null</c> or a negative value to use the global default.
    /// </value>
    /// <remarks>
    ///     After the <c>KeepAllVersionsNewerThanDays</c> period, only one version per day is kept for this duration.
    /// </remarks>
    [Obsolete("Use Rules.KeepWithinDaily instead. Scheduled for removal in Umbraco 21.")]
    public int? KeepLatestVersionPerDayForDays
    {
        get => Rules.KeepWithinDaily?.ToWholeDays();
        set => Rules = Rules with { KeepWithinDaily = ContentVersionRetentionRules.DurationFromLegacyDays(value) };
    }

    /// <summary>
    ///     Gets or sets the date and time when these settings were last updated.
    /// </summary>
    [Obsolete("Content types no longer record when their cleanup policy changed. Scheduled for removal in Umbraco 21.")]
    public DateTime Updated { get; set; }
}
