namespace Umbraco.Cms.Core.Models;

/// <summary>
///     A range of content version dates.
/// </summary>
/// <param name="After">The start of the range; a version with exactly this date is outside it.</param>
/// <param name="UpTo">The end of the range; a version with exactly this date is inside it.</param>
public readonly record struct ContentVersionDateRange(DateTime After, DateTime UpTo);
