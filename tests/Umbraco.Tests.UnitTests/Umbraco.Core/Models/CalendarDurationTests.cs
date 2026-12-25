using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Models;

[TestFixture]
public class CalendarDurationTests
{
    private static IEnumerable<TestCaseData> ValidDurations()
    {
        yield return new TestCaseData("P3D", new CalendarDuration(days: 3), "P3D");
        yield return new TestCaseData("PT6H", new CalendarDuration(hours: 6), "PT6H");
        yield return new TestCaseData("PT30M", new CalendarDuration(minutes: 30), "PT30M");
        yield return new TestCaseData("PT1H30M", new CalendarDuration(hours: 1, minutes: 30), "PT1H30M");
        yield return new TestCaseData("PT1H5S", new CalendarDuration(hours: 1, seconds: 5), "PT1H5S");
        yield return new TestCaseData("P7M5D", new CalendarDuration(months: 7, days: 5), "P7M5D");
        yield return new TestCaseData("P1Y10D", new CalendarDuration(years: 1, days: 10), "P1Y10D");
        yield return new TestCaseData("P1DT12H", new CalendarDuration(days: 1, hours: 12), "P1DT12H");
        yield return new TestCaseData("P1Y2M3DT4H5M6S", new CalendarDuration(1, 2, 0, 3, 4, 5, 6), "P1Y2M3DT4H5M6S");
        yield return new TestCaseData("P1Y", new CalendarDuration(years: 1), "P1Y");
        yield return new TestCaseData("P2W", new CalendarDuration(weeks: 2), "P2W");
        yield return new TestCaseData("P0W", default(CalendarDuration), "P0D");
        yield return new TestCaseData("P01D", new CalendarDuration(days: 1), "P1D");
        yield return new TestCaseData(" P7D ", new CalendarDuration(days: 7), "P7D");
        yield return new TestCaseData("P0Y0M0DT0H0M0S", default(CalendarDuration), "P0D");
        yield return new TestCaseData("PT0H", default(CalendarDuration), "P0D");
        yield return new TestCaseData("P2147483647D", new CalendarDuration(days: int.MaxValue), "P2147483647D");
    }

    [TestCaseSource(nameof(ValidDurations))]
    public void Parse_ValidInput_ReturnsDurationThatFormatsCanonically(string input, CalendarDuration expected, string formatted)
    {
        var duration = CalendarDuration.Parse(input);

        Assert.Multiple(() =>
        {
            Assert.That(duration, Is.EqualTo(expected));
            Assert.That(duration.ToString(), Is.EqualTo(formatted));
        });
    }

    // Valid ISO 8601 durations outside the supported subset, followed by malformed input.
    [TestCase("P1W2D")]
    [TestCase("P1Y1W")]
    [TestCase("P1WT1H")]
    [TestCase("P0Y1W")]
    [TestCase("PT0.5S")]
    [TestCase("PT1S1M")]
    [TestCase("PT1M1H")]
    [TestCase("P1S")]
    [TestCase("PT1W")]
    [TestCase("P1DT")]
    [TestCase("PT1D")]
    [TestCase("P1H")]
    [TestCase("PT1HT1H")]
    [TestCase("P0.5D")]
    [TestCase("P0,5D")]
    [TestCase("-P1D")]
    [TestCase("P-1D")]
    [TestCase("+P1D")]
    [TestCase("P0001-02-03")]
    [TestCase("P")]
    [TestCase("PT")]
    [TestCase("P5D7M")]
    [TestCase("P1D1Y")]
    [TestCase("P1D1D")]
    [TestCase("P7d")]
    [TestCase("p7D")]
    [TestCase("7D")]
    [TestCase("7d")]
    [TestCase("P7")]
    [TestCase("PD")]
    [TestCase("P1 D")]
    [TestCase("P\u07C0D")] // NKO digit zero
    [TestCase("P\u0663D")] // Arabic-Indic digit three
    [TestCase("P\uFF13D")] // full-width digit three
    [TestCase("P99999999999999999999999999Y")]
    [TestCase("P2147483648D")]
    [TestCase("")]
    [TestCase("   ")]
    public void TryParse_InvalidInput_ReturnsFalse(string input)
    {
        Assert.Multiple(() =>
        {
            Assert.That(CalendarDuration.TryParse(input, out _), Is.False);
            Assert.Throws<FormatException>(() => CalendarDuration.Parse(input));
        });
    }

