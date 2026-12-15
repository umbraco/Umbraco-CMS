using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Blocks;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

// NOTE: These tests are in place to ensure that elements based on reusable content work for Rich Text. The feature
//       is tested more in-depth for Block List (see BlockListWithReusableContentTest), and since the actual
//       implementation is shared between Block List and Rich Text, we won't repeat all those tests here.
internal class RichTextEditorWithReusableContentTests : BlockEditorWithReusableContentTestBase
{
    [Test]
    public async Task Can_Handle_Reusable_Element()
    {
        var elementType = await CreateElementType(ContentVariation.Nothing);
        var richTextDataType = await CreateRichTextDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Nothing, richTextDataType);

        var reusableElementKey = await CreateAndPublishInvariantReusableElement(elementType.Key);

        var richTextValue = new RichTextEditorValue
        {
            Markup = $"""
                      <p>Some text.</p>
                      <umb-rte-block data-content-key="{reusableElementKey:D}"><!--Umbraco-Block--></umb-rte-block>
                      <p>More text.</p>
                      """,
            Blocks = new RichTextBlockValue
            {
                Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
                {
                    {
                        Constants.PropertyEditors.Aliases.RichText, [
                            new RichTextBlockLayoutItem { ContentKey = reusableElementKey, IsExternalContent = true }
                        ]
                    },
                },
                ContentData = [],
                SettingsData = [],
                Expose = [],
            },
        };

        var contentBuilder = new ContentBuilder()
            .WithContentType(contentType)
            .WithName("Page");

        var content = contentBuilder.Build();
        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(richTextValue));
        await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);

        PublishContent(content, ["*"]);

        SetVariationContext("en-US", null);

        var publishedContent = GetPublishedContent(content.Key);
        var property = publishedContent.GetProperty("blocks");
        Assert.IsNotNull(property);

        var propertyValue = property.GetDeliveryApiValue(false, "en-US") as RichTextModel;
        Assert.IsNotNull(propertyValue);

        var blocks = propertyValue.Blocks.ToArray();
        Assert.AreEqual(1, blocks.Length);

        var block = blocks.First();
        Assert.AreEqual(reusableElementKey, block.Content.Id);
        Assert.AreEqual(2, block.Content.Properties.Count);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("The reusable invariant text", block.Content.Properties["invariantText"]);
            Assert.AreEqual("The reusable variant text", block.Content.Properties["variantText"]);
        });
    }

    [Test]
    public async Task Can_Render_Each_Placement_Of_Reusable_Element_Placed_More_Than_Once()
    {
        var elementType = await CreateElementType(ContentVariation.Nothing);
        var reusableElementKey = await CreateAndPublishInvariantReusableElement(elementType.Key);
        var firstLayoutKey = Guid.NewGuid();
        var secondLayoutKey = Guid.NewGuid();

        var rendered = await RenderRichText(
            elementType,
            $"""
             <p>Some text.</p>
             <umb-rte-block data-key="{firstLayoutKey:D}" data-content-key="{reusableElementKey:D}"><!--Umbraco-Block--></umb-rte-block>
             <p>More text.</p>
             <umb-rte-block data-key="{secondLayoutKey:D}" data-content-key="{reusableElementKey:D}"><!--Umbraco-Block--></umb-rte-block>
             """,
            new RichTextBlockLayoutItem { Key = firstLayoutKey, ContentKey = reusableElementKey, IsExternalContent = true },
            new RichTextBlockLayoutItem { Key = secondLayoutKey, ContentKey = reusableElementKey, IsExternalContent = true });

        var firstIndex = rendered.IndexOf(LayoutKeyRenderingPartialViewBlockEngine.Render(firstLayoutKey, reusableElementKey), StringComparison.Ordinal);
        var secondIndex = rendered.IndexOf(LayoutKeyRenderingPartialViewBlockEngine.Render(secondLayoutKey, reusableElementKey), StringComparison.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(firstIndex, Is.GreaterThanOrEqualTo(0), "The first placement was not rendered.");
            Assert.That(secondIndex, Is.GreaterThan(firstIndex), "The second placement was not rendered after the first.");
        });
    }

    [Test]
    public async Task Can_Render_Block_By_Content_Key_When_Markup_Has_No_Layout_Key()
    {
        var elementType = await CreateElementType(ContentVariation.Nothing);
        var reusableElementKey = await CreateAndPublishInvariantReusableElement(elementType.Key);

        var rendered = await RenderRichText(
            elementType,
            $"""
             <p>Some text.</p>
             <umb-rte-block data-content-key="{reusableElementKey:D}"><!--Umbraco-Block--></umb-rte-block>
             <p>More text.</p>
             """,
            new RichTextBlockLayoutItem { ContentKey = reusableElementKey, IsExternalContent = true });

        Assert.Multiple(() =>
        {
            Assert.That(rendered, Does.Contain($"content={reusableElementKey:D}]"), "The block was not rendered.");
            Assert.That(rendered, Does.Not.Contain("umb-rte-block"));
        });
    }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);
        builder.Services.AddUnique<IPartialViewBlockEngine, LayoutKeyRenderingPartialViewBlockEngine>();
    }

    private async Task<string> RenderRichText(IContentType elementType, string markup, params RichTextBlockLayoutItem[] layoutItems)
    {
        var richTextDataType = await CreateRichTextDataType(elementType);
        var contentType = await CreateContentType(ContentVariation.Nothing, richTextDataType);

        var richTextValue = new RichTextEditorValue
        {
            Markup = markup,
            Blocks = new RichTextBlockValue
            {
                Layout = new Dictionary<string, IEnumerable<IBlockLayoutItem>>
                {
                    { Constants.PropertyEditors.Aliases.RichText, layoutItems },
                },
                ContentData = [],
                SettingsData = [],
                Expose = [],
            },
        };

        var content = new ContentBuilder()
            .WithContentType(contentType)
            .WithName("Page")
            .Build();
        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(richTextValue));
        await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);

        PublishContent(content, ["*"]);

        SetVariationContext("en-US", null);

        var publishedContent = GetPublishedContent(content.Key);
        var property = publishedContent.GetProperty("blocks");
        Assert.IsNotNull(property);

        var rendered = property.GetValue()?.ToString();
        Assert.IsNotNull(rendered);
        return rendered;
    }

    private async Task<IDataType> CreateRichTextDataType(IContentType elementType)
        => await CreateBlockEditorDataType(
            Constants.PropertyEditors.Aliases.RichText,
            new RichTextConfiguration.RichTextBlockConfiguration[]
            {
                new()
                {
                    ContentElementTypeKey = elementType.Key,
                    SettingsElementTypeKey = elementType.Key,
                }
            });

    private sealed class LayoutKeyRenderingPartialViewBlockEngine : IPartialViewBlockEngine
    {
        public static string Render(Guid layoutKey, Guid contentKey) => $"[block layout={layoutKey:D} content={contentKey:D}]";

        public Task<string> ExecuteAsync(IBlockReference<IPublishedElement, IPublishedElement> blockReference)
            => Task.FromResult(
                blockReference is RichTextBlockItem richTextBlockItem
                    ? Render(richTextBlockItem.LayoutKey, richTextBlockItem.ContentKey)
                    : string.Empty);
    }
}
