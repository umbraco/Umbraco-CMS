using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Cache.PropertyEditors;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Extensions;
using static Umbraco.Cms.Core.PropertyEditors.BlockGridPropertyEditorBase;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class BlockGridEditorPropertyValueEditorTests
{
    private static readonly Guid _contentTypeKey = Guid.NewGuid();
    private static readonly Guid _contentKey = Guid.NewGuid();
    private static readonly Guid _areaKey = Guid.NewGuid();

    [Test]
    public void Can_Validate_Null_When_Minimum_Configured_And_Not_Mandatory()
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(null, false, null, PropertyValidationContext.Empty());

        Assert.IsEmpty(result);
    }

    [Test]
    public void Cannot_Validate_Null_When_Mandatory()
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(null, true, null, PropertyValidationContext.Empty());

        Assert.AreEqual(1, result.Count());
        Assert.AreEqual(Constants.Validation.ErrorMessages.Properties.Missing, result.First().ErrorMessage);
    }

    [Test]
    public void Cannot_Validate_Empty_Blocks_When_Mandatory()
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(CreateBlocksJson(0), true, null, PropertyValidationContext.Empty());

        Assert.AreEqual(1, result.Count());
        Assert.AreEqual(Constants.Validation.ErrorMessages.Properties.Empty, result.First().ErrorMessage);
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    public void Validates_Number_Of_Items_Is_Greater_Than_Or_Equal_To_Configured_Min(int numberOfBlocks, bool expectedSuccess)
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(CreateBlocksJson(numberOfBlocks), false, null, PropertyValidationContext.Empty());

        if (expectedSuccess)
        {
            Assert.IsEmpty(result);
        }
        else
        {
            Assert.AreEqual(1, result.Count());
            Assert.AreEqual("validation_entriesShort", result.First().ErrorMessage);
        }
    }

    [TestCase(3, true)]
    [TestCase(4, true)]
    [TestCase(5, false)]
    public void Validates_Number_Of_Items_Is_Less_Than_Or_Equal_To_Configured_Max(int numberOfBlocks, bool expectedSuccess)
    {
        var editor = CreateValueEditor();

        var result = editor.Validate(CreateBlocksJson(numberOfBlocks), false, null, PropertyValidationContext.Empty());

        if (expectedSuccess)
        {
            Assert.IsEmpty(result);
        }
        else
        {
            Assert.AreEqual(1, result.Count());
            Assert.AreEqual("validation_entriesExceed", result.First().ErrorMessage);
        }
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    public void Validates_Number_Of_Items_In_Area_Is_Greater_Than_Or_Equal_To_Configured_Min(int numberOfItemsInArea, bool expectedSuccess)
    {
        var editor = CreateValueEditor(rootMin: null, rootMax: null, areaMinAllowed: 2);

        var result = editor.Validate(CreateBlocksJson(1, numberOfItemsInArea), false, null, PropertyValidationContext.Empty());

        if (expectedSuccess)
        {
            Assert.IsEmpty(result);
        }
        else
        {
            Assert.AreEqual(1, result.Count());
            Assert.AreEqual("validation_entriesAreasMismatch", result.First().ErrorMessage);
        }
    }

    [Test]
    public void ToEditor_Fills_Empty_Layout_Keys_Inside_Areas_With_The_Content_Key()
    {
        var rootContentKey = Guid.NewGuid();
        var firstAreaContentKey = Guid.NewGuid();
        var secondAreaContentKey = Guid.NewGuid();
        var nestedContentKey = Guid.NewGuid();
        var keptLayoutKey = Guid.NewGuid();
        var keptContentKey = Guid.NewGuid();
        var editor = CreateValueEditor(rootMin: null, rootMax: null);
        var property = new Property(new PropertyType(Mock.Of<IShortStringHelper>(), "Umbraco.BlockGrid", ValueStorageType.Ntext));
        property.SetValue(CreateKeylessAreaGridJson(rootContentKey, firstAreaContentKey, secondAreaContentKey, nestedContentKey, keptLayoutKey, keptContentKey).ToJsonString());

        var result = (BlockGridValue)editor.ToEditor(property);
        BlockGridLayoutItem root = result.GetLayouts()!.Single();
        BlockGridLayoutItem[] areaItems = root.Areas.Single().Items;

        Assert.AreEqual(rootContentKey, root.Key);
        Assert.AreEqual(firstAreaContentKey, areaItems[0].Key);
        Assert.AreEqual(secondAreaContentKey, areaItems[1].Key);
        Assert.AreNotEqual(areaItems[0].Key, areaItems[1].Key);
        Assert.AreEqual(nestedContentKey, areaItems[0].Areas.Single().Items.Single().Key);
        Assert.AreEqual(keptLayoutKey, areaItems[2].Key);
    }

    [Test]
    public void FromEditor_Stores_Content_Keys_For_Empty_Layout_Keys_Inside_Areas()
    {
        var rootContentKey = Guid.NewGuid();
        var firstAreaContentKey = Guid.NewGuid();
        var secondAreaContentKey = Guid.NewGuid();
        var nestedContentKey = Guid.NewGuid();
        var keptLayoutKey = Guid.NewGuid();
        var keptContentKey = Guid.NewGuid();
        var editor = CreateValueEditor(rootMin: null, rootMax: null);
        JsonObject value = CreateKeylessAreaGridJson(rootContentKey, firstAreaContentKey, secondAreaContentKey, nestedContentKey, keptLayoutKey, keptContentKey);

        var result = (string)editor.FromEditor(new ContentPropertyData(value, null), null)!;
        JsonNode stored = JsonNode.Parse(result)!;
        JsonArray layouts = stored["layout"]![Constants.PropertyEditors.Aliases.BlockGrid]!.AsArray();
        JsonNode root = layouts[0]!;
        JsonArray areaItems = root["areas"]![0]!["items"]!.AsArray();

        Assert.AreEqual(rootContentKey, Guid.Parse(root["key"]!.ToString()));
        Assert.AreEqual(firstAreaContentKey, Guid.Parse(areaItems[0]!["key"]!.ToString()));
        Assert.AreEqual(secondAreaContentKey, Guid.Parse(areaItems[1]!["key"]!.ToString()));
        Assert.AreNotEqual(Guid.Parse(areaItems[0]!["key"]!.ToString()), Guid.Parse(areaItems[1]!["key"]!.ToString()));
        Assert.AreEqual(nestedContentKey, Guid.Parse(areaItems[0]!["areas"]![0]!["items"]![0]!["key"]!.ToString()));
        Assert.AreEqual(keptLayoutKey, Guid.Parse(areaItems[2]!["key"]!.ToString()));
    }

    [Test]
    public void Empty_Layout_Keys_Are_Unique_And_Stable_When_Content_Is_Placed_More_Than_Once()
    {
        var rootContentKey = Guid.NewGuid();
        var repeatedContentKey = Guid.NewGuid();
        var explicitlyKeyedContentKey = Guid.NewGuid();
        var editor = CreateValueEditor(rootMin: null, rootMax: null);
        JsonObject value = CreateRepeatedContentGridJson(rootContentKey, repeatedContentKey, explicitlyKeyedContentKey);

        Guid[] ReadKeys()
        {
            var property = new Property(new PropertyType(Mock.Of<IShortStringHelper>(), "Umbraco.BlockGrid", ValueStorageType.Ntext));
            property.SetValue(value.ToJsonString());
            BlockGridLayoutItem root = ((BlockGridValue)editor.ToEditor(property)).GetLayouts()!.Single();
            return [root.Key, .. root.Areas.Single().Items.Select(item => item.Key)];
        }

        Guid[] keys = ReadKeys();

        Assert.AreEqual(6, keys.Distinct().Count(), "Every layout item must have its own key.");
        Assert.IsFalse(keys.Contains(Guid.Empty));
        Assert.AreEqual(rootContentKey, keys[0]);
        Assert.AreEqual(repeatedContentKey, keys[1]);
        Assert.AreEqual(explicitlyKeyedContentKey, keys[4]);
        CollectionAssert.AreEqual(keys, ReadKeys(), "The fallback must assign the same keys on every read.");

        var stored = (string)editor.FromEditor(new ContentPropertyData(value, null), null)!;
        JsonNode storedRoot = JsonNode.Parse(stored)!["layout"]![Constants.PropertyEditors.Aliases.BlockGrid]![0]!;
        Guid[] storedKeys =
        [
            Guid.Parse(storedRoot["key"]!.ToString()),
            .. storedRoot["areas"]![0]!["items"]!.AsArray().Select(item => Guid.Parse(item!["key"]!.ToString())),
        ];
        CollectionAssert.AreEqual(keys, storedKeys, "Save must persist the keys that read assigns.");
    }

    [Test]
    public void Empty_Layout_Keys_For_Repeated_Content_Use_Consecutive_Occurrences()
    {
        const int placements = 500;
        var contentKey = Guid.NewGuid();
        var editor = CreateValueEditor(rootMin: null, rootMax: null);
        var layoutItems = new JsonArray();
        for (var i = 0; i < placements; i++)
        {
            layoutItems.Add(new JsonObject { { "contentKey", contentKey }, { "columnSpan", 12 }, { "rowSpan", 1 }, { "areas", new JsonArray() } });
        }

        var value = new JsonObject
        {
            { "layout", new JsonObject { { Constants.PropertyEditors.Aliases.BlockGrid, layoutItems } } },
            { "contentData", new JsonArray { new JsonObject { { "key", contentKey }, { "contentTypeKey", _contentTypeKey }, { "values", new JsonArray() } } } },
            { "settingsData", new JsonArray() },
            { "expose", new JsonArray() },
        };

        var stored = (string)editor.FromEditor(new ContentPropertyData(value, null), null)!;
        Guid[] keys = JsonNode.Parse(stored)!["layout"]![Constants.PropertyEditors.Aliases.BlockGrid]!.AsArray()
            .Select(item => Guid.Parse(item!["key"]!.ToString()))
            .ToArray();

        Guid[] expected = [contentKey, .. Enumerable.Range(1, placements - 1).Select(occurrence => BlockLayoutItemKeyGenerator.CreateKey(contentKey, occurrence))];
        CollectionAssert.AreEqual(expected, keys);
    }

    private static JsonObject CreateRepeatedContentGridJson(Guid rootContentKey, Guid repeatedContentKey, Guid explicitlyKeyedContentKey)
    {
        JsonObject Item(Guid contentKey, Guid? key = null, JsonArray? areas = null)
        {
            var item = new JsonObject
            {
                { "contentKey", contentKey },
                { "columnSpan", 6 },
                { "rowSpan", 1 },
                { "areas", areas ?? new JsonArray() },
            };
            if (key.HasValue)
            {
                item["key"] = key.Value;
            }

            return item;
        }

        JsonObject Content(Guid contentKey) =>
            new()
            {
                { "key", contentKey },
                { "contentTypeKey", _contentTypeKey },
                { "values", new JsonArray() },
            };

        JsonArray areas = new()
        {
            new JsonObject
            {
                { "key", _areaKey },
                {
                    "items", new JsonArray
                    {
                        Item(repeatedContentKey),
                        Item(repeatedContentKey),
                        Item(rootContentKey),
                        Item(explicitlyKeyedContentKey, key: explicitlyKeyedContentKey),
                        Item(explicitlyKeyedContentKey),
                    }
                },
            },
        };

        return new JsonObject
        {
            { "layout", new JsonObject { { Constants.PropertyEditors.Aliases.BlockGrid, new JsonArray { Item(rootContentKey, areas: areas) } } } },
            { "contentData", new JsonArray { Content(rootContentKey), Content(repeatedContentKey), Content(explicitlyKeyedContentKey) } },
            { "settingsData", new JsonArray() },
            { "expose", new JsonArray() },
        };
    }

    private static JsonObject CreateBlocksJson(int numberOfBlocks, int numberOfItemsInArea = 0)
    {
        var layoutItems = new JsonArray();
        var contentData = new JsonArray();
        for (var i = 0; i < numberOfBlocks; i++)
        {
            layoutItems.Add(CreateLayoutBlockJson(numberOfItemsInArea));
            contentData.Add(CreateContentDataBlockJson());
        }

        return new JsonObject
        {
            {
                "layout", new JsonObject
                {
                    { Constants.PropertyEditors.Aliases.BlockGrid, layoutItems },
                }
            },
            { "contentData", contentData },
        };
    }

    private static JsonObject CreateLayoutBlockJson(int numberOfItemsInArea)
    {
        var areaItems = new JsonArray();
        for (var i = 0; i < numberOfItemsInArea; i++)
        {
            areaItems.Add(new JsonObject { { "contentKey", _contentKey } });
        }

        return new JsonObject
        {
            { "contentKey", _contentKey },
            {
                "areas", new JsonArray
                {
                    new JsonObject
                    {
                        { "key", _areaKey },
                        { "items", areaItems },
                    },
                }
            },
        };
    }

    private static JsonObject CreateContentDataBlockJson() =>
        new()
        {
            { "key", _contentKey },
            { "contentTypeKey", _contentTypeKey },
            { "values", new JsonArray() },
        };

    private static JsonObject CreateKeylessAreaGridJson(
        Guid rootContentKey,
        Guid firstAreaContentKey,
        Guid secondAreaContentKey,
        Guid nestedContentKey,
        Guid keptLayoutKey,
        Guid keptContentKey)
    {
        JsonObject Content(Guid contentKey) =>
            new()
            {
                { "key", contentKey },
                { "contentTypeKey", _contentTypeKey },
                { "values", new JsonArray() },
            };

        JsonObject KeylessItem(Guid contentKey, JsonArray? areas = null) =>
            new()
            {
                { "contentKey", contentKey },
                { "columnSpan", 6 },
                { "rowSpan", 1 },
                { "areas", areas ?? new JsonArray() },
            };

        return new JsonObject
        {
            {
                "layout", new JsonObject
                {
                    {
                        Constants.PropertyEditors.Aliases.BlockGrid, new JsonArray
                        {
                            new JsonObject
                            {
                                { "contentKey", rootContentKey },
                                { "columnSpan", 12 },
                                { "rowSpan", 1 },
                                {
                                    "areas", new JsonArray
                                    {
                                        new JsonObject
                                        {
                                            { "key", _areaKey },
                                            {
                                                "items", new JsonArray
                                                {
                                                    KeylessItem(
                                                        firstAreaContentKey,
                                                        new JsonArray
                                                        {
                                                            new JsonObject
                                                            {
                                                                { "key", _areaKey },
                                                                { "items", new JsonArray { KeylessItem(nestedContentKey) } },
                                                            },
                                                        }),
                                                    KeylessItem(secondAreaContentKey),
                                                    new JsonObject
                                                    {
                                                        { "key", keptLayoutKey },
                                                        { "contentKey", keptContentKey },
                                                        { "columnSpan", 6 },
                                                        { "rowSpan", 1 },
                                                        { "areas", new JsonArray() },
                                                    },
                                                }
                                            },
                                        },
                                    }
                                },
                            },
                        }
                    },
                }
            },
            {
                "contentData", new JsonArray
                {
                    Content(rootContentKey),
                    Content(firstAreaContentKey),
                    Content(secondAreaContentKey),
                    Content(nestedContentKey),
                    Content(keptContentKey),
                }
            },
            { "settingsData", new JsonArray() },
            { "expose", new JsonArray() },
        };
    }

    private static BlockGridEditorPropertyValueEditor CreateValueEditor(int? rootMin = 2, int? rootMax = 4, int? areaMinAllowed = null)
    {
        var localizedTextServiceMock = new Mock<ILocalizedTextService>();
        localizedTextServiceMock
            .Setup(x => x.Localize(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CultureInfo>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns((string key, string alias, CultureInfo culture, IDictionary<string, string> args) => $"{key}_{alias}");

        var jsonSerializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var languageService = Mock.Of<ILanguageService>();

        var dataValueEditorFactoryMock = new Mock<IDataValueEditorFactory>();
        dataValueEditorFactoryMock
            .Setup(x => x.Create<TextOnlyValueEditor>(It.IsAny<object[]>()))
            .Returns(new TextOnlyValueEditor(
                new DataEditorAttribute("a"),
                Mock.Of<ILocalizedTextService>(),
                Mock.Of<IShortStringHelper>(),
                jsonSerializer,
                Mock.Of<IIOHelper>()));
        DataEditor textBoxEditor = new TextboxPropertyEditor(dataValueEditorFactoryMock.Object, Mock.Of<IIOHelper>());

        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => textBoxEditor.Yield()));

        var elementType = new ContentTypeBuilder()
            .WithKey(_contentTypeKey)
            .AddPropertyType()
                .WithAlias("message")
                .Done()
            .Build();
        var elementTypeCacheMock = new Mock<IBlockEditorElementTypeCache>();
        elementTypeCacheMock
            .Setup(x => x.GetMany(It.Is<IEnumerable<Guid>>(y => y.First() == _contentTypeKey)))
            .Returns([elementType]);

        return new BlockGridEditorPropertyValueEditor(
            new DataEditorAttribute("alias"),
            propertyEditors,
            new DataValueReferenceFactoryCollection(Enumerable.Empty<IDataValueReferenceFactory>, Mock.Of<ILogger<DataValueReferenceFactoryCollection>>()),
            Mock.Of<IDataTypeConfigurationCache>(),
            localizedTextServiceMock.Object,
            new NullLogger<BlockGridEditorPropertyValueEditor>(),
            Mock.Of<IShortStringHelper>(),
            jsonSerializer,
            elementTypeCacheMock.Object,
            Mock.Of<IPropertyValidationService>(),
            new BlockEditorVarianceHandler(languageService, Mock.Of<IContentTypeService>(), Mock.Of<IVariationContextAccessor>()),
            languageService,
            Mock.Of<IIOHelper>())
        {
            ConfigurationObject = new BlockGridConfiguration
            {
                ValidationLimit = new NumberRange
                {
                    Min = rootMin,
                    Max = rootMax,
                },
                Blocks =
                [
                    new BlockGridConfiguration.BlockGridBlockConfiguration
                    {
                        ContentElementTypeKey = _contentTypeKey,
                        Areas =
                        [
                            new BlockGridConfiguration.BlockGridAreaConfiguration
                            {
                                Key = _areaKey,
                                ValidationLimit = new NumberRange { Min = areaMinAllowed },
                            },
                        ],
                    },
                ],
            },
        };
    }
}
