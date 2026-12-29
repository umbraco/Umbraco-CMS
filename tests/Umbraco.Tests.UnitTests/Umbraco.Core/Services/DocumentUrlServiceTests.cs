using System.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class DocumentUrlServiceTests
{
    #region ConvertToCacheModel Tests

    [Test]
    public void ConvertToCacheModel_Converts_Single_Document_With_Single_Segment_To_Expected_Cache_Model()
    {
        var documentKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1,
                UrlSegment = "test-segment",
            },
        };
        var cacheModels = DocumentUrlService.ConvertToCacheModel(segments).ToList();

        Assert.That(cacheModels, Has.Count.EqualTo(1));
        Assert.That(cacheModels[0].Key.DocumentKey, Is.EqualTo(documentKey));
        Assert.That(cacheModels[0].Key.LanguageId, Is.EqualTo(1));
        Assert.That(cacheModels[0].Key.IsDraft, Is.False);
        Assert.That(cacheModels[0].Cache.PrimarySegment, Is.EqualTo("test-segment"));
        Assert.That(cacheModels[0].Cache.AlternateSegments, Is.Null);
    }

    [Test]
    public void ConvertToCacheModel_Converts_Multiple_Documents_With_Single_Segment_To_Expected_Cache_Model()
    {
        var documentKey1 = Guid.NewGuid();
        var documentKey2 = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey1,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1,
                UrlSegment = "test-segment",
            },
            new()
            {
                DocumentKey = documentKey2,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1,
                UrlSegment = "test-segment-2",
            },
        };
        var cacheModels = DocumentUrlService.ConvertToCacheModel(segments).ToList();

        Assert.That(cacheModels, Has.Count.EqualTo(2));

        var model1 = cacheModels.First(m => m.Key.DocumentKey == documentKey1);
        var model2 = cacheModels.First(m => m.Key.DocumentKey == documentKey2);

        Assert.That(model1.Key.LanguageId, Is.EqualTo(1));
        Assert.That(model2.Key.LanguageId, Is.EqualTo(1));
        Assert.That(model1.Cache.PrimarySegment, Is.EqualTo("test-segment"));
        Assert.That(model2.Cache.PrimarySegment, Is.EqualTo("test-segment-2"));
        Assert.That(model1.Cache.AlternateSegments, Is.Null);
        Assert.That(model2.Cache.AlternateSegments, Is.Null);
    }

    [Test]
    public void ConvertToCacheModel_Converts_Single_Document_With_Multiple_Segments_To_Expected_Cache_Model()
    {
        var documentKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1,
                UrlSegment = "test-segment",
            },
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = false,
                LanguageId = 1,
                UrlSegment = "test-segment-2",
            },
        };
        var cacheModels = DocumentUrlService.ConvertToCacheModel(segments).ToList();

        Assert.That(cacheModels, Has.Count.EqualTo(1));
        Assert.That(cacheModels[0].Key.DocumentKey, Is.EqualTo(documentKey));
        Assert.That(cacheModels[0].Key.LanguageId, Is.EqualTo(1));
        Assert.That(cacheModels[0].Cache.PrimarySegment, Is.EqualTo("test-segment"));
        Assert.That(cacheModels[0].Cache.AlternateSegments, Is.Not.Null);
        Assert.That(cacheModels[0].Cache.AlternateSegments!.Length, Is.EqualTo(1));
        Assert.That(cacheModels[0].Cache.AlternateSegments[0], Is.EqualTo("test-segment-2"));
    }

    [Test]
    public void ConvertToCacheModel_Performance_Test()
    {
        const int NumberOfSegments = 1;
        var segments = Enumerable.Range(0, NumberOfSegments)
            .Select((x, i) => new PublishedDocumentUrlSegment
            {
                DocumentKey = Guid.NewGuid(),
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1,
                UrlSegment = $"test-segment-{x + 1}",
            });
        var cacheModels = DocumentUrlService.ConvertToCacheModel(segments).ToList();

        Assert.That(cacheModels, Has.Count.EqualTo(NumberOfSegments));

        // Benchmarking (for NumberOfSegments = 50000):
        //  - Initial implementation (15.4): ~28s
        //  - Previous implementation (versions 15.5 through 17.0, optimized algorithm): ~75ms
        //  - Current implementation (17.1+, refactored for memory optimization, same performance as previous): ~75ms
    }

    [Test]
    public void ConvertToCacheModel_Handles_Null_LanguageId_For_Invariant_Content()
    {
        var documentKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = null, // Invariant content uses NULL
                UrlSegment = "test-segment",
            },
        };
        var cacheModels = DocumentUrlService.ConvertToCacheModel(segments).ToList();

        Assert.That(cacheModels, Has.Count.EqualTo(1));
        Assert.That(cacheModels[0].Key.DocumentKey, Is.EqualTo(documentKey));
        Assert.That(cacheModels[0].Key.LanguageId, Is.Null, "Invariant content should have NULL LanguageId");
        Assert.That(cacheModels[0].Key.IsDraft, Is.False);
        Assert.That(cacheModels[0].Cache.PrimarySegment, Is.EqualTo("test-segment"));
        Assert.That(cacheModels[0].Cache.AlternateSegments, Is.Null);
    }

    [Test]
    public void ConvertToCacheModel_Handles_Mixed_Invariant_And_Variant_Content()
    {
        var invariantDocKey = Guid.NewGuid();
        var variantDocKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = invariantDocKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = null, // Invariant content
                UrlSegment = "invariant-segment",
            },
            new()
            {
                DocumentKey = variantDocKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1, // Variant content
                UrlSegment = "variant-segment",
            },
        };
        var cacheModels = DocumentUrlService.ConvertToCacheModel(segments).ToList();

        Assert.That(cacheModels, Has.Count.EqualTo(2));

        var invariantModel = cacheModels.First(m => m.Key.DocumentKey == invariantDocKey);
        var variantModel = cacheModels.First(m => m.Key.DocumentKey == variantDocKey);

        Assert.That(invariantModel.Key.LanguageId, Is.Null, "Invariant content should have NULL LanguageId");
        Assert.That(variantModel.Key.LanguageId, Is.EqualTo(1), "Variant content should have specific LanguageId");
        Assert.That(invariantModel.Cache.PrimarySegment, Is.EqualTo("invariant-segment"));
        Assert.That(variantModel.Cache.PrimarySegment, Is.EqualTo("variant-segment"));
    }

    #endregion

    #region CreateOrUpdateUrlSegmentsAsync Tests

    /// <summary>
    /// Creates a DocumentUrlService for testing with mocked dependencies.
    /// </summary>
    private static (DocumentUrlService Service, Mock<IDocumentUrlRepository> Repository) CreateDocumentUrlServiceWithMocks(
        UrlSegmentProviderCollection urlSegmentProviderCollection,
        IEnumerable<ILanguage> languages,
        ServerRole serverRole = ServerRole.Single)
    {
        var loggerMock = Mock.Of<ILogger<DocumentUrlService>>();
        var documentUrlRepositoryMock = new Mock<IDocumentUrlRepository>();
        var documentRepositoryMock = Mock.Of<IDocumentRepository>();
        var globalSettingsMock = Options.Create(new GlobalSettings());
        var webRoutingSettingsMock = Options.Create(new WebRoutingSettings());
        var contentServiceMock = Mock.Of<IContentService>();

        var languageServiceMock = new Mock<ILanguageService>();
        languageServiceMock.Setup(x => x.GetAllAsync()).ReturnsAsync(languages);

        var keyValueServiceMock = Mock.Of<IKeyValueService>();
        var idKeyMapMock = Mock.Of<IIdKeyMap>();
        var documentNavigationQueryServiceMock = Mock.Of<IDocumentNavigationQueryService>();
        var publishStatusQueryServiceMock = Mock.Of<IDocumentPublishStatusQueryService>();
        var domainCacheServiceMock = Mock.Of<IDomainCacheService>();
        var defaultCultureAccessorMock = Mock.Of<IDefaultCultureAccessor>();

        var serverRoleAccessorMock = new Mock<IServerRoleAccessor>();
        serverRoleAccessorMock.Setup(x => x.CurrentServerRole).Returns(serverRole);

        var scopeContextMock = new Mock<IScopeContext>();
        var coreScopeMock = new Mock<ICoreScope>();
        coreScopeMock.Setup(x => x.Complete());

        var coreScopeProviderMock = new Mock<ICoreScopeProvider>();
        coreScopeProviderMock.Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(coreScopeMock.Object);
        coreScopeProviderMock.Setup(x => x.Context).Returns(scopeContextMock.Object);

        var service = new DocumentUrlService(
            loggerMock,
            documentUrlRepositoryMock.Object,
            documentRepositoryMock,
            coreScopeProviderMock.Object,
            globalSettingsMock,
            webRoutingSettingsMock,
            urlSegmentProviderCollection,
            contentServiceMock,
            new DefaultShortStringHelper(new DefaultShortStringHelperConfig()),
            languageServiceMock.Object,
            keyValueServiceMock,
            idKeyMapMock,
            documentNavigationQueryServiceMock,
            publishStatusQueryServiceMock,
            domainCacheServiceMock,
            defaultCultureAccessorMock,
            serverRoleAccessorMock.Object);

        return (service, documentUrlRepositoryMock);
    }

    /// <summary>
    /// Creates a mock IContent with the specified configuration.
    /// </summary>
    private static Mock<IContent> CreateMockContent(Guid key, bool variesByCulture, bool isPublished, bool isTrashed = false)
    {
        // IContent.ContentType returns ISimpleContentType, and VariesByCulture() is an extension method
        // that checks the Variations property, so we need to mock Variations correctly.
        var contentTypeMock = new Mock<ISimpleContentType>();
        contentTypeMock.Setup(x => x.Variations).Returns(variesByCulture ? ContentVariation.Culture : ContentVariation.Nothing);

        var contentMock = new Mock<IContent>();
        contentMock.Setup(x => x.Key).Returns(key);
        contentMock.Setup(x => x.ContentType).Returns(contentTypeMock.Object);
        contentMock.Setup(x => x.Published).Returns(isPublished);
        contentMock.Setup(x => x.Trashed).Returns(isTrashed);
        contentMock.Setup(x => x.Name).Returns("Test Content");

        return contentMock;
    }

    /// <summary>
    /// Creates a mock ILanguage.
    /// </summary>
    private static ILanguage CreateMockLanguage(int id, string isoCode)
    {
        var languageMock = new Mock<ILanguage>();
        languageMock.Setup(x => x.Id).Returns(id);
        languageMock.Setup(x => x.IsoCode).Returns(isoCode);
        return languageMock.Object;
    }

    /// <summary>
    /// Creates a URL segment provider that returns a fixed segment for all cultures.
    /// </summary>
    private static IUrlSegmentProvider CreateFixedSegmentProvider(string segment)
    {
        var providerMock = new Mock<IUrlSegmentProvider>();
        providerMock.Setup(x => x.GetUrlSegment(It.IsAny<IContentBase>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .Returns(segment);
        providerMock.Setup(x => x.AllowAdditionalSegments).Returns(false);
        return providerMock.Object;
    }

    /// <summary>
    /// Creates a URL segment provider that returns different segments based on culture.
    /// </summary>
    private static IUrlSegmentProvider CreateCultureSpecificSegmentProvider(Dictionary<string?, string> cultureToSegment)
    {
        var providerMock = new Mock<IUrlSegmentProvider>();
        providerMock.Setup(x => x.GetUrlSegment(It.IsAny<IContentBase>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .Returns<IContentBase, bool, string?>((_, _, culture) =>
                cultureToSegment.TryGetValue(culture, out var segment) ? segment : "default-segment");
        providerMock.Setup(x => x.AllowAdditionalSegments).Returns(false);
        return providerMock.Object;
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_VariantContent_Stores_PerLanguage()
    {
        // Arrange
        var languages = new List<ILanguage>
        {
            CreateMockLanguage(1, "en-US"),
            CreateMockLanguage(2, "fr-FR"),
        };

        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        var documentKey = Guid.NewGuid();
        var contentMock = CreateMockContent(documentKey, variesByCulture: true, isPublished: true);

        // Set up variant content - needs culture-specific published info
        var publishCultureInfos = new ContentCultureInfosCollection();
        publishCultureInfos.AddOrUpdate("en-US", "English Name", DateTime.Now);
        publishCultureInfos.AddOrUpdate("fr-FR", "French Name", DateTime.Now);
        contentMock.Setup(x => x.PublishCultureInfos).Returns(publishCultureInfos);

        List<PublishedDocumentUrlSegment>? savedSegments = null;
        repositoryMock.Setup(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()))
            .Callback<IEnumerable<PublishedDocumentUrlSegment>>(segments => savedSegments = segments.ToList());

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert
        repositoryMock.Verify(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()), Times.Once);

        Assert.That(savedSegments, Is.Not.Null);
        Assert.That(savedSegments, Has.Count.GreaterThan(0), "Should have saved URL segments");

        // Verify all saved segments have specific language IDs (not NULL)
        Assert.That(
            savedSegments!.All(s => s.LanguageId.HasValue),
            Is.True,
            "Variant content should have specific LanguageId values (not NULL)");

        // Should have segments for both languages
        var languageIds = savedSegments.Select(s => s.LanguageId).Distinct().ToList();
        Assert.That(languageIds, Does.Contain(1), "Should have segments for en-US (language ID 1)");
        Assert.That(languageIds, Does.Contain(2), "Should have segments for fr-FR (language ID 2)");
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_InvariantContent_WithIdenticalSegments_Stores_NullLanguageId()
    {
        // Arrange
        var languages = new List<ILanguage>
        {
            CreateMockLanguage(1, "en-US"),
            CreateMockLanguage(2, "fr-FR"),
        };

        // Provider returns same segment for all cultures
        var urlSegmentProvider = CreateFixedSegmentProvider("same-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        var documentKey = Guid.NewGuid();
        var contentMock = CreateMockContent(documentKey, variesByCulture: false, isPublished: true);

        List<PublishedDocumentUrlSegment>? savedSegments = null;
        repositoryMock.Setup(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()))
            .Callback<IEnumerable<PublishedDocumentUrlSegment>>(segments => savedSegments = segments.ToList());

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert
        repositoryMock.Verify(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()), Times.Once);

        Assert.That(savedSegments, Is.Not.Null);
        Assert.That(savedSegments, Has.Count.GreaterThan(0), "Should have saved URL segments");

        // Verify all saved segments have NULL language ID
        Assert.That(
            savedSegments!.All(s => s.LanguageId is null),
            Is.True,
            "Invariant content with identical segments should have NULL LanguageId");
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_InvariantContent_WithDifferentSegments_Stores_PerLanguage()
    {
        // Arrange
        var languages = new List<ILanguage>
        {
            CreateMockLanguage(1, "en-US"),
            CreateMockLanguage(2, "fr-FR"),
        };

        // Provider returns different segments for different cultures
        var cultureToSegment = new Dictionary<string?, string>
        {
            { "en-US", "english-segment" },
            { "fr-FR", "french-segment" },
        };
        var urlSegmentProvider = CreateCultureSpecificSegmentProvider(cultureToSegment);
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        var documentKey = Guid.NewGuid();
        var contentMock = CreateMockContent(documentKey, variesByCulture: false, isPublished: true);

        List<PublishedDocumentUrlSegment>? savedSegments = null;
        repositoryMock.Setup(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()))
            .Callback<IEnumerable<PublishedDocumentUrlSegment>>(segments => savedSegments = segments.ToList());

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert
        repositoryMock.Verify(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()), Times.Once);

        Assert.That(savedSegments, Is.Not.Null);
        Assert.That(savedSegments, Has.Count.GreaterThan(0), "Should have saved URL segments");

        // Verify all saved segments have specific language IDs (not NULL)
        Assert.That(
            savedSegments!.All(s => s.LanguageId.HasValue),
            Is.True,
            "Invariant content with different segments should have specific LanguageId values (not NULL)");

        // Should have segments for both languages
        var languageIds = savedSegments.Select(s => s.LanguageId).Distinct().ToList();
        Assert.That(languageIds, Does.Contain(1), "Should have segments for en-US (language ID 1)");
        Assert.That(languageIds, Does.Contain(2), "Should have segments for fr-FR (language ID 2)");
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_InvariantContent_WithSingleLanguage_Stores_NullLanguageId()
    {
        // Arrange - only one language
        var languages = new List<ILanguage>
        {
            CreateMockLanguage(1, "en-US"),
        };

        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        var documentKey = Guid.NewGuid();
        var contentMock = CreateMockContent(documentKey, variesByCulture: false, isPublished: true);

        List<PublishedDocumentUrlSegment>? savedSegments = null;
        repositoryMock.Setup(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()))
            .Callback<IEnumerable<PublishedDocumentUrlSegment>>(segments => savedSegments = segments.ToList());

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert
        repositoryMock.Verify(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()), Times.Once);

        Assert.That(savedSegments, Is.Not.Null);
        Assert.That(savedSegments, Has.Count.GreaterThan(0), "Should have saved URL segments");

        // Verify all saved segments have NULL language ID (single language optimization)
        Assert.That(
            savedSegments!.All(s => s.LanguageId is null),
            Is.True,
            "Invariant content with single language should have NULL LanguageId");
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_EmptyDocuments_DoesNotCallRepository()
    {
        // Arrange
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };

        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync(Array.Empty<IContent>());

        // Assert
        repositoryMock.Verify(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()), Times.Never);
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_TrashedInvariantContent_DoesNotStoreSegments()
    {
        // Arrange
        var languages = new List<ILanguage>
        {
            CreateMockLanguage(1, "en-US"),
            CreateMockLanguage(2, "fr-FR"),
        };

        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        var documentKey = Guid.NewGuid();
        var contentMock = CreateMockContent(documentKey, variesByCulture: false, isPublished: false, isTrashed: true);

        List<PublishedDocumentUrlSegment>? savedSegments = null;
        repositoryMock.Setup(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()))
            .Callback<IEnumerable<PublishedDocumentUrlSegment>>(segments => savedSegments = segments.ToList());

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert - trashed content should not have any segments saved (cache is cleared instead)
        // The repository.Save is still called but with no segments that should be cached
        repositoryMock.Verify(x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()), Times.Never);
    }

    /// <summary>
    /// CreateOrUpdateUrlSegmentsAsync runs for a change made on this server, after the content write has committed
    /// on this server's connection, and no other server persists the segments for that change (they only refresh
    /// their in-memory cache from the instruction). The write must therefore happen whatever the elected server
    /// role: an instance serving the backoffice can hold the Subscriber role (a second backoffice replica, or the
    /// surviving instance during a deployment), and skipping there leaves the document unroutable on every server
    /// after its next restart. Unknown is included because the role is unresolved at boot.
    /// </summary>
    [TestCase(ServerRole.Single)]
    [TestCase(ServerRole.SchedulingPublisher)]
    [TestCase(ServerRole.Subscriber)]
    [TestCase(ServerRole.Unknown)]
    public async Task CreateOrUpdateUrlSegmentsAsync_CallsRepositorySave_ForAnyServerRole(ServerRole role)
    {
        // Arrange
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };

        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(
            urlSegmentProviderCollection, languages, role);

        var contentMock = CreateMockContent(Guid.NewGuid(), variesByCulture: false, isPublished: true);

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert
        repositoryMock.Verify(
            x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()),
            Times.Once,
            $"The {role} role must persist URL segments for changes made on this server.");
    }

    /// <summary>
    /// The start-up rebuild is a database write that no local content change precedes, so it keeps honouring the
    /// Subscriber role, which may be configured against a read-only database (issue #22570).
    /// </summary>
    [Test]
    public async Task RebuildAllUrlsAsync_OnSubscriber_DoesNotCallRepositorySave()
    {
        // Arrange
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };

        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(
            urlSegmentProviderCollection, languages, ServerRole.Subscriber);

        // Act
        await service.RebuildAllUrlsAsync();

        // Assert
        repositoryMock.Verify(
            x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()),
            Times.Never,
            "Subscribers must not rebuild URL segments — the publisher maintains them.");
    }

    /// <summary>
    /// The in-memory URL cache must be refreshed alongside the write, so URL resolution works immediately on the
    /// server that made the change whatever its role. This guards against over-zealous skipping of the deferred
    /// scope-context enlistments.
    /// </summary>
    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_OnSubscriber_StillPopulatesInMemoryCache()
    {
        // Arrange — initialize an empty subscriber service with immediate scope-context enlistment
        // so deferred cache updates apply straight away.
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var service = await CreateInitializedDocumentUrlService(
            segments: Array.Empty<PublishedDocumentUrlSegment>(),
            languages: languages,
            serverRole: ServerRole.Subscriber);

        var documentKey = Guid.NewGuid();
        var contentMock = CreateMockContent(documentKey, variesByCulture: false, isPublished: true);

        // Act
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);

        // Assert — the in-memory lookup resolves without waiting for a cache instruction.
        var resolved = service.GetUrlSegment(documentKey, "en-US", isDraft: false);
        Assert.That(
            resolved,
            Is.EqualTo("test-segment"),
            "The in-memory URL cache must be updated so routing works locally straight away.");
    }

    #endregion

    #region GetUrlSegment Tests

    /// <summary>
    /// Creates a DocumentUrlService with its cache populated via <see cref="DocumentUrlService.InitAsync"/>,
    /// suitable for testing <see cref="DocumentUrlService.GetUrlSegment"/> and related lookup methods.
    /// </summary>
    private static async Task<DocumentUrlService> CreateInitializedDocumentUrlService(
        IEnumerable<PublishedDocumentUrlSegment> segments,
        IEnumerable<ILanguage> languages,
        ServerRole serverRole = ServerRole.Single)
    {
        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var loggerMock = Mock.Of<ILogger<DocumentUrlService>>();
        var documentUrlRepositoryMock = new Mock<IDocumentUrlRepository>();
        documentUrlRepositoryMock.Setup(x => x.GetAll()).Returns(segments);

        var documentRepositoryMock = Mock.Of<IDocumentRepository>();
        var globalSettingsMock = Options.Create(new GlobalSettings());
        var webRoutingSettingsMock = Options.Create(new WebRoutingSettings());
        var contentServiceMock = Mock.Of<IContentService>();

        var languageServiceMock = new Mock<ILanguageService>();
        languageServiceMock.Setup(x => x.GetAllAsync()).ReturnsAsync(languages);

        // Return the provider type name so ShouldRebuildUrls() returns false (no rebuild needed).
        var keyValueServiceMock = new Mock<IKeyValueService>();
        keyValueServiceMock.Setup(x => x.GetValue(DocumentUrlService.RebuildKey))
            .Returns(string.Join("|", urlSegmentProviderCollection.Select(x => x.GetType().Name)));

        var idKeyMapMock = Mock.Of<IIdKeyMap>();
        var documentNavigationQueryServiceMock = Mock.Of<IDocumentNavigationQueryService>();
        var publishStatusQueryServiceMock = Mock.Of<IDocumentPublishStatusQueryService>();
        var domainCacheServiceMock = Mock.Of<IDomainCacheService>();
        var defaultCultureAccessorMock = Mock.Of<IDefaultCultureAccessor>();

        // Set up scope context to immediately execute Enlist callbacks so the cache is populated.
        var scopeContextMock = new Mock<IScopeContext>();
        scopeContextMock.Setup(x => x.Enlist<bool>(
                It.IsAny<string>(),
                It.IsAny<Func<bool>>(),
                It.IsAny<Action<bool, bool>?>(),
                It.IsAny<int>()))
            .Returns((string _, Func<bool> creator, Action<bool, bool>? _, int _) => creator());

        var coreScopeMock = new Mock<ICoreScope>();
        coreScopeMock.Setup(x => x.Complete());

        var coreScopeProviderMock = new Mock<ICoreScopeProvider>();
        coreScopeProviderMock.Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(coreScopeMock.Object);
        coreScopeProviderMock.Setup(x => x.Context).Returns(scopeContextMock.Object);

        var serverRoleAccessorMock = new Mock<IServerRoleAccessor>();
        serverRoleAccessorMock.Setup(x => x.CurrentServerRole).Returns(serverRole);

        var service = new DocumentUrlService(
            loggerMock,
            documentUrlRepositoryMock.Object,
            documentRepositoryMock,
            coreScopeProviderMock.Object,
            globalSettingsMock,
            webRoutingSettingsMock,
            urlSegmentProviderCollection,
            contentServiceMock,
            new DefaultShortStringHelper(new DefaultShortStringHelperConfig()),
            languageServiceMock.Object,
            keyValueServiceMock.Object,
            idKeyMapMock,
            documentNavigationQueryServiceMock,
            publishStatusQueryServiceMock,
            domainCacheServiceMock,
            defaultCultureAccessorMock,
            serverRoleAccessorMock.Object);

        await service.InitAsync(forceEmpty: false, CancellationToken.None);

        return service;
    }

    /// <summary>
    /// Verifies that <see cref="DocumentUrlService.GetUrlSegment"/> returns the correct segment for
    /// invariant content when called with an empty culture string. Invariant content is stored with a
    /// null language ID in the cache; passing an empty culture must still resolve to the invariant entry.
    /// </summary>
    [Test]
    public async Task GetUrlSegment_InvariantContent_WithEmptyCulture_Returns_Segment()
    {
        var documentKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = null, // Invariant content
                UrlSegment = "invariant-page",
            },
        };

        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var service = await CreateInitializedDocumentUrlService(segments, languages);

        var result = service.GetUrlSegment(documentKey, string.Empty, isDraft: false);

        Assert.That(result, Is.EqualTo("invariant-page"));
    }

    /// <summary>
    /// Verifies that <see cref="DocumentUrlService.GetUrlSegment"/> returns the correct segment for
    /// variant content when called with a valid culture code.
    /// </summary>
    [Test]
    public async Task GetUrlSegment_VariantContent_WithCulture_Returns_Segment()
    {
        var documentKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = 1,
                UrlSegment = "english-page",
            },
        };

        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var service = await CreateInitializedDocumentUrlService(segments, languages);

        var result = service.GetUrlSegment(documentKey, "en-US", isDraft: false);

        Assert.That(result, Is.EqualTo("english-page"));
    }

    /// <summary>
    /// Verifies that <see cref="DocumentUrlService.GetUrlSegment"/> falls back to the invariant cache
    /// entry when variant content doesn't have a culture-specific entry. This handles the case where
    /// a valid culture is passed but the content is actually invariant.
    /// </summary>
    [Test]
    public async Task GetUrlSegment_InvariantContent_WithValidCulture_Falls_Back_To_Invariant()
    {
        var documentKey = Guid.NewGuid();
        var segments = new List<PublishedDocumentUrlSegment>
        {
            new()
            {
                DocumentKey = documentKey,
                IsDraft = false,
                IsPrimary = true,
                LanguageId = null, // Stored as invariant
                UrlSegment = "invariant-page",
            },
        };

        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var service = await CreateInitializedDocumentUrlService(segments, languages);

        // Pass a valid culture, but the content only has an invariant entry.
        var result = service.GetUrlSegment(documentKey, "en-US", isDraft: false);

        Assert.That(result, Is.EqualTo("invariant-page"));
    }

    #endregion

    #region UpdateUrlSegmentCache Tests

    /// <summary>
    /// <see cref="DocumentUrlService.UpdateUrlSegmentCacheAsync"/> must never call <c>Save</c> on the
    /// repository, even when content exists and would produce segments. Its sole purpose is to refresh
    /// the in-memory cache without a DB write.
    /// </summary>
    [Test]
    public async Task UpdateUrlSegmentCacheAsync_DoesNotCallRepositorySave()
    {
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        // GetById returns null by default — no content, no segments, Save must never be called.
        await service.UpdateUrlSegmentCacheAsync(Guid.NewGuid());

        repositoryMock.Verify(
            x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()),
            Times.Never,
            "UpdateUrlSegmentCacheAsync must not write URL segments to the database.");
    }

    /// <summary>
    /// Even when content exists and the service is a SchedulingPublisher (which would normally
    /// write), <see cref="DocumentUrlService.UpdateUrlSegmentCacheAsync"/> must not call <c>Save</c>.
    /// </summary>
    [TestCase(ServerRole.Single)]
    [TestCase(ServerRole.SchedulingPublisher)]
    public async Task UpdateUrlSegmentCacheAsync_DoesNotCallRepositorySave_ForAnyPublisherRole(ServerRole role)
    {
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages, role);

        await service.UpdateUrlSegmentCacheAsync(Guid.NewGuid());

        repositoryMock.Verify(
            x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()),
            Times.Never,
            $"UpdateUrlSegmentCacheAsync must not write URL segments to the database even for {role}.");
    }

    /// <summary>
    /// <see cref="DocumentUrlService.UpdateUrlSegmentCacheWithDescendantsAsync"/> must not call
    /// <c>Save</c> on the repository — it is strictly a cache-warming operation.
    /// </summary>
    [Test]
    public async Task UpdateUrlSegmentCacheWithDescendantsAsync_DoesNotCallRepositorySave()
    {
        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var urlSegmentProvider = CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var (service, repositoryMock) = CreateDocumentUrlServiceWithMocks(urlSegmentProviderCollection, languages);

        // GetById returns null by default — the method returns early without calling Save.
        await service.UpdateUrlSegmentCacheWithDescendantsAsync(Guid.NewGuid());

        repositoryMock.Verify(
            x => x.Save(It.IsAny<IEnumerable<PublishedDocumentUrlSegment>>()),
            Times.Never,
            "UpdateUrlSegmentCacheWithDescendantsAsync must not write URL segments to the database.");
    }

    #endregion

    #region GetLegacyRouteFormat Tests

    /// <summary>
    /// Route resolved by <see cref="GetLegacyRouteFormat_NonDraft_Invariant_DocumentNotPublished_ReturnsUnroutable"/> and friends
    /// once a document key has a real cached URL segment and the publish status guard lets resolution through.
    /// </summary>
    private const string SeededLegacyRoute = "/test-segment";

    /// <summary>
    /// Creates a DocumentUrlService for testing <see cref="DocumentUrlService.GetLegacyRouteFormat"/>, with the
    /// mocks that guard publish status returned so each test can configure them. The rest of the route-building
    /// pipeline (domain lookup, url segment cache, default culture) is wired up to succeed for a single root-level
    /// document with one cached segment, so a test can tell a "blocked by the publish status guard" result apart
    /// from a "blocked for an unrelated reason" result: if the guard did not block, <see cref="SeededLegacyRoute"/>
    /// comes back instead of <see cref="Constants.Routing.Unroutable"/>.
    /// </summary>
    private static (
        DocumentUrlService Service,
        Mock<IIdKeyMap> IdKeyMap,
        Mock<IDocumentNavigationQueryService> NavigationQueryService,
        Mock<IDocumentPublishStatusQueryService> PublishStatusQueryService) CreateDocumentUrlServiceForLegacyRouteTests(
            Mock<IDomainCacheService>? domainCacheService = null,
            GlobalSettings? globalSettings = null,
            IUrlSegmentProvider? urlSegmentProvider = null)
    {
        var loggerMock = Mock.Of<ILogger<DocumentUrlService>>();
        var documentUrlRepositoryMock = Mock.Of<IDocumentUrlRepository>();
        var documentRepositoryMock = Mock.Of<IDocumentRepository>();
        var globalSettingsMock = Options.Create(globalSettings ?? new GlobalSettings());
        var webRoutingSettingsMock = Options.Create(new WebRoutingSettings());
        var contentServiceMock = Mock.Of<IContentService>();
        urlSegmentProvider ??= CreateFixedSegmentProvider("test-segment");
        var urlSegmentProviderCollection = new UrlSegmentProviderCollection(() => [urlSegmentProvider]);

        var languages = new List<ILanguage> { CreateMockLanguage(1, "en-US") };
        var languageServiceMock = new Mock<ILanguageService>();
        languageServiceMock.Setup(x => x.GetAllAsync()).ReturnsAsync(languages);

        var keyValueServiceMock = Mock.Of<IKeyValueService>();
        var idKeyMapMock = new Mock<IIdKeyMap>();
        var documentNavigationQueryServiceMock = new Mock<IDocumentNavigationQueryService>();
        var publishStatusQueryServiceMock = new Mock<IDocumentPublishStatusQueryService>();
        var domainCacheServiceMock = domainCacheService ?? new Mock<IDomainCacheService>();
        if (domainCacheService is null)
        {
            domainCacheServiceMock.Setup(x => x.GetAssigned(It.IsAny<int>(), It.IsAny<bool>())).Returns(Enumerable.Empty<Domain>());
        }
        var defaultCultureAccessorMock = Mock.Of<IDefaultCultureAccessor>(x => x.DefaultCulture == "en-US");
        var serverRoleAccessorMock = Mock.Of<IServerRoleAccessor>();

        // Enlist must execute its callback immediately for the seeded segment (below) to actually land in the
        // in-memory cache — UpdateCache/RemoveFromCache defer their work through scopeContext.Enlist.
        var scopeContextMock = new Mock<IScopeContext>();
        scopeContextMock.Setup(x => x.Enlist<bool>(
                It.IsAny<string>(),
                It.IsAny<Func<bool>>(),
                It.IsAny<Action<bool, bool>?>(),
                It.IsAny<int>()))
            .Returns((string _, Func<bool> creator, Action<bool, bool>? _, int _) => creator());

        var coreScopeProviderMock = new Mock<ICoreScopeProvider>();
        coreScopeProviderMock.Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(Mock.Of<ICoreScope>());
        coreScopeProviderMock.Setup(x => x.Context).Returns(scopeContextMock.Object);

        var service = new DocumentUrlService(
            loggerMock,
            documentUrlRepositoryMock,
            documentRepositoryMock,
            coreScopeProviderMock.Object,
            globalSettingsMock,
            webRoutingSettingsMock,
            urlSegmentProviderCollection,
            contentServiceMock,
            new DefaultShortStringHelper(new DefaultShortStringHelperConfig()),
            languageServiceMock.Object,
            keyValueServiceMock,
            idKeyMapMock.Object,
            documentNavigationQueryServiceMock.Object,
            publishStatusQueryServiceMock.Object,
            domainCacheServiceMock.Object,
            defaultCultureAccessorMock,
            serverRoleAccessorMock);

        return (service, idKeyMapMock, documentNavigationQueryServiceMock, publishStatusQueryServiceMock);
    }

    /// <summary>
    /// Configures the preamble checks (id lookup and ancestors-or-self lookup) that
    /// <see cref="DocumentUrlService.GetLegacyRouteFormat"/> performs before evaluating publish status, and seeds a
    /// real cached URL segment for the document so that — if the publish status guard fails to block a request it
    /// should — resolution succeeds all the way through to <see cref="SeededLegacyRoute"/> instead of coincidentally
    /// hitting <see cref="Constants.Routing.Unroutable"/> for an unrelated reason (e.g. a missing segment).
    /// </summary>
    private static async Task SetupSuccessfulPreambleAsync(DocumentUrlService service, Mock<IIdKeyMap> idKeyMap, Mock<IDocumentNavigationQueryService> navigationQueryService, Guid documentKey)
    {
        idKeyMap.Setup(x => x.GetIdForKey(documentKey, UmbracoObjectTypes.Document)).Returns(Attempt.Succeed(1));

        IEnumerable<Guid> ancestorsOrSelfKeys = new[] { documentKey };
        navigationQueryService.Setup(x => x.TryGetAncestorsOrSelfKeys(documentKey, out ancestorsOrSelfKeys)).Returns(true);

        var contentMock = CreateMockContent(documentKey, variesByCulture: false, isPublished: true);
        await service.CreateOrUpdateUrlSegmentsAsync([contentMock.Object]);
    }

    [Test]
    public async Task GetLegacyRouteFormat_Draft_Does_Not_Check_Publish_Status()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        service.GetLegacyRouteFormat(documentKey, "en-US", isDraft: true);

        publishStatusQueryService.Verify(x => x.IsPublished(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        publishStatusQueryService.Verify(x => x.IsPublishedInAnyCulture(It.IsAny<Guid>()), Times.Never);
        publishStatusQueryService.Verify(x => x.HasPublishedAncestorPath(It.IsAny<Guid>()), Times.Never);
        publishStatusQueryService.Verify(x => x.HasPublishedAncestorPath(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task GetLegacyRouteFormat_NonDraft_Invariant_DocumentNotPublished_ReturnsUnroutable()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        publishStatusQueryService.Setup(x => x.IsPublishedInAnyCulture(documentKey)).Returns(false);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentKey)).Returns(true);

        var result = service.GetLegacyRouteFormat(documentKey, culture: null, isDraft: false);

        Assert.That(result, Is.EqualTo(Constants.Routing.Unroutable));
    }

    [Test]
    public async Task GetLegacyRouteFormat_NonDraft_Invariant_AncestorNotPublished_ReturnsUnroutable()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        // The document itself is published, but an ancestor is not — this is the scenario the fix addresses.
        publishStatusQueryService.Setup(x => x.IsPublishedInAnyCulture(documentKey)).Returns(true);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentKey)).Returns(false);

        var result = service.GetLegacyRouteFormat(documentKey, culture: null, isDraft: false);

        Assert.That(result, Is.EqualTo(Constants.Routing.Unroutable));
    }

    [Test]
    public async Task GetLegacyRouteFormat_NonDraft_Culture_DocumentNotPublishedInCulture_ReturnsUnroutable()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        publishStatusQueryService.Setup(x => x.IsPublished(documentKey, "en-US")).Returns(false);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentKey, "en-US")).Returns(true);

        var result = service.GetLegacyRouteFormat(documentKey, "en-US", isDraft: false);

        Assert.That(result, Is.EqualTo(Constants.Routing.Unroutable));
    }

    [Test]
    public async Task GetLegacyRouteFormat_NonDraft_Culture_AncestorNotPublishedInCulture_ReturnsUnroutable()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        // The document itself is published in the requested culture, but an ancestor is not — this is the
        // scenario the fix addresses.
        publishStatusQueryService.Setup(x => x.IsPublished(documentKey, "en-US")).Returns(true);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentKey, "en-US")).Returns(false);

        var result = service.GetLegacyRouteFormat(documentKey, "en-US", isDraft: false);

        Assert.That(result, Is.EqualTo(Constants.Routing.Unroutable));
    }

    [Test]
    public async Task GetLegacyRouteFormat_NonDraft_Invariant_PublishedDocumentAndAncestors_ReturnsRoute()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        publishStatusQueryService.Setup(x => x.IsPublishedInAnyCulture(documentKey)).Returns(true);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentKey)).Returns(true);

        var result = service.GetLegacyRouteFormat(documentKey, culture: null, isDraft: false);

        Assert.That(result, Is.EqualTo(SeededLegacyRoute));
    }

    [Test]
    public async Task GetLegacyRouteFormat_NonDraft_Culture_PublishedDocumentAndAncestors_ReturnsRoute()
    {
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests();
        var documentKey = Guid.NewGuid();
        await SetupSuccessfulPreambleAsync(service, idKeyMap, navigationQueryService, documentKey);

        publishStatusQueryService.Setup(x => x.IsPublished(documentKey, "en-US")).Returns(true);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentKey, "en-US")).Returns(true);

        var result = service.GetLegacyRouteFormat(documentKey, "en-US", isDraft: false);

        Assert.That(result, Is.EqualTo(SeededLegacyRoute));
    }

    /// <summary>
    /// Seeds a published hierarchy (the document first, then its ancestors up to the root) with a cached URL segment for
    /// every document, mapping each document key to an id (1 for the document, 2 for its parent, and so on).
    /// </summary>
    private static async Task SetupHierarchyAsync(
        DocumentUrlService service,
        Mock<IIdKeyMap> idKeyMap,
        Mock<IDocumentNavigationQueryService> navigationQueryService,
        Mock<IDocumentPublishStatusQueryService> publishStatusQueryService,
        Guid[] documentAndAncestorKeys)
    {
        for (var i = 0; i < documentAndAncestorKeys.Length; i++)
        {
            idKeyMap.Setup(x => x.GetIdForKey(documentAndAncestorKeys[i], UmbracoObjectTypes.Document)).Returns(Attempt.Succeed(i + 1));
        }

        IEnumerable<Guid> ancestorsOrSelfKeys = documentAndAncestorKeys;
        navigationQueryService.Setup(x => x.TryGetAncestorsOrSelfKeys(documentAndAncestorKeys[0], out ancestorsOrSelfKeys)).Returns(true);

        publishStatusQueryService.Setup(x => x.IsPublishedInAnyCulture(documentAndAncestorKeys[0])).Returns(true);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(documentAndAncestorKeys[0])).Returns(true);

        await service.CreateOrUpdateUrlSegmentsAsync(
            documentAndAncestorKeys.Select(key => CreateMockContent(key, variesByCulture: false, isPublished: true).Object));
    }

    /// <summary>
    /// Creates the keys of a hierarchy (the document first, then its ancestors up to the root) along with a URL segment
    /// provider that names each document by its level ("level-1" for the root), so a route shows which segments it kept
    /// and in which order.
    /// </summary>
    private static (Guid[] Keys, IUrlSegmentProvider SegmentProvider) CreateHierarchyWithLevelSegments(int depth)
    {
        Guid[] keys = Enumerable.Range(0, depth).Select(_ => Guid.NewGuid()).ToArray();
        Dictionary<Guid, string> segmentsByKey = keys
            .Select((key, index) => (Key: key, Segment: $"level-{depth - index}"))
            .ToDictionary(x => x.Key, x => x.Segment);

        var providerMock = new Mock<IUrlSegmentProvider>();
        providerMock.Setup(x => x.GetUrlSegment(It.IsAny<IContentBase>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .Returns<IContentBase, bool, string?>((content, _, _) => segmentsByKey[content.Key]);
        providerMock.Setup(x => x.AllowAdditionalSegments).Returns(false);

        return (keys, providerMock.Object);
    }

    [Test]
    public async Task Can_Get_Legacy_Route_Format_Without_Looking_Up_The_Root_Keys_For_A_Page_Below_The_First_Level()
    {
        var (keys, segmentProvider) = CreateHierarchyWithLevelSegments(3);
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests(
            urlSegmentProvider: segmentProvider);
        await SetupHierarchyAsync(service, idKeyMap, navigationQueryService, publishStatusQueryService, keys);

        var result = service.GetLegacyRouteFormat(keys[0], culture: null, isDraft: false);

        Assert.Multiple(() =>
        {
            // The topmost content is hidden from the path by default, which leaves the other two segments.
            Assert.That(result, Is.EqualTo("/level-2/level-3"));
            IEnumerable<Guid> rootKeys = [];
            navigationQueryService.Verify(x => x.TryGetRootKeys(out rootKeys), Times.Never);
        });
    }

    [Test]
    public async Task Can_Get_Legacy_Route_Format_With_All_Segments_When_The_Top_Level_Is_Not_Hidden()
    {
        var (keys, segmentProvider) = CreateHierarchyWithLevelSegments(3);
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests(
            globalSettings: new GlobalSettings { HideTopLevelNodeFromPath = false },
            urlSegmentProvider: segmentProvider);
        await SetupHierarchyAsync(service, idKeyMap, navigationQueryService, publishStatusQueryService, keys);

        var result = service.GetLegacyRouteFormat(keys[0], culture: null, isDraft: false);

        Assert.That(result, Is.EqualTo("/level-1/level-2/level-3"));
    }

    [TestCase(true, false, "/level-3/level-2")]
    [TestCase(false, false, "/level-3/level-2/level-1")]
    [TestCase(true, true, "/level-2/level-3")]
    public async Task Can_Get_Legacy_Route_Format_For_A_Right_To_Left_Culture(bool hideTopLevelNodeFromPath, bool forceCombineUrlPathLeftToRight, string expectedRoute)
    {
        const string rightToLeftCulture = "he-IL";
        var (keys, segmentProvider) = CreateHierarchyWithLevelSegments(3);
        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests(
            globalSettings: new GlobalSettings
            {
                HideTopLevelNodeFromPath = hideTopLevelNodeFromPath,
                ForceCombineUrlPathLeftToRight = forceCombineUrlPathLeftToRight,
            },
            urlSegmentProvider: segmentProvider);
        await SetupHierarchyAsync(service, idKeyMap, navigationQueryService, publishStatusQueryService, keys);
        publishStatusQueryService.Setup(x => x.IsPublished(keys[0], rightToLeftCulture)).Returns(true);
        publishStatusQueryService.Setup(x => x.HasPublishedAncestorPath(keys[0], rightToLeftCulture)).Returns(true);

        var result = service.GetLegacyRouteFormat(keys[0], rightToLeftCulture, isDraft: false);

        Assert.That(result, Is.EqualTo(expectedRoute));
    }

    [Test]
    public async Task Can_Get_Legacy_Route_Format_Resolving_Domains_Only_Up_To_The_First_Ancestor_With_A_Domain()
    {
        var domainCacheService = new Mock<IDomainCacheService>();
        domainCacheService.Setup(x => x.GetAssigned(It.IsAny<int>(), It.IsAny<bool>())).Returns([]);

        // The parent (id 2) has a domain, so the grandparent (id 3) is never needed.
        domainCacheService.Setup(x => x.GetAssigned(2, It.IsAny<bool>())).Returns([new Domain(1, "/site", 2, "en-US", false, 0)]);

        var (service, idKeyMap, navigationQueryService, publishStatusQueryService) = CreateDocumentUrlServiceForLegacyRouteTests(domainCacheService);
        Guid[] keys = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        await SetupHierarchyAsync(service, idKeyMap, navigationQueryService, publishStatusQueryService, keys);

        var result = service.GetLegacyRouteFormat(keys[0], culture: null, isDraft: false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo("2/test-segment"));
            domainCacheService.Verify(x => x.GetAssigned(1, It.IsAny<bool>()), Times.Once);
            domainCacheService.Verify(x => x.GetAssigned(2, It.IsAny<bool>()), Times.Once);
            domainCacheService.Verify(x => x.GetAssigned(3, It.IsAny<bool>()), Times.Never);
        });
    }

    #endregion
}
