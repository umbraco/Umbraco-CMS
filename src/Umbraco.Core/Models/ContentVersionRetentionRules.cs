using System.ComponentModel.DataAnnotations;

namespace Umbraco.Cms.Core.Models;

/// <summary>
///     The rules that decide which versions of a content item are kept when old versions are cleaned up.
/// </summary>
/// <remarks>
///     <para>
///         A version is kept when any rule keeps it. The current draft, the published version and pinned versions are always
///         kept, and they count towards every rule like any other version.
///     </para>
///     <para>
///         The count rules keep the newest version in each of the last <c>n</c> hours, days, ISO weeks, months or years that
///         have a version; <c>0</c> switches a rule off and <c>-1</c> keeps every such period. While a count rule still has
///         periods left, the oldest version is kept as well.
///     </para>
///     <para>
///         The duration rules count back from the date the cleanup runs at. <see cref="KeepWithin" /> keeps every version
///         in that window; the other duration rules keep the newest version per period in theirs. A zero duration switches a
///         rule off. A <c>null</c> rule inherits from the policy it is resolved against.
///     </para>
/// </remarks>
public sealed record ContentVersionRetentionRules
{
    /// <summary>The units the duration rules can use: years, months, days and hours.</summary>
    public const CalendarDurationUnits DurationUnits = CalendarDurationUnits.Years | CalendarDurationUnits.Months | CalendarDurationUnits.Days | CalendarDurationUnits.Hours;

    /// <summary>Gets an instance with no rules set.</summary>
    public static ContentVersionRetentionRules None { get; } = new();

    /// <summary>Gets the number of newest versions to keep.</summary>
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

    /// <summary>Gets the window, counted back from the date the cleanup runs at, in which every version is kept.</summary>
    [CalendarDurationUnits(DurationUnits)]
    public CalendarDuration? KeepWithin { get; init; }

    /// <summary>Gets the window in which the newest version of each hour is kept.</summary>
    [CalendarDurationUnits(DurationUnits)]
    public CalendarDuration? KeepWithinHourly { get; init; }

    /// <summary>Gets the window in which the newest version of each day is kept.</summary>
    [CalendarDurationUnits(DurationUnits)]
    public CalendarDuration? KeepWithinDaily { get; init; }

    /// <summary>Gets the window in which the newest version of each ISO week is kept.</summary>
    [CalendarDurationUnits(DurationUnits)]
    public CalendarDuration? KeepWithinWeekly { get; init; }

    /// <summary>Gets the window in which the newest version of each month is kept.</summary>
    [CalendarDurationUnits(DurationUnits)]
    public CalendarDuration? KeepWithinMonthly { get; init; }

    /// <summary>Gets the window in which the newest version of each year is kept.</summary>
    [CalendarDurationUnits(DurationUnits)]
    public CalendarDuration? KeepWithinYearly { get; init; }

    /// <summary>Converts a legacy day setting to a duration, where a negative value means the setting is unset.</summary>
    internal static CalendarDuration? DurationFromLegacyDays(int? days) => days is >= 0 and int value ? CalendarDuration.FromDays(value) : null;

    /// <summary>
    ///     Gets the reasons these rules are invalid, or an empty collection when they are valid.
    /// </summary>
    /// <remarks>A count can't be below <c>-1</c>, and a duration can only use <see cref="DurationUnits" />.</remarks>
    internal IReadOnlyCollection<string> GetValidationErrors()
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(this, new ValidationContext(this), results, validateAllProperties: true);
        return results.Select(x => x.ErrorMessage ?? string.Join(", ", x.MemberNames)).ToArray();
    }

    /// <summary>
    ///     Resolves these rules against a fallback: each rule that is <c>null</c> here takes the fallback's value.
    /// </summary>
    public ContentVersionRetentionRules InheritFrom(ContentVersionRetentionRules fallback) => new()
    {
        KeepLast = KeepLast ?? fallback.KeepLast,
        KeepHourly = KeepHourly ?? fallback.KeepHourly,
        KeepDaily = KeepDaily ?? fallback.KeepDaily,
        KeepWeekly = KeepWeekly ?? fallback.KeepWeekly,
        KeepMonthly = KeepMonthly ?? fallback.KeepMonthly,
        KeepYearly = KeepYearly ?? fallback.KeepYearly,
        KeepWithin = KeepWithin ?? fallback.KeepWithin,
        KeepWithinHourly = KeepWithinHourly ?? fallback.KeepWithinHourly,
        KeepWithinDaily = KeepWithinDaily ?? fallback.KeepWithinDaily,
        KeepWithinWeekly = KeepWithinWeekly ?? fallback.KeepWithinWeekly,
        KeepWithinMonthly = KeepWithinMonthly ?? fallback.KeepWithinMonthly,
        KeepWithinYearly = KeepWithinYearly ?? fallback.KeepWithinYearly,
    };
}
