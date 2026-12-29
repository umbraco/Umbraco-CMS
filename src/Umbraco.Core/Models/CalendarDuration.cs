using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Umbraco.Cms.Core.Models;

/// <summary>
///     A calendar duration of whole years, months, days, hours, minutes and seconds, or of whole weeks, written as an ISO 8601
///     duration such as <c>P1Y6M</c>.
/// </summary>
/// <remarks>
///     <para>
///         The duration is written as <c>P</c> followed by whole non-negative numbers in ASCII digits, each with its designator:
///         <c>Y</c> (years), <c>M</c> (months) and <c>D</c> (days), then <c>T</c> followed by <c>H</c> (hours), <c>M</c> (minutes)
///         and <c>S</c> (seconds). The designators are upper case and come in that order, each at most once, for example
///         <c>P1Y6M</c>, <c>P30D</c> or <c>P1DT12H</c>. Weeks are written as <c>P2W</c> and can't be combined with other units. A
///         zero duration is written as <c>P0D</c>. Fractions, signs and the date-like format are not supported.
///     </para>
///     <para>Durations are equal when every unit is equal, so <c>P1W</c> and <c>P7D</c> differ.</para>
/// </remarks>
[TypeConverter(typeof(CalendarDurationTypeConverter))]
[JsonConverter(typeof(CalendarDurationJsonConverter))]
public readonly record struct CalendarDuration : ISpanParsable<CalendarDuration>
{
    private const string Designators = "YMWDHMS";
    private const int WeeksPart = 2;
    private const int FirstTimePart = 4;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CalendarDuration" /> struct.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A part is negative.</exception>
    /// <exception cref="ArgumentException">Weeks are combined with other units.</exception>
    public CalendarDuration(int years = 0, int months = 0, int weeks = 0, int days = 0, int hours = 0, int minutes = 0, int seconds = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(years);
        ArgumentOutOfRangeException.ThrowIfNegative(months);
        ArgumentOutOfRangeException.ThrowIfNegative(weeks);
        ArgumentOutOfRangeException.ThrowIfNegative(days);
        ArgumentOutOfRangeException.ThrowIfNegative(hours);
        ArgumentOutOfRangeException.ThrowIfNegative(minutes);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);

        Years = years;
        Months = months;
        Weeks = weeks;
        Days = days;
        Hours = hours;
        Minutes = minutes;
        Seconds = seconds;

        if (weeks != 0 && Units != CalendarDurationUnits.Weeks)
        {
            throw new ArgumentException("Weeks can't be combined with other units.", nameof(weeks));
        }
    }

    /// <summary>Gets the number of years.</summary>
    public int Years { get; }

    /// <summary>Gets the number of months.</summary>
    public int Months { get; }

    /// <summary>Gets the number of weeks. When it is not zero, every other part is.</summary>
    public int Weeks { get; }

    /// <summary>Gets the number of days.</summary>
    public int Days { get; }

    /// <summary>Gets the number of hours.</summary>
    public int Hours { get; }

    /// <summary>Gets the number of minutes.</summary>
    public int Minutes { get; }

    /// <summary>Gets the number of seconds.</summary>
    public int Seconds { get; }

    /// <summary>Gets the units that are not zero.</summary>
    public CalendarDurationUnits Units
        => (Years != 0 ? CalendarDurationUnits.Years : 0)
            | (Months != 0 ? CalendarDurationUnits.Months : 0)
            | (Weeks != 0 ? CalendarDurationUnits.Weeks : 0)
            | (Days != 0 ? CalendarDurationUnits.Days : 0)
            | (Hours != 0 ? CalendarDurationUnits.Hours : 0)
            | (Minutes != 0 ? CalendarDurationUnits.Minutes : 0)
            | (Seconds != 0 ? CalendarDurationUnits.Seconds : 0);

    /// <summary>Gets a value indicating whether every part is zero.</summary>
    public bool IsZero => Units == CalendarDurationUnits.None;

    /// <summary>Creates a duration of a number of days.</summary>
    public static CalendarDuration FromDays(int days) => new(days: days);

    /// <summary>
    ///     Gets a regular expression for validating durations that only use the allowed units. It is stricter than
    ///     <see cref="Parse(string, CalendarDurationUnits)" />, which also accepts surrounding whitespace, more than ten digits per
    ///     unit and other units that are zero.
    /// </summary>
    public static string GetPattern(CalendarDurationUnits allowedUnits = CalendarDurationUnits.All)
    {
        var alternatives = new List<string>();
        if ((allowedUnits & ~CalendarDurationUnits.Weeks) != 0)
        {
            var time = Part(CalendarDurationUnits.Hours, 'H') + Part(CalendarDurationUnits.Minutes, 'M') + Part(CalendarDurationUnits.Seconds, 'S');
            alternatives.Add(
                "(?=T?[0-9])"
                + Part(CalendarDurationUnits.Years, 'Y')
                + Part(CalendarDurationUnits.Months, 'M')
                + Part(CalendarDurationUnits.Days, 'D')
                + (time.Length == 0 ? string.Empty : $"(?:T(?=[0-9]){time})?"));
        }

        if (allowedUnits.HasFlag(CalendarDurationUnits.Weeks))
        {
            alternatives.Add("[0-9]{1,10}W");
        }

        if (allowedUnits.HasFlag(CalendarDurationUnits.Days) is false)
        {
            alternatives.Add("0D");
        }

        return alternatives.Count == 1 ? $"^P{alternatives[0]}$" : $"^P(?:{string.Join('|', alternatives)})$";

        string Part(CalendarDurationUnits unit, char designator)
            => allowedUnits.HasFlag(unit) ? $"(?:[0-9]{{1,10}}{designator})?" : string.Empty;
    }

    /// <summary>Parses an ISO 8601 duration such as <c>P1Y6M</c>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="s" /> is <c>null</c>.</exception>
    /// <exception cref="FormatException"><paramref name="s" /> is not a valid duration.</exception>
    public static CalendarDuration Parse(string s) => Parse(s, CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public static CalendarDuration Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <inheritdoc />
    public static CalendarDuration Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out CalendarDuration result))
        {
            return result;
        }

        throw new FormatException($"'{s}' is not a valid duration. Use an ISO 8601 duration with whole numbers of years (Y), months (M) and days (D), then T and hours (H), minutes (M) and seconds (S), in that order, for example P1Y6M, P30D or PT6H, or only weeks (W), for example P2W.");
    }

    /// <summary>Parses an ISO 8601 duration that only uses the allowed units.</summary>
    /// <param name="s">The duration to parse.</param>
    /// <param name="allowedUnits">The units that are allowed. Units that are zero are ignored, so <c>P0D</c> is always allowed.</param>
    /// <exception cref="ArgumentNullException"><paramref name="s" /> is <c>null</c>.</exception>
    /// <exception cref="FormatException"><paramref name="s" /> is not a valid duration or uses a unit that is not allowed.</exception>
    public static CalendarDuration Parse(string s, CalendarDurationUnits allowedUnits)
    {
        CalendarDuration result = Parse(s);
        return result.HasOnly(allowedUnits)
            ? result
            : throw new FormatException($"'{s}' uses units that are not allowed: {result.Units & ~allowedUnits}. Allowed units: {allowedUnits}.");
    }

    /// <summary>Tries to parse an ISO 8601 duration such as <c>P1Y6M</c>.</summary>
    public static bool TryParse([NotNullWhen(true)] string? s, out CalendarDuration result)
        => TryParse(s.AsSpan(), CultureInfo.InvariantCulture, out result) && s is not null;

    /// <summary>Tries to parse an ISO 8601 duration that only uses the allowed units.</summary>
    /// <param name="s">The duration to parse.</param>
    /// <param name="allowedUnits">The units that are allowed. Units that are zero are ignored, so <c>P0D</c> is always allowed.</param>
    /// <param name="result">The duration, or a zero duration if parsing failed.</param>
    public static bool TryParse([NotNullWhen(true)] string? s, CalendarDurationUnits allowedUnits, out CalendarDuration result)
    {
        if (TryParse(s, out result) && result.HasOnly(allowedUnits))
        {
            return true;
        }

        result = default;
        return false;
    }

    /// <inheritdoc />
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CalendarDuration result)
        => TryParse(s.AsSpan(), provider, out result) && s is not null;

    /// <inheritdoc />
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out CalendarDuration result)
    {
        result = default;
        s = s.Trim();
        if (s.Length < 2 || s[0] != 'P')
        {
            return false;
        }

        s = s[1..];
        Span<int> parts = stackalloc int[Designators.Length];
        var nextPart = 0;
        var partCount = 0;
        var hasWeeks = false;
        var inTime = false;
        while (s.IsEmpty is false)
        {
            if (s[0] == 'T')
            {
                if (inTime || s.Length == 1)
                {
                    return false;
                }

                inTime = true;
                nextPart = FirstTimePart;
                s = s[1..];
                continue;
            }

            var digits = 0;
            while (digits < s.Length && char.IsAsciiDigit(s[digits]))
            {
                digits++;
            }

            if (digits == 0 || digits == s.Length)
            {
                return false;
            }

            var part = Designators.IndexOf(s[digits], nextPart);
            if (part < 0 || part >= FirstTimePart != inTime)
            {
                return false;
            }

            if (int.TryParse(s[..digits], NumberStyles.None, CultureInfo.InvariantCulture, out parts[part]) is false)
            {
                return false;
            }

            partCount++;
            hasWeeks |= part == WeeksPart;
            nextPart = part + 1;
            s = s[(digits + 1)..];
        }

        if (hasWeeks && partCount > 1)
        {
            return false;
        }

        result = new CalendarDuration(parts[0], parts[1], parts[2], parts[3], parts[4], parts[5], parts[6]);
        return true;
    }

    /// <summary>
    ///     Subtracts this duration from a date with calendar arithmetic, clamping to the last valid day of a month.
    /// </summary>
    /// <returns>The earlier date, or <see cref="DateTime.MinValue" /> if it would be before the earliest date.</returns>
    public DateTime SubtractFrom(DateTime value)
    {
        try
        {
            return value
                .AddYears(-Years)
                .AddMonths(-Months)
                .AddDays((-7d * Weeks) - Days)
                .AddHours(-Hours)
                .AddMinutes(-Minutes)
                .AddSeconds(-Seconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            return DateTime.SpecifyKind(DateTime.MinValue, value.Kind);
        }
    }

    /// <summary>Gets a value indicating whether every unit that is not zero is one of the allowed units.</summary>
    public bool HasOnly(CalendarDurationUnits allowedUnits) => (Units & ~allowedUnits) == 0;

    /// <summary>Gets the number of days, if the duration only has days or weeks.</summary>
    /// <returns>The days, or <c>null</c> if other units are set or the number of days is too large.</returns>
    public int? ToWholeDays()
    {
        var days = (7L * Weeks) + Days;
        return HasOnly(CalendarDurationUnits.Weeks | CalendarDurationUnits.Days) && days <= int.MaxValue ? (int)days : null;
    }

    /// <summary>Formats the duration with the parts that are not zero, in canonical order; a zero duration is <c>P0D</c>.</summary>
    public override string ToString()
    {
        if (IsZero)
        {
            return "P0D";
        }

        var builder = new StringBuilder("P");
        Append(builder, Years, 'Y');
        Append(builder, Months, 'M');
        Append(builder, Weeks, 'W');
        Append(builder, Days, 'D');
        if ((Units & CalendarDurationUnits.Time) != 0)
        {
            builder.Append('T');
            Append(builder, Hours, 'H');
            Append(builder, Minutes, 'M');
            Append(builder, Seconds, 'S');
        }

        return builder.ToString();

        static void Append(StringBuilder builder, int value, char designator)
        {
            if (value != 0)
            {
                builder.Append(value.ToString(CultureInfo.InvariantCulture)).Append(designator);
            }
        }
    }
}

/// <summary>
///     Converts <see cref="CalendarDuration" /> to and from its string form, for configuration binding.
/// </summary>
public sealed class CalendarDurationTypeConverter : TypeConverter
{
    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        => value is string s ? CalendarDuration.Parse(s, CultureInfo.InvariantCulture) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        => destinationType == typeof(string) && value is CalendarDuration duration
            ? duration.ToString()
            : base.ConvertTo(context, culture, value, destinationType);
}

/// <summary>
///     Reads and writes <see cref="CalendarDuration" /> as its string form.
/// </summary>
public sealed class CalendarDurationJsonConverter : JsonConverter<CalendarDuration>
{
    /// <inheritdoc />
    public override CalendarDuration Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected a duration string such as \"P30D\", but found {reader.TokenType}.");
        }

        var value = reader.GetString();
        return CalendarDuration.TryParse(value, CultureInfo.InvariantCulture, out CalendarDuration duration)
            ? duration
            : throw new JsonException($"'{value}' is not a valid duration.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, CalendarDuration value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
