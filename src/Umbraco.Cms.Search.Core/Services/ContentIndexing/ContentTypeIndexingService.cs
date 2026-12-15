using Umbraco.Cms.Core.HostedServices;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Search.Core.Services.ContentIndexing;

/// <summary>
/// Default implementation of <see cref="IContentTypeIndexingService"/>.
/// </summary>
internal sealed class ContentTypeIndexingService : IContentTypeIndexingService
{
    private readonly IContentIndexingService _contentIndexingService;
    private readonly IIndexDocumentService _indexDocumentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly IContentService _contentService;
    private readonly IMediaTypeService _mediaTypeService;
    private readonly IMediaService _mediaService;
    private readonly IMemberTypeService _memberTypeService;
    private readonly IMemberService _memberService;
    private readonly IElementService _elementService;
    private readonly IBackgroundTaskQueue _backgroundTaskQueue;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentTypeIndexingService"/> class.
    /// </summary>
    /// <param name="contentIndexingService">The service used to queue the resulting content changes for indexing.</param>
    /// <param name="indexDocumentService">The service used to flush stale document snapshots before re-indexing.</param>
    /// <param name="contentTypeService">The service used to resolve document type IDs and compositions.</param>
    /// <param name="contentService">The service used to page through documents of the given types.</param>
    /// <param name="mediaTypeService">The service used to resolve media type IDs and compositions.</param>
    /// <param name="mediaService">The service used to page through media of the given types.</param>
    /// <param name="memberTypeService">The service used to resolve member type IDs and compositions.</param>
    /// <param name="memberService">The service used to retrieve members of the given types.</param>
    /// <param name="elementService">The service used to page through elements of the given types.</param>
    /// <param name="backgroundTaskQueue">The queue used to run the re-index work in the background.</param>
    public ContentTypeIndexingService(
        IContentIndexingService contentIndexingService,
        IIndexDocumentService indexDocumentService,
        IContentTypeService contentTypeService,
        IContentService contentService,
        IMediaTypeService mediaTypeService,
        IMediaService mediaService,
        IMemberTypeService memberTypeService,
        IMemberService memberService,
        IElementService elementService,
        IBackgroundTaskQueue backgroundTaskQueue)
    {
        _contentIndexingService = contentIndexingService;
        _indexDocumentService = indexDocumentService;
        _contentTypeService = contentTypeService;
        _contentService = contentService;
        _mediaTypeService = mediaTypeService;
        _mediaService = mediaService;
        _memberTypeService = memberTypeService;
        _memberService = memberService;
        _elementService = elementService;
        _backgroundTaskQueue = backgroundTaskQueue;
    }

    /// <inheritdoc />
    public void ReindexByContentTypes(Guid[] contentTypeKeys, UmbracoObjectTypes objectType, string origin)
        => _backgroundTaskQueue.QueueBackgroundWorkItem(async cancellationToken =>
        {
            Guid[] contentKeys = await GetContentKeysByContentTypesAsync(contentTypeKeys, objectType, cancellationToken);

            // element types are document types, so their changes arrive as document type changes
            Guid[] elementKeys = objectType is UmbracoObjectTypes.Document
                ? await GetElementKeysByContentTypesAsync(contentTypeKeys, cancellationToken)
                : [];

            if (contentKeys.Length == 0 && elementKeys.Length == 0)
            {
                return;
            }

            await FlushDocumentIndexCacheAsync([.. contentKeys, .. elementKeys], cancellationToken);

            ContentChange[] changes = [.. CreateContentChanges(contentKeys, objectType), .. CreateContentChanges(elementKeys, UmbracoObjectTypes.Element)];
            _contentIndexingService.Handle(changes, origin);
        });

    private async Task<Guid[]> GetContentKeysByContentTypesAsync(Guid[] contentTypeKeys, UmbracoObjectTypes objectType, CancellationToken cancellationToken)
        => objectType switch
        {
            UmbracoObjectTypes.Document => await GetDocumentKeysByContentTypesAsync(contentTypeKeys, cancellationToken),
            UmbracoObjectTypes.Media => await GetMediaKeysByMediaTypesAsync(contentTypeKeys, cancellationToken),
            UmbracoObjectTypes.Member => await GetMemberKeysByMemberTypesAsync(contentTypeKeys, cancellationToken),
            _ => [],
        };

