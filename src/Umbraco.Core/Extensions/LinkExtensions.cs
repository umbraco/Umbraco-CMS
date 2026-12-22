using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Umbraco.Extensions;

/// <summary>
///     Provides extension methods for <see cref="Link" />.
/// </summary>
public static class LinkExtensions
{
    /// <summary>
    ///     Gets the published content or media item an internal link points to.
    /// </summary>
    /// <param name="link">The link.</param>
    /// <param name="umbracoContextAccessor">The Umbraco context accessor, used to resolve the item and the preview state.</param>
    /// <returns>
    ///     The published item, or <c>null</c> for external links, when the item cannot be found, or when there is no
    ///     current Umbraco context.
    /// </returns>
    public static IPublishedContent? Content(this Link link, IUmbracoContextAccessor umbracoContextAccessor)
    {
        if (link.Udi is not GuidUdi udi || umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? umbracoContext) is false)
        {
            return null;
        }

        return udi.EntityType switch
        {
            Constants.UdiEntityType.Document => umbracoContext.Content.GetById(umbracoContext.InPreviewMode, udi.Guid),
            Constants.UdiEntityType.Media => umbracoContext.Media.GetById(umbracoContext.InPreviewMode, udi.Guid),
            _ => null,
        };
    }
}
