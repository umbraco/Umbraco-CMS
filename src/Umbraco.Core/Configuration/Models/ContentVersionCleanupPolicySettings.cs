using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Configuration.Models;

/// <summary>
///     Model representing the global content version cleanup policy.
/// </summary>
/// <remarks>
///     The rules work as described on <see cref="ContentVersionRetentionRules" />. A document or element type can override
///     each rule; the rules it leaves unset use the values here.
/// </remarks>
public class ContentVersionCleanupPolicySettings : IValidatableObject
{
    private const bool StaticEnableCleanup = true;
    private const int StaticKeepAllVersionsNewerThanDays = 7;
    private const int StaticKeepLatestVersionPerDayForDays = 90;
    private const int StaticMaxVersionsToDeletePerRun = 50_000;

    /// <summary>
    ///     Gets or sets a value indicating whether or not the cleanup job should be executed. Defaults to <c>true</c>.
    /// </summary>
    [DefaultValue(StaticEnableCleanup)]
    public bool EnableCleanup { get; set; } = StaticEnableCleanup;

    /// <summary>Gets or sets the number of newest versions to keep.</summary>
    [Range(-1, int.MaxValue)]
    public int KeepLast { get; set; }

    /// <summary>Gets or sets the number of hours to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int KeepHourly { get; set; }

    /// <summary>Gets or sets the number of days to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int KeepDaily { get; set; }

    /// <summary>Gets or sets the number of ISO weeks to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int KeepWeekly { get; set; }

    /// <summary>Gets or sets the number of months to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int KeepMonthly { get; set; }

    /// <summary>Gets or sets the number of years to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int KeepYearly { get; set; }

    /// <summary>Gets or sets the window, counted back from the date the cleanup runs at, in which every version is kept. Defaults to <c>P7D</c>.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithin { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each hour is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinHourly { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each day is kept. Defaults to <c>P90D</c>.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinDaily { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each ISO week is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinWeekly { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each month is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinMonthly { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each year is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinYearly { get; set; }

    /// <summary>
    ///     Gets or sets the number of days where all historical content versions are kept.
    /// </summary>
    [Obsolete("Use KeepWithin instead, which takes precedence when set. Scheduled for removal in Umbraco 21.")]
    [DefaultValue(StaticKeepAllVersionsNewerThanDays)]
    public int KeepAllVersionsNewerThanDays { get; set; } = StaticKeepAllVersionsNewerThanDays;

    /// <summary>
    ///     Gets or sets the number of days where the latest historical content version for that day are kept.
    /// </summary>
    [Obsolete("Use KeepWithinDaily instead, which takes precedence when set. Scheduled for removal in Umbraco 21.")]
    [DefaultValue(StaticKeepLatestVersionPerDayForDays)]
    public int KeepLatestVersionPerDayForDays { get; set; } = StaticKeepLatestVersionPerDayForDays;

    /// <summary>
    ///     Gets or sets the maximum number of content versions to delete per cleanup run. A run stops after the content item
    ///     that reaches it, and the next run continues with the following item. A value of 0 means no limit.
    /// </summary>
    [DefaultValue(StaticMaxVersionsToDeletePerRun)]
    public int MaxVersionsToDeletePerRun { get; set; } = StaticMaxVersionsToDeletePerRun;

    /// <summary>
    ///     Gets or sets settings per content type, keyed by content type alias. They override the value set in the
    ///     backoffice, rule by rule; read the resolved settings for a content type through
    ///     <c>IOptionsFactory&lt;ContentTypeVersionCleanupPolicySettings&gt;</c> with the alias as the name.
    /// </summary>
    public Dictionary<string, ContentTypeVersionCleanupPolicySettings> ContentTypes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets the global retention rules, with the legacy day settings applied where the matching duration is unset.
    /// </summary>
    public ContentVersionRetentionRules GetRetentionRules() => new()
    {
        KeepLast = KeepLast,
        KeepHourly = KeepHourly,
        KeepDaily = KeepDaily,
        KeepWeekly = KeepWeekly,
        KeepMonthly = KeepMonthly,
        KeepYearly = KeepYearly,
#pragma warning disable CS0618 // Type or member is obsolete
        KeepWithin = KeepWithin ?? CalendarDuration.FromDays(Math.Max(0, KeepAllVersionsNewerThanDays)),
        KeepWithinDaily = KeepWithinDaily ?? CalendarDuration.FromDays(Math.Max(0, KeepLatestVersionPerDayForDays)),
#pragma warning restore CS0618 // Type or member is obsolete
        KeepWithinHourly = KeepWithinHourly,
        KeepWithinWeekly = KeepWithinWeekly,
        KeepWithinMonthly = KeepWithinMonthly,
        KeepWithinYearly = KeepWithinYearly,
    };

    /// <inheritdoc />
    /// <remarks>Validates the settings per content type, as data annotations do not reach dictionary values.</remarks>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach ((var alias, ContentTypeVersionCleanupPolicySettings? settings) in ContentTypes)
        {
            if (settings is null)
            {
                continue;
            }

            var results = new List<ValidationResult>();
            Validator.TryValidateObject(settings, new ValidationContext(settings), results, validateAllProperties: true);

            foreach (ValidationResult result in results)
            {
                yield return new ValidationResult(
                    result.ErrorMessage,
                    result.MemberNames.Select(memberName => $"{nameof(ContentTypes)}:{alias}:{memberName}"));
            }
        }
    }
}
