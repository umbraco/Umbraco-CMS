// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Globalization;
using System.Xml.Linq;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Services;

[TestFixture]
public class LocalizedTextServiceTests
{
    private static readonly ILoggerFactory s_loggerFactory = NullLoggerFactory.Instance;

    [Test]
    public void Using_Dictionary_Gets_All_Stored_Values()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            {
                                "testArea1",
                                new Dictionary<string, string> { { "testKey1", "testValue1" }, { "testKey2", "testValue2" } }
                            },
                            {
                                "testArea2",
                                new Dictionary<string, string> { { "blah1", "blahValue1" }, { "blah2", "blahValue2" } }
                            },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.GetAllStoredValues(culture);

        Assert.AreEqual(4, result.Count);
        Assert.AreEqual("testArea1/testKey1", result.ElementAt(0).Key);
        Assert.AreEqual("testArea1/testKey2", result.ElementAt(1).Key);
        Assert.AreEqual("testArea2/blah1", result.ElementAt(2).Key);
        Assert.AreEqual("testArea2/blah2", result.ElementAt(3).Key);
        Assert.AreEqual("testValue1", result["testArea1/testKey1"]);
        Assert.AreEqual("testValue2", result["testArea1/testKey2"]);
        Assert.AreEqual("blahValue1", result["testArea2/blah1"]);
        Assert.AreEqual("blahValue2", result["testArea2/blah2"]);
    }

    [Test]
    public void Using_XDocument_Gets_All_Stored_Values()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement(
                            "language",
                            new XElement(
                                "area",
                                new XAttribute("alias", "testArea1"),
                                new XElement("key", new XAttribute("alias", "testKey1"), "testValue1"),
                                new XElement("key", new XAttribute("alias", "testKey2"), "testValue2")),
                            new XElement(
                                "area",
                                new XAttribute("alias", "testArea2"),
                                new XElement("key", new XAttribute("alias", "blah1"), "blahValue1"),
                                new XElement("key", new XAttribute("alias", "blah2"), "blahValue2")))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.GetAllStoredValues(culture);

        Assert.AreEqual(4, result.Count());
        Assert.AreEqual("testArea1/testKey1", result.ElementAt(0).Key);
        Assert.AreEqual("testArea1/testKey2", result.ElementAt(1).Key);
        Assert.AreEqual("testArea2/blah1", result.ElementAt(2).Key);
        Assert.AreEqual("testArea2/blah2", result.ElementAt(3).Key);
        Assert.AreEqual("testValue1", result["testArea1/testKey1"]);
        Assert.AreEqual("testValue2", result["testArea1/testKey2"]);
        Assert.AreEqual("blahValue1", result["testArea2/blah1"]);
        Assert.AreEqual("blahValue2", result["testArea2/blah2"]);
    }

    [Test]
    public void Using_XDocument_Gets_All_Stored_Values_With_Duplicates()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement(
                            "language",
                            new XElement(
                                "area",
                                new XAttribute("alias", "testArea1"),
                                new XElement("key", new XAttribute("alias", "testKey1"), "testValue1"),
                                new XElement("key", new XAttribute("alias", "testKey1"), "testValue1")))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.GetAllStoredValues(culture);

        Assert.AreEqual(1, result.Count());
    }

    [Test]
    public void Using_Dictionary_Returns_Text_With_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            { "testArea", new Dictionary<string, string> { { "testKey", "testValue" } } },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testArea/testKey", culture);

        Assert.AreEqual("testValue", result);
    }

    [Test]
    public void Using_Dictionary_Returns_Text_Without_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            { "testArea", new Dictionary<string, string> { { "testKey", "testValue" } } },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testKey", culture);

        Assert.AreEqual("testValue", result);
    }

    [Test]
    public void Using_Dictionary_Returns_Default_Text_When_Not_Found_With_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            { "testArea", new Dictionary<string, string> { { "testKey", "testValue" } } },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testArea/doNotFind", culture);

        // NOTE: Based on how legacy works, the default text does not contain the area, just the key
        Assert.AreEqual("[doNotFind]", result);
    }

    [Test]
    public void Using_Dictionary_Returns_Default_Text_When_Not_Found_Without_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            { "testArea", new Dictionary<string, string> { { "testKey", "testValue" } } },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("doNotFind", culture);

        Assert.AreEqual("[doNotFind]", result);
    }

    [Test]
    public void Using_Dictionary_Returns_Tokenized_Text()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            {
                                "testArea",
                                new Dictionary<string, string> { { "testKey", "Hello %0%, you are such a %1% %2%" } }
                            },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize(
            "testKey",
            culture,
            new Dictionary<string, string> { { "0", "world" }, { "1", "great" }, { "2", "planet" } });

        Assert.AreEqual("Hello world, you are such a great planet", result);
    }

    [Test]
    public void Using_XDocument_Returns_Text_With_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement("area", new XAttribute("alias", "testArea"), new XElement("key", new XAttribute("alias", "testKey"), "testValue"))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testArea/testKey", culture);

        Assert.AreEqual("testValue", result);
    }

    [Test]
    public void Using_XDocument_Returns_Text_Without_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement("area", new XAttribute("alias", "testArea"), new XElement("key", new XAttribute("alias", "testKey"), "testValue"))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testKey", culture);

        Assert.AreEqual("testValue", result);
    }

    [Test]
    public void Using_XDocument_Returns_Default_Text_When_Not_Found_With_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement("area", new XAttribute("alias", "testArea"), new XElement("key", new XAttribute("alias", "testKey"), "testValue"))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testArea/doNotFind", culture);

        // NOTE: Based on how legacy works, the default text does not contain the area, just the key
        Assert.AreEqual("[doNotFind]", result);
    }

    [Test]
    public void Using_XDocument_Returns_Default_Text_When_Not_Found_Without_Area()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement("area", new XAttribute("alias", "testArea"), new XElement("key", new XAttribute("alias", "testKey"), "testValue"))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("doNotFind", culture);

        Assert.AreEqual("[doNotFind]", result);
    }

    [Test]
    public void Using_XDocument_Returns_Tokenized_Text()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement(
                            "area",
                            new XAttribute("alias", "testArea"),
                            new XElement("key", new XAttribute("alias", "testKey"), "Hello %0%, you are such a %1% %2%"))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testKey", culture, new Dictionary<string, string> { { "0", "world" }, { "1", "great" }, { "2", "planet" } });

        Assert.AreEqual("Hello world, you are such a great planet", result);
    }

    [Test]
    public void Using_Dictionary_Returns_Default_Text__When_No_Culture_Found()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                {
                    culture,
                    new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                        new Dictionary<string, IDictionary<string, string>>
                        {
                            { "testArea", new Dictionary<string, string> { { "testKey", "testValue" } } },
                        })
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        Assert.AreEqual("[testKey]", txtService.Localize("testArea/testKey", CultureInfo.GetCultureInfo("en-AU")));
    }

    [Test]
    public void Using_XDocument_Returns_Default_Text_When_No_Culture_Found()
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement("area", new XAttribute("alias", "testArea"), new XElement("key", new XAttribute("alias", "testKey"), "testValue"))))
                },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        Assert.AreEqual("[testKey]", txtService.Localize("testArea/testKey", CultureInfo.GetCultureInfo("en-AU")));
    }

    [TestCase("testArea/regionalKey", "fr-CA value")]
    [TestCase("testArea/languageKey", "fr value")]
    [TestCase("testArea/englishKey", "en-US value")]
    [TestCase("testArea/englishLanguageKey", "en value")]
    [TestCase("languageKey", "fr value")]
    public void Using_Files_Falls_Back_From_Culture_To_Language_Then_English(string key, string expected)
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().Localize(key, CultureInfo.GetCultureInfo("fr-CA"));

        Assert.AreEqual(expected, result);
    }

    [Test]
    public void Using_Files_Resolves_Culture_Without_File_To_Language_File()
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().Localize("testArea/languageKey", CultureInfo.GetCultureInfo("fr-BE"));

        Assert.AreEqual("fr value", result);
    }

    [TestCase("zh-TW", "testArea/regionalKey", "zh-TW value")]
    [TestCase("zh-TW", "testArea/languageKey", "en value")]
    [TestCase("zh-SG", "testArea/languageKey", "zh-CN value")]
    public void Using_Files_Does_Not_Fall_Back_To_Language_File_In_Another_Script(string culture, string key, string expected)
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().Localize(key, CultureInfo.GetCultureInfo(culture));

        Assert.AreEqual(expected, result);
    }

    [Test]
    public void Using_Files_Gets_All_Stored_Values_Including_Fallbacks()
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().GetAllStoredValues(CultureInfo.GetCultureInfo("fr-CA"));

        Assert.Multiple(() =>
        {
            Assert.AreEqual("fr-CA value", result["testArea/regionalKey"]);
            Assert.AreEqual("fr value", result["testArea/languageKey"]);
            Assert.AreEqual("en-US value", result["testArea/englishKey"]);
            Assert.AreEqual("en value", result["testArea/englishLanguageKey"]);
        });
    }

    [Test]
    public void Using_Dictionary_Falls_Back_To_Language()
    {
        static Lazy<IDictionary<string, IDictionary<string, string>>> Values(params (string Key, string Value)[] values) =>
            new(() => new Dictionary<string, IDictionary<string, string>>
            {
                { "testArea", values.ToDictionary(x => x.Key, x => x.Value) },
            });

        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
            {
                { CultureInfo.GetCultureInfo("de"), Values(("languageKey", "de value"), ("regionalKey", "de value")) },
                { CultureInfo.GetCultureInfo("de-CH"), Values(("regionalKey", "de-CH value")) },
            },
            s_loggerFactory.CreateLogger<LocalizedTextService>());

        var culture = CultureInfo.GetCultureInfo("de-CH");
        Assert.Multiple(() =>
        {
            Assert.AreEqual("de-CH value", txtService.Localize("testArea/regionalKey", culture));
            Assert.AreEqual("de value", txtService.Localize("testArea/languageKey", culture));
            Assert.AreEqual("de value", txtService.Localize("languageKey", culture));
        });
    }

    /// <summary>
    ///     Language files laid out as shipped: two-letter files declaring a specific culture, with sparse regional files.
    /// </summary>
    private sealed class LanguageFiles : IDisposable
    {
        private readonly DirectoryInfo _folder =
            Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"LocalizedTextServiceTests-{Guid.NewGuid():N}"));

        public LanguageFiles()
        {
            Write("en.xml", "en-GB", ("englishLanguageKey", "en value"), ("englishKey", "en value"), ("languageKey", "en value"), ("regionalKey", "en value"));
            Write("en_us.xml", "en-US", ("englishKey", "en-US value"));
            Write("fr.xml", "fr-FR", ("languageKey", "fr value"), ("regionalKey", "fr value"));
            Write("fr_ca.xml", "fr-CA", ("regionalKey", "fr-CA value"));
            Write("zh.xml", "zh-CN", ("languageKey", "zh-CN value"), ("regionalKey", "zh-CN value"));
            Write("zh_tw.xml", "zh-TW", ("regionalKey", "zh-TW value"));
        }

        public LocalizedTextService CreateService() =>
            new(
                new Lazy<LocalizedTextServiceFileSources>(() => new LocalizedTextServiceFileSources(
                    s_loggerFactory.CreateLogger<LocalizedTextServiceFileSources>(),
                    AppCaches.NoCache,
                    _folder,
                    [],
                    NotFoundDirectoryContents.Singleton)),
                s_loggerFactory.CreateLogger<LocalizedTextService>());

        public void Dispose() => _folder.Delete(true);

        private void Write(string fileName, string culture, params (string Alias, string Value)[] keys) =>
            new XDocument(
                    new XElement(
                        "language",
                        new XAttribute("culture", culture),
                        new XElement(
                            "area",
                            new XAttribute("alias", "testArea"),
                            keys.Select(x => new XElement("key", new XAttribute("alias", x.Alias), x.Value)))))
                .Save(Path.Combine(_folder.FullName, fileName));
    }
}
