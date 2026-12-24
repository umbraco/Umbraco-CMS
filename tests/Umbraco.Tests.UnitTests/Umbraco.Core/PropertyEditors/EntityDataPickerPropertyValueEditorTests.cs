using System.Globalization;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class EntityDataPickerPropertyValueEditorTests
{
    [TestCase(0, true)]
    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    public void Validates_Is_Greater_Than_Or_Equal_To_Configured_Min(int numberOfSelections, bool expectedSuccess)
    {
        var editor = CreateValueEditor();
        var value = new EntityDataPickerPropertyEditor.EntityDataPickerDto
        {
            Ids = [.. Enumerable.Range(1, numberOfSelections).Select(i => i.ToString())],
        };
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var serializedValue = serializer.Serialize(value);
        var result = editor.Validate(serializedValue, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_entriesShort"));
        }
    }

    [TestCase(3, true)]
    [TestCase(4, true)]
    [TestCase(5, false)]
    public void Validates_Is_Less_Than_Or_Equal_To_Configured_Max(int numberOfSelections, bool expectedSuccess)
    {
        var editor = CreateValueEditor();
        var value = new EntityDataPickerPropertyEditor.EntityDataPickerDto
        {
            Ids = [.. Enumerable.Range(1, numberOfSelections).Select(i => i.ToString())],
        };
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var serializedValue = serializer.Serialize(value);
        var result = editor.Validate(serializedValue, false, null, PropertyValidationContext.Empty());
        if (expectedSuccess)
        {
            Assert.That(result, Is.Empty);
        }
        else
        {
            Assert.That(result.Count(), Is.EqualTo(1));

            var validationResult = result.First();
            Assert.That(validationResult.ErrorMessage, Is.EqualTo("validation_entriesExceed"));
        }
    }

    [TestCase(null)]
    [TestCase("{\"ids\":[]}")]
    public void Can_Validate_Empty_Value_When_Minimum_Configured_And_Not_Mandatory(string? value)
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(value, false, null, PropertyValidationContext.Empty());

        Assert.That(result, Is.Empty);
    }

    [TestCase(null, Constants.Validation.ErrorMessages.Properties.Missing)]
    [TestCase("{\"ids\":[]}", Constants.Validation.ErrorMessages.Properties.Empty)]
    public void Cannot_Validate_Empty_Value_When_Mandatory(string? value, string expectedErrorMessage)
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(value, true, null, PropertyValidationContext.Empty());

        Assert.That(result.Count(), Is.EqualTo(1));
        Assert.That(result.First().ErrorMessage, Is.EqualTo(expectedErrorMessage));
    }

    [Test]
    public void Can_Validate_Populated_Value_When_Mandatory()
    {
        var editor = CreateValueEditor();

        var result = editor.Validate("{\"ids\":[\"1\",\"2\"]}", true, null, PropertyValidationContext.Empty());

        Assert.That(result, Is.Empty);
    }

    private static EntityDataPickerPropertyEditor.EntityDataPickerPropertyValueEditor CreateValueEditor()
    {
        var localizedTextServiceMock = new Mock<ILocalizedTextService>();
        localizedTextServiceMock.Setup(x => x.Localize(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CultureInfo>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns((string key, string alias, CultureInfo culture, IDictionary<string, string> args) => $"{key}_{alias}");
        return new EntityDataPickerPropertyEditor.EntityDataPickerPropertyValueEditor(
            Mock.Of<IShortStringHelper>(),
            new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
            Mock.Of<IIOHelper>(),
            new DataEditorAttribute("alias") { ValueType = ValueTypes.Json },
            localizedTextServiceMock.Object)
        {
            ConfigurationObject = new EntityDataPickerConfiguration
            {
                DataSource = "testDataSource",
                ValidationLimit = new NumberRange
                {
                    Min = 2,
                    Max = 4
                }
            },
        };
    }
}
