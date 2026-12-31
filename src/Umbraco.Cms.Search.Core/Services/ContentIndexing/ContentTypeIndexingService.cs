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
            Guid[] contentKeys = GetContentKeysByContentTypes(contentTypeKeys, objectType);

            // element types are document types, so their changes arrive as document type changes
            Guid[] elementKeys = objectType is UmbracoObjectTypes.Document
                ? GetElementKeysByContentTypes(contentTypeKeys)
                : [];

            if (contentKeys.Length == 0 && elementKeys.Length == 0)
            {
                return;
            }

            await FlushDocumentIndexCacheAsync([.. contentKeys, .. elementKeys], cancellationToken);

            ContentChange[] changes = [.. CreateContentChanges(contentKeys, objectType), .. CreateContentChanges(elementKeys, UmbracoObjectTypes.Element)];
            _contentIndexingService.Handle(changes, origin);
        });

    private Guid[] GetContentKeysByContentTypes(Guid[] contentTypeKeys, UmbracoObjectTypes objectType)
        => objectType switch
        {
            UmbracoObjectTypes.Document => GetDocumentKeysByContentTypes(contentTypeKeys),
            UmbracoObjectTypes.Media => GetMediaKeysByMediaTypes(contentTypeKeys),
            UmbracoObjectTypes.Member => GetMemberKeysByMemberTypes(contentTypeKeys),
            _ => [],
        };

    private Guid[] GetDocumentKeysByContentTypes(Guid[] contentTypeKeys)
    {
        int[] directContentTypeIds = contentTypeKeys
            .Select(key => _contentTypeService.Get(key))
            .Where(ct => ct is not null)
            .Select(ct => ct!.Id)
            .ToArray();

        if (directContentTypeIds.Length == 0)
        {
            return [];
        }

        int[] allContentTypeIds = ExpandWithDependentContentTypes(_contentTypeService, directContentTypeIds);

        var keys = new List<Guid>();
        var pageIndex = 0L;

        while (true)
        {
            IContent[] page = _contentService.GetPagedOfTypes(
                allContentTypeIds, pageIndex, 1000, out long totalRecords, null, null).ToArray();
            keys.AddRange(page.Select(c => c.Key));
            pageIndex++;

            if (keys.Count >= totalRecords)
            {
                break;
            }
        }

        return keys.ToArray();
    }

    private Guid[] GetElementKeysByContentTypes(Guid[] contentTypeKeys)
    {
        IContentType[] allContentTypes = _contentTypeService.GetAll().ToArray();
        int[] directContentTypeIds = allContentTypes
            .Where(ct => ct.IsElement && contentTypeKeys.Contains(ct.Key))
            .Select(ct => ct.Id)
            .ToArray();

        if (directContentTypeIds.Length == 0)
        {
            return [];
        }

        var allContentTypeIds = ExpandWithDependentContentTypes(_contentTypeService, directContentTypeIds);

        var keys = new List<Guid>();
        var pageIndex = 0L;
        IElement[] page;
        do
        {
            page = _elementService.GetPagedOfTypes(allContentTypeIds, pageIndex, ContentChangeStrategyBase.ContentEnumerationPageSize, out _, null).ToArray();
            keys.AddRange(page.Select(element => element.Key));
            pageIndex++;
        }
        while (page.Length == ContentChangeStrategyBase.ContentEnumerationPageSize);

        return keys.ToArray();
    }

    private Guid[] GetMediaKeysByMediaTypes(Guid[] mediaTypeKeys)
    {
        int[] directMediaTypeIds = mediaTypeKeys
            .Select(key => _mediaTypeService.Get(key))
            .Where(mt => mt is not null)
            .Select(mt => mt!.Id)
            .ToArray();

        if (directMediaTypeIds.Length == 0)
        {
            return [];
        }

        int[] allMediaTypeIds = ExpandWithDependentContentTypes(_mediaTypeService, directMediaTypeIds);

        var keys = new List<Guid>();
        var pageIndex = 0L;

        while (true)
        {
            IMedia[] page = _mediaService.GetPagedOfTypes(
                allMediaTypeIds, pageIndex, 1000, out long totalRecords, null, null).ToArray();
            keys.AddRange(page.Select(m => m.Key));
            pageIndex++;

            if (keys.Count >= totalRecords)
            {
                break;
            }
        }

        return keys.ToArray();
    }

    private Guid[] GetMemberKeysByMemberTypes(Guid[] memberTypeKeys)
    {
        int[] directMemberTypeIds = memberTypeKeys
            .Select(key => _memberTypeService.Get(key))
            .Where(mt => mt is not null)
            .Select(mt => mt!.Id)
            .ToArray();

        if (directMemberTypeIds.Length == 0)
        {
            return [];
        }

        int[] allMemberTypeIds = ExpandWithDependentContentTypes(_memberTypeService, directMemberTypeIds);

        var keys = new List<Guid>();
        foreach (int memberTypeId in allMemberTypeIds)
        {
            IEnumerable<IMember> members = _memberService.GetMembersByMemberType(memberTypeId);
            keys.AddRange(members.Select(m => m.Key));
        }

        return keys.ToArray();
    }

    private static int[] ExpandWithDependentContentTypes<T>(IContentTypeBaseService<T> contentTypeService, int[] contentTypeIds)
        where T : IContentTypeComposition
    {
        T[] allTypes = contentTypeService.GetAll().ToArray();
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
