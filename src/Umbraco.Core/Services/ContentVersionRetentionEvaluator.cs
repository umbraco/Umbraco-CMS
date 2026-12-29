using System.Globalization;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Decides which versions of one content item a set of <see cref="ContentVersionRetentionRules" /> keeps.
/// </summary>
/// <remarks>
///     Versions are walked newest first, every rule is applied to every version, and a version is kept when any rule keeps it.
/// </remarks>
internal static class ContentVersionRetentionEvaluator
{
    /// <summary>
    ///     Gets the ids of the versions to keep.
    /// </summary>
    /// <param name="versions">Every version of one content item, including the current draft, published and pinned versions.</param>
    /// <param name="rules">The resolved rules. Rule values left <c>null</c> are off.</param>
    /// <param name="asAtDate">The date the duration rules count back from.</param>
    public static IReadOnlySet<int> GetVersionIdsToKeep(IEnumerable<ContentVersionMeta> versions, ContentVersionRetentionRules rules, DateTime asAtDate)
    {
        ContentVersionMeta[] newestFirst = versions
            .OrderByDescending(x => x.VersionDate)
            .ThenByDescending(x => x.VersionId)
            .ToArray();

        var keep = new HashSet<int>();
        if (newestFirst.Length == 0)
        {
            return keep;
        }

        CountRule[] countRules =
        [
            new(rules.KeepLast, static (_, index) => index),
            new(rules.KeepHourly, static (date, _) => HourKey(date)),
            new(rules.KeepDaily, static (date, _) => DayKey(date)),
            new(rules.KeepWeekly, static (date, _) => WeekKey(date)),
            new(rules.KeepMonthly, static (date, _) => MonthKey(date)),
            new(rules.KeepYearly, static (date, _) => YearKey(date)),
        ];

        WithinRule[] withinRules =
        [
            new(Cutoff(rules.KeepWithinHourly, asAtDate), HourKey),
            new(Cutoff(rules.KeepWithinDaily, asAtDate), DayKey),
            new(Cutoff(rules.KeepWithinWeekly, asAtDate), WeekKey),
            new(Cutoff(rules.KeepWithinMonthly, asAtDate), MonthKey),
            new(Cutoff(rules.KeepWithinYearly, asAtDate), YearKey),
        ];

        DateTime? keepWithinCutoff = Cutoff(rules.KeepWithin, asAtDate);

        for (var index = 0; index < newestFirst.Length; index++)
        {
            ContentVersionMeta version = newestFirst[index];
            var isOldest = index == newestFirst.Length - 1;
            var keepVersion = version.CurrentDraftVersion || version.CurrentPublishedVersion || version.PreventCleanup;

            if (keepWithinCutoff is DateTime cutoff && version.VersionDate > cutoff)
            {
                keepVersion = true;
            }

            foreach (CountRule rule in countRules)
            {
                keepVersion |= rule.Apply(version.VersionDate, index, isOldest);
            }

            foreach (WithinRule rule in withinRules)
            {
                keepVersion |= rule.Apply(version.VersionDate, isOldest);
            }

            if (keepVersion)
            {
                keep.Add(version.VersionId);
            }
        }

        return keep;
    }

    private static DateTime? Cutoff(CalendarDuration? duration, DateTime asAtDate)
        => duration is { IsZero: false } value ? value.SubtractFrom(asAtDate) : null;

    private static long HourKey(DateTime date) => ((((((long)date.Year * 100) + date.Month) * 100) + date.Day) * 100) + date.Hour;

    private static long DayKey(DateTime date) => ((((long)date.Year * 100) + date.Month) * 100) + date.Day;

    private static long WeekKey(DateTime date) => ((long)ISOWeek.GetYear(date) * 100) + ISOWeek.GetWeekOfYear(date);

    private static long MonthKey(DateTime date) => ((long)date.Year * 100) + date.Month;

    private static long YearKey(DateTime date) => date.Year;

    private sealed class CountRule(int? count, Func<DateTime, int, long> getKey)
    {
        private int _remaining = count ?? 0;
        private long? _lastKey;

        public bool Apply(DateTime date, int index, bool isOldest)
        {
            if (_remaining <= 0 && _remaining != -1)
            {
                return false;
            }

            var key = getKey(date, index);
            if (key == _lastKey && isOldest is false)
            {
                return false;
            }

            _lastKey = key;
            if (_remaining > 0)
            {
                _remaining--;
            }

            return true;
        }
    }

    private sealed class WithinRule(DateTime? cutoff, Func<DateTime, long> getKey)
    {
        private long? _lastKey;

        public bool Apply(DateTime date, bool isOldest)
        {
            if (cutoff is not DateTime value || date <= value)
            {
                return false;
            }

            var key = getKey(date);
            if (key == _lastKey && isOldest is false)
            {
                return false;
            }

            _lastKey = key;
            return true;
        }
    }
}
