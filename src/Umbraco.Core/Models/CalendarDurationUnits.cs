namespace Umbraco.Cms.Core.Models;

/// <summary>
///     The units of a <see cref="CalendarDuration" />.
/// </summary>
[Flags]
public enum CalendarDurationUnits
{
    /// <summary>No units.</summary>
    None = 0,

    /// <summary>Years.</summary>
    Years = 1 << 0,

    /// <summary>Months.</summary>
    Months = 1 << 1,

    /// <summary>Weeks, which a duration can't combine with other units.</summary>
    Weeks = 1 << 2,

    /// <summary>Days.</summary>
    Days = 1 << 3,

    /// <summary>Hours.</summary>
    Hours = 1 << 4,

    /// <summary>Minutes.</summary>
    Minutes = 1 << 5,

    /// <summary>Seconds.</summary>
    Seconds = 1 << 6,

    /// <summary>The date units: years, months and days, or only weeks.</summary>
    Date = Years | Months | Weeks | Days,

    /// <summary>The time units: hours, minutes and seconds.</summary>
    Time = Hours | Minutes | Seconds,

    /// <summary>All units.</summary>
    All = Date | Time,
}
