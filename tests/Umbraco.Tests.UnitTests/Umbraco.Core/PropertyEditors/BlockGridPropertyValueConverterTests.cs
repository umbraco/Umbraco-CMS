using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class BlockGridPropertyValueConverterTests : BlockPropertyValueConverterTestsBase<BlockGridConfiguration>
{
    protected override string PropertyEditorAlias => Constants.PropertyEditors.Aliases.BlockGrid;

    [Test]
    public void Get_Value_Type()
    {
        var editor = CreateConverter();
        var config = ConfigForSingle();
        var propertyType = GetPropertyType(config);

        var valueType = editor.GetPropertyValueType(propertyType);

        // the result is always block grid model
        Assert.That(valueType, Is.EqualTo(typeof(BlockGridModel)));
    }

    [Test]
    public void Convert_Valid_Json()
    {
        var editor = CreateConverter();
        var config = ConfigForSingle(SettingKey1);
        var propertyType = GetPropertyType(config);
        var publishedElement = GetPublishedElement();

        var json = @"
{
    ""layout"": {
        """ + Constants.PropertyEditors.Aliases.BlockGrid + @""": [
            {
                ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D"",
                ""settingsKey"": ""2D3529ED-B47B-4B10-9F6D-4B802DD5DFE2"",
                ""rowSpan"": 1,
                ""columnSpan"": 12,
                ""areas"": []
            }
        ]
    },
    ""contentData"": [
        {
            ""contentTypeKey"": """ + ContentKey1 + @""",
            ""key"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
        }
    ],
    ""settingsData"": [
        {
            ""contentTypeKey"": """ + SettingKey1 + @""",
            ""key"": ""2D3529ED-B47B-4B10-9F6D-4B802DD5DFE2""
        }
    ],
    ""expose"": [
        {
            ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
        }
    ]
}";
        var converted =
            editor.ConvertIntermediateToObject(publishedElement, propertyType, PropertyCacheLevel.None, json, false) as
                BlockGridModel;

        Assert.That(converted, Is.Not.Null);
        Assert.That(converted, Has.Count.EqualTo(1));
        Assert.That(converted[0].Content.Key, Is.EqualTo(Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D")));
        Assert.That(converted[0].ContentKey, Is.EqualTo(Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D")));
        Assert.That(converted[0].Content.ContentType.Alias, Is.EqualTo(ContentAlias1));
        Assert.That(converted[0].Settings!.Key, Is.EqualTo(Guid.Parse("2D3529ED-B47B-4B10-9F6D-4B802DD5DFE2")));
        Assert.That(converted[0].SettingsKey, Is.EqualTo(Guid.Parse("2D3529ED-B47B-4B10-9F6D-4B802DD5DFE2")));
        Assert.That(converted[0].Settings.ContentType.Alias, Is.EqualTo(SettingAlias1));
    }

    [Test]
    public void Can_Convert_Without_Settings()
    {
        var editor = CreateConverter();
        var config = ConfigForSingle();
        var propertyType = GetPropertyType(config);
        var publishedElement = GetPublishedElement();

        var json = @"
{
    ""layout"": {
        """ + Constants.PropertyEditors.Aliases.BlockGrid + @""": [
            {
                ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D"",
                ""rowSpan"": 1,
                ""columnSpan"": 12,
                ""areas"": []
            }
        ]
    },
    ""contentData"": [
        {
            ""contentTypeKey"": """ + ContentKey1 + @""",
            ""key"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
        }
    ],
    ""expose"": [
        {
            ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
        }
    ]
}";
        var converted =
            editor.ConvertIntermediateToObject(publishedElement, propertyType, PropertyCacheLevel.None, json, false) as
                BlockGridModel;

        Assert.That(converted, Is.Not.Null);
        Assert.That(converted, Has.Count.EqualTo(1));
        var item0 = converted[0].Content;
        Assert.That(item0.Key, Is.EqualTo(Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D")));
        Assert.That(converted[0].ContentKey, Is.EqualTo(Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D")));
        Assert.That(item0.ContentType.Alias, Is.EqualTo("Test1"));
        Assert.That(converted[0].Settings, Is.Null);
    }

    [Test]
    public void Ignores_Other_Layouts()
    {
        var editor = CreateConverter();
        var config = ConfigForSingle();
        var propertyType = GetPropertyType(config);
        var publishedElement = GetPublishedElement();

        var json = @"
{
    ""layout"": {
        """ + Constants.PropertyEditors.Aliases.BlockGrid + @""": [
            {
                ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D"",
                ""rowSpan"": 1,
                ""columnSpan"": 12,
                ""areas"": []
            }
        ],
       """ + Constants.PropertyEditors.Aliases.BlockList + @""": [
            {
                ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
            }
        ],
        ""Some.Custom.BlockEditor"": [
            {
                ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
            }
        ]
    },
    ""contentData"": [
        {
            ""contentTypeKey"": """ + ContentKey1 + @""",
            ""key"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
        }
    ],
    ""expose"": [
        {
            ""contentKey"": ""1304E1DD-AC87-4396-84FE-8A399231CB3D""
        }
    ]
}";
        var converted =
            editor.ConvertIntermediateToObject(publishedElement, propertyType, PropertyCacheLevel.None, json, false) as
                BlockGridModel;

        Assert.That(converted, Is.Not.Null);
        Assert.That(converted, Has.Count.EqualTo(1));
        var item0 = converted[0].Content;
        Assert.That(item0.Key, Is.EqualTo(Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D")));
        Assert.That(converted[0].ContentKey, Is.EqualTo(Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D")));
        Assert.That(item0.ContentType.Alias, Is.EqualTo("Test1"));
        Assert.That(converted[0].Settings, Is.Null);
    }

    [Test]
    public void Converts_Nested_Areas_At_Multiple_Levels()
    {
        var areaKey = Guid.Parse("A1111111-1111-1111-1111-111111111111");
        var level0Key = Guid.Parse("1304E1DD-AC87-4396-84FE-8A399231CB3D");
        var level1SiblingKey = Guid.Parse("2304E1DD-AC87-4396-84FE-8A399231CB3D");
        var level1ContainerKey = Guid.Parse("3304E1DD-AC87-4396-84FE-8A399231CB3D");
        var level2Key = Guid.Parse("4304E1DD-AC87-4396-84FE-8A399231CB3D");

        var editor = CreateConverter();
        var config = new BlockGridConfiguration
        {
            Blocks =
            [
                new BlockGridConfiguration.BlockGridBlockConfiguration
                {
                    ContentElementTypeKey = ContentKey1,
                    Areas =
                    [
                        new BlockGridConfiguration.BlockGridAreaConfiguration
                        {
                            Key = areaKey,
                            Alias = "main",
                            ColumnSpan = 12,
                            RowSpan = 1,
                        },
                    ],
                },
            ],
        };
        var propertyType = GetPropertyType(config);
        var publishedElement = GetPublishedElement();

        var json = $$"""
{
    "layout": {
        "{{Constants.PropertyEditors.Aliases.BlockGrid}}": [
            {
                "contentKey": "{{level0Key}}",
                "rowSpan": 1,
                "columnSpan": 12,
                "areas": [
                    {
                        "key": "{{areaKey}}",
                        "items": [
                            {
                                "contentKey": "{{level1SiblingKey}}",
                                "rowSpan": 1,
                                "columnSpan": 12,
                                "areas": []
                            },
                            {
                                "contentKey": "{{level1ContainerKey}}",
                                "rowSpan": 1,
                                "columnSpan": 12,
                                "areas": [
                                    {
                                        "key": "{{areaKey}}",
                                        "items": [
                                            {
                                                "contentKey": "{{level2Key}}",
                                                "rowSpan": 1,
                                                "columnSpan": 12,
                                                "areas": []
                                            }
                                        ]
                                    }
                                ]
                            }
                        ]
                    }
                ]
            }
        ]
    },
    "contentData": [
        { "contentTypeKey": "{{ContentKey1}}", "key": "{{level0Key}}" },
        { "contentTypeKey": "{{ContentKey1}}", "key": "{{level1SiblingKey}}" },
        { "contentTypeKey": "{{ContentKey1}}", "key": "{{level1ContainerKey}}" },
        { "contentTypeKey": "{{ContentKey1}}", "key": "{{level2Key}}" }
    ],
    "expose": [
        { "contentKey": "{{level0Key}}" },
        { "contentKey": "{{level1SiblingKey}}" },
        { "contentKey": "{{level1ContainerKey}}" },
        { "contentKey": "{{level2Key}}" }
    ]
}
""";

        var converted =
            editor.ConvertIntermediateToObject(publishedElement, propertyType, PropertyCacheLevel.None, json, false) as
                BlockGridModel;

        Assert.That(converted, Is.Not.Null);
        Assert.That(converted, Has.Count.EqualTo(1));
        Assert.That(converted[0].ContentKey, Is.EqualTo(level0Key));

        var level1Area = converted[0].Areas.Single();
        Assert.That(level1Area, Has.Count.EqualTo(2));
        Assert.That(level1Area[0].ContentKey, Is.EqualTo(level1SiblingKey));
        Assert.That(level1Area[1].ContentKey, Is.EqualTo(level1ContainerKey));

        var level2Area = level1Area[1].Areas.Single();
        Assert.That(level2Area, Has.Count.EqualTo(1));
        Assert.That(level2Area[0].ContentKey, Is.EqualTo(level2Key));
    }

    private BlockGridPropertyValueConverter CreateConverter()
    {
        var blockElementServiceMock = new Mock<IBlockElementService>();
        var publishedContentTypeCache = GetPublishedContentTypeCache();
        blockElementServiceMock
            .Setup(service => service.BuildElementAsync(It.IsAny<IPublishedElement>(), It.IsAny<BlockItemData>(), It.IsAny<bool?>()))
            .Returns<IPublishedElement, BlockItemData, bool?>((owner, blockItemData, preview) =>
            {
                var publishedElementType = publishedContentTypeCache.Get(PublishedItemType.Element, blockItemData.ContentTypeKey);

                var elementTypeMock = Mock.Of<IPublishedContentType>(mock =>
                    mock.Variations == publishedElementType.Variations
                    && mock.Key == publishedElementType.Key
                    && mock.Alias == publishedElementType.Alias);

                var elementMock = Mock.Of<IPublishedElement>(mock =>
                    mock.Key == blockItemData.Key
                    && mock.ContentType == elementTypeMock);

                return Task.FromResult(elementMock);
            });

        var publishedModelFactory = new NoopPublishedModelFactory();
        var blockVarianceHandler = new BlockEditorVarianceHandler(Mock.Of<ILanguageService>(), Mock.Of<IContentTypeService>(), Mock.Of<IVariationContextAccessor>());
        var editor = new BlockGridPropertyValueConverter(
            Mock.Of<IProfilingLogger>(),
            new BlockEditorConverter(publishedContentTypeCache, publishedModelFactory, Mock.Of<IVariationContextAccessor>(), blockVarianceHandler, blockElementServiceMock.Object),
            new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
            new ApiElementBuilder(Mock.Of<IOutputExpansionStrategyAccessor>()),
            new BlockGridPropertyValueConstructorCache(),
            Mock.Of<IVariationContextAccessor>(),
            blockVarianceHandler,
            Mock.Of<ILanguageService>(),
            Mock.Of<IPropertyRenderingContextAccessor>(),
            Mock.Of<IElementCacheService>());
        return editor;
    }

    private BlockGridConfiguration ConfigForSingle(Guid? settingsElementTypeKey = null) => new()
    {
        Blocks = new[] { new BlockGridConfiguration.BlockGridBlockConfiguration { ContentElementTypeKey = ContentKey1, SettingsElementTypeKey = settingsElementTypeKey} },
    };
}
