using System.Runtime.Serialization;
using Umbraco.Cms.Core.Models.Entities;

namespace Umbraco.Cms.Core.Models.ContentEditing;

/// <summary>
///     Represents the history cleanup settings for content versions.
/// </summary>
[DataContract(Name = "historyCleanup", Namespace = "")]
public class HistoryCleanup : BeingDirtyBase
{
    private ContentVersionRetentionRules _rules = ContentVersionRetentionRules.None;
    private bool _preventCleanup;

    /// <summary>
    ///     Gets or sets a value indicating whether to prevent automatic history cleanup for this content.
    /// </summary>
    [DataMember(Name = "preventCleanup")]
    public bool PreventCleanup
    {
        get => _preventCleanup;
        set => SetPropertyValueAndDetectChanges(value, ref _preventCleanup, nameof(PreventCleanup));
    }

    /// <summary>
    ///     Gets or sets the retention rules for this content type; rules left <c>null</c> use the global settings.
    /// </summary>
    [DataMember(Name = "rules")]
    public ContentVersionRetentionRules Rules
    {
        get => _rules;
        set => SetPropertyValueAndDetectChanges(value ?? ContentVersionRetentionRules.None, ref _rules!, nameof(Rules));
    }

    /// <summary>
    ///     Gets or sets the number of days to keep all versions of this content; <c>null</c> or a negative value uses the global setting.
    /// </summary>
    [Obsolete("Use Rules.KeepWithin instead. Scheduled for removal in Umbraco 21.")]
    [DataMember(Name = "keepAllVersionsNewerThanDays")]
    public int? KeepAllVersionsNewerThanDays
    {
        get => Rules.KeepWithin?.ToWholeDays();
        set => Rules = Rules with { KeepWithin = ContentVersionRetentionRules.DurationFromLegacyDays(value) };
    }

    /// <summary>
    ///     Gets or sets the number of days to keep the latest version per day for this content; <c>null</c> or a negative value uses the global setting.
    /// </summary>
    [Obsolete("Use Rules.KeepWithinDaily instead. Scheduled for removal in Umbraco 21.")]
    [DataMember(Name = "keepLatestVersionPerDayForDays")]
    public int? KeepLatestVersionPerDayForDays
    {
        get => Rules.KeepWithinDaily?.ToWholeDays();
        set => Rules = Rules with { KeepWithinDaily = ContentVersionRetentionRules.DurationFromLegacyDays(value) };
    }
}
