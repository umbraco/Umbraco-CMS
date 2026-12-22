using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Configuration.Models;

/// <summary>
///     Content version cleanup settings for one content type, as named options with the content type alias as the name.
/// </summary>
/// <remarks>
///     <para>
///         Each setting is taken from the last of these sources that sets it: the value saved on the content type in the
///         backoffice, the <c>Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:{alias}</c> configuration section,
///         then <c>Configure</c> and <c>PostConfigure</c> calls for the alias, in the order they are registered.
///     </para>
///     <para>
///         A rule that is still <c>null</c> uses the global <see cref="ContentVersionCleanupPolicySettings" />.
///     </para>
/// </remarks>
public class ContentTypeVersionCleanupPolicySettings
{
    /// <summary>Gets or sets a value indicating whether cleanup skips versions of this content type.</summary>
    public bool? PreventCleanup { get; set; }

    /// <summary>Gets or sets the number of newest versions to keep.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepLast { get; set; }

    /// <summary>Gets or sets the number of hours to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepHourly { get; set; }

    /// <summary>Gets or sets the number of days to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepDaily { get; set; }

    /// <summary>Gets or sets the number of ISO weeks to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepWeekly { get; set; }

    /// <summary>Gets or sets the number of months to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepMonthly { get; set; }

    /// <summary>Gets or sets the number of years to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepYearly { get; set; }

    /// <summary>Gets or sets the window, counted back from the date the cleanup runs at, in which every version is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithin { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each hour is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinHourly { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each day is kept.</summary>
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
    ///     Gets the rules set here; the ones that are <c>null</c> are resolved against the global rules by the caller.
    /// </summary>
    public ContentVersionRetentionRules GetRetentionRules() => new()
    {
        KeepLast = KeepLast,
        KeepHourly = KeepHourly,
        KeepDaily = KeepDaily,
        KeepWeekly = KeepWeekly,
        KeepMonthly = KeepMonthly,
        KeepYearly = KeepYearly,
        KeepWithin = KeepWithin,
        KeepWithinHourly = KeepWithinHourly,
        KeepWithinDaily = KeepWithinDaily,
        KeepWithinWeekly = KeepWithinWeekly,
        KeepWithinMonthly = KeepWithinMonthly,
        KeepWithinYearly = KeepWithinYearly,
    };

    internal void OverrideWith(bool? preventCleanup, ContentVersionRetentionRules rules)
    {
        PreventCleanup = preventCleanup ?? PreventCleanup;
        KeepLast = rules.KeepLast ?? KeepLast;
        KeepHourly = rules.KeepHourly ?? KeepHourly;
        KeepDaily = rules.KeepDaily ?? KeepDaily;
        KeepWeekly = rules.KeepWeekly ?? KeepWeekly;
        KeepMonthly = rules.KeepMonthly ?? KeepMonthly;
        KeepYearly = rules.KeepYearly ?? KeepYearly;
        KeepWithin = rules.KeepWithin ?? KeepWithin;
        KeepWithinHourly = rules.KeepWithinHourly ?? KeepWithinHourly;
        KeepWithinDaily = rules.KeepWithinDaily ?? KeepWithinDaily;
        KeepWithinWeekly = rules.KeepWithinWeekly ?? KeepWithinWeekly;
        KeepWithinMonthly = rules.KeepWithinMonthly ?? KeepWithinMonthly;
        KeepWithinYearly = rules.KeepWithinYearly ?? KeepWithinYearly;
    }
}
