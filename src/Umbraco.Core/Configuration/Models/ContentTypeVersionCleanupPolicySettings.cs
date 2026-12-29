using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Configuration.Models;

/// <summary>
///     Content version cleanup settings for one content type, as named options with the content type alias as the name.
/// </summary>
/// <remarks>
///     <para>
///         The settings come from the <c>Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:{alias}</c>
///         configuration section, then from <c>Configure</c> and <c>PostConfigure</c> calls for the alias, in the order they
///         are registered. They don't include the value saved in the backoffice.
///     </para>
///     <para>
///         A rule set here is a default: a value saved in the backoffice replaces it. Set the matching <c>Locked</c> property to
///         enforce the rule instead. A locked rule can't be changed in the backoffice, and a value that was saved there before
///         is ignored, but kept, so it applies again when the lock is removed. A rule that is <c>null</c> uses the global
///         <see cref="ContentVersionCleanupPolicySettings" />, locked or not.
///     </para>
///     <para>
///         Locks can only be set in configuration and code, and only restrict the backoffice: code can still change a rule that
///         configuration locks, and remove the lock.
///     </para>
///     <para>
///         <b>Locking a rule can delete versions.</b> The next cleanup deletes the versions that were only kept by the value
///         saved in the backoffice, and removing the lock doesn't bring them back.
///     </para>
///     <para>
///         Use <see cref="IContentTypeVersionCleanupPolicyResolver" /> to get the policy that applies to a content type,
///         including the value saved in the backoffice.
///     </para>
/// </remarks>
public class ContentTypeVersionCleanupPolicySettings
{
    /// <summary>
    ///     Gets or sets a value indicating whether cleanup skips versions of this content type; <c>null</c> uses the value saved
    ///     in the backoffice.
    /// </summary>
    /// <remarks>
    ///     Any value set here is enforced and can't be changed in the backoffice. Unlike the rules, it has no separate lock,
    ///     because the backoffice always saves this setting as on or off, so a default would never apply. Setting it to
    ///     <c>false</c> lets cleanup delete versions of a content type that had cleanup prevented in the backoffice.
    /// </remarks>
    public bool? PreventCleanup { get; set; }

    /// <summary>Gets or sets the number of newest versions to keep.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepLast { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepLast" /> can't be changed in the backoffice.</summary>
    public bool KeepLastLocked { get; set; }

    /// <summary>Gets or sets the number of hours to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepHourly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepHourly" /> can't be changed in the backoffice.</summary>
    public bool KeepHourlyLocked { get; set; }

    /// <summary>Gets or sets the number of days to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepDaily { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepDaily" /> can't be changed in the backoffice.</summary>
    public bool KeepDailyLocked { get; set; }

    /// <summary>Gets or sets the number of ISO weeks to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepWeekly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWeekly" /> can't be changed in the backoffice.</summary>
    public bool KeepWeeklyLocked { get; set; }

    /// <summary>Gets or sets the number of months to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepMonthly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepMonthly" /> can't be changed in the backoffice.</summary>
    public bool KeepMonthlyLocked { get; set; }

    /// <summary>Gets or sets the number of years to keep the newest version of.</summary>
    [Range(-1, int.MaxValue)]
    public int? KeepYearly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepYearly" /> can't be changed in the backoffice.</summary>
    public bool KeepYearlyLocked { get; set; }

