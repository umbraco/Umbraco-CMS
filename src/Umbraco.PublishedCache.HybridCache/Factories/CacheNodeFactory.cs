using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.HybridCache.Serialization;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.HybridCache.Factories;

/// <summary>
/// Creates the <see cref="ContentCacheNode"/> stored in the published cache for a document or media item.
/// </summary>
internal sealed class CacheNodeFactory : ICacheNodeFactory
{
    private readonly IShortStringHelper _shortStringHelper;
    private readonly UrlSegmentProviderCollection _urlSegmentProviders;

    /// <summary>
    /// Initializes a new instance of the <see cref="CacheNodeFactory"/> class.
    /// </summary>
    /// <param name="shortStringHelper">The short string helper used to create URL segments.</param>
    /// <param name="urlSegmentProviders">The providers that create the URL segments.</param>
    public CacheNodeFactory(IShortStringHelper shortStringHelper, UrlSegmentProviderCollection urlSegmentProviders)
    {
        _shortStringHelper = shortStringHelper;
        _urlSegmentProviders = urlSegmentProviders;
    }

    /// <inheritdoc />
    public ContentCacheNode ToContentCacheNode(IContent content, bool preview)
    {
        ContentData contentData = GetContentData(
            content,
            preview is false,
            GetTemplateId(content, preview),
            content.PublishCultureInfos!.Values.Select(x => x.Culture).ToHashSet());
        return new ContentCacheNode
        {
            Id = content.Id,
            Key = content.Key,
            SortOrder = content.SortOrder,
            CreateDate = content.CreateDate,
            CreatorId = content.CreatorId,
            ContentTypeId = content.ContentTypeId,
            Data = contentData,
            EntityType = ContentCacheDataSerializerEntityType.Document,
            IsDraft = preview,
        };
    }

    private static int? GetTemplateId(IContent content, bool preview)
    {
        switch (content.PublishedState)
        {
            case PublishedState.Published:
                return preview ? content.TemplateId : content.PublishTemplateId;
            case PublishedState.Publishing:
            case PublishedState.Unpublished:
            case PublishedState.Unpublishing:
                return content.TemplateId;

            default:
                return null;
        }
    }

    /// <inheritdoc />
    public ContentCacheNode ToContentCacheNode(IMedia media)
    {
        ContentData contentData = GetContentData(media, false, null, new HashSet<string>());
        return new ContentCacheNode
        {
            Id = media.Id,
            Key = media.Key,
            SortOrder = media.SortOrder,
            CreateDate = media.CreateDate,
            CreatorId = media.CreatorId,
            ContentTypeId = media.ContentTypeId,
            Data = contentData,
            EntityType = ContentCacheDataSerializerEntityType.Media,
            IsDraft = false,
        };
    }

    private ContentData GetContentData(IContentBase content, bool published, int? templateId, ISet<string> publishedCultures)
    {
        var propertyData = new Dictionary<string, PropertyData[]>(StringComparer.OrdinalIgnoreCase);
        foreach (IProperty prop in content.Properties)
        {
            var pdatas = new List<PropertyData>();
            foreach (IPropertyValue pvalue in prop.Values.OrderBy(x => x.Culture))
            {
                // sanitize - properties should be ok but ... never knows
                if (!prop.PropertyType.SupportsVariation(pvalue.Culture, pvalue.Segment))
                {
                    continue;
                }

                // note: at service level, invariant is 'null', but here invariant becomes 'string.Empty'
                if (published && (string.IsNullOrEmpty(pvalue.Culture) is false && publishedCultures.Contains(pvalue.Culture) is false))
                {
                    continue;
                }

                var value = published
                    ? pvalue.PublishedValue
                    : pvalue.EditedValue;

                if (value != null)
                {
                    pdatas.Add(new PropertyData
                    {
                        Culture = pvalue.Culture ?? string.Empty,
                        Segment = pvalue.Segment ?? string.Empty,
                        Value = value,
                    });
                }
            }

            propertyData[prop.Alias] = pdatas.ToArray();
        }

        var cultureData = new Dictionary<string, CultureVariation>(StringComparer.OrdinalIgnoreCase);
        string? urlSegment = null;

        // sanitize - names should be ok but ... never knows
        if (content.ContentType.VariesByCulture())
        {
            ContentCultureInfosCollection? infos = content is IContent document
                ? published
                    ? document.PublishCultureInfos
                    : document.CultureInfos
                : content.CultureInfos;

            // ReSharper disable once UseDeconstruction
            if (infos is not null)
            {
                foreach (ContentCultureInfos cultureInfo in infos)
                {
                    var cultureIsDraft = !published && content is IContent d && d.IsCultureEdited(cultureInfo.Culture);
                    cultureData[cultureInfo.Culture] = new CultureVariation
                    {
                        Name = cultureInfo.Name,
                        UrlSegment =
                            content.GetUrlSegment(_shortStringHelper, _urlSegmentProviders, cultureInfo.Culture),
                        Date = content.GetUpdateDate(cultureInfo.Culture) ?? DateTime.MinValue,
                        IsDraft = cultureIsDraft,
                    };
                }
            }
        }
        else
        {
            urlSegment = content.GetUrlSegment(_shortStringHelper, _urlSegmentProviders);
        }

        return new ContentData(
            content.Name,
            urlSegment,
            content.VersionId,
            content.UpdateDate,
            content.CreatorId,
            templateId,
            published,
            propertyData,
            cultureData);
    }
}
