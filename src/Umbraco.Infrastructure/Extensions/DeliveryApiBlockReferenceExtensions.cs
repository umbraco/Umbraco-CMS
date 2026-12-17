using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Umbraco.Cms.Infrastructure.Extensions;

internal static class DeliveryApiBlockReferenceExtensions
{
    internal static ApiBlockItem CreateApiBlockItem(
        this IBlockReference<IPublishedElement, IPublishedElement> blockItem,
        IApiElementBuilder apiElementBuilder)
    {
        // Rich text blocks stored before layout keys existed fall back to their content key, as the block editors do.
        Guid? id = blockItem is RichTextBlockItem richTextBlockItem
            ? richTextBlockItem.LayoutKey != Guid.Empty ? richTextBlockItem.LayoutKey : richTextBlockItem.ContentKey
            : null;
        return new ApiBlockItem(
            apiElementBuilder.Build(blockItem.Content),
            blockItem.Settings != null ? apiElementBuilder.Build(blockItem.Settings) : null,
            id);
    }
}
