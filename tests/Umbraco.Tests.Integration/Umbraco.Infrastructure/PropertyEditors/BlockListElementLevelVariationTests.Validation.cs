using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

internal partial class BlockListElementLevelVariationTests
{
    private IContentValidationService ContentValidationService => GetRequiredService<IContentValidationService>();

    /// <summary>
    /// Tests whether validating for all cultures includes the culture variant block values held in a non-default
    /// segment of a culture invariant block property.
    /// </summary>
    [TestCase("Valid value in Danish", true)]
    [TestCase("Invalid value in Danish", false)]
    public async Task Validates_Culture_Variant_Block_Values_In_Non_Default_Segments_For_All_Cultures(string segmentValueInDanish, bool expectedValid)
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.CultureAndSegment, blockListDataType, ContentVariation.Segment);

        var content = CreateContent(
            contentType,
            elementType,
            [BlockPropertyForSegment(null, "Valid value in Danish"), BlockPropertyForSegment("s1", segmentValueInDanish)],
            false);

        var isValid = GetRequiredService<IPropertyValidationService>().IsPropertyDataValid(content, out IProperty[] invalidProperties, CultureImpact.All);

        Assert.That(isValid, Is.EqualTo(expectedValid));
        Assert.That(invalidProperties.Length, Is.EqualTo(expectedValid ? 0 : 1));

        BlockProperty BlockPropertyForSegment(string? segment, string valueInDanish)
        {
            return new BlockProperty(BlockValues(), BlockValues(), null, segment);

            List<BlockPropertyValue> BlockValues() =>
            [
                new() { Alias = "invariantText", Value = "Valid invariant value" },
                new() { Alias = "variantText", Value = "Valid value in English", Culture = "en-US" },
                new() { Alias = "variantText", Value = valueInDanish, Culture = "da-DK" },
            ];
        }
    }

    [Test]
    public async Task Can_Validate_Invalid_Properties()
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Invalid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Invalid content value in Danish", Culture = "da-DK" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Invalid settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Valid settings value in Danish", Culture = "da-DK" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(3));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[2].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[1].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Invalid_Properties_Nested_Blocks()
    {
        var (rootElementType, nestedElementType) = await CreateElementTypeWithValidationAndNestedBlocksAsync();
        var rootBlockListDataType = await CreateBlockListDataType(rootElementType);
        var contentType = await CreateContentType(ContentVariation.Culture, rootBlockListDataType);

        var blockListValue = BlockListPropertyValue(
            rootElementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new()
                    {
                        Alias = "nestedBlocks",
                        Value = BlockListPropertyValue(
                            nestedElementType,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            new BlockProperty(
                                new List<BlockPropertyValue>
                                {
                                    new() { Alias = "invariantText", Value = "Invalid nested invariant content value" },
                                    new() { Alias = "variantText", Value = "Valid nested content value in English", Culture = "en-US" },
                                    new() { Alias = "variantText", Value = "Invalid nested content value in Danish", Culture = "da-DK" },
                                },
                                new List<BlockPropertyValue>
                                {
                                    new() { Alias = "invariantText", Value = "Valid nested invariant settings value" },
                                    new() { Alias = "variantText", Value = "Invalid nested settings value in English", Culture = "en-US" },
                                    new() { Alias = "variantText", Value = "Valid nested settings value in Danish", Culture = "da-DK" },
                                },
                                null,
                                null))
                    },
                    new() { Alias = "invariantText", Value = "Invalid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Invalid content value in Danish", Culture = "da-DK" },
                },
                new List<BlockPropertyValue>
                {
                    new()
                    {
                        Alias = "nestedBlocks",
                        Value = BlockListPropertyValue(
                            nestedElementType,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            new BlockProperty(
                                new List<BlockPropertyValue>
                                {
                                    new() { Alias = "invariantText", Value = "Valid nested invariant content value" },
                                    new() { Alias = "variantText", Value = "Invalid nested content value in English", Culture = "en-US" },
                                    new() { Alias = "variantText", Value = "Valid nested content value in Danish", Culture = "da-DK" },
                                },
                                new List<BlockPropertyValue>
                                {
                                    new() { Alias = "invariantText", Value = "Invalid nested invariant settings value" },
                                    new() { Alias = "variantText", Value = "Valid nested settings value in English", Culture = "en-US" },
                                    new() { Alias = "variantText", Value = "Invalid nested settings value in Danish", Culture = "da-DK" },
                                },
                                null,
                                null))
                    },
                    new() { Alias = "invariantText", Value = "Valid invariant content value" },
                    new() { Alias = "variantText", Value = "Invalid content value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Valid content value in Danish", Culture = "da-DK" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(9));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);

            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value.contentData[0].values[0].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value.contentData[0].values[2].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value.settingsData[0].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[3].value"), Is.Not.Null);

            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value.contentData[0].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value.settingsData[0].values[0].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value.settingsData[0].values[2].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[2].value"), Is.Not.Null);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Validate_Invalid_Properties_Specific_Culture_Only(bool includeInvariantValues)
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Invalid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Invalid content value in Danish", Culture = "da-DK" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Invalid settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Valid settings value in Danish", Culture = "da-DK" },
                },
                null,
                null));

        var contentCreateModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            Variants =
            [
                new VariantModel { Name = "Name en-US", Culture = "en-US" },
                new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            ],
        };

        // Validate en-US (conditionally including invariant).
        var result = await ContentValidationService.ValidatePropertiesAsync(
            contentCreateModel,
            contentType,
            ["en-US"],
            validateCultureInvariantProperties: includeInvariantValues);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(includeInvariantValues ? 2 : 1));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);

            // The "Invalid settings value in English" should be flagged for en-US.
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[1].value"), Is.Not.Null);
            if (includeInvariantValues)
            {
                // The "Invalid invariant content value" should also be flagged when including invariant values.
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value"), Is.Not.Null);
            }
        });

        // Validate da-DK (conditionally including invariant).
        result = await ContentValidationService.ValidatePropertiesAsync(
            contentCreateModel,
            contentType,
            ["da-DK"],
            validateCultureInvariantProperties: includeInvariantValues);

        errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(includeInvariantValues ? 2 : 1));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);

            // The "Invalid content value in Danish" should be flagged for da-DK.
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[2].value"), Is.Not.Null);
            if (includeInvariantValues)
            {
                // The "Invalid invariant content value" should also be flagged when including invariant values.
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value"), Is.Not.Null);
            }
        });
    }

    [Test]
    public async Task Can_Validate_Invalid_Properties_With_Wildcard_Culture()
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Invalid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Invalid content value in Danish", Culture = "da-DK" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Invalid settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Valid settings value in Danish", Culture = "da-DK" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType,
            ["*"]);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(3));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[2].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[1].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Missing_Properties()
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "invariantText" (invariant) and "variantText" (in Danish)
                    new() { Alias = "variantText", Value = "Valid content value in English", Culture = "en-US" },
                },
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "variantText" (in English)
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Valid settings value in Danish", Culture = "da-DK" },
                },
                null,
                null));

        // make sure all blocks are exposed
        blockListValue.Expose =
        [
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = "en-US" },
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = "da-DK" },
        ];

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(3));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[?(@.alias == 'invariantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[?(@.alias == 'variantText' && @.culture == 'en-US' && @.segment == null)].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Missing_Properties_Nested_Blocks_Specific_Culture_Only_With_AllowEditInvariantFromNonDefault()
        => await Can_Validate_Missing_Properties_Nested_Blocks_Specific_Culture_Only(true);

    [Test]
    public async Task Can_Validate_Missing_Properties_Nested_Blocks_Specific_Culture_Only_Without_AllowEditInvariantFromNonDefault()
        => await Can_Validate_Missing_Properties_Nested_Blocks_Specific_Culture_Only(false);

    private async Task Can_Validate_Missing_Properties_Nested_Blocks_Specific_Culture_Only(bool expectedInvariantValidationErrors)
    {
        var (rootElementType, nestedElementType) = await CreateElementTypeWithValidationAndNestedBlocksAsync();
        var rootBlockListDataType = await CreateBlockListDataType(rootElementType);
        var contentType = await CreateContentType(ContentVariation.Culture, rootBlockListDataType);

        var nestedContentBlocks = BlockListPropertyValue(
            nestedElementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "invariantText" (invariant) and "variantText" (in Danish)
                    new() { Alias = "variantText", Value = "Valid nested content value in English", Culture = "en-US" },
                },
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "variantText" (in English)
                    new() { Alias = "invariantText", Value = "Valid nested invariant settings value" },
                    new() { Alias = "variantText", Value = "Valid nested settings value in Danish", Culture = "da-DK" },
                },
                null,
                null));

        var nestedSettingsBlocks = BlockListPropertyValue(
            nestedElementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "variantText" (in English)
                    new() { Alias = "invariantText", Value = "Valid nested invariant content value" },
                    new() { Alias = "variantText", Value = "Valid nested content value in Danish", Culture = "da-DK" },
                },
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "invariantText" (invariant) and "variantText" (in Danish)
                    new() { Alias = "variantText", Value = "Valid nested settings value in English", Culture = "en-US" },
                },
                null,
                null));

        // make sure all nested blocks are exposed
        nestedContentBlocks.Expose =
        [
            new() { ContentKey = nestedContentBlocks.ContentData[0].Key, Culture = "en-US" },
            new() { ContentKey = nestedContentBlocks.ContentData[0].Key, Culture = "da-DK" },
        ];
        nestedSettingsBlocks.Expose =
        [
            new() { ContentKey = nestedSettingsBlocks.ContentData[0].Key, Culture = "en-US" },
            new() { ContentKey = nestedSettingsBlocks.ContentData[0].Key, Culture = "da-DK" },
        ];

        var blockListValue = BlockListPropertyValue(
            rootElementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new()
                    {
                        Alias = "nestedBlocks",
                        Value = nestedContentBlocks
                    },
                    // missing the mandatory "variantText" (in both English and Danish)
                    new() { Alias = "invariantText", Value = "Valid root invariant content value" }
                },
                new List<BlockPropertyValue>
                {
                    new()
                    {
                        Alias = "nestedBlocks",
                        Value = nestedSettingsBlocks
                    },
                    // missing the mandatory "invariantText"
                    new() { Alias = "variantText", Value = "Valid root settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "Valid root settings value in Danish", Culture = "da-DK" }
                },
                null,
                null));

        // make sure all root blocks are exposed
        blockListValue.Expose =
        [
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = "en-US" },
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = "da-DK" },
        ];

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType,
            culturesToValidate: ["da-DK"],
            validateCultureInvariantProperties: expectedInvariantValidationErrors);

        var errors = result.ValidationErrors.ToArray();

        // NOTE: since the default culture is not being validated, we expect different results depending
        //       on the AllowEditInvariantFromNonDefault configuration

        if (expectedInvariantValidationErrors)
        {
            Assert.Multiple(() =>
            {
                Assert.That(errors.Length, Is.EqualTo(6));
                Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);

                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value.contentData[0].values[?(@.alias == 'invariantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value.contentData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);

                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value.settingsData[0].values[?(@.alias == 'invariantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value.settingsData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[?(@.alias == 'invariantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.That(errors.Length, Is.EqualTo(3));
                Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);

                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value.contentData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);
                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);

                Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value.settingsData[0].values[?(@.alias == 'variantText' && @.culture == 'da-DK' && @.segment == null)].value"), Is.Not.Null);
            });
        }
    }

    [Test]
    public async Task Does_Not_Validate_Unexposed_Blocks()
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value in English", Culture = "en-US" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Valid settings value in English", Culture = "en-US" },
                },
                null,
                null));

        // only expose the block in English
        blockListValue.Expose =
        [
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = "en-US" },
        ];

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType,
            ["da-DK"]);

        Assert.That(result.ValidationErrors, Is.Empty);
    }

    [Test]
    public async Task Can_Validate_Invalid_Properties_Of_Exposed_Block_After_Unexposed_Block()
    {
        var elementType = await CreateElementTypeWithValidationAsync();
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);

        // the first block is exposed in Danish only and the second in English only, so validating English
        // must report the second block's errors at its position in the unfiltered contentData and settingsData
        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "Valid invariant content value" },
                            new() { Alias = "variantText", Value = "Valid content value in Danish", Culture = "da-DK" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                            new() { Alias = "variantText", Value = "Valid settings value in Danish", Culture = "da-DK" },
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "Valid invariant content value" },
                            new() { Alias = "variantText", Value = "Invalid content value in English", Culture = "en-US" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                            new() { Alias = "variantText", Value = "Invalid settings value in English", Culture = "en-US" },
                        },
                        null,
                        null)),
            ]);

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType,
            ["en-US"]);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(2));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[1].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[1].values[1].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Properties_Variant_Blocks()
    {
        var elementType = await CreateElementTypeWithValidationAsync(ContentVariation.Nothing);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType, ContentVariation.Culture);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    // blocks property values use null culture for culture variant block editor properties
                    new() { Alias = "invariantText", Value = "Valid invariantText content value", Culture = null },
                    new() { Alias = "variantText", Value = "Invalid variantText content value", Culture = null },
                },
                new List<BlockPropertyValue>
                {
                    // blocks property values use null culture for culture variant block editor properties
                    new() { Alias = "invariantText", Value = "Invalid invariantText settings value", Culture = null },
                    new() { Alias = "variantText", Value = "Valid variantText settings value", Culture = null },
                },
                "en-US",
                null));

        // make sure all blocks are exposed as they would be for culture variant properties
        blockListValue.Expose =
        [
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = null }
        ];

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue), Culture = "en-US" }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(2));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == "en-US" && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[0].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Missing_Properties_Variant_Blocks()
    {
        var elementType = await CreateElementTypeWithValidationAsync(ContentVariation.Nothing);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType, ContentVariation.Culture);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "invariantText"
                    new() { Alias = "variantText", Value = "Valid variantText content value", Culture = null },
                },
                new List<BlockPropertyValue>
                {
                    // missing the mandatory "variantText" (which, to add to the confusion, is invariant at block level in this test case)
                    new() { Alias = "invariantText", Value = "Valid invariantText settings value", Culture = null },
                },
                "en-US",
                null));

        // make sure all blocks are exposed as they would be for culture variant properties
        blockListValue.Expose =
        [
            new() { ContentKey = blockListValue.ContentData[0].Key, Culture = null }
        ];

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" }
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue), Culture = "en-US" }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(2));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == "en-US" && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[?(@.alias == 'invariantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[?(@.alias == 'variantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Does_Not_Validate_Invariant_Block_Values_For_Segments_Of_Another_Culture()
    {
        var elementType = await CreateSegmentLeakElementType();
        var blockListDataType = await CreateBlockListDataType(elementType);

        // the "blocks" property varies by culture, so validation runs with a concrete context culture
        var contentType = await CreateContentType(ContentVariation.CultureAndSegment, blockListDataType, ContentVariation.Culture);

        var contentKey = Guid.NewGuid();
        var blockListValue = BlockListPropertyValue(
            elementType,
            contentKey,
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    // the mandatory, culture invariant + segment variant property only has a default segment value
                    new() { Alias = "segmentText", Value = "Content value, default segment", Culture = null, Segment = null },

                    // segment "s1" exists *only* on a da-DK value of a culture + segment variant property
                    new() { Alias = "cultureSegmentText", Value = "Content value, da-DK/s1", Culture = "da-DK", Segment = "s1" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "segmentText", Value = "Settings value, default segment", Culture = null, Segment = null },
                },
                null,
                null));

        // expose the block for both cultures, so exposure cannot be the reason for a skipped/added validation
        blockListValue.Expose =
        [
            new() { ContentKey = contentKey, Culture = "en-US" },
            new() { ContentKey = contentKey, Culture = "da-DK" },
        ];

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name en-US", Culture = "en-US" },
                    new VariantModel { Name = "Name da-DK", Culture = "da-DK" },
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue), Culture = "en-US" },
                ],
            },
            contentType,
            ["en-US"]);

        var errors = result.ValidationErrors.ToArray();

        // "segmentText" is culture invariant and has a value for the default segment. Segment "s1" is only
        // populated for a da-DK value, so there is no "s1" override of the invariant values to validate.
        Assert.That(
            errors,
            Is.Empty,
            "Expected no validation errors, got: "
            + string.Join(", ", errors.Select(error => $"[culture={error.Culture ?? "null"}, segment={error.Segment ?? "null"}, path={error.JsonPath}]")));
    }

    private async Task<IContentType> CreateSegmentLeakElementType()
    {
        var elementType = new ContentTypeBuilder()
            .WithAlias("segmentLeakElementType")
            .WithName("Segment Leak Element Type")
            .WithIsElement(true)
            .WithAllowedInLibrary(true)
            .WithContentVariation(ContentVariation.CultureAndSegment)
            .AddPropertyType()
                .WithAlias("segmentText")
                .WithName("Segment text")
                .WithMandatory(true)
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.Segment)
                .Done()
            .AddPropertyType()
                .WithAlias("cultureSegmentText")
                .WithName("Culture and segment text")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.CultureAndSegment)
                .Done()
            .Build();

        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);
        return elementType;
    }

    [Test]
    public async Task Can_Validate_Invalid_Segment_Variant_Properties()
    {
        var elementType = await CreateElementTypeWithValidationAsync(ContentVariation.Segment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Segment, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Invalid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value for default", Segment = null },
                    new() { Alias = "variantText", Value = "Invalid content value for seg1", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Valid content value for seg2", Segment = "seg2" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Invalid settings value for default", Segment = null },
                    new() { Alias = "variantText", Value = "Valid settings value for seg1", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Invalid settings value for seg2", Segment = "seg2" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name", Culture = null },
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(4));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[2].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[3].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Invalid_Culture_And_Segment_Variant_Properties()
    {
        var elementType = await CreateElementTypeWithValidationAsync(ContentVariation.CultureAndSegment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.CultureAndSegment, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Invalid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value for default, en-US", Culture = "en-US", Segment = null },
                    new() { Alias = "variantText", Value = "Invalid content value for seg1, en-US", Culture = "en-US", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Valid content value for seg2, en-US", Culture = "en-US", Segment = "seg2" },
                    new() { Alias = "variantText", Value = "Invalid content value for default, da-DK", Culture = "da-DK", Segment = null },
                    new() { Alias = "variantText", Value = "Valid content value for seg1, da-DK", Culture = "da-DK", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "inValid content value for seg2, da-DK", Culture = "da-DK", Segment = "seg2" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Invalid settings value for default, en-US", Culture = "en-US", Segment = null },
                    new() { Alias = "variantText", Value = "Valid settings value for seg1, en-US", Culture = "en-US", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Invalid settings value for seg2, en-US", Culture = "en-US", Segment = "seg2" },
                    new() { Alias = "variantText", Value = "Valid settings value for default, da-DK", Culture = "da-DK", Segment = null },
                    new() { Alias = "variantText", Value = "Invalid settings value for seg1, da-DK", Culture = "da-DK", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Valid settings value for seg2, da-DK", Culture = "da-DK", Segment = "seg2" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name", Culture = "en-US" },
                    new VariantModel { Name = "Name", Culture = "da-DK" },
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(errors.Length, Is.EqualTo(7));
            Assert.That(errors.All(error => error.Alias == "blocks" && error.Culture == null && error.Segment == null), Is.True);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[0].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[2].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[4].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[6].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[1].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[3].value"), Is.Not.Null);
            Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[5].value"), Is.Not.Null);
        });
    }

    [Test]
    public async Task Can_Validate_Missing_Default_Segment_Values_For_Segment_Variant_Properties()
    {
        var elementType = await CreateElementTypeWithValidationAsync(ContentVariation.Segment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Segment, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant content value" },

                    // no default segment value for "variantText"
                    new() { Alias = "variantText", Value = "Valid content value for seg1", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Valid content value for seg2", Segment = "seg2" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },

                    // no default segment value for "variantText"
                    new() { Alias = "variantText", Value = "Valid settings value for seg1", Segment = "seg1" },
                    new() { Alias = "variantText", Value = "Valid settings value for seg2", Segment = "seg2" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name", Culture = null },
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        var errors = result.ValidationErrors.ToArray();
        Assert.That(errors.Length, Is.EqualTo(2));
        Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".contentData[0].values[?(@.alias == 'variantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
        Assert.That(errors.FirstOrDefault(error => error.JsonPath == ".settingsData[0].values[?(@.alias == 'variantText' && @.culture == null && @.segment == null)].value"), Is.Not.Null);
    }

    [Test]
    public async Task Does_Not_Flag_Missing_Segment_Values_For_Segment_Variant_Properties()
    {
        var elementType = await CreateElementTypeWithValidationAsync(ContentVariation.Segment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Segment, blockListDataType);
        var blockListValue = BlockListPropertyValue(
            elementType,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant content value" },
                    new() { Alias = "variantText", Value = "Valid content value for default", Segment = null },
                    new() { Alias = "variantText", Value = "Valid content value for seg1", Segment = "seg1" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "Valid invariant settings value" },
                    new() { Alias = "variantText", Value = "Valid settings value for default", Segment = null },
                    new() { Alias = "variantText", Value = "Valid settings value for seg2", Segment = "seg2" },
                },
                null,
                null));

        var result = await ContentValidationService.ValidatePropertiesAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants =
                [
                    new VariantModel { Name = "Name", Culture = null },
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
                ]
            },
            contentType);

        Assert.That(result.ValidationErrors, Is.Empty);
    }
}
