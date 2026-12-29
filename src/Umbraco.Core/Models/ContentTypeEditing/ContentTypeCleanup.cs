namespace Umbraco.Cms.Core.Models.ContentTypeEditing;

/// <summary>
///     Represents the cleanup settings for content version history of a content type.
/// </summary>
public class ContentTypeCleanup
{
    private readonly ContentVersionRetentionRules _rules = ContentVersionRetentionRules.None;

    /// <summary>
    ///     Gets or sets a value indicating whether automatic cleanup of content versions is prevented.
    /// </summary>
    public bool PreventCleanup { get; init; }

    /// <summary>
    ///     Gets or sets the number of days for which all content versions should be retained; <c>null</c> or a negative value uses the global setting.
    /// </summary>
    [Obsolete("Use Rules instead. Scheduled for removal in Umbraco 21.")]
    public int? KeepAllVersionsNewerThanDays { get; init; }

    /// <summary>
    ///     Gets or sets the number of days for which to keep only the latest version per day; <c>null</c> or a negative value uses the global setting.
    /// </summary>
    [Obsolete("Use Rules instead. Scheduled for removal in Umbraco 21.")]
    public int? KeepLatestVersionPerDayForDays { get; init; }

    /// <summary>
    ///     Gets the retention rules for the content type; rules left <c>null</c> use the global settings.
    /// </summary>
    public ContentVersionRetentionRules Rules
    {
        get => _rules;
        init => _rules = value ?? ContentVersionRetentionRules.None;
    }

    internal ContentVersionRetentionRules GetRetentionRules() => Rules with
    {
#pragma warning disable CS0618 // Type or member is obsolete
        KeepWithin = Rules.KeepWithin ?? ContentVersionRetentionRules.DurationFromLegacyDays(KeepAllVersionsNewerThanDays),
        KeepWithinDaily = Rules.KeepWithinDaily ?? ContentVersionRetentionRules.DurationFromLegacyDays(KeepLatestVersionPerDayForDays),
#pragma warning restore CS0618 // Type or member is obsolete
    };
}
