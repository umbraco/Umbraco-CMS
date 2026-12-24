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
public class IntegerPropertyValueEditorTests
{
    // annoyingly we can't use decimals etc. in attributes, so we can't turn these into test cases :(
    private Dictionary<object?,object?> _valuesAndExpectedResults = new();

    [SetUp]
    public void SetUp() => _valuesAndExpectedResults = new Dictionary<object?, object?>
    {
        { 123m, 123 },
        { 123, 123 },
        { -123, -123 },
        { 123.45d, null },
        { "123.45", null },
        { "1234.56", null },
        { "123,45", null },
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
    [TestCase(10, true)]
    public void Validates_Is_Integer(object value, bool expectedSuccess)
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
            Assert.That(validationResult.ErrorMessage, Is.EqualTo($"The value {value} is not a valid integer"));
        }
    }

    [TestCase(8, false)]
    [TestCase(10, true)]
    [TestCase(12, true)]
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

    [TestCase(18, true)]
    [TestCase(20, true)]
    [TestCase(22, false)]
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

    [TestCase(2, 17, false)]
    [TestCase(2, 18, true)]
    [TestCase(0, 17, true)] // A step of zero would trigger a divide by zero error in evaluating. So we always pass validation for zero, as effectively any step value is valid.
    public void Validates_Matches_Configured_Step(int step, object value, bool expectedSuccess)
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

    [TestCase(17, false)] // With no configured minimum, step validation is anchored at zero, so 17 is not a valid step of 2.
    [TestCase(18, true)]
    public void Validates_Step_Anchored_At_Zero_When_Minimum_Unset(object value, bool expectedSuccess)
    {
        var editor = CreateValueEditor(step: 2, min: null);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.First().ErrorMessage, Is.EqualTo("validation_invalidStep"));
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

    private static IntegerPropertyEditor.IntegerPropertyValueEditor CreateValueEditor(int step = 2, int? min = 10)
    {
        var localizedTextServiceMock = new Mock<ILocalizedTextService>();
        localizedTextServiceMock.Setup(x => x.Localize(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CultureInfo>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns((string key, string alias, CultureInfo culture, IDictionary<string, string> args) => $"{key}_{alias}");
        return new IntegerPropertyEditor.IntegerPropertyValueEditor(
            Mock.Of<IShortStringHelper>(),
            Mock.Of<IJsonSerializer>(),
            Mock.Of<IIOHelper>(),
            new DataEditorAttribute("alias"),
            localizedTextServiceMock.Object)
        {
            ConfigurationObject = new IntegerConfigurationEditor(Mock.Of<IIOHelper>())
                .ToConfigurationObject(
                    new Dictionary<string, object>
                    {
                        { "validationRange", CreateRange(min, 20) },
                        { "step", step },
                    },
                    new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory())),
        };
    }

    private static Dictionary<string, object> CreateRange(int? min, int? max)
    {
        var range = new Dictionary<string, object>();
        if (min.HasValue)
        {
            range["min"] = min.Value;
        }

        if (max.HasValue)
        {
            range["max"] = max.Value;
        }

        return range;
    }
}