    private async Task<Guid[]> GetDocumentKeysByContentTypesAsync(Guid[] contentTypeKeys, CancellationToken cancellationToken)
    {
        IContentType[] allContentTypes = (await _contentTypeService.GetAllAsync()).ToArray();
        int[] directContentTypeIds = allContentTypes
            .Where(ct => contentTypeKeys.Contains(ct.Key))
            .Select(ct => ct.Id)
            .ToArray();

        if (directContentTypeIds.Length == 0)
        {
            return [];
        }

        int[] allContentTypeIds = ExpandWithDependentContentTypes(allContentTypes, directContentTypeIds);
        Guid[] allContentTypeKeys = allContentTypes
            .Where(ct => allContentTypeIds.Contains(ct.Id))
            .Select(ct => ct.Key)
            .ToArray();

        var keys = new List<Guid>();
        var skip = 0;
        const int take = 1000;

        while (true)
        {
            PagedModel<IContent> page = await _contentService.GetPagedOfTypesAsync(allContentTypeKeys, skip, take, ordering: null, cancellationToken);
            Guid[] pageKeys = page.Items.Select(c => c.Key).ToArray();
            keys.AddRange(pageKeys);
            skip += take;

            // An empty page means there is nothing further to read whatever the reported total says. Relying on
            // the total alone spins forever if it ever exceeds what the query can actually return.
            if (pageKeys.Length == 0 || keys.Count >= page.Total)
            {
                break;
            }
        }

        return keys.ToArray();
    }

    private async Task<Guid[]> GetElementKeysByContentTypesAsync(Guid[] contentTypeKeys, CancellationToken cancellationToken)
    {
        IContentType[] allContentTypes = (await _contentTypeService.GetAllAsync()).ToArray();
        int[] directContentTypeIds = allContentTypes
            .Where(ct => ct.IsElement && contentTypeKeys.Contains(ct.Key))
            .Select(ct => ct.Id)
            .ToArray();

        if (directContentTypeIds.Length == 0)
        {
            return [];
        }

        int[] allContentTypeIds = ExpandWithDependentContentTypes(allContentTypes, directContentTypeIds);
        Guid[] allContentTypeKeys = allContentTypes
            .Where(ct => allContentTypeIds.Contains(ct.Id))
            .Select(ct => ct.Key)
            .ToArray();

        var keys = new List<Guid>();
        var skip = 0;
        int take = ContentChangeStrategyBase.ContentEnumerationPageSize;
        Guid[] pageKeys;
        do
        {
            PagedModel<IElement> page = await _elementService.GetPagedOfTypesAsync(allContentTypeKeys, skip, take, ordering: null, cancellationToken);
            pageKeys = page.Items.Select(element => element.Key).ToArray();
            keys.AddRange(pageKeys);
            skip += take;
        }
        while (pageKeys.Length == take);

        return keys.ToArray();
    }

    private async Task<Guid[]> GetMediaKeysByMediaTypesAsync(Guid[] mediaTypeKeys, CancellationToken cancellationToken)
    {
        IMediaType[] allMediaTypes = (await _mediaTypeService.GetAllAsync()).ToArray();
        int[] directMediaTypeIds = allMediaTypes
            .Where(mt => mediaTypeKeys.Contains(mt.Key))
            .Select(mt => mt.Id)
            .ToArray();

        if (directMediaTypeIds.Length == 0)
        {
            return [];
        }

        int[] allMediaTypeIds = ExpandWithDependentContentTypes(allMediaTypes, directMediaTypeIds);
        Guid[] allMediaTypeKeys = allMediaTypes
            .Where(mt => allMediaTypeIds.Contains(mt.Id))
            .Select(mt => mt.Key)
            .ToArray();

        var keys = new List<Guid>();
        var skip = 0;
        const int take = 1000;

        while (true)
        {
            PagedModel<IMedia> page = await _mediaService.GetPagedOfTypesAsync(allMediaTypeKeys, skip, take, ordering: null, cancellationToken);
            Guid[] pageKeys = page.Items.Select(m => m.Key).ToArray();
            keys.AddRange(pageKeys);
            skip += take;

            // An empty page means there is nothing further to read whatever the reported total says.
            if (pageKeys.Length == 0 || keys.Count >= page.Total)
            {
                break;
            }
        }

        return keys.ToArray();
    }