    /// <summary>Gets or sets the window, counted back from the date the cleanup runs at, in which every version is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithin { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWithin" /> can't be changed in the backoffice.</summary>
    public bool KeepWithinLocked { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each hour is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinHourly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWithinHourly" /> can't be changed in the backoffice.</summary>
    public bool KeepWithinHourlyLocked { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each day is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinDaily { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWithinDaily" /> can't be changed in the backoffice.</summary>
    public bool KeepWithinDailyLocked { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each ISO week is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinWeekly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWithinWeekly" /> can't be changed in the backoffice.</summary>
    public bool KeepWithinWeeklyLocked { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each month is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinMonthly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWithinMonthly" /> can't be changed in the backoffice.</summary>
    public bool KeepWithinMonthlyLocked { get; set; }

    /// <summary>Gets or sets the window in which the newest version of each year is kept.</summary>
    [CalendarDurationUnits(ContentVersionRetentionRules.DurationUnits)]
    public CalendarDuration? KeepWithinYearly { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="KeepWithinYearly" /> can't be changed in the backoffice.</summary>
    public bool KeepWithinYearlyLocked { get; set; }

    /// <summary>
    ///     Gets the rules set here, without the value saved in the backoffice; the ones that are <c>null</c> use the global rules.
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

    /// <summary>
    ///     Turns every rule off, so no versions are kept except by the rules set after this call.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>Set at least one rule after this call.</b> Otherwise the cleanup deletes every version except the current draft,
    ///         published and pinned versions, unless rules are set in the backoffice. To keep every version instead, set
    ///         <see cref="PreventCleanup" /> to <c>true</c>.
    ///     </para>
    ///     <para>
    ///         Counts are set to <c>0</c> and durations to <c>P0D</c>. This differs from <c>null</c>, which uses the global value.
    ///         Values from the configuration section of the content type and earlier <c>Configure</c> calls are overwritten.
    ///         The locks and <see cref="PreventCleanup" /> are not changed.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     Keep only the 10 newest versions, whatever the global rules and the rules in the backoffice are:
    ///     <code>
    ///     builder.Services.Configure&lt;ContentTypeVersionCleanupPolicySettings&gt;("article", settings =&gt;
    ///     {
    ///         settings.KeepNone();
    ///         settings.KeepLast = 10;
    ///         settings.LockAll();
    ///     });
    ///     </code>
    /// </example>
    public void KeepNone()
    {
        KeepLast = 0;
        KeepHourly = 0;
        KeepDaily = 0;
        KeepWeekly = 0;
        KeepMonthly = 0;
        KeepYearly = 0;
        KeepWithin = default(CalendarDuration);
        KeepWithinHourly = default(CalendarDuration);
        KeepWithinDaily = default(CalendarDuration);
        KeepWithinWeekly = default(CalendarDuration);
        KeepWithinMonthly = default(CalendarDuration);
        KeepWithinYearly = default(CalendarDuration);
    }

    /// <summary>
    ///     Locks every setting, so none of them can be changed in the backoffice.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The rules keep their values, so this can be called before or after setting them. A rule without a value uses the
    ///         global one, also when that changes later, so calling only this method locks a content type to the global rules.
    ///     </para>
    ///     <para>
    ///         <see cref="PreventCleanup" /> is set to <c>false</c> if it has no value, because preventing cleanup in the backoffice
    ///         would otherwise bypass the locked rules.
    ///     </para>
    ///     <para>
    ///         <b>This can delete versions</b> that were only kept by a value saved in the backoffice, including those of a content
    ///         type that had cleanup prevented there.
    ///     </para>
    /// </remarks>
    public void LockAll()
    {
        PreventCleanup ??= false;
        KeepLastLocked = true;
        KeepHourlyLocked = true;
        KeepDailyLocked = true;
        KeepWeeklyLocked = true;
        KeepMonthlyLocked = true;
        KeepYearlyLocked = true;
        KeepWithinLocked = true;
        KeepWithinHourlyLocked = true;
        KeepWithinDailyLocked = true;
        KeepWithinWeeklyLocked = true;
        KeepWithinMonthlyLocked = true;
        KeepWithinYearlyLocked = true;
    }

    /// <summary>
    ///     Gets the enforced rules: the locked ones, with the inherited value where none is set here. The others are <c>null</c>.
    /// </summary>
    /// <param name="inheritedRules">The rules set here, resolved against the global rules.</param>
    /// <remarks>A locked rule that is not set anywhere is off, so it still replaces the value saved in the backoffice.</remarks>
    public ContentVersionRetentionRules GetLockedRules(ContentVersionRetentionRules inheritedRules) => new()
    {
        KeepLast = KeepLastLocked ? inheritedRules.KeepLast ?? 0 : null,
        KeepHourly = KeepHourlyLocked ? inheritedRules.KeepHourly ?? 0 : null,
        KeepDaily = KeepDailyLocked ? inheritedRules.KeepDaily ?? 0 : null,
        KeepWeekly = KeepWeeklyLocked ? inheritedRules.KeepWeekly ?? 0 : null,
        KeepMonthly = KeepMonthlyLocked ? inheritedRules.KeepMonthly ?? 0 : null,
        KeepYearly = KeepYearlyLocked ? inheritedRules.KeepYearly ?? 0 : null,
        KeepWithin = KeepWithinLocked ? inheritedRules.KeepWithin ?? default(CalendarDuration) : null,
        KeepWithinHourly = KeepWithinHourlyLocked ? inheritedRules.KeepWithinHourly ?? default(CalendarDuration) : null,
        KeepWithinDaily = KeepWithinDailyLocked ? inheritedRules.KeepWithinDaily ?? default(CalendarDuration) : null,
        KeepWithinWeekly = KeepWithinWeeklyLocked ? inheritedRules.KeepWithinWeekly ?? default(CalendarDuration) : null,
        KeepWithinMonthly = KeepWithinMonthlyLocked ? inheritedRules.KeepWithinMonthly ?? default(CalendarDuration) : null,
        KeepWithinYearly = KeepWithinYearlyLocked ? inheritedRules.KeepWithinYearly ?? default(CalendarDuration) : null,
    };

    internal ContentTypeVersionCleanupPolicySettings Clone() => (ContentTypeVersionCleanupPolicySettings)MemberwiseClone();
}