    [TestCase("PT30M", CalendarDurationUnits.Time, true)]
    [TestCase("PT30M", CalendarDurationUnits.Date, false)]
    [TestCase("PT30M", CalendarDurationUnits.Date | CalendarDurationUnits.Hours, false)]
    [TestCase("P1Y6M", CalendarDurationUnits.Date, true)]
    [TestCase("P1Y6M", CalendarDurationUnits.Years, false)]
    [TestCase("P2W", CalendarDurationUnits.Date, true)]
    [TestCase("P2W", CalendarDurationUnits.Date & ~CalendarDurationUnits.Weeks, false)]
    [TestCase("P1DT12H", CalendarDurationUnits.All, true)]
    [TestCase("P1DT0M", CalendarDurationUnits.Date, true)]
    [TestCase("P0D", CalendarDurationUnits.Time, true)]
    [TestCase("P0D", CalendarDurationUnits.None, true)]
    public void Parse_WithAllowedUnits_OnlyAcceptsDurationsWithoutOtherUnits(string input, CalendarDurationUnits allowedUnits, bool allowed)
    {
        var attribute = new CalendarDurationUnitsAttribute(allowedUnits);
        CalendarDuration duration = CalendarDuration.Parse(input);

        Assert.Multiple(() =>
        {
            Assert.That(CalendarDuration.TryParse(input, allowedUnits, out CalendarDuration result), Is.EqualTo(allowed));
            Assert.That(result, Is.EqualTo(allowed ? duration : default));
            Assert.That(() => CalendarDuration.Parse(input, allowedUnits), allowed ? Is.EqualTo(duration) : Throws.TypeOf<FormatException>());
            Assert.That(attribute.IsValid(input), Is.EqualTo(allowed));
            Assert.That(attribute.IsValid(duration), Is.EqualTo(allowed));
        });
    }

    [Test]
    public void CalendarDurationUnitsAttribute_AcceptsNullAndRejectsOtherValues()
    {
        var attribute = new CalendarDurationUnitsAttribute(CalendarDurationUnits.All);

        Assert.Multiple(() =>
        {
            Assert.That(attribute.IsValid(null), Is.True);
            Assert.That(attribute.IsValid("7d"), Is.False);
            Assert.That(attribute.IsValid(7), Is.False);
        });
    }

    [Test]
    public void Units_ReturnsTheUnitsThatAreNotZero()
        => Assert.Multiple(() =>
        {
            Assert.That(CalendarDuration.Parse("P1Y0M3D").Units, Is.EqualTo(CalendarDurationUnits.Years | CalendarDurationUnits.Days));
            Assert.That(CalendarDuration.Parse("P2W").Units, Is.EqualTo(CalendarDurationUnits.Weeks));
            Assert.That(new CalendarDuration(1, 1, 0, 1, 1, 1, 1).Units, Is.EqualTo(CalendarDurationUnits.All & ~CalendarDurationUnits.Weeks));
            Assert.That(default(CalendarDuration).Units, Is.EqualTo(CalendarDurationUnits.None));
        });

