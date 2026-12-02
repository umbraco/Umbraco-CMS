// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Globalization;
using System.Xml.Linq;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.FileProviders.Physical;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Services;

[TestFixture]
public class LocalizedTextServiceTests
{
    private static readonly ILoggerFactory _loggerFactory = NullLoggerFactory.Instance;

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            _loggerFactory.CreateLogger<LocalizedTextService>());

        var result = txtService.Localize("testKey", culture, new Dictionary<string, string> { { "0", "world" }, { "1", "great" }, { "2", "planet" } });

        Assert.AreEqual("Hello world, you are such a great planet", result);
    }

    [TestCase("en-AU")]
    [TestCase("ar")]
    public void Using_Dictionary_Returns_English_Text_When_No_Culture_Found(string requestedCulture)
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
            _loggerFactory.CreateLogger<LocalizedTextService>());

        Assert.AreEqual("testValue", txtService.Localize("testArea/testKey", CultureInfo.GetCultureInfo(requestedCulture)));
    }

    [TestCase("en-AU")]
    [TestCase("ar")]
    public void Using_XDocument_Returns_English_Text_When_No_Culture_Found(string requestedCulture)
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
            _loggerFactory.CreateLogger<LocalizedTextService>());

        Assert.AreEqual("testValue", txtService.Localize("testArea/testKey", CultureInfo.GetCultureInfo(requestedCulture)));
    }

    [Test]
    public void Using_XDocument_Without_English_Returns_Default_Text_When_Not_Found()
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                {
                    culture, new Lazy<XDocument>(() => new XDocument(
                        new XElement("area", new XAttribute("alias", "testArea"), new XElement("key", new XAttribute("alias", "testKey"), "testValue"))))
                },
            },
            _loggerFactory.CreateLogger<LocalizedTextService>());

        Assert.Multiple(() =>
        {
            Assert.AreEqual("testValue", txtService.Localize("testArea/testKey", culture));
            Assert.AreEqual("[doNotFind]", txtService.Localize("testArea/doNotFind", culture));
            Assert.AreEqual("[testKey]", txtService.Localize("testArea/testKey", CultureInfo.GetCultureInfo("ar")));
        });
    }

    [Test]
    public void Using_XDocument_Falls_Back_To_English()
    {
        static Lazy<XDocument> Values(params (string Key, string Value)[] values) =>
            new(() => new XDocument(
                new XElement(
                    "language",
                    new XElement(
                        "area",
                        new XAttribute("alias", "testArea"),
                        values.Select(x => new XElement("key", new XAttribute("alias", x.Key), x.Value))))));

        var culture = CultureInfo.GetCultureInfo("de-DE");
        var txtService = new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                { CultureInfo.GetCultureInfo("en-US"), Values(("englishKey", "en-US value"), ("germanKey", "en-US value")) },
                { culture, Values(("germanKey", "de value")) },
            },
            _loggerFactory.CreateLogger<LocalizedTextService>());

        Assert.Multiple(() =>
        {
            Assert.AreEqual("de value", txtService.Localize("testArea/germanKey", culture));
            Assert.AreEqual("en-US value", txtService.Localize("testArea/englishKey", culture));
            Assert.AreEqual("en-US value", txtService.Localize("englishKey", culture));
        });
    }

    [TestCase("testArea/regionalKey", "fr-CA value")]
    [TestCase("testArea/languageKey", "fr value")]
    [TestCase("testArea/englishKey", "en-US value")]
    [TestCase("testArea/englishLanguageKey", "en value")]
    [TestCase("languageKey", "fr value")]
    [TestCase("englishKey", "en-US value")]
    [TestCase("englishLanguageKey", "en value")]
    public void Using_Files_Falls_Back_From_Culture_To_Language_Then_English(string key, string expected)
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().Localize(key, CultureInfo.GetCultureInfo("fr-CA"));

        Assert.AreEqual(expected, result);
    }

    [TestCase("fr-BE", "testArea/languageKey", "fr value")]
    [TestCase("fr", "testArea/languageKey", "fr value")]
    [TestCase("uk", "testArea/languageKey", "uk-UA value")]
    [TestCase("zh-HK", "testArea/regionalKey", "zh-TW value")]
    [TestCase("ar", "testArea/englishKey", "en-US value")]
    [TestCase("ar", "testArea/englishLanguageKey", "en value")]
    public void Using_Files_Resolves_Culture_Without_File(string culture, string key, string expected)
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().Localize(key, CultureInfo.GetCultureInfo(culture));

        Assert.AreEqual(expected, result);
    }

    [Test]
    public void Using_Files_Applies_User_File_Over_Culture_And_Fallbacks()
    {
        using var languageFiles = new LanguageFiles();
        LocalizedTextServiceSupplementaryFileSource userFile =
            languageFiles.WriteUserFile("fr_ch.user.xml", "fr-CH", ("regionalKey", "fr-CH user value"));

        var service = languageFiles.CreateService(userFile);

        var culture = CultureInfo.GetCultureInfo("fr-CH");
        Assert.Multiple(() =>
        {
            Assert.AreEqual("fr-CH user value", service.Localize("testArea/regionalKey", culture));
            Assert.AreEqual("fr value", service.Localize("testArea/languageKey", culture));
            Assert.AreEqual("en-US value", service.Localize("testArea/englishKey", culture));
        });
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
    public void Using_Files_Gets_All_Stored_Values_By_Area_And_Alias_Including_Fallbacks()
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().GetAllStoredValuesByAreaAndAlias(CultureInfo.GetCultureInfo("fr-CA"))["testArea"];

        Assert.Multiple(() =>
        {
            Assert.AreEqual("fr-CA value", result["regionalKey"]);
            Assert.AreEqual("fr value", result["languageKey"]);
            Assert.AreEqual("en-US value", result["englishKey"]);
            Assert.AreEqual("en value", result["englishLanguageKey"]);
        });
    }

    [Test]
    public void Using_Files_Gets_All_Stored_Values_For_Culture_Without_File()
    {
        using var languageFiles = new LanguageFiles();

        var result = languageFiles.CreateService().GetAllStoredValues(CultureInfo.GetCultureInfo("fr-BE"));

        Assert.Multiple(() =>
        {
            Assert.AreEqual("fr value", result["testArea/regionalKey"]);
            Assert.AreEqual("fr value", result["testArea/languageKey"]);
            Assert.AreEqual("en-US value", result["testArea/englishKey"]);
        });
    }

    [TestCase("en-US", "testArea/englishLanguageKey", "en value")]
    [TestCase("en-US", "testArea/packageKey", "package value")]
    [TestCase("fr-FR", "testArea/englishLanguageKey", "en value")]
    [TestCase("ar", "testArea/englishLanguageKey", "en value")]
    public void Using_Files_Falls_Back_To_Language_File_And_Language_Source_Without_Culture(string culture, string key, string expected)
    {
        using var languageFiles = new LanguageFiles();
        LocalizedTextServiceSupplementaryFileSource packageFile =
            languageFiles.WritePackageFile("en.xml", null, ("packageKey", "package value"));

        var result = languageFiles.CreateService(packageFile).Localize(key, CultureInfo.GetCultureInfo(culture));

        Assert.AreEqual(expected, result);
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
            _loggerFactory.CreateLogger<LocalizedTextService>());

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
            Write("fr_ch.xml", "fr-CH");
            Write("ua.xml", "uk-UA", ("languageKey", "uk-UA value"));
        }

        public LocalizedTextService CreateService(params LocalizedTextServiceSupplementaryFileSource[] supplementaryFiles) =>
            new(
                new Lazy<LocalizedTextServiceFileSources>(() => new LocalizedTextServiceFileSources(
                    _loggerFactory.CreateLogger<LocalizedTextServiceFileSources>(),
                    AppCaches.NoCache,
                    _folder,
                    supplementaryFiles,
                    NotFoundDirectoryContents.Singleton)),
                _loggerFactory.CreateLogger<LocalizedTextService>());

        public LocalizedTextServiceSupplementaryFileSource WriteUserFile(string fileName, string culture, params (string Alias, string Value)[] keys)
            => WriteSupplementaryFile("user", fileName, culture, true, keys);

        public LocalizedTextServiceSupplementaryFileSource WritePackageFile(string fileName, string? culture, params (string Alias, string Value)[] keys)
            => WriteSupplementaryFile("package", fileName, culture, false, keys);

        public void Dispose() => _folder.Delete(true);

        private LocalizedTextServiceSupplementaryFileSource WriteSupplementaryFile(
            string folderName,
            string fileName,
            string? culture,
            bool overwriteCoreKeys,
            (string Alias, string Value)[] keys)
        {
            DirectoryInfo folder = _folder.CreateSubdirectory(folderName);
            Write(Path.Combine(folder.Name, fileName), culture, keys);
            return new LocalizedTextServiceSupplementaryFileSource(
                new PhysicalFileInfo(new FileInfo(Path.Combine(folder.FullName, fileName))),
                overwriteCoreKeys);
        }

        private void Write(string fileName, string? culture, params (string Alias, string Value)[] keys) =>
            new XDocument(
                    new XElement(
                        "language",
                        culture is null ? null : new XAttribute("culture", culture),
                        new XElement(
                            "area",
                            new XAttribute("alias", "testArea"),
                            keys.Select(x => new XElement("key", new XAttribute("alias", x.Alias), x.Value)))))
                .Save(Path.Combine(_folder.FullName, fileName));
    }
}
