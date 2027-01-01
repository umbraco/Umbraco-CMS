using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Preview;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Infrastructure.HybridCache.Factories;
using Umbraco.Cms.Infrastructure.HybridCache.Persistence;
using Umbraco.Cms.Infrastructure.HybridCache.SeedKeyProviders.Document;
using Umbraco.Cms.Infrastructure.HybridCache.Serialization;
using Umbraco.Cms.Infrastructure.HybridCache.Services;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DocumentHybridCacheMockTests : UmbracoIntegrationTestWithContent
{
    private IPublishedContentCache _mockedCache;
    private Mock<IDatabaseCacheRepository> _mockDatabaseCacheRepository;
    private IDocumentCacheService _documentCacheService;

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder.AddUmbracoHybridCache();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private CacheSettings _cacheSettings;

    [SetUp]
    public void SetUp()
    {
        _mockDatabaseCacheRepository = new Mock<IDatabaseCacheRepository>();
        _mockDatabaseCacheRepository
            .Setup(r => r.GetKeysOfEntityTypes(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<ContentCacheDataSerializerEntityType>()))
            .Returns(new HashSet<Guid>());

        var contentData = new ContentData(
            Textpage.Name,
            null,
            1,
            Textpage.UpdateDate,
            Textpage.CreatorId,
            -1,
            false,
            new Dictionary<string, PropertyData[]>(),
            null);


        var draftTestCacheNode = new ContentCacheNode()
        {
            ContentTypeId = Textpage.ContentTypeId,
            CreatorId = Textpage.CreatorId,
            CreateDate = Textpage.CreateDate,
            Id = Textpage.Id,
            Key = Textpage.Key,
            SortOrder = 0,
            Data = contentData,
            IsDraft = true,
        };

        var publishedTestCacheNode = new ContentCacheNode()
        {
            ContentTypeId = Textpage.ContentTypeId,
            CreatorId = Textpage.CreatorId,
            CreateDate = Textpage.CreateDate,
            Id = Textpage.Id,
            Key = Textpage.Key,
            SortOrder = 0,
            Data = contentData,
            IsDraft = false,
        };

        _mockDatabaseCacheRepository.Setup(r => r.GetContentSourceAsync(It.IsAny<Guid>(), true))
            .ReturnsAsync(draftTestCacheNode);
        _mockDatabaseCacheRepository.Setup(r => r.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), true))
            .ReturnsAsync([draftTestCacheNode]);

        _mockDatabaseCacheRepository.Setup(r => r.GetContentSourceAsync(It.IsAny<Guid>(), false))
            .ReturnsAsync(publishedTestCacheNode);
        _mockDatabaseCacheRepository.Setup(r => r.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false))
            .ReturnsAsync([publishedTestCacheNode]);

        _mockDatabaseCacheRepository.Setup(r => r.GetContentSource(It.IsAny<Guid>(), true))
            .Returns(draftTestCacheNode);
        _mockDatabaseCacheRepository.Setup(r => r.GetContentSources(It.IsAny<IEnumerable<Guid>>(), true))
            .Returns([draftTestCacheNode]);

        _mockDatabaseCacheRepository.Setup(r => r.GetContentSource(It.IsAny<Guid>(), false))
            .Returns(publishedTestCacheNode);
        _mockDatabaseCacheRepository.Setup(r => r.GetContentSources(It.IsAny<IEnumerable<Guid>>(), false))
            .Returns([publishedTestCacheNode]);

        _mockDatabaseCacheRepository.Setup(r => r.GetContentSourceForPublishStatesAsync(It.IsAny<Guid>()))
            .ReturnsAsync((draftTestCacheNode, publishedTestCacheNode));

        _mockDatabaseCacheRepository.Setup(r => r.GetContentByContentTypeKey(It.IsAny<IReadOnlyCollection<Guid>>(), ContentCacheDataSerializerEntityType.Document)).Returns(
            new List<ContentCacheNode>()
            {
                draftTestCacheNode,
            });

        _mockDatabaseCacheRepository.Setup(r => r.DeleteContentItemAsync(It.IsAny<int>()));

        var mockedPublishedStatusService = new Mock<IPublishStatusQueryService>();
        mockedPublishedStatusService.Setup(x => x.IsDocumentPublishedInAnyCulture(It.IsAny<Guid>())).Returns(true);
        mockedPublishedStatusService.Setup(x => x.HasPublishedAncestorPath(It.IsAny<Guid>())).Returns(true);

        _documentCacheService = new DocumentCacheService(
            _mockDatabaseCacheRepository.Object,
            GetRequiredService<IIdKeyMap>(),
            GetRequiredService<ICoreScopeProvider>(),
            GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>(),
            GetRequiredService<IPublishedContentFactory>(),
            GetRequiredService<ICacheNodeFactory>(),
            GetSeedProviders(mockedPublishedStatusService.Object),
            new OptionsWrapper<CacheSettings>(new CacheSettings()),
            GetRequiredService<IPublishedModelFactory>(),
            GetRequiredService<IPreviewService>(),
            mockedPublishedStatusService.Object,
            new NullLogger<DocumentCacheService>(),
            new ConvertedPublishedContentCacheFactory(null, new NullLogger<ConvertedPublishedContentCacheFactory>()),
            Mock.Of<IPreviewAccessEvaluator>(evaluator => evaluator.CanPreviewDocument(It.IsAny<IPublishedContent>())),
            Mock.Of<IContentCacheDataSerializerFactory>(),
            AppCaches.NoCache);

        _mockedCache = new DocumentCache(
            _documentCacheService,
            GetRequiredService<IPublishedContentTypeCache>(),
            GetRequiredService<IDocumentNavigationQueryService>(),
            GetRequiredService<IDocumentUrlService>(),
            new Lazy<IPublishedUrlProvider>(GetRequiredService<IPublishedUrlProvider>));
    }

    // We want to be able to alter the settings for the providers AFTER the test has started
    // So we'll manually create them with a magic options mock.
    private IEnumerable<IDocumentSeedKeyProvider> GetSeedProviders(IPublishStatusQueryService publishStatusQueryService)
    {
        _cacheSettings = new CacheSettings
        {
            DocumentBreadthFirstSeedCount = 0
        };

        var mock = new Mock<IOptions<CacheSettings>>();
        mock.Setup(m => m.Value).Returns(() => _cacheSettings);

        return new List<IDocumentSeedKeyProvider>
        {
            new ContentTypeSeedKeyProvider(GetRequiredService<ICoreScopeProvider>(), GetRequiredService<IDatabaseCacheRepository>(), mock.Object, publishStatusQueryService),
            new DocumentBreadthFirstKeyProvider(GetRequiredService<IDocumentNavigationQueryService>(), mock.Object, publishStatusQueryService),
        };
    }

    [Test]
    public async Task Content_Is_Cached_By_Key()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        var textPage = await _mockedCache.GetByIdAsync(Textpage.Key, true);
        var textPage2 = await _mockedCache.GetByIdAsync(Textpage.Key, true);
        AssertTextPage(textPage);
        AssertTextPage(textPage2);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Exactly(1));
    }

    [Test]
    public async Task Content_Is_Cached_By_Id()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        var textPage = await _mockedCache.GetByIdAsync(Textpage.Id, true);
        var textPage2 = await _mockedCache.GetByIdAsync(Textpage.Id, true);
        AssertTextPage(textPage);
        AssertTextPage(textPage2);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Exactly(1));
    }

    [Test]
    public async Task Synchronous_Lookup_By_Key_Reads_The_Database_Synchronously()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");

        IPublishedContent? textPage = _mockedCache.GetById(true, Textpage.Key);

        AssertTextPage(textPage);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSource(Textpage.Key, true), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task Synchronous_Lookup_By_Id_Reads_The_Database_Synchronously()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");

        IPublishedContent? textPage = _mockedCache.GetById(true, Textpage.Id);

        AssertTextPage(textPage);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSource(Textpage.Key, true), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task Synchronous_Batched_Lookup_Reads_The_Database_Synchronously()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        IReadOnlyList<IPublishedContent> result = _documentCacheService.GetByKeys([Textpage.Key, Guid.NewGuid()], false);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(Textpage.Key, result[0].Key);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSources(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task Synchronous_Batched_Preview_Lookup_Rereads_Refused_Drafts_Synchronously()
    {
        DocumentCacheService refusingCacheService = CreateDraftRefusingCacheService();

        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        IReadOnlyList<IPublishedContent> result = refusingCacheService.GetByKeys([Textpage.Key], true);

        // The refused draft is replaced by the published version, and both reads stay synchronous.
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(Textpage.Key, result[0].Key);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSources(It.IsAny<IEnumerable<Guid>>(), true), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSources(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Never);
    }

    // The synchronous members block on these tasks, so with no distributed cache to wait for they must have
    // completed by the time they are returned. A task that has not means some step of the shared read logic
    // awaited asynchronous work, and synchronous callers are blocking on it again.
    [TestCase(true)]
    [TestCase(false)]
    public async Task Synchronous_Read_Logic_Completes_Synchronously_On_A_Cache_Miss(bool preview)
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        Task<IPublishedContent?> task = ((DocumentCacheService)_documentCacheService).GetByKeyWithSynchronousReadsAsync(Textpage.Key, preview);

        Assert.IsTrue(task.IsCompleted);
        Assert.AreEqual(Textpage.Key, (await task)?.Key);
    }

    [Test]
    public async Task Synchronous_Read_Logic_Completes_Synchronously_When_Rereading_A_Refused_Draft()
    {
        DocumentCacheService refusingCacheService = CreateDraftRefusingCacheService();

        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        Task<IPublishedContent?> task = refusingCacheService.GetByKeyWithSynchronousReadsAsync(Textpage.Key, true);

        Assert.IsTrue(task.IsCompleted);
        Assert.AreEqual(Textpage.Key, (await task)?.Key);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Synchronous_Batched_Read_Logic_Completes_Synchronously_On_A_Cache_Miss(bool preview)
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        Task<IReadOnlyList<IPublishedContent>> task = ((DocumentCacheService)_documentCacheService).GetByKeysWithSynchronousReadsAsync([Textpage.Key], preview);

        Assert.IsTrue(task.IsCompleted);
        Assert.AreEqual(Textpage.Key, (await task).Single().Key);
    }

    [Test]
    public async Task Synchronous_Batched_Read_Logic_Completes_Synchronously_When_Rereading_Refused_Drafts()
    {
        DocumentCacheService refusingCacheService = CreateDraftRefusingCacheService();

        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        Task<IReadOnlyList<IPublishedContent>> task = refusingCacheService.GetByKeysWithSynchronousReadsAsync([Textpage.Key], true);

        Assert.IsTrue(task.IsCompleted);
        Assert.AreEqual(Textpage.Key, (await task).Single().Key);
    }

    private DocumentCacheService CreateDraftRefusingCacheService()
    {
        var mockedPublishedStatusService = new Mock<IPublishStatusQueryService>();
        mockedPublishedStatusService.Setup(x => x.IsDocumentPublishedInAnyCulture(It.IsAny<Guid>())).Returns(true);
        mockedPublishedStatusService.Setup(x => x.HasPublishedAncestorPath(It.IsAny<Guid>())).Returns(true);

        return new DocumentCacheService(
            _mockDatabaseCacheRepository.Object,
            GetRequiredService<IIdKeyMap>(),
            GetRequiredService<ICoreScopeProvider>(),
            GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>(),
            GetRequiredService<IPublishedContentFactory>(),
            GetRequiredService<ICacheNodeFactory>(),
            GetSeedProviders(mockedPublishedStatusService.Object),
            new OptionsWrapper<CacheSettings>(new CacheSettings()),
            GetRequiredService<IPublishedModelFactory>(),
            GetRequiredService<IPreviewService>(),
            mockedPublishedStatusService.Object,
            new NullLogger<DocumentCacheService>(),
            new ConvertedPublishedContentCacheFactory(null, new NullLogger<ConvertedPublishedContentCacheFactory>()),
            Mock.Of<IPreviewAccessEvaluator>(evaluator => evaluator.CanPreviewDocument(It.IsAny<IPublishedContent>()) == false),
            Mock.Of<IContentCacheDataSerializerFactory>(),
            AppCaches.NoCache);
    }

    [Test]
    public async Task Content_Is_Seeded_By_Id()
    {
        var schedule = new CulturePublishScheduleModel
        {
            Culture = Constants.System.InvariantCulture,
        };

        var publishResult = await ContentPublishingService.PublishAsync(Textpage.Key, [schedule], Constants.Security.SuperUserKey);
        Assert.IsTrue(publishResult.Success);
        Textpage.Published = true;
        await _documentCacheService.DeleteItemAsync(Textpage);

        _cacheSettings.ContentTypeKeys = [ Textpage.ContentType.Key ];
        await _documentCacheService.SeedAsync(CancellationToken.None);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Exactly(1));

        var textPage = await _mockedCache.GetByIdAsync(Textpage.Id);
        AssertTextPage(textPage);

        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Exactly(1));
    }

    [Test]
    public async Task Content_Is_Seeded_By_Key()
    {
        var schedule = new CulturePublishScheduleModel
        {
            Culture = Constants.System.InvariantCulture,
        };

        var publishResult = await ContentPublishingService.PublishAsync(Textpage.Key, [schedule], Constants.Security.SuperUserKey);
        Assert.IsTrue(publishResult.Success);
        Textpage.Published = true;
        await _documentCacheService.DeleteItemAsync(Textpage);

        _cacheSettings.ContentTypeKeys = [ Textpage.ContentType.Key ];
        await _documentCacheService.SeedAsync(CancellationToken.None);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Exactly(1));
        var textPage = await _mockedCache.GetByIdAsync(Textpage.Key);
        AssertTextPage(textPage);

        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Exactly(1));
    }

    [Test]
    public async Task Content_Is_Not_Seeded_If_Unpblished_By_Id()
    {

        await _documentCacheService.DeleteItemAsync(Textpage);

        _cacheSettings.ContentTypeKeys = [ Textpage.ContentType.Key ];
        await _documentCacheService.SeedAsync(CancellationToken.None);
        var textPage = await _mockedCache.GetByIdAsync(Textpage.Id, true);
        AssertTextPage(textPage);

        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Exactly(1));
    }

    [Test]
    public async Task Content_Is_Not_Seeded_If_Unpublished_By_Key()
    {
        _cacheSettings.ContentTypeKeys = [ Textpage.ContentType.Key ];
        await _documentCacheService.DeleteItemAsync(Textpage);

        await _documentCacheService.SeedAsync(CancellationToken.None);
        var textPage = await _mockedCache.GetByIdAsync(Textpage.Key, true);
        AssertTextPage(textPage);

        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Exactly(1));
    }

    [Test]
    public async Task GetByKeysAsync_BatchesDatabaseRead_AndNeverCallsSinglePerItem()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        // A set of cold keys (only Textpage resolves against the mocked batch).
        var keys = new[] { Textpage.Key, Guid.NewGuid(), Guid.NewGuid() };

        IReadOnlyList<IPublishedContent> result = await _documentCacheService.GetByKeysAsync(keys, false);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(Textpage.Key, result[0].Key);

        // The single batched query is used; the per-item single query is never called.
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeysAsync_PopulatesMemoryCache_SoSubsequentReadsDoNotHitDatabase()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        _ = await _documentCacheService.GetByKeysAsync([Textpage.Key], false);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);

        // Now served from the in-memory (L0) cache — the sync fast path hits.
        Assert.IsTrue(_documentCacheService.TryGetCached(Textpage.Key, false, out IPublishedContent? cached));
        Assert.IsNotNull(cached);

        // And a further retrieval makes no additional database call.
        var again = await _mockedCache.GetByIdAsync(Textpage.Key, false);
        Assert.IsNotNull(again);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeysAsync_HonoursCachedNull_WithoutQueryingDatabase()
    {
        Guid missingKey = Guid.NewGuid();

        // Nothing in the database for this key, so the per-key read-through caches a null against it.
        _mockDatabaseCacheRepository.Setup(x => x.GetContentSourceAsync(missingKey, false)).ReturnsAsync((ContentCacheNode?)null);
        _mockDatabaseCacheRepository
            .Setup(x => x.GetContentSourcesAsync(It.Is<IEnumerable<Guid>>(keys => keys.Contains(missingKey)), false))
            .ReturnsAsync(Array.Empty<ContentCacheNode>());

        Assert.IsNull(await _documentCacheService.GetByKeyAsync(missingKey, false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(missingKey, false), Times.Once);

        IReadOnlyList<IPublishedContent> result = await _documentCacheService.GetByKeysAsync([missingKey], false);

        // A cached null means "already known to resolve to nothing", so the batched path has to serve it
        // from the cache as the per-key path does. Re-reading such a key on every request is the
        // regression reported in #18869.
        Assert.IsEmpty(result);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeysAsync_CachesNull_ForKeysTheDatabaseDoesNotReturn()
    {
        Guid unpublishedKey = Guid.NewGuid();

        // Nothing published for this key (e.g. an unpublished child passed by a Children("*") traversal).
        _mockDatabaseCacheRepository
            .Setup(x => x.GetContentSourcesAsync(It.Is<IEnumerable<Guid>>(keys => keys.Contains(unpublishedKey)), false))
            .ReturnsAsync(Array.Empty<ContentCacheNode>());

        Assert.IsEmpty(await _documentCacheService.GetByKeysAsync([unpublishedKey], false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);

        // The batched read caches the null itself, as the per-key read-through does, so neither path
        // goes back to the database for this key.
        Assert.IsEmpty(await _documentCacheService.GetByKeysAsync([unpublishedKey], false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);

        Assert.IsNull(await _documentCacheService.GetByKeyAsync(unpublishedKey, false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(unpublishedKey, It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeys_CachesNull_ForKeysTheDatabaseDoesNotReturn()
    {
        Guid unpublishedKey = Guid.NewGuid();

        _mockDatabaseCacheRepository
            .Setup(x => x.GetContentSources(It.Is<IEnumerable<Guid>>(keys => keys.Contains(unpublishedKey)), false))
            .Returns(Array.Empty<ContentCacheNode>());

        Assert.IsEmpty(_documentCacheService.GetByKeys([unpublishedKey], false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSources(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);

        // The synchronous batched read caches the null as the asynchronous one does, so neither path goes back
        // to the database for this key.
        Assert.IsEmpty(_documentCacheService.GetByKeys([unpublishedKey], false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSources(It.IsAny<IEnumerable<Guid>>(), false), Times.Once);

        Assert.IsNull(_documentCacheService.GetByKey(unpublishedKey, false));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSource(unpublishedKey, It.IsAny<bool>()), Times.Never);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeysAsync_Preview_PopulatesHybridCache_SoSubsequentReadsDoNotHitDatabase()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        var reporter = (IMemoryCacheSizeReporter)_documentCacheService;
        long convertedCountBefore = reporter.GetApproximateCount();

        IReadOnlyList<IPublishedContent> result = await _documentCacheService.GetByKeysAsync([Textpage.Key], true);
        Assert.AreEqual(1, result.Count);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), true), Times.Once);

        // The draft is cached as the per-key read-through caches it, so neither path goes back to the database.
        result = await _documentCacheService.GetByKeysAsync([Textpage.Key], true);
        Assert.AreEqual(1, result.Count);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), true), Times.Once);

        Assert.IsNotNull(await _mockedCache.GetByIdAsync(Textpage.Key, true));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);

        // Drafts are held in the HybridCache only; the converted (L0) cache stays published-only.
        Assert.AreEqual(convertedCountBefore, reporter.GetApproximateCount());
    }

    [Test]
    public async Task GetByKeysAsync_Preview_CachesNull_ForKeysTheDatabaseDoesNotReturn()
    {
        Guid missingKey = Guid.NewGuid();

        _mockDatabaseCacheRepository
            .Setup(x => x.GetContentSourcesAsync(It.Is<IEnumerable<Guid>>(keys => keys.Contains(missingKey)), true))
            .ReturnsAsync(Array.Empty<ContentCacheNode>());

        Assert.IsEmpty(await _documentCacheService.GetByKeysAsync([missingKey], true));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), true), Times.Once);

        Assert.IsEmpty(await _documentCacheService.GetByKeysAsync([missingKey], true));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), true), Times.Once);

        Assert.IsNull(await _documentCacheService.GetByKeyAsync(missingKey, true));
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(missingKey, It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeysAsync_DoesNotCacheNull_WhenContentExistsButAncestorCheckFails()
    {
        var ancestorCheckReturnsTrue = false;
        DocumentCacheService controlledCacheService = CreateControllableCacheService(() => ancestorCheckReturnsTrue);

        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        // The database returns the node but the ancestor check fails, so the batched read resolves nothing.
        Assert.IsEmpty(await controlledCacheService.GetByKeysAsync([Textpage.Key], false));

        // Once the ancestor check passes the node must be found: no null was cached by the first read.
        ancestorCheckReturnsTrue = true;
        IReadOnlyList<IPublishedContent> result = await controlledCacheService.GetByKeysAsync([Textpage.Key], false);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(Textpage.Key, result[0].Key);
    }

    [Test]
    public async Task SeedAsync_DoesNotCacheNull_WhenContentExistsButAncestorCheckFails()
    {
        var ancestorCheckReturnsTrue = false;
        var seedProvider = new Mock<IDocumentSeedKeyProvider>();
        seedProvider.Setup(x => x.GetSeedKeys()).Returns(new HashSet<Guid> { Textpage.Key });
        DocumentCacheService controlledCacheService = CreateControllableCacheService(
            () => ancestorCheckReturnsTrue,
            [seedProvider.Object]);

        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        // The database returns the node during seeding but the ancestor check fails, so nothing is cached.
        await controlledCacheService.SeedAsync(CancellationToken.None);
        Assert.IsFalse(await controlledCacheService.HasContentByIdAsync(Textpage.Id));

        // Once the ancestor check passes the node must be found: seeding must not cache null.
        ancestorCheckReturnsTrue = true;
        IReadOnlyList<IPublishedContent> result = await controlledCacheService.GetByKeysAsync([Textpage.Key], false);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(Textpage.Key, result[0].Key);
    }

    private DocumentCacheService CreateControllableCacheService(
        Func<bool> ancestorCheck,
        IEnumerable<IDocumentSeedKeyProvider>? seedProviders = null)
    {
        var controllableMock = new Mock<IPublishStatusQueryService>();
        controllableMock.Setup(x => x.IsDocumentPublishedInAnyCulture(It.IsAny<Guid>())).Returns(true);
        controllableMock.Setup(x => x.HasPublishedAncestorPath(It.IsAny<Guid>())).Returns(ancestorCheck);

        return new DocumentCacheService(
            _mockDatabaseCacheRepository.Object,
            GetRequiredService<IIdKeyMap>(),
            GetRequiredService<ICoreScopeProvider>(),
            GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>(),
            GetRequiredService<IPublishedContentFactory>(),
            GetRequiredService<ICacheNodeFactory>(),
            seedProviders ?? GetSeedProviders(controllableMock.Object),
            new OptionsWrapper<CacheSettings>(new CacheSettings()),
            GetRequiredService<IPublishedModelFactory>(),
            GetRequiredService<IPreviewService>(),
            controllableMock.Object,
            new NullLogger<DocumentCacheService>(),
            new ConvertedPublishedContentCacheFactory(null, new NullLogger<ConvertedPublishedContentCacheFactory>()),
            Mock.Of<IPreviewAccessEvaluator>(evaluator => evaluator.CanPreviewDocument(It.IsAny<IPublishedContent>())),
            Mock.Of<IContentCacheDataSerializerFactory>(),
            AppCaches.NoCache);
    }

    [Test]
    public async Task GetByKeysAsync_EmptyInput_ReturnsEmpty()
    {
        IReadOnlyList<IPublishedContent> result = await _documentCacheService.GetByKeysAsync(Array.Empty<Guid>(), false);

        Assert.IsEmpty(result);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<bool>()), Times.Never);
        _mockDatabaseCacheRepository.Verify(x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task GetByKeysAsync_DuplicateKeys_ResolveToSameItemAtEveryOccurrence()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        // A batched lookup preserves input multiplicity rather than collapsing duplicates, while only
        // looking the key up once against the database.
        var keys = new[] { Textpage.Key, Textpage.Key };

        IReadOnlyList<IPublishedContent> result = await _documentCacheService.GetByKeysAsync(keys, false);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(Textpage.Key, result[0].Key);
        Assert.AreEqual(Textpage.Key, result[1].Key);

        _mockDatabaseCacheRepository.Verify(
            x => x.GetContentSourcesAsync(It.Is<IEnumerable<Guid>>(k => k.Count() == 1 && k.Contains(Textpage.Key)), false),
            Times.Once);
    }

    [Test]
    public async Task GetByKeysAsync_PreservesInputOrder_AcrossMixedCacheHits()
    {
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");
        await hybridCache.RemoveAsync($"{Subpage.Key}");
        await hybridCache.RemoveAsync($"{Subpage2.Key}");

        var nodesByKey = new Dictionary<Guid, ContentCacheNode>
        {
            [Textpage.Key] = BuildCacheNode(Textpage),
            [Subpage.Key] = BuildCacheNode(Subpage),
            [Subpage2.Key] = BuildCacheNode(Subpage2),
        };

        _mockDatabaseCacheRepository
            .Setup(x => x.GetContentSourceAsync(It.IsAny<Guid>(), false))
            .ReturnsAsync((Guid key, bool _) => nodesByKey.GetValueOrDefault(key));
        _mockDatabaseCacheRepository
            .Setup(x => x.GetContentSourcesAsync(It.IsAny<IEnumerable<Guid>>(), false))
            .ReturnsAsync((IEnumerable<Guid> keys, bool _) => keys.Where(nodesByKey.ContainsKey).Select(k => nodesByKey[k]));

        // Warm Subpage into L0 ahead of time; Textpage and Subpage2 stay cold, so the batched call below
        // resolves a mix of tiers in one go.
        _ = await _documentCacheService.GetByKeyAsync(Subpage.Key, false);

        Guid[] requestOrder = [Subpage2.Key, Subpage.Key, Textpage.Key];
        IReadOnlyList<IPublishedContent> result = await _documentCacheService.GetByKeysAsync(requestOrder, false);

        CollectionAssert.AreEqual(requestOrder, result.Select(x => x.Key));
    }

    [Test]
    public async Task RefreshMemoryCache_Fetches_Draft_And_Published()
    {
        // Arrange
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

        // Clear both draft and published cache entries.
        await hybridCache.RemoveAsync($"{Textpage.Key}+draft");
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        // Act
        await _documentCacheService.RefreshMemoryCacheAsync(Textpage.Key);

        // Assert - verify only a single call was made to the combined method for retrieving both states.
        _mockDatabaseCacheRepository.Verify(
            x => x.GetContentSourceForPublishStatesAsync(Textpage.Key),
            Times.Exactly(1));

        // Verify individual GetContentSourceAsync was NOT called
        _mockDatabaseCacheRepository.Verify(
            x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()),
            Times.Never);

        // Verify content is now cached - fetching should not hit the repository again.
        var draftPage = await _mockedCache.GetByIdAsync(Textpage.Key, true);
        var publishedPage = await _mockedCache.GetByIdAsync(Textpage.Key, false);

        Assert.IsNotNull(draftPage);
        Assert.IsNotNull(publishedPage);
        Assert.AreEqual(Textpage.Name, draftPage.Name);
        Assert.AreEqual(Textpage.Name, publishedPage.Name);

        // Verify no additional repository calls were made (content served from cache).
        _mockDatabaseCacheRepository.Verify(
            x => x.GetContentSourceAsync(It.IsAny<Guid>(), It.IsAny<bool>()),
            Times.Never);
        _mockDatabaseCacheRepository.Verify(
            x => x.GetContentSourceForPublishStatesAsync(It.IsAny<Guid>()),
            Times.Exactly(1));
    }

    [Test]
    public async Task Null_Is_Not_Cached_When_Content_Exists_But_Ancestor_Check_Fails()
    {
        // Arrange - create a new DocumentCacheService with a controllable HasPublishedAncestorPath mock.
        var ancestorCheckReturnsTrue = false;

        var controllableMock = new Mock<IPublishStatusQueryService>();
        controllableMock.Setup(x => x.IsDocumentPublishedInAnyCulture(It.IsAny<Guid>())).Returns(true);
        controllableMock.Setup(x => x.HasPublishedAncestorPath(It.IsAny<Guid>()))
            .Returns(() => ancestorCheckReturnsTrue);

        var controlledCacheService = new DocumentCacheService(
            _mockDatabaseCacheRepository.Object,
            GetRequiredService<IIdKeyMap>(),
            GetRequiredService<ICoreScopeProvider>(),
            GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>(),
            GetRequiredService<IPublishedContentFactory>(),
            GetRequiredService<ICacheNodeFactory>(),
            GetSeedProviders(controllableMock.Object),
            new OptionsWrapper<CacheSettings>(new CacheSettings()),
            GetRequiredService<IPublishedModelFactory>(),
            GetRequiredService<IPreviewService>(),
            controllableMock.Object,
            new NullLogger<DocumentCacheService>(),
            new ConvertedPublishedContentCacheFactory(null, new NullLogger<ConvertedPublishedContentCacheFactory>()),
            Mock.Of<IPreviewAccessEvaluator>(evaluator => evaluator.CanPreviewDocument(It.IsAny<IPublishedContent>())),
            Mock.Of<IContentCacheDataSerializerFactory>(),
            AppCaches.NoCache);

        var controlledCache = new DocumentCache(
            controlledCacheService,
            GetRequiredService<IPublishedContentTypeCache>(),
            GetRequiredService<IDocumentNavigationQueryService>(),
            GetRequiredService<IDocumentUrlService>(),
            new Lazy<IPublishedUrlProvider>(GetRequiredService<IPublishedUrlProvider>));

        // Clear any existing cache entry for this key.
        var hybridCache = GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();
        await hybridCache.RemoveAsync($"{Textpage.Key}");

        // Act 1 - ancestor check returns false, so GetByKeyAsync should return null.
        var firstResult = await controlledCache.GetByIdAsync(Textpage.Key, false);
        Assert.IsNull(firstResult, "First call should return null when ancestor check fails");

        // Act 2 - now the ancestor check returns true.
        ancestorCheckReturnsTrue = true;
        var secondResult = await controlledCache.GetByIdAsync(Textpage.Key, false);

        // Assert - the null from step 1 should NOT have been cached, so step 2 should
        // hit the database again and return the content.
        Assert.IsNotNull(secondResult, "Second call should return content because null should not have been cached when ancestor check failed");
    }

    private static ContentCacheNode BuildCacheNode(Content content) =>
        new()
        {
            ContentTypeId = content.ContentTypeId,
            CreatorId = content.CreatorId,
            CreateDate = content.CreateDate,
            Id = content.Id,
            Key = content.Key,
            SortOrder = content.SortOrder,
            Data = new ContentData(
                content.Name,
                null,
                1,
                content.UpdateDate,
                content.CreatorId,
                -1,
                false,
                new Dictionary<string, PropertyData[]>(),
                null),
            IsDraft = false,
        };

    private void AssertTextPage(IPublishedContent textPage)
    {
        Assert.Multiple(() =>
        {
            Assert.IsNotNull(textPage);
            Assert.AreEqual(Textpage.Name, textPage.Name);
            Assert.AreEqual(Textpage.Published, textPage.IsPublished());
        });
        AssertProperties(Textpage.Properties, textPage.Properties);
    }

    private void AssertProperties(IPropertyCollection propertyCollection, IEnumerable<IPublishedProperty> publishedProperties)
    {
        foreach (var prop in propertyCollection)
        {
            AssertProperty(prop, publishedProperties.First(x => x.Alias == prop.Alias));
        }
    }

    private void AssertProperty(IProperty property, IPublishedProperty publishedProperty)
    {
        Assert.Multiple(() =>
        {
            Assert.AreEqual(property.Alias, publishedProperty.Alias);
            Assert.AreEqual(property.PropertyType.Alias, publishedProperty.PropertyType.Alias);
        });
    }
}