    private async Task<Guid[]> GetMemberKeysByMemberTypesAsync(Guid[] memberTypeKeys, CancellationToken cancellationToken)
    {
        IMemberType[] allMemberTypes = (await _memberTypeService.GetAllAsync()).ToArray();
        int[] directMemberTypeIds = allMemberTypes
            .Where(memberType => memberTypeKeys.Contains(memberType.Key))
            .Select(memberType => memberType.Id)
            .ToArray();

        if (directMemberTypeIds.Length == 0)
        {
            return [];
        }

        int[] allMemberTypeIds = ExpandWithDependentContentTypes(allMemberTypes, directMemberTypeIds);
        Guid[] allMemberTypeKeys = allMemberTypes
            .Where(memberType => allMemberTypeIds.Contains(memberType.Id))
            .Select(memberType => memberType.Key)
            .ToArray();

        var keys = new List<Guid>();
        int take = ContentChangeStrategyBase.ContentEnumerationPageSize;
        foreach (Guid memberTypeKey in allMemberTypeKeys)
        {
            var skip = 0;
            Guid[] pageKeys;
            do
            {
                PagedModel<IMember> page = await _memberService.GetPagedOfTypeAsync(memberTypeKey, skip, take, ordering: null, cancellationToken);
                pageKeys = page.Items.Select(member => member.Key).ToArray();
                keys.AddRange(pageKeys);
                skip += take;
            }
            while (pageKeys.Length == take);
        }

        return keys.ToArray();
    }

    private static int[] ExpandWithDependentContentTypes<T>(T[] allTypes, int[] contentTypeIds)
        where T : IContentTypeComposition
    {
        var result = new HashSet<int>(contentTypeIds);

        int previousCount;
        do
        {
            previousCount = result.Count;
            foreach (T ct in allTypes)
            {
                if (result.Contains(ct.Id) is false && ct.CompositionIds().Any(result.Contains))
                {
                    result.Add(ct.Id);
                }
            }
        }
        while (result.Count > previousCount);

        return result.ToArray();
    }

    private async Task FlushDocumentIndexCacheAsync(Guid[] contentKeys, CancellationToken cancellationToken)
    {
        await _indexDocumentService.DeleteAsync(contentKeys, true, cancellationToken);
        await _indexDocumentService.DeleteAsync(contentKeys, false, cancellationToken);
    }

    private static ContentChange[] CreateContentChanges(Guid[] contentKeys, UmbracoObjectTypes objectType)
        => objectType switch
        {
            UmbracoObjectTypes.Document => contentKeys
                .SelectMany(key => new[]
                {
                    ContentChange.Document(key, ChangeImpact.Refresh, ContentState.Draft),
                    ContentChange.Document(key, ChangeImpact.Refresh, ContentState.Published),
                })
                .ToArray(),
            UmbracoObjectTypes.Media => contentKeys
                .Select(key => ContentChange.Media(key, ChangeImpact.Refresh, ContentState.Draft))
                .ToArray(),
            UmbracoObjectTypes.Member => contentKeys
                .Select(key => ContentChange.Member(key, ChangeImpact.Refresh, ContentState.Draft))
                .ToArray(),
            UmbracoObjectTypes.Element => contentKeys
                .Select(key => ContentChange.Element(key, ChangeImpact.Refresh, ContentState.Draft))
                .ToArray(),
            _ => [],
        };
}