    [Test]
    public void Parse_Null_ThrowsArgumentNullException()
        => Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => CalendarDuration.Parse(null!));
            Assert.Throws<ArgumentNullException>(() => CalendarDuration.Parse(null!, CultureInfo.InvariantCulture));
        });

    [Test]
    public void TryParse_Null_ReturnsFalse() => Assert.That(CalendarDuration.TryParse((string?)null, out _), Is.False);

    [Test]
    public void ToString_ThenParse_RoundTripsAnyDuration()
    {
        var random = new Random(20261218);
        for (var i = 0; i < 500; i++)
        {
            var duration = i % 5 == 0
                ? new CalendarDuration(weeks: random.Next(0, 1_000))
                : new CalendarDuration(random.Next(0, 100), random.Next(0, 100), 0, random.Next(0, 10_000), random.Next(0, 1_000), random.Next(0, 3), random.Next(0, 3));

            Assert.That(CalendarDuration.Parse(duration.ToString()), Is.EqualTo(duration), duration.ToString());
        }
    }

    [Test]
    public void GetPattern_AcceptsExactlyWhatParseAcceptsForEveryCombinationOfUnits()
    {
        string[] inputs =
        [
            "P3D", "PT6H", "P1Y2M3DT4H", "P1Y2M3DT4H5M6S", "P0D", "P1Y", "P1M", "PT1M", "PT1S", "P2W", "P1Y10D", "PT1H5S", "P1DT1M",
            "", "P", "PT", "P1DT", "P1H", "P1W1D", "P1WT1H", "P5D7M", "P7d", "7d", "P\u0663D", "P-1D", "P1D1D", "PT1S1M", "P0.5D",
        ];

        Assert.Multiple(() =>
        {
            for (var units = CalendarDurationUnits.None; units <= CalendarDurationUnits.All; units++)
            {
                var regex = new System.Text.RegularExpressions.Regex(CalendarDuration.GetPattern(units));
                foreach (var input in inputs)
                {
                    Assert.That(regex.IsMatch(input), Is.EqualTo(CalendarDuration.TryParse(input, units, out _)), $"{input} with {units}");
                }
            }
        });
    }

    [Test]
    public void Equality_ComparesThePartsAsWritten()
        => Assert.Multiple(() =>
        {
            Assert.That(CalendarDuration.Parse("PT24H"), Is.Not.EqualTo(CalendarDuration.Parse("P1D")));
            Assert.That(CalendarDuration.Parse("P2W"), Is.Not.EqualTo(CalendarDuration.Parse("P14D")));
            Assert.That(CalendarDuration.FromDays(14), Is.EqualTo(CalendarDuration.Parse("P14D")));
            Assert.That(CalendarDuration.FromDays(14).ToString(), Is.EqualTo("P14D"));
        });

    [TestCase(-1, 0, 0, 0, 0, 0, 0)]
    [TestCase(0, -1, 0, 0, 0, 0, 0)]
    [TestCase(0, 0, -1, 0, 0, 0, 0)]
    [TestCase(0, 0, 0, -1, 0, 0, 0)]
    [TestCase(0, 0, 0, 0, -1, 0, 0)]
    [TestCase(0, 0, 0, 0, 0, -1, 0)]
    [TestCase(0, 0, 0, 0, 0, 0, -1)]
    public void Constructor_NegativePart_Throws(int years, int months, int weeks, int days, int hours, int minutes, int seconds)
        => Assert.Throws<ArgumentOutOfRangeException>(() => _ = new CalendarDuration(years, months, weeks, days, hours, minutes, seconds));

    [Test]
    public void Constructor_WeeksWithOtherUnits_Throws()
        => Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => _ = new CalendarDuration(weeks: 1, days: 2));
            Assert.Throws<ArgumentException>(() => _ = new CalendarDuration(weeks: 1, seconds: 1));
        });

    [TestCase("2025-03-31T12:00:00", "P1M", "2025-02-28T12:00:00")] // clamps to the last day of the month
    [TestCase("2024-02-29T00:00:00", "P1Y", "2023-02-28T00:00:00")] // leap day
    [TestCase("2025-06-15T12:00:00", "PT18H", "2025-06-14T18:00:00")]
    [TestCase("2025-06-15T12:00:00", "P1Y2M3DT4H", "2024-04-12T08:00:00")]
    [TestCase("2025-06-15T12:00:00", "P2W", "2025-06-01T12:00:00")]
    [TestCase("2025-06-15T12:00:00", "PT1H30M15S", "2025-06-15T10:29:45")]
    [TestCase("2025-06-15T12:00:00", "P0D", "2025-06-15T12:00:00")]
    public void SubtractFrom_UsesCalendarArithmetic(string from, string duration, string expected)
    {
        var value = DateTime.SpecifyKind(DateTime.Parse(from, CultureInfo.InvariantCulture), DateTimeKind.Utc);

        DateTime result = CalendarDuration.Parse(duration).SubtractFrom(value);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(DateTime.Parse(expected, CultureInfo.InvariantCulture)));
            Assert.That(result.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [TestCase("P2147483647D")]
    [TestCase("P2147483647W")]
    [TestCase("PT2147483647H")]
    public void SubtractFrom_BeyondMinValue_ClampsToMinValue(string duration)
    {
        DateTime result = CalendarDuration.Parse(duration).SubtractFrom(new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.That(result, Is.EqualTo(DateTime.MinValue));
    }

    [TestCase("P30D", 30)]
    [TestCase("P0D", 0)]
    [TestCase("P2147483647D", int.MaxValue)]
    [TestCase("P2W", 14)]
    [TestCase("P2147483647W", null)]
    [TestCase("PT1M", null)]
    [TestCase("PT1S", null)]
    [TestCase("P1M", null)]
    [TestCase("P1Y", null)]
    [TestCase("PT1H", null)]
    [TestCase("P1DT1H", null)]
    public void ToWholeDays_ReturnsTheDaysWhenOnlyDaysOrWeeksAreSet(string duration, int? expected)
        => Assert.That(CalendarDuration.Parse(duration).ToWholeDays(), Is.EqualTo(expected));

    [Test]
    public void TypeConverter_IsUsedByConfigurationBinding()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["KeepWithin"] = "P1Y6M" })
            .Build();

        var options = configuration.Get<BindingTarget>()!;

        Assert.Multiple(() =>
        {
            Assert.That(options.KeepWithin, Is.EqualTo(new CalendarDuration(1, 6)));
            Assert.That(options.KeepWithinDaily, Is.Null);
            Assert.That(TypeDescriptor.GetConverter(typeof(CalendarDuration)).ConvertToInvariantString(new CalendarDuration(days: 7)), Is.EqualTo("P7D"));
        });
    }

    [Test]
    public void TypeConverter_InvalidConfigurationValue_FailsBinding()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["KeepWithin"] = "7d" })
            .Build();

        Assert.Throws<InvalidOperationException>(() => configuration.Get<BindingTarget>());
    }

    [Test]
    public void JsonConverter_WritesAndReadsTheStringForm()
    {
        var json = JsonSerializer.Serialize(new BindingTarget { KeepWithin = new CalendarDuration(days: 7) });
        BindingTarget roundTripped = JsonSerializer.Deserialize<BindingTarget>(json)!;

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo("{\"KeepWithin\":\"P7D\",\"KeepWithinDaily\":null}"));
            Assert.That(roundTripped.KeepWithin, Is.EqualTo(new CalendarDuration(days: 7)));
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BindingTarget>("{\"KeepWithin\":\"7d\"}"));
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BindingTarget>("{\"KeepWithin\":7}"));
        });
    }

    private sealed class BindingTarget
    {
        public CalendarDuration? KeepWithin { get; set; }

        public CalendarDuration? KeepWithinDaily { get; set; }
    }
}
