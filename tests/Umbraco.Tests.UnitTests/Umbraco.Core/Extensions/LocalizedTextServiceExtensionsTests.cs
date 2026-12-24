// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Globalization;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Extensions;

[TestFixture]
public class LocalizedTextServiceExtensionsTests
{
    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("Plain text", "Plain text")]
    [TestCase("area_key", "area_key")]
    public void UmbracoDictionaryTranslate_Returns_Text_Without_Leading_Hash_Unchanged(string? text, string? expected)
    {
        var result = CreateTextService().UmbracoDictionaryTranslate(CreateCultureDictionary(), text);

        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void UmbracoDictionaryTranslate_Returns_Dictionary_Value_For_Key()
    {
        var cultureDictionary = CreateCultureDictionary(("myDictionaryItem", "Dictionary value"));

        var result = CreateTextService().UmbracoDictionaryTranslate(cultureDictionary, "#myDictionaryItem");

        Assert.That(result, Is.EqualTo("Dictionary value"));
    }

    [Test]
    public void UmbracoDictionaryTranslate_Returns_Localized_Text_For_Area_And_Key()
    {
        var textService = CreateTextService(("validation", "invalidNull", "Value cannot be null"));

        var result = textService.UmbracoDictionaryTranslate(CreateCultureDictionary(), "#validation_invalidNull");

        Assert.That(result, Is.EqualTo("Value cannot be null"));
    }

    [TestCase("#properties_title_message")]
    [TestCase("#area_key")]
    [TestCase("#keyWithoutArea")]
    [TestCase("#")]
    public void UmbracoDictionaryTranslate_Returns_Original_Text_When_Key_Is_Not_Found(string text)
    {
        var result = CreateTextService().UmbracoDictionaryTranslate(CreateCultureDictionary(), text);

        Assert.That(result, Is.EqualTo(text));
    }

    private static ILocalizedTextService CreateTextService(params (string Area, string Alias, string Value)[] entries)
    {
        var textService = new Mock<ILocalizedTextService>();
        textService
            .Setup(x => x.Localize(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CultureInfo?>(), It.IsAny<IDictionary<string, string?>?>()))
            .Returns((string? area, string? alias, CultureInfo? _, IDictionary<string, string?>? _) =>
                entries.FirstOrDefault(e => e.Area == area && e.Alias == alias).Value ?? $"[{alias}]");
        return textService.Object;
    }

    private static ICultureDictionary CreateCultureDictionary(params (string Key, string Value)[] entries)
    {
        var cultureDictionary = new Mock<ICultureDictionary>();
        cultureDictionary
            .Setup(x => x[It.IsAny<string>()])
            .Returns((string key) => entries.FirstOrDefault(e => e.Key == key).Value);
        return cultureDictionary.Object;
    }
}
