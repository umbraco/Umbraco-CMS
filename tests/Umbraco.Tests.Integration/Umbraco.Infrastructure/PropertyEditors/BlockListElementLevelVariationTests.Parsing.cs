using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

internal partial class BlockListElementLevelVariationTests
{
    [TestCase("en-US", "The culture variant content value in English", "The culture variant settings value in English")]
    [TestCase("da-DK", "The culture variant content value in Danish", "The culture variant settings value in Danish")]
    public async Task Can_Parse_Element_Level_Culture_Variations(string culture, string expectedVariantContentValue, string expectedVariantSettingsValue)
    {
        var publishedContent = await CreatePublishedContent(
            ContentVariation.Culture,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "The culture variant content value in English", Culture = "en-US" },
                new() { Alias = "variantText", Value = "The culture variant content value in Danish", Culture = "da-DK" },
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "The culture variant settings value in English", Culture = "en-US" },
                new() { Alias = "variantText", Value = "The culture variant settings value in Danish", Culture = "da-DK" },
            });

        SetVariationContext(culture, null);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant content value"));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo(expectedVariantContentValue));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant settings value"));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo(expectedVariantSettingsValue));
        });
    }

    [TestCase("segment1", "The segment variant content value for Segment1", "The segment variant settings value for Segment1")]
    [TestCase("segment2", "The segment variant content value for Segment2", "The segment variant settings value for Segment2")]
    public async Task Can_Parse_Element_Level_Segment_Variations(string segment, string expectedVariantContentValue, string expectedVariantSettingsValue)
    {
        var publishedContent = await CreatePublishedContent(
            ContentVariation.Segment,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "The segment variant content value for Segment1", Segment = "segment1" },
                new() { Alias = "variantText", Value = "The segment variant content value for Segment2", Segment = "segment2" },
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "The segment variant settings value for Segment1", Segment = "segment1" },
                new() { Alias = "variantText", Value = "The segment variant settings value for Segment2", Segment = "segment2" },
            });

        SetVariationContext(null, segment);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant content value"));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo(expectedVariantContentValue));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant settings value"));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo(expectedVariantSettingsValue));
        });
    }

    [TestCase(
        "en-US",
        "segment1",
        "The variant content value in English for Segment1",
        "The variant settings value in English for Segment1")]
    [TestCase(
        "en-US",
        "segment2",
        "The variant content value in English for Segment2",
        "The variant settings value in English for Segment2")]
    [TestCase(
        "da-DK",
        "segment1",
        "The variant content value in Danish for Segment1",
        "The variant settings value in Danish for Segment1")]
    [TestCase(
        "da-DK",
        "segment2",
        "The variant content value in Danish for Segment2",
        "The variant settings value in Danish for Segment2")]
    public async Task Can_Parse_Element_Level_Culture_And_Segment_Variations(
        string culture,
        string segment,
        string expectedVariantContentValue,
        string expectedVariantSettingsValue)
    {
        var publishedContent = await CreatePublishedContent(
            ContentVariation.CultureAndSegment,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "The variant content value in English for Segment1", Culture = "en-US", Segment = "segment1" },
                new() { Alias = "variantText", Value = "The variant content value in English for Segment2", Culture = "en-US", Segment = "segment2" },
                new() { Alias = "variantText", Value = "The variant content value in Danish for Segment1", Culture = "da-DK", Segment = "segment1" },
                new() { Alias = "variantText", Value = "The variant content value in Danish for Segment2", Culture = "da-DK", Segment = "segment2" }
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "The variant settings value in English for Segment1", Culture = "en-US", Segment = "segment1" },
                new() { Alias = "variantText", Value = "The variant settings value in English for Segment2", Culture = "en-US", Segment = "segment2" },
                new() { Alias = "variantText", Value = "The variant settings value in Danish for Segment1", Culture = "da-DK", Segment = "segment1" },
                new() { Alias = "variantText", Value = "The variant settings value in Danish for Segment2", Culture = "da-DK", Segment = "segment2" }
            });

        SetVariationContext(culture, segment);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant content value"));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo(expectedVariantContentValue));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant settings value"));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo(expectedVariantSettingsValue));
        });
    }

    [TestCase("en-US")]
    [TestCase("da-DK")]
    public async Task Can_Be_Invariant(string culture)
    {
        var publishedContent = await CreatePublishedContent(
            ContentVariation.Nothing,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "Another invariant content value" }
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "Another invariant settings value" }
            });

        SetVariationContext(culture, null);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant content value"));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo("Another invariant content value"));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant settings value"));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo("Another invariant settings value"));
        });
    }

    [TestCase("en-US", true)]
    [TestCase("da-DK", false)]
    public async Task Can_Become_Variant_After_Publish(string culture, bool expectExposedBlocks)
    {
        var elementType = await CreateElementType(ContentVariation.Nothing);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Nothing, blockListDataType);

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "Another invariant content value" }
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "Another invariant settings value" }
            },
            true);

        // the content and element types are created invariant; now make them culture variant, and enable culture variance on the "variantText" property
        elementType.Variations = ContentVariation.Culture;
        elementType.PropertyTypes.First(pt => pt.Alias == "variantText").Variations = ContentVariation.Culture;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        contentType.Variations = ContentVariation.Culture;
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);

        RefreshContentTypeCache(elementType, contentType);

        var publishedContent = GetPublishedContent(content.Key);

        SetVariationContext(culture, null);

        // the "blocks" property is invariant (at content level), and the block data currently stored is also invariant.
        // however, the content and element types both vary by culture at this point, so the blocks should be parsed
        // accordingly. this means that the block is exposed only in the default culture, and the "variantText" property
        // should perform a fallback to the default language (which is en-US).
        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(expectExposedBlocks ? 1 : 0));

        if (expectExposedBlocks)
        {
            var blockListItem = value.First();
            Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
            Assert.Multiple(() =>
            {
                var invariantProperty = blockListItem.Content.Properties.First();
                Assert.That(invariantProperty.PropertyType.VariesByCulture(), Is.False);
                Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
                Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant content value"));

                var variantProperty = blockListItem.Content.Properties.Last();
                Assert.That(variantProperty.PropertyType.VariesByCulture(), Is.True);
                Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
                Assert.That(variantProperty.GetValue(), Is.EqualTo("Another invariant content value"));
            });

            Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
            Assert.Multiple(() =>
            {
                var invariantProperty = blockListItem.Settings.Properties.First();
                Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
                Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant settings value"));

                var variantProperty = blockListItem.Settings.Properties.Last();
                Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
                Assert.That(variantProperty.GetValue(), Is.EqualTo("Another invariant settings value"));
            });
        }
    }

    [TestCase("en-US", "en-US", ContentVariation.Nothing)]
    [TestCase("en-US", "en-US", ContentVariation.Culture)]
    [TestCase("en-US", "da-DK", ContentVariation.Nothing)]
    [TestCase("en-US", "da-DK", ContentVariation.Culture)]
    [TestCase("da-DK", "en-US", ContentVariation.Nothing)]
    [TestCase("da-DK", "en-US", ContentVariation.Culture)]
    [TestCase("da-DK", "da-DK", ContentVariation.Nothing)]
    [TestCase("da-DK", "da-DK", ContentVariation.Culture)]
    public async Task Can_Become_Invariant_After_Publish(string requestCulture, string defaultCulture, ContentVariation elementVariationAfterPublish)
    {
        var language = await LanguageService.GetAsync(defaultCulture);
        language!.IsDefault = true;
        await LanguageService.UpdateAsync(language, Constants.Security.SuperUserKey);

        var elementType = await CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType);

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "The en-US content value", Culture = "en-US" },
                new() { Alias = "variantText", Value = "The da-DK content value", Culture = "da-DK" },
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "The en-US settings value", Culture = "en-US" },
                new() { Alias = "variantText", Value = "The da-DK settings value", Culture = "da-DK" },
            },
            true);

        // the content and element types are created as variant; now update the element type according to the test case
        elementType.Variations = elementVariationAfterPublish;
        elementType.PropertyTypes.First(pt => pt.Alias == "variantText").Variations = elementVariationAfterPublish;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        // ...and make the content type invariant
        contentType.Variations = ContentVariation.Nothing;
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);

        RefreshContentTypeCache(elementType, contentType);

        var publishedContent = GetPublishedContent(content.Key);

        SetVariationContext(requestCulture, null);

        // the "blocks" property is invariant (at content level), but the block data currently stored is variant because the
        // content type was originally variant. however, as the content type has changed to invariant, we expect no variance
        // in the rendered block output, despite the variance of the element (which may or may not vary by culture, depending
        // on the test case). this means that the "variantText" property should now always output the value set for the
        // default language (which is also depending on the test case).
        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant content value"));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo($"The {defaultCulture} content value"));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo("The invariant settings value"));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue(), Is.EqualTo($"The {defaultCulture} settings value"));
        });
    }

    [TestCase(null, ContentVariation.Nothing, true)]
    [TestCase(null, ContentVariation.Nothing, false)]
    [TestCase(null, ContentVariation.Segment, true)]
    [TestCase(null, ContentVariation.Segment, false)]
    [TestCase("s1", ContentVariation.Nothing, true)]
    [TestCase("s1", ContentVariation.Nothing, false)]
    [TestCase("s1", ContentVariation.Segment, true)]
    [TestCase("s1", ContentVariation.Segment, false)]
    public async Task Can_Become_Segment_Invariant_After_Publish(string? requestSegment, ContentVariation elementVariationAfterPublish, bool defaultFirst)
    {
        var elementType = await CreateElementType(ContentVariation.Segment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Segment, blockListDataType);

        var defaultContentValue = new BlockPropertyValue { Alias = "variantText", Value = "The default segment content value", Segment = null };
        var segmentContentValue = new BlockPropertyValue { Alias = "variantText", Value = "The s1 content value", Segment = "s1" };
        var defaultSettingsValue = new BlockPropertyValue { Alias = "variantText", Value = "The default segment settings value", Segment = null };
        var segmentSettingsValue = new BlockPropertyValue { Alias = "variantText", Value = "The s1 settings value", Segment = "s1" };

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                defaultFirst ? defaultContentValue : segmentContentValue,
                defaultFirst ? segmentContentValue : defaultContentValue,
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                defaultFirst ? defaultSettingsValue : segmentSettingsValue,
                defaultFirst ? segmentSettingsValue : defaultSettingsValue,
            },
            true);

        // the "variantText" property type no longer varies by segment, but the stored block data still holds a segment value
        elementType.Variations = elementVariationAfterPublish;
        elementType.PropertyTypes.First(pt => pt.Alias == "variantText").Variations = ContentVariation.Nothing;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        RefreshContentTypeCache(elementType, contentType);

        SetVariationContext(null, requestSegment);
        var publishedContent = GetPublishedContent(content.Key);

        // regardless of the requested segment, a segment invariant property must render the default segment value
        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value.Count, Is.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(blockListItem.Content.Value<string>("invariantText"), Is.EqualTo("The invariant content value"));
            Assert.That(blockListItem.Content.Value<string>("variantText"), Is.EqualTo("The default segment content value"));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(blockListItem.Settings.Value<string>("invariantText"), Is.EqualTo("The invariant settings value"));
            Assert.That(blockListItem.Settings.Value<string>("variantText"), Is.EqualTo("The default segment settings value"));
        });
    }

    [TestCase("en-US", null, true)]
    [TestCase("en-US", null, false)]
    [TestCase("en-US", "s1", true)]
    [TestCase("en-US", "s1", false)]
    [TestCase("da-DK", null, true)]
    [TestCase("da-DK", null, false)]
    [TestCase("da-DK", "s1", true)]
    [TestCase("da-DK", "s1", false)]
    public async Task Culture_Variant_Values_Are_Replicated_Per_Segment_When_Owner_Does_Not_Vary_By_Culture(string requestCulture, string? requestSegment, bool defaultFirst)
    {
        var elementType = await CreateElementType(ContentVariation.CultureAndSegment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Segment, blockListDataType);

        var defaultContentValue = new BlockPropertyValue { Alias = "variantText", Value = "The default segment content value", Segment = null };
        var segmentContentValue = new BlockPropertyValue { Alias = "variantText", Value = "The s1 content value", Segment = "s1" };
        var defaultSettingsValue = new BlockPropertyValue { Alias = "variantText", Value = "The default segment settings value", Segment = null };
        var segmentSettingsValue = new BlockPropertyValue { Alias = "variantText", Value = "The s1 settings value", Segment = "s1" };

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                defaultFirst ? defaultContentValue : segmentContentValue,
                defaultFirst ? segmentContentValue : defaultContentValue,
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                defaultFirst ? defaultSettingsValue : segmentSettingsValue,
                defaultFirst ? segmentSettingsValue : defaultSettingsValue,
            },
            true);

        SetVariationContext(requestCulture, requestSegment);
        var publishedContent = GetPublishedContent(content.Key);

        // the element varies by culture while the page does not, so the values are replicated across all languages -
        // and every segment value must survive that, regardless of the order the values are stored in
        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value.Count, Is.EqualTo(1));

        var expectedSegmentName = requestSegment is null ? "default segment" : requestSegment;
        var blockListItem = value.First();
        Assert.Multiple(() =>
        {
            Assert.That(blockListItem.Content.Value<string>("invariantText"), Is.EqualTo("The invariant content value"));
            Assert.That(blockListItem.Content.Value<string>("variantText"), Is.EqualTo($"The {expectedSegmentName} content value"));
            Assert.That(blockListItem.Settings.Value<string>("invariantText"), Is.EqualTo("The invariant settings value"));
            Assert.That(blockListItem.Settings.Value<string>("variantText"), Is.EqualTo($"The {expectedSegmentName} settings value"));
        });
    }

    [TestCase(ContentVariation.Nothing, "en-US", "English")]
    [TestCase(ContentVariation.Nothing, "da-DK", "Danish")]
    [TestCase(ContentVariation.Culture, "en-US", "English")]
    [TestCase(ContentVariation.Culture, "da-DK", "Danish")]
    [TestCase(ContentVariation.CultureAndSegment, "en-US", "English")]
    [TestCase(ContentVariation.CultureAndSegment, "da-DK", "Danish")]
    [TestCase(ContentVariation.Segment, "en-US", "English")]
    [TestCase(ContentVariation.Segment, "da-DK", "Danish")]
    public async Task Can_Handle_Both_Content_And_Element_Level_Variation(ContentVariation elementVariation, string culture, string expectedStartsWith)
    {
        var elementType = await CreateElementType(elementVariation);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType, ContentVariation.Culture);

        var content = CreateContent(
            contentType,
            elementType,
            new []
            {
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "English invariant content value" },
                        new() { Alias = "variantText", Value = "English variant content value", Culture = elementVariation.VariesByCulture() ? "en-US" : null }
                    },
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "English invariant settings value" },
                        new() { Alias = "variantText", Value = "English variant settings value", Culture = elementVariation.VariesByCulture() ? "en-US" : null }
                    },
                    "en-US",
                    null),
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "Danish invariant content value" },
                        new() { Alias = "variantText", Value = "Danish variant content value", Culture = elementVariation.VariesByCulture() ? "da-DK" : null }
                    },
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "Danish invariant settings value" },
                        new() { Alias = "variantText", Value = "Danish variant settings value", Culture = elementVariation.VariesByCulture() ? "da-DK" : null }
                    },
                    "da-DK",
                    null)
            },
            true);

        SetVariationContext(culture, null);

        var publishedContent = GetPublishedContent(content.Key);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));
        });
    }

    [TestCase("en-US", "English")]
    [TestCase("da-DK", "Danish")]
    public async Task Can_Become_Invariant_After_Publish_For_Variant_Block_Property(string culture, string expectedStartsWith)
    {
        var elementType = await CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Culture, blockListDataType, ContentVariation.Culture);

        var content = CreateContent(
            contentType,
            elementType,
            new[]
            {
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "English invariant content value" },
                        new() { Alias = "variantText", Value = "English variant content value", Culture = "en-US" },
                    },
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "English invariant settings value" },
                        new() { Alias = "variantText", Value = "English variant settings value", Culture = "en-US" },
                    },
                    "en-US",
                    null),
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "Danish invariant content value" },
                        new() { Alias = "variantText", Value = "Danish variant content value", Culture = "da-DK" },
                    },
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "Danish invariant settings value" },
                        new() { Alias = "variantText", Value = "Danish variant settings value", Culture = "da-DK" },
                    },
                    "da-DK",
                    null),
            },
            true);

        // the element type is made invariant after publishing. the "blocks" property varies by culture, so each culture
        // holds its own block value - which means every culture retains the values it was published with.
        elementType.Variations = ContentVariation.Nothing;
        elementType.PropertyTypes.First(pt => pt.Alias == "variantText").Variations = ContentVariation.Nothing;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        RefreshContentTypeCache(elementType);

        SetVariationContext(culture, null);

        var publishedContent = GetPublishedContent(content.Key);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value.Count, Is.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(variantProperty.GetValue()!.ToString()!, Does.StartWith(expectedStartsWith));
        });
    }

    [TestCase(ContentVariation.Culture, "en-US", null)]
    [TestCase(ContentVariation.Culture, "da-DK", null)]
    [TestCase(ContentVariation.Culture, "en-US", "Segment1")]
    [TestCase(ContentVariation.Culture, "en-US", "Segment2")]
    [TestCase(ContentVariation.Culture, "da-DK", "Segment1")]
    [TestCase(ContentVariation.Culture, "da-DK", "Segment2")]
    [TestCase(ContentVariation.CultureAndSegment, "en-US", "Segment1")]
    [TestCase(ContentVariation.CultureAndSegment, "en-US", "Segment2")]
    [TestCase(ContentVariation.CultureAndSegment, "da-DK", "Segment1")]
    [TestCase(ContentVariation.CultureAndSegment, "da-DK", "Segment2")]
    [TestCase(ContentVariation.Segment, "en-US", "Segment1")]
    [TestCase(ContentVariation.Segment, "en-US", "Segment2")]
    [TestCase(ContentVariation.Segment, "da-DK", "Segment1")]
    [TestCase(ContentVariation.Segment, "da-DK", "Segment2")]
    public async Task Can_Handle_Variant_Element_For_Invariant_Content(ContentVariation elementVariation, string culture, string? segment)
    {
        var elementType = await CreateElementType(elementVariation);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Nothing, blockListDataType);

        var content = CreateContent(
            contentType,
            elementType,
            new []
            {
                // NOTE: the content is fully invariant, so the variant element properties can only ever vary by the
                //       default language (if they even vary) - appearing to be invariant, but being variant at data level.
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new()
                        {
                            Alias = "invariantText",
                            Value = "This is invariant content text"
                        },
                        new()
                        {
                            Alias = "variantText",
                            Value = "This is variant content text",
                            Culture = elementVariation.VariesByCulture() ? "en-US" : null,
                            Segment = null
                        }
                    },
                    new List<BlockPropertyValue>
                    {
                        new()
                        {
                            Alias = "invariantText",
                            Value = "This is invariant settings text"
                        },
                        new()
                        {
                            Alias = "variantText",
                            Value = "This is variant settings text",
                            Culture = elementVariation.VariesByCulture() ? "en-US" : null,
                            Segment = null
                        }
                    },
                    null,
                    null)
            },
            true);

        SetVariationContext(culture, segment);
        AssertBlockValues();

        // Retry to re-visit the cache within the same test, but for another culture, so we don't get false positives
        // because of caching. No matter the requested culture, the variant-for-invariant handling should always
        // resolve the default language for rendering.
        culture = culture == "en-US" ? "da-DK" : "en-US";
        SetVariationContext(culture, segment);
        AssertBlockValues();

        void AssertBlockValues()
        {
            var publishedContent = GetPublishedContent(content.Key);

            var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
            Assert.That(value, Is.Not.Null);
            Assert.That(value, Has.Count.EqualTo(1));

            var blockListItem = value.First();
            Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
            Assert.Multiple(() =>
            {
                var invariantProperty = blockListItem.Content.Properties.First();
                Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
                Assert.That(invariantProperty.GetValue(), Is.EqualTo("This is invariant content text"));

                var variantProperty = blockListItem.Content.Properties.Last();
                Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
                Assert.That(variantProperty.GetValue(), Is.EqualTo("This is variant content text"));
            });

            Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
            Assert.Multiple(() =>
            {
                var invariantProperty = blockListItem.Settings.Properties.First();
                Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
                Assert.That(invariantProperty.GetValue(), Is.EqualTo("This is invariant settings text"));

                var variantProperty = blockListItem.Settings.Properties.Last();
                Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
                Assert.That(variantProperty.GetValue(), Is.EqualTo("This is variant settings text"));
            });
        }
    }

    [TestCase("en-US", null)]
    [TestCase("en-US", "segment1")]
    [TestCase("en-US", "segment2")]
    [TestCase("da-DK", null)]
    [TestCase("da-DK", "segment1")]
    [TestCase("da-DK", "segment2")]
    public async Task Can_Combine_Element_Level_Segment_Variation_With_Document_Level_Language_Variation(string culture, string? segment)
    {
        var elementType = await CreateElementType(ContentVariation.Segment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.CultureAndSegment, blockListDataType, ContentVariation.Culture);

        var content = CreateContent(
            contentType,
            elementType,
            new []
            {
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "This is invariant content text for en-US" },
                        new() { Alias = "variantText", Value = "This is the default segment content text for en-US", Segment = null },
                        new() { Alias = "variantText", Value = "This is the segment1 segment content text for en-US", Segment = "segment1" },
                        new() { Alias = "variantText", Value = "This is the segment2 segment content text for en-US", Segment = "segment2" },
                    },
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "This is invariant settings text for en-US" },
                        new() { Alias = "variantText", Value = "This is the default segment settings text for en-US", Segment = null },
                        new() { Alias = "variantText", Value = "This is the segment1 segment settings text for en-US", Segment = "segment1" },
                        new() { Alias = "variantText", Value = "This is the segment2 segment settings text for en-US", Segment = "segment2" }
                    },
                    "en-US",
                    null),
                new BlockProperty(
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "This is invariant content text for da-DK" },
                        new() { Alias = "variantText", Value = "This is the default segment content text for da-DK", Segment = null },
                        new() { Alias = "variantText", Value = "This is the segment1 segment content text for da-DK", Segment = "segment1" },
                        new() { Alias = "variantText", Value = "This is the segment2 segment content text for da-DK", Segment = "segment2" },
                    },
                    new List<BlockPropertyValue>
                    {
                        new() { Alias = "invariantText", Value = "This is invariant settings text for da-DK" },
                        new() { Alias = "variantText", Value = "This is the default segment settings text for da-DK", Segment = null },
                        new() { Alias = "variantText", Value = "This is the segment1 segment settings text for da-DK", Segment = "segment1" },
                        new() { Alias = "variantText", Value = "This is the segment2 segment settings text for da-DK", Segment = "segment2" }
                    },
                    "da-DK",
                    null)
            },
            true);

        SetVariationContext(culture, segment);

        var publishedContent = GetPublishedContent(content.Key);

        var value = publishedContent.GetProperty("blocks")!.GetValue() as BlockListModel;
        Assert.That(value, Is.Not.Null);
        Assert.That(value, Has.Count.EqualTo(1));

        var blockListItem = value.First();
        Assert.That(blockListItem.Content.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Content.Properties.First();
            Assert.That(invariantProperty.PropertyType.Variations, Is.EqualTo(ContentVariation.Nothing));
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo($"This is invariant content text for {culture}"));

            var variantProperty = blockListItem.Content.Properties.Last();
            Assert.That(variantProperty.PropertyType.Variations, Is.EqualTo(ContentVariation.Segment));
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(
                variantProperty.GetValue(),
                Is.EqualTo(segment is null ? $"This is the default segment content text for {culture}" : $"This is the {segment} segment content text for {culture}"));
        });

        Assert.That(blockListItem.Settings.Properties.Count(), Is.EqualTo(2));
        Assert.Multiple(() =>
        {
            var invariantProperty = blockListItem.Settings.Properties.First();
            Assert.That(invariantProperty.PropertyType.Variations, Is.EqualTo(ContentVariation.Nothing));
            Assert.That(invariantProperty.Alias, Is.EqualTo("invariantText"));
            Assert.That(invariantProperty.GetValue(), Is.EqualTo($"This is invariant settings text for {culture}"));

            var variantProperty = blockListItem.Settings.Properties.Last();
            Assert.That(variantProperty.PropertyType.Variations, Is.EqualTo(ContentVariation.Segment));
            Assert.That(variantProperty.Alias, Is.EqualTo("variantText"));
            Assert.That(
                variantProperty.GetValue(),
                Is.EqualTo(segment is null ? $"This is the default segment settings text for {culture}" : $"This is the {segment} segment settings text for {culture}"));
        });
    }
}
