using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class BlockListPropertyEditorTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private IJsonSerializer JsonSerializer => GetRequiredService<IJsonSerializer>();

    private IConfigurationEditorJsonSerializer ConfigurationEditorJsonSerializer => GetRequiredService<IConfigurationEditorJsonSerializer>();

    private PropertyEditorCollection PropertyEditorCollection => GetRequiredService<PropertyEditorCollection>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    [Test]
    public async Task Can_Track_References()
    {
        var textPageContentType = ContentTypeBuilder.CreateTextPageContentType("myContentType");
        textPageContentType.AllowedTemplates = Enumerable.Empty<ITemplate>();
        await ContentTypeService.CreateAsync(textPageContentType, Constants.Security.SuperUserKey);

        var textPage = ContentBuilder.CreateTextpageContent(textPageContentType, "My Picked Content", -1);
        ContentService.Save(textPage);

        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        var contentElementKey = Guid.NewGuid();
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = contentElementKey }
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new ()
                        {
                            Alias = "contentPicker",
                            Value = textPage.GetUdi()
                        }
                    ]
                }
            ]
        };
        var blocksPropertyValue = JsonSerializer.Serialize(blockListValue);

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = blocksPropertyValue })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);

        var references = valueEditor.GetReferences(content.GetValue("blocks")).ToArray();
        Assert.That(references, Has.Length.EqualTo(1));
        var reference = references.First();
        Assert.That(reference.RelationTypeAlias, Is.EqualTo(Constants.Conventions.RelationTypes.RelatedDocumentAlias));
        Assert.That(reference.Udi, Is.EqualTo(textPage.GetUdi()));
    }

    [Test]
    public async Task Can_Track_Tags()
    {
        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        var contentElementKey = Guid.NewGuid();
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = contentElementKey }
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new ()
                        {
                            Alias = "tags",
                            // this is a little skewed, but the tags editor expects a serialized array of strings
                            Value = JsonSerializer.Serialize(new[] { "Tag One", "Tag Two", "Tag Three" })
                        }
                    ]
                }
            ]
        };
        var blocksPropertyValue = JsonSerializer.Serialize(blockListValue);

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = blocksPropertyValue })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);

        var tags = valueEditor.GetTags(content.GetValue("blocks"), null, null).ToArray();
        Assert.That(tags, Has.Length.EqualTo(3));
        Assert.That(tags.Single(tag => tag.Text == "Tag One" && tag.LanguageId == null), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag Two" && tag.LanguageId == null), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag Three" && tag.LanguageId == null), Is.Not.Null);
    }

    [Test]
    public async Task Can_Track_Tags_For_Block_Level_Variance()
    {
        var result = await LanguageService.CreateAsync(
            new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        var daDkId = result.Result.Id;

        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        elementType.Variations = ContentVariation.Culture;
        elementType.PropertyTypes.First(p => p.Alias == "tags").Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);
        blockListContentType.Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(blockListContentType, Constants.Security.SuperUserKey);

        var contentElementKey = Guid.NewGuid();
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = contentElementKey }
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new ()
                        {
                            Alias = "tags",
                            // this is a little skewed, but the tags editor expects a serialized array of strings
                            Value = JsonSerializer.Serialize(new[] { "Tag One EN", "Tag Two EN", "Tag Three EN" }),
                            Culture = "en-US"
                        },
                        new ()
                        {
                            Alias = "tags",
                            // this is a little skewed, but the tags editor expects a serialized array of strings
                            Value = JsonSerializer.Serialize(new[] { "Tag One DA", "Tag Two DA", "Tag Three DA" }),
                            Culture = "da-DK"
                        }
                    ]
                }
            ]
        };
        var blocksPropertyValue = JsonSerializer.Serialize(blockListValue);

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithCultureName("en-US", "My Blocks EN")
            .WithCultureName("da-DK", "My Blocks DA")
            .WithPropertyValues(new { blocks = blocksPropertyValue })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);

        var tags = valueEditor.GetTags(content.GetValue("blocks"), null, null).ToArray();
        Assert.That(tags, Has.Length.EqualTo(6));
        Assert.That(tags.Single(tag => tag.Text == "Tag One EN" && tag.LanguageId == 1), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag Two EN" && tag.LanguageId == 1), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag Three EN" && tag.LanguageId == 1), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag One DA" && tag.LanguageId == daDkId), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag Two DA" && tag.LanguageId == daDkId), Is.Not.Null);
        Assert.That(tags.Single(tag => tag.Text == "Tag Three DA" && tag.LanguageId == daDkId), Is.Not.Null);
    }

    [Test]
    public async Task Can_Handle_Culture_Variance_Addition()
    {
        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        var contentElementKey = Guid.NewGuid();
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = contentElementKey }
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new ()
                        {
                            Alias = "singleLineText",
                            Value = "The single line text"
                        }
                    ]
                }
            ],
            Expose =
            [
                new (contentElementKey, null)
            ]
        };
        var blocksPropertyValue = JsonSerializer.Serialize(blockListValue);

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = blocksPropertyValue })
            .Build();
        ContentService.Save(content);

        elementType.Variations = ContentVariation.Culture;
        elementType.PropertyTypes.First(pt => pt.Alias == "singleLineText").Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var valueEditor = await GetValueEditor(blockListContentType);
        var toEditorValue = valueEditor.ToEditor(content.Properties["blocks"]!) as BlockListValue;
        Assert.That(toEditorValue, Is.Not.Null);
        Assert.That(toEditorValue.ContentData, Has.Count.EqualTo(1));

        var properties = toEditorValue.ContentData.First().Values;
        Assert.That(properties, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            var property = properties.First();
            Assert.That(property.Alias, Is.EqualTo("singleLineText"));
            Assert.That(property.Value, Is.EqualTo("The single line text"));
            Assert.That(property.Culture, Is.EqualTo("en-US"));
        });

        Assert.That(toEditorValue.Expose, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            var itemVariation = toEditorValue.Expose[0];
            Assert.That(itemVariation.ContentKey, Is.EqualTo(contentElementKey));
            Assert.That(itemVariation.Culture, Is.EqualTo("en-US"));
        });
    }

    [Test]
    public async Task Can_Handle_Culture_Variance_Removal()
    {
        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        elementType.Variations = ContentVariation.Culture;
        elementType.PropertyTypes.First(pt => pt.Alias == "singleLineText").Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        var contentElementKey = Guid.NewGuid();
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = contentElementKey }
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new ()
                        {
                            Alias = "singleLineText",
                            Value = "The single line text",
                            Culture = "en-US"
                        }
                    ]
                }
            ],
            Expose =
            [
                new (contentElementKey, "en-US")
            ]
        };
        var blocksPropertyValue = JsonSerializer.Serialize(blockListValue);

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = blocksPropertyValue })
            .Build();
        ContentService.Save(content);

        elementType.PropertyTypes.First(pt => pt.Alias == "singleLineText").Variations = ContentVariation.Nothing;
        elementType.Variations = ContentVariation.Nothing;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var valueEditor = await GetValueEditor(blockListContentType);
        var toEditorValue = valueEditor.ToEditor(content.Properties["blocks"]!) as BlockListValue;
        Assert.That(toEditorValue, Is.Not.Null);
        Assert.That(toEditorValue.ContentData, Has.Count.EqualTo(1));

        var properties = toEditorValue.ContentData.First().Values;
        Assert.That(properties, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            var property = properties.First();
            Assert.That(property.Alias, Is.EqualTo("singleLineText"));
            Assert.That(property.Value, Is.EqualTo("The single line text"));
            Assert.That(property.Culture, Is.EqualTo(null));
        });

        Assert.That(toEditorValue.Expose, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            var itemVariation = toEditorValue.Expose[0];
            Assert.That(itemVariation.ContentKey, Is.EqualTo(contentElementKey));
            Assert.That(itemVariation.Culture, Is.EqualTo(null));
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Handle_Missing_Layout_Keys(bool useLayoutKey)
    {
        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        var contentElementKey = Guid.NewGuid();
        var layoutKey = Guid.NewGuid();
        var layoutItem = useLayoutKey
            ? new BlockListLayoutItem { Key = layoutKey, ContentKey = contentElementKey }
            : new BlockListLayoutItem { ContentKey = contentElementKey };
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList, [layoutItem]
                },
            },
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values = [],
                }
            ],
            Expose = [new(contentElementKey, null)],
        };
        var blocksPropertyValue = JsonSerializer.Serialize(blockListValue);

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = blocksPropertyValue })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);
        var toEditorValue = valueEditor.ToEditor(content.Properties["blocks"]!) as BlockListValue;
        Assert.That(toEditorValue, Is.Not.Null);

        var blockListLayoutItems = toEditorValue!.GetLayouts().ToArray();
        Assert.That(blockListLayoutItems, Is.Not.Null);
        Assert.That(blockListLayoutItems, Has.Length.EqualTo(1));
        Assert.That(blockListLayoutItems.First().Key, Is.EqualTo(useLayoutKey ? layoutKey : contentElementKey));
    }

    [Test]
    public async Task Can_Read_Value_Stored_By_The_Single_Block_Editor()
    {
        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        // e.g. a value saved while the data type used the single block editor, before being switched to the block list
        var contentElementKey = Guid.NewGuid();
        var singleBlockValue = new SingleBlockValue(new SingleBlockLayoutItem { ContentKey = contentElementKey })
        {
            ContentData =
            [
                new()
                {
                    Key = contentElementKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new()
                        {
                            Alias = "singleLineText",
                            Value = "The single line text",
                        },
                    ],
                }
            ],
            Expose =
            [
                new(contentElementKey, null),
            ],
        };

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = JsonSerializer.Serialize(singleBlockValue) })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);
        var toEditorValue = valueEditor.ToEditor(content.Properties["blocks"]!) as BlockListValue;
        Assert.That(toEditorValue, Is.Not.Null);

        var layoutItems = toEditorValue.GetLayouts()?.ToArray();
        Assert.That(layoutItems, Is.Not.Null);
        Assert.That(layoutItems.Length, Is.EqualTo(1));
        Assert.That(layoutItems[0].ContentKey, Is.EqualTo(contentElementKey));

        Assert.That(toEditorValue.ContentData.Count, Is.EqualTo(1));
        var property = toEditorValue.ContentData.First().Values.Single();
        Assert.Multiple(() =>
        {
            Assert.That(property.Alias, Is.EqualTo("singleLineText"));
            Assert.That(property.Value, Is.EqualTo("The single line text"));
        });

        // saving the value back stores it in the block list format
        var savedValue = valueEditor.FromEditor(new ContentPropertyData(JsonSerializer.Serialize(toEditorValue), null), null) as string;
        Assert.That(savedValue, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(savedValue, Does.Contain($"\"{Constants.PropertyEditors.Aliases.BlockList}\""));
            Assert.That(savedValue, Does.Not.Contain($"\"{Constants.PropertyEditors.Aliases.SingleBlock}\""));
        });
    }

    [Test]
    public async Task ToEditor_Orders_Block_Values_And_Expose_Deterministically()
    {
        var elementType = ContentTypeBuilder.CreateAllTypesContentType("myElementType", "My Element Type");
        elementType.IsElement = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(elementType);

        // keys and aliases are stored in reverse of their ordinal order
        var firstContentKey = new Guid("00000000-0000-0000-0000-000000000002");
        var secondContentKey = new Guid("00000000-0000-0000-0000-000000000001");
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = firstContentKey },
                        new BlockListLayoutItem { ContentKey = secondContentKey },
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = firstContentKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values =
                    [
                        new() { Alias = "singleLineText", Value = "The single line text" },
                        new() { Alias = "multilineText", Value = "The multiline text" },
                    ]
                },
                new()
                {
                    Key = secondContentKey,
                    ContentTypeAlias = elementType.Alias,
                    ContentTypeKey = elementType.Key,
                    Values = [new() { Alias = "singleLineText", Value = "The other single line text" }]
                }
            ],
            Expose =
            [
                new(firstContentKey, null),
                new(secondContentKey, null),
            ]
        };

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Blocks")
            .WithPropertyValues(new { blocks = JsonSerializer.Serialize(blockListValue) })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);
        var toEditorValue = valueEditor.ToEditor(content.Properties["blocks"]!) as BlockListValue;
        Assert.That(toEditorValue, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                toEditorValue.ContentData.First(c => c.Key == firstContentKey).Values.Select(v => v.Alias),
                Is.EqualTo(new[] { "multilineText", "singleLineText" }).AsCollection);
            Assert.That(
                toEditorValue.Expose.Select(e => e.ContentKey),
                Is.EqualTo(new[] { secondContentKey, firstContentKey }).AsCollection);
            Assert.That(
                toEditorValue.ContentData.Select(c => c.Key),
                Is.EqualTo(new[] { firstContentKey, secondContentKey }).AsCollection,
                "Block order is defined by the layout and must not be changed.");
        });
    }

    [Test]
    public async Task ToEditor_Orders_Nested_Block_Values_And_Expose_Deterministically()
    {
        var nestedElementType = ContentTypeBuilder.CreateAllTypesContentType("myNestedElementType", "My Nested Element Type");
        nestedElementType.IsElement = true;
        await ContentTypeService.CreateAsync(nestedElementType, Constants.Security.SuperUserKey);
        var nestedBlockListDataType = await CreateBlockListDataType(nestedElementType);

        var rootElementType = new ContentTypeBuilder()
            .WithAlias("myRootElementType")
            .WithName("My Root Element Type")
            .WithIsElement(true)
            .AddPropertyType()
                .WithAlias("title")
                .WithName("Title")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .Done()
            .AddPropertyType()
                .WithAlias("nestedBlocks")
                .WithName("Nested blocks")
                .WithDataTypeId(nestedBlockListDataType.Id)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.BlockList)
                .WithValueStorageType(ValueStorageType.Ntext)
                .Done()
            .Build();
        await ContentTypeService.CreateAsync(rootElementType, Constants.Security.SuperUserKey);

        var blockListContentType = await CreateBlockListContentType(rootElementType);

        // keys and aliases are stored in reverse of their ordinal order, at both levels
        var firstNestedContentKey = new Guid("00000000-0000-0000-0000-000000000002");
        var secondNestedContentKey = new Guid("00000000-0000-0000-0000-000000000001");
        var nestedBlockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[]
                    {
                        new BlockListLayoutItem { ContentKey = firstNestedContentKey },
                        new BlockListLayoutItem { ContentKey = secondNestedContentKey },
                    }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = firstNestedContentKey,
                    ContentTypeAlias = nestedElementType.Alias,
                    ContentTypeKey = nestedElementType.Key,
                    Values =
                    [
                        new() { Alias = "singleLineText", Value = "The nested single line text" },
                        new() { Alias = "multilineText", Value = "The nested multiline text" },
                    ]
                },
                new()
                {
                    Key = secondNestedContentKey,
                    ContentTypeAlias = nestedElementType.Alias,
                    ContentTypeKey = nestedElementType.Key,
                    Values = [new() { Alias = "singleLineText", Value = "The other nested single line text" }]
                }
            ],
            Expose =
            [
                new(firstNestedContentKey, null),
                new(secondNestedContentKey, null),
            ]
        };

        var rootContentKey = Guid.NewGuid();
        var blockListValue = new BlockListValue
        {
            Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
            {
                {
                    Constants.PropertyEditors.Aliases.BlockList,
                    new IBlockLayoutItem[] { new BlockListLayoutItem { ContentKey = rootContentKey } }
                }
            },
            ContentData =
            [
                new()
                {
                    Key = rootContentKey,
                    ContentTypeAlias = rootElementType.Alias,
                    ContentTypeKey = rootElementType.Key,
                    Values =
                    [
                        new() { Alias = "title", Value = "The root title" },
                        new() { Alias = "nestedBlocks", Value = nestedBlockListValue },
                    ]
                }
            ],
            Expose = [new(rootContentKey, null)]
        };

        var content = new ContentBuilder()
            .WithContentType(blockListContentType)
            .WithName("My Nested Blocks")
            .WithPropertyValues(new { blocks = JsonSerializer.Serialize(blockListValue) })
            .Build();
        ContentService.Save(content);

        var valueEditor = await GetValueEditor(blockListContentType);
        var toEditorValue = valueEditor.ToEditor(content.Properties["blocks"]!) as BlockListValue;
        Assert.That(toEditorValue, Is.Not.Null);

        IList<BlockPropertyValue> rootValues = toEditorValue.ContentData.Single().Values;
        var nestedToEditorValue = rootValues.Single(v => v.Alias == "nestedBlocks").Value as BlockListValue;
        Assert.That(nestedToEditorValue, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(rootValues.Select(v => v.Alias), Is.EqualTo(new[] { "nestedBlocks", "title" }).AsCollection);
            Assert.That(
                nestedToEditorValue.ContentData.First(c => c.Key == firstNestedContentKey).Values.Select(v => v.Alias),
                Is.EqualTo(new[] { "multilineText", "singleLineText" }).AsCollection);
            Assert.That(
                nestedToEditorValue.Expose.Select(e => e.ContentKey),
                Is.EqualTo(new[] { secondNestedContentKey, firstNestedContentKey }).AsCollection);
            Assert.That(
                nestedToEditorValue.ContentData.Select(c => c.Key),
                Is.EqualTo(new[] { firstNestedContentKey, secondNestedContentKey }).AsCollection,
                "Block order is defined by the layout and must not be changed.");
        });
    }

    private async Task<IContentType> CreateBlockListContentType(IContentType elementType)
    {
        var blockListDataType = await CreateBlockListDataType(elementType);

        var contentType = new ContentTypeBuilder()
            .WithAlias("myPage")
            .WithName("My Page")
            .AddPropertyType()
            .WithAlias("blocks")
            .WithName("Blocks")
            .WithDataTypeId(blockListDataType.Id)
            .Done()
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        // re-fetch to wire up all key bindings (particularly to the datatype)
        return await ContentTypeService.GetAsync(contentType.Key);
    }

    private async Task<IDataType> CreateBlockListDataType(IContentType elementType)
    {
        var blockListDataType = new DataType(PropertyEditorCollection[Constants.PropertyEditors.Aliases.BlockList], ConfigurationEditorJsonSerializer)
        {
            ConfigurationData = new Dictionary<string, object>
            {
                {
                    "blocks",
                    new BlockListConfiguration.BlockConfiguration[]
                    {
                        new() { ContentElementTypeKey = elementType.Key }
                    }
                }
            },
            Name = $"My Block List ({elementType.Alias})",
            DatabaseType = ValueStorageType.Ntext,
            ParentId = Constants.System.Root,
            CreateDate = DateTime.UtcNow
        };

        await DataTypeService.CreateAsync(blockListDataType, Constants.Security.SuperUserKey);
        return blockListDataType;
    }

    private async Task<BlockListPropertyEditorBase.BlockListEditorPropertyValueEditor> GetValueEditor(IContentType contentType)
    {
        var dataType = await DataTypeService.GetAsync(contentType.PropertyTypes.First(propertyType => propertyType.Alias == "blocks").DataTypeKey);
        Assert.That(dataType?.Editor, Is.Not.Null);
        var valueEditor = dataType.Editor.GetValueEditor() as BlockListPropertyEditorBase.BlockListEditorPropertyValueEditor;
        Assert.That(valueEditor, Is.Not.Null);

        return valueEditor;
    }
}
