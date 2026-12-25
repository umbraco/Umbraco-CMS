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
///     <para>
///         Read these settings through <c>IOptionsFactory&lt;ContentTypeVersionCleanupPolicySettings&gt;</c>.
///         <c>IOptionsMonitor</c> and <c>IOptionsSnapshot</c> cache them per name, so they can miss changes saved in the
///         backoffice.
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

    /// <summary>
    ///     Replaces every setting with the value of the global policy, so none of them can be changed in the backoffice.
    /// </summary>
    /// <param name="policy">The global policy to copy the retention rules from.</param>
    /// <remarks>
    ///     <para>
    ///         A setting that is <c>null</c> also uses the global value, but can still be changed in the backoffice. After this
    ///         call no setting is <c>null</c>: a rule the global policy leaves unset is turned off, and
    ///         <see cref="PreventCleanup" />, which has no global value, is set to <c>false</c>.
    ///     </para>
    ///     <para>
    ///         Values from the backoffice, the configuration section of the content type and earlier <c>Configure</c> calls are
    ///         overwritten, so set the values that differ from the global policy after this call. They can't be changed in the
    ///         backoffice either.
    ///     </para>
    ///     <para>
    ///         Only the retention rules are copied. <see cref="ContentVersionCleanupPolicySettings.EnableCleanup" /> and
    ///         <see cref="ContentVersionCleanupPolicySettings.MaxVersionsToDeletePerRun" /> always apply globally.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     <code>
    ///     builder.Services.AddOptions&lt;ContentTypeVersionCleanupPolicySettings&gt;("article")
    ///         .Configure&lt;IOptionsMonitor&lt;ContentSettings&gt;&gt;((settings, contentSettings) =&gt;
    ///         {
    ///             settings.CopyFrom(contentSettings.CurrentValue.ContentVersionCleanupPolicy);
    ///             settings.KeepLast = 10;
    ///         });
    ///     </code>
    /// </example>
    public void CopyFrom(ContentVersionCleanupPolicySettings policy)
    {
        ArgumentNullException.ThrowIfNull(policy);

        KeepNone();
        OverrideWith(null, policy.GetRetentionRules());
    }

    /// <summary>
    ///     Turns every retention rule off, so no versions are kept except by the rules set after this call, and none of the
    ///     settings can be changed in the backoffice.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <b>Set at least one rule after this call.</b> Otherwise the cleanup deletes every version except the current draft,
    ///         published and pinned versions. To keep every version instead, set <see cref="PreventCleanup" /> to <c>true</c>.
    ///     </para>
    ///     <para>
    ///         Counts are set to <c>0</c>, durations to <c>P0D</c> and <see cref="PreventCleanup" /> to <c>false</c>. This differs
    ///         from <c>null</c>, which uses the global value and can be changed in the backoffice.
    ///     </para>
    ///     <para>
    ///         Values from the backoffice, the configuration section of the content type and earlier <c>Configure</c> calls are
    ///         overwritten.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     Keep only the 10 newest versions, whatever the global rules are:
    ///     <code>
    ///     builder.Services.Configure&lt;ContentTypeVersionCleanupPolicySettings&gt;("article", settings =&gt;
    ///     {
    ///         settings.KeepNone();
    ///         settings.KeepLast = 10;
    ///     });
    ///     </code>
    /// </example>
    public void KeepNone()
    {
        PreventCleanup = false;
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
