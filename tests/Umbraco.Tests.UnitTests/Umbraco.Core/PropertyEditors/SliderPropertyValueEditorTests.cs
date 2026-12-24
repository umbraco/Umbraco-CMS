using System.Globalization;
using System.Text.Json.Nodes;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class SliderPropertyValueEditorTests
{
#pragma warning disable IDE1006 // Naming Styles
    public static object[] InvalidCaseData = new object[]
#pragma warning restore IDE1006 // Naming Styles
    {
        123m,
        123,
        -123,
        "something",
        true,
        new object(),
        new List<string> { "some", "values" },
    };

    [TestCaseSource(nameof(InvalidCaseData))]
    public void Can_Handle_Invalid_Values_From_Editor(object value)
    {
        var fromEditor = FromEditor(value);
        Assert.That(fromEditor, Is.Null);
    }

    [Test]
    public void Can_Handle_Invalid_Values_From_Editor_Guid()
    {
        var fromEditor = FromEditor(Guid.NewGuid());
        Assert.That(fromEditor, Is.Null);
    }

    [Test]
    public void Can_Handle_Invalid_Values_From_Editor_Udi()
    {
        var fromEditor = FromEditor(new GuidUdi(Constants.UdiEntityType.Document, Guid.NewGuid()));
        Assert.That(fromEditor, Is.Null);
    }

    [TestCase("1", 1)]
    [TestCase("0", 0)]
    [TestCase("-1", -1)]
    [TestCase("123456789", 123456789)]
    [TestCase("123.45", "123.45")]
    public void Can_Parse_Single_Value_To_Editor(string value, decimal expected)
    {
        var toEditor = ToEditor(value) as SliderPropertyEditorBase.SliderPropertyValueEditor.SliderRange;
        Assert.That(toEditor, Is.Not.Null);
        Assert.That(expected, Is.EqualTo(toEditor.From));
        Assert.That(expected, Is.EqualTo(toEditor.To));
    }

    [TestCase("1,1", 1, 1)]
    [TestCase("0,0", 0, 0)]
    [TestCase("-1,-1", -1, -1)]
    [TestCase("10,123456789", 10, 123456789)]
    [TestCase("1.234,56", "1.234", 56)]
    [TestCase("4,6.234", 4, "6.234")]
    [TestCase("10.45,15.3", "10.45", "15.3")]
    public void Can_Parse_Range_Value_To_Editor(string value, decimal expectedFrom, decimal expectedTo)
    {
        var toEditor = ToEditor(value) as SliderPropertyEditorBase.SliderPropertyValueEditor.SliderRange;
        Assert.That(toEditor, Is.Not.Null);
        Assert.That(expectedFrom, Is.EqualTo(toEditor.From));
        Assert.That(expectedTo, Is.EqualTo(toEditor.To));
    }

    [TestCase(0, 10, "0,10")]
    [TestCase(10, 10, "10")]
    [TestCase(0, 0, "0")]
    [TestCase(-10, -10, "-10")]
    [TestCase(10, 123456789, "10,123456789")]
    [TestCase("1.5", "1.5", "1.5")]
    [TestCase(0, "0.5", "0,0.5")]
    [TestCase(5, "5.4", "5,5.4")]
    [TestCase("0.5", "0.6", "0.5,0.6")]
    public void Can_Parse_Valid_Value_From_Editor(decimal from, decimal to, string expectedResult)
    {
        var value = JsonNode.Parse($"{{\"from\": {from}, \"to\": {to}}}");
        var fromEditor = FromEditor(value) as string;
        Assert.That(fromEditor, Is.EqualTo(expectedResult));
    }

    [TestCaseSource(nameof(InvalidCaseData))]
    public void Can_Handle_Invalid_Values_To_Editor(object value)
    {
        var toEditor = ToEditor(value);
        Assert.That(toEditor, Is.Null, $"Failed for: {value}");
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

    [TestCase(true, "1.1", "1.1", true)]
    [TestCase(true, "1.1", "1.3", true)]
    [TestCase(false, "1.1", "1.1", true)]
    [TestCase(false, "1.1", "1.3", false)]
    public void Validates_Contains_Range_Only_When_Enabled(bool enableRange, decimal from, decimal to, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
        var editor = CreateValueEditor(enableRange: enableRange);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_unexpectedRange"));
        }
    }

    [TestCase("1.1", "1.1", true)]
    [TestCase("1.1", "1.3", true)]
    [TestCase("1.3", "1.1", false)]
    public void Validates_Contains_Valid_Range_Only_When_Enabled(decimal from, decimal to, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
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
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_invalidRange"));
        }
    }

    [TestCase("0.9", "1.1", false)]
    [TestCase("1.1", "1.1", true)]
    [TestCase("1.3", "1.7", true)]
    public void Validates_Is_Greater_Than_Or_Equal_To_Configured_Min(decimal from, decimal to, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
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

    [TestCase("1.3", "1.7", true)]
    [TestCase("1.9", "1.9", true)]
    [TestCase("1.9", "2.1", false)]
    public void Validates_Is_Less_Than_Or_Equal_To_Configured_Max(decimal from, decimal to, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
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

    [Test]
    public void Max_Item_Validation_Respects_0_As_Unlimited()
    {
        var value = new JsonObject
        {
            { "from", 1.0m },
            { "to", 1.0m },
        };
        var editor = CreateValueEditor();
        editor.ConfigurationObject = new SliderConfiguration();

        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        Assert.That(result, Is.Empty);
    }

    [TestCase("0.2", "1.3", "1.7", true)]
    [TestCase("0.2", "1.4", "1.7", false)]
    [TestCase("0.2", "1.3", "1.6", false)]
    [TestCase("0.0", "1.4", "1.7", true)] // A step of zero would trigger a divide by zero error in evaluating. So we always pass validation for zero, as effectively any step value is valid.
    public void Validates_Matches_Configured_Step(decimal step, decimal from, decimal to, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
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

    [TestCase("1.1", "1.1", 0, true)]
    [TestCase("1.1", "1.1", "0.1", false)]
    [TestCase("1.1", "1.3", "0.4", false)]
    [TestCase("1.1", "1.5", "0.4", true)]
    [TestCase("1.1", "1.9", "0.2", true)]
    [TestCase("1.1", "1.1", -1, true)] // Negative minimumRange treated as 0
    [TestCase("1.1", "1.3", "-0.5", true)] // Negative minimumRange treated as 0
    public void Validates_Minimum_Range_When_Range_Enabled(decimal from, decimal to, decimal minimumRange, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
        var editor = CreateValueEditor(minimumRange: minimumRange);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_minimumRange"));
        }
    }

    [TestCase("1.3", "1.3", "0.2", true)]
    public void Minimum_Range_Not_Applied_When_Range_Disabled(decimal from, decimal to, decimal minimumRange, bool expectedSuccess)
    {
        var value = new JsonObject
        {
            { "from", from },
            { "to", to },
        };
        var editor = CreateValueEditor(enableRange: false, minimumRange: minimumRange);
        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result, Is.Not.Empty);
        }
    }

    private static SliderPropertyEditorBase.SliderPropertyValueEditor CreateValueEditor(bool enableRange = true, decimal step = 0.2m, decimal minimumRange = 0m)
    {
        var localizedTextServiceMock = new Mock<ILocalizedTextService>();
        localizedTextServiceMock.Setup(x => x.Localize(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CultureInfo>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns((string key, string alias, CultureInfo culture, IDictionary<string, string> args) => $"{key}_{alias}");
        return new SliderPropertyEditorBase.SliderPropertyValueEditor(
            Mock.Of<IShortStringHelper>(),
            new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
            Mock.Of<IIOHelper>(),
            new DataEditorAttribute("alias"),
            localizedTextServiceMock.Object)
        {
            // The editor that holds a range is identified by its own configuration type, not by a flag.
            ConfigurationObject = enableRange
                ? new RangeSliderConfiguration
                {
                    ValidationRange = new DecimalRange { Min = 1.1m, Max = 1.9m },
                    Step = step,
                    MinimumRange = minimumRange,
                }
                : new SliderConfiguration
                {
                    ValidationRange = new DecimalRange { Min = 1.1m, Max = 1.9m },
                    Step = step,
                },
        };
    }
}
