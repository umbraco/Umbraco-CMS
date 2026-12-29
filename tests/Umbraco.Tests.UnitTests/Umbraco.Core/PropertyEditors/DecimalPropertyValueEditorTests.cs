using System.Globalization;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class DecimalPropertyValueEditorTests
{
    // annoyingly we can't use decimals etc. in attributes, so we can't turn these into test cases :(
    private Dictionary<object?,object?> _valuesAndExpectedResults = new();

    [SetUp]
    public void SetUp() => _valuesAndExpectedResults = new Dictionary<object?, object?>
    {
        { 123m, 123m },
        { 123, 123m },
        { -123, -123m },
        { 123.45d, 123.45m },
        { 123.45f, 123.45m },
        { "123.45", 123.45m },
        { "1234.56", 1234.56m },
        { "1,234.56", 1234.56m },
        { "123,45", 12345m },
        { "1.234,56", null },
        { "123 45", null },
        { "something", null },
        { true, null },
        { new object(), null },
        { new List<string> { "some", "values" }, null },
        { Guid.NewGuid(), null },
        { new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid()), null }
    };

    [Test]
    public void Can_Parse_Values_From_Editor()
    {
        foreach (var (value, expected) in _valuesAndExpectedResults)
        {
            var fromEditor = FromEditor(value);
            Assert.That(fromEditor, Is.EqualTo(expected), $"Failed for: {value}");
        }
    }

    [SetCulture("it-IT")]
    [SetUICulture("it-IT")]
    [TestCase("123,45", "123.45")]
    [TestCase("1.234,56", "1234.56")]
    [TestCase("123.45", "12345")]
    [TestCase("1,234.56", null)]
    public void Can_Parse_Values_From_Editor_Using_Culture_With_Non_EnUs_Decimal_Separator(object value, string? expected)
    {
        // The expected value is parsed explicitly with the invariant culture so the test culture set above
        // only applies to the value under test.
        decimal? expectedDecimal = expected is null ? null : decimal.Parse(expected, CultureInfo.InvariantCulture);

        var fromEditor = FromEditor(value);
        Assert.That(fromEditor, Is.EqualTo(expectedDecimal));
    }

    [Test]
    public void Can_Parse_Values_To_Editor()
    {
        foreach (var (value, expected) in _valuesAndExpectedResults)
        {
            var toEditor = ToEditor(value);
            Assert.That(toEditor, Is.EqualTo(expected), $"Failed for: {value}");
        }
    }

    [Test]
    public void Null_From_Editor_Yields_Null()
    {
        var result = FromEditor(null);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void Null_To_Editor_Yields_Null()
    {
        var result = ToEditor(null);
        Assert.That(result, Is.Null);
    }

    [TestCase("x", false)]
    [TestCase(1.5, true)]
    public void Validates_Is_Decimal(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor();
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo($"The value {value} is not a valid decimal"));
        }
    }

    [TestCase(0.9, false)]
    [TestCase(1.1, true)]
    [TestCase(1.3, true)]
    public void Validates_Is_Greater_Than_Or_Equal_To_Configured_Min(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor();
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_outOfRangeMinimum"));
        }
    }

    [TestCase(1.7, true)]
    [TestCase(1.9, true)]
    [TestCase(2.1, false)]
    public void Validates_Is_Less_Than_Or_Equal_To_Configured_Max(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor();
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_outOfRangeMaximum"));
        }
    }

    [TestCase(1.8, true)]
    [TestCase(2.2, false)]
    public void Validates_Is_Less_Than_Or_Equal_To_Configured_Max_With_Configured_Whole_Numbers(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor(min: 1, max: 2);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_outOfRangeMaximum"));
        }
    }

    [TestCase(1.8, true)]
    [TestCase(2.2, false)]
    [SetCulture("it-IT")] // Uses "," as the decimal separator.
    public void Validates_Is_Less_Than_Or_Equal_To_Configured_Max_With_Comma_Decimal_Separator(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor(min: 1, max: 2);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_outOfRangeMaximum"));
        }
    }

    [TestCase(0.2, 1.4, false)]
    [TestCase(0.2, 1.5, true)]
    [TestCase(0.0, 1.4, true)] // A step of zero would trigger a divide by zero error in evaluating. So we always pass validation for zero, as effectively any step value is valid.
    public void Validates_Matches_Configured_Step(double step, object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor(step: step);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_invalidStep"));
        }
    }

    [TestCase(1.123456, true)] // 6 decimal places - matches DB DECIMAL(38,6)
    [TestCase(1.1234567, false)] // 7 decimal places - exceeds DB precision
    [TestCase(1.5, true)]
    public void Validates_Step_Defaults_To_Six_Decimal_Places_When_Not_Configured(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor(step: null);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_invalidStep"));
        }
    }

    [TestCase(1.5, true)]
    [TestCase(1.1234567, false)]
    public void Validates_Step_Defaults_When_Neither_Min_Nor_Step_Configured(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor(min: null, step: null);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_invalidStep"));
        }
    }

    private static object? FromEditor(object? value)
        => CreateValueEditor().FromEditor(new ContentPropertyData(value, null), null);

    private static object? ToEditor(object? value)
    {
        var property = new Mock<IProperty>();
        property
            .Setup(p => p.GetValue(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>()))
            .Returns(value);

        return CreateValueEditor().ToEditor(property.Object);
    }

    private static DecimalPropertyEditor.DecimalPropertyValueEditor CreateValueEditor(double? min = 1.1, double? max = 1.9, double? step = 0.2)
    {
        var localizedTextServiceMock = new Mock<ILocalizedTextService>();
        localizedTextServiceMock.Setup(x => x.Localize(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CultureInfo>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns((string key, string alias, CultureInfo culture, IDictionary<string, string> args) => $"{key}_{alias}");

        // When configuration is populated from the deserialized JSON, whole number values are deserialized as integers.
        // So we want to replicate that in our tests.
        var configuration = new Dictionary<string, object>();

        var range = new Dictionary<string, object>();
        if (min.HasValue)
        {
            range.Add("min", min.Value % 1 == 0 ? (object)(int)min.Value : min.Value);
        }

        if (max.HasValue)
        {
            range.Add("max", max.Value % 1 == 0 ? (object)(int)max.Value : max.Value);
        }

        if (range.Count > 0)
        {
            configuration.Add("validationRange", range);
        }

        if (step.HasValue)
        {
            if (step.Value % 1 == 0)
            {
                configuration.Add("step", (int)step.Value);
            }
            else
            {
                configuration.Add("step", step.Value);
            }
        }

        return new DecimalPropertyEditor.DecimalPropertyValueEditor(
            Mock.Of<IShortStringHelper>(),
            Mock.Of<IJsonSerializer>(),
            Mock.Of<IIOHelper>(),
            new DataEditorAttribute("alias"),
            localizedTextServiceMock.Object)
        {
            ConfigurationObject = new DecimalConfigurationEditor(Mock.Of<IIOHelper>())
                .ToConfigurationObject(configuration, new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory())),
        };
    }
}
