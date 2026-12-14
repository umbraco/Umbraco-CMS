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
        Guid? id = blockItem is RichTextBlockItem { LayoutKey: var layoutKey } && layoutKey != Guid.Empty
            ? layoutKey
            : null;
        return new ApiBlockItem(
            apiElementBuilder.Build(blockItem.Content),
            blockItem.Settings != null ? apiElementBuilder.Build(blockItem.Settings) : null,
            id);
    }
}
