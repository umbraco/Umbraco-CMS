using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Preview;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.HybridCache.Factories;
using Umbraco.Cms.Infrastructure.HybridCache.Persistence;
using Umbraco.Cms.Infrastructure.HybridCache.Serialization;
using Umbraco.Cms.Infrastructure.HybridCache.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.PublishedCache.HybridCache;

/// <summary>
/// The id/key map only remembers identifiers that exist, and queries the database for any other. An identifier that
/// identifies no document must therefore be remembered by the document cache, until something changes that could make
/// it exist.
/// </summary>
[TestFixture]
public class DocumentCacheServiceMissingIdTests
{
    private const int MissingId = 999999;

    private Mock<IIdKeyMap> _idKeyMap = null!;
    private Mock<ICoreScopeProvider> _scopeProvider = null!;
    private Mock<IConvertedPublishedContentCache<string>> _convertedCache = null!;
    private CacheSettings _cacheSettings = null!;
    private DocumentCacheService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _idKeyMap = new Mock<IIdKeyMap>();
        _idKeyMap
            .Setup(x => x.GetKeyForId(It.IsAny<int>(), UmbracoObjectTypes.Document))
            .Returns(Attempt<Guid>.Fail());
        _scopeProvider = new Mock<ICoreScopeProvider>();
        _scopeProvider.SetupGet(x => x.Context).Returns((IScopeContext?)null);
        _convertedCache = new Mock<IConvertedPublishedContentCache<string>>();
        _cacheSettings = new CacheSettings();
        _service = CreateService();
    }

    [Test]
    public async Task Missing_Id_Is_Resolved_Once_Across_All_Lookups_By_Id()
    {
        for (var i = 0; i < 5; i++)
        {
            Assert.That(_service.GetById(MissingId, false), Is.Null);
            Assert.That(_service.GetById(MissingId, true), Is.Null);
            Assert.That(await _service.GetByIdAsync(MissingId, false), Is.Null);
            Assert.That(await _service.HasContentByIdAsync(MissingId), Is.False);
        }

        VerifyLookups(MissingId, Times.Once());
    }

    [Test]
    public void Missing_Ids_Are_Remembered_Independently()
    {
        _service.GetById(MissingId, false);
        _service.GetById(MissingId + 1, false);

        VerifyLookups(MissingId, Times.Once());
        VerifyLookups(MissingId + 1, Times.Once());
    }

    [Test]
    public async Task Missing_Id_Is_Resolved_Again_After_The_Memory_Cache_Is_Invalidated()
    {
        IPublishedContent content = SetupConvertedContent(out Guid key);
        Assert.That(_service.GetById(MissingId, false), Is.Null);

        SetupExisting(MissingId, key);
        await _service.RemoveFromMemoryCacheAsync(Guid.NewGuid());

        Assert.That(_service.GetById(MissingId, false), Is.SameAs(content));
    }

    [Test]
    public void Missing_Id_Is_Not_Remembered_When_The_Memory_Cache_Is_Invalidated_During_The_Lookup()
    {
        IPublishedContent content = SetupConvertedContent(out Guid key);
        _idKeyMap
            .Setup(x => x.GetKeyForId(MissingId, UmbracoObjectTypes.Document))
            .Callback(() => _service.ClearConvertedContentCache())
            .Returns(Attempt<Guid>.Fail());
        Assert.That(_service.GetById(MissingId, false), Is.Null);

        SetupExisting(MissingId, key);

        Assert.That(_service.GetById(MissingId, false), Is.SameAs(content));
    }

    [Test]
    public void Missing_Id_Is_Resolved_Again_After_The_Local_Cache_Duration()
    {
        _cacheSettings.Entry.Document.LocalCacheDuration = TimeSpan.FromMilliseconds(50);
        _service.GetById(MissingId, false);

        Thread.Sleep(200);
        _service.GetById(MissingId, false);

        VerifyLookups(MissingId, Times.Exactly(2));
    }

    [Test]
    public void Missing_Id_Is_Neither_Remembered_Nor_Assumed_Missing_Inside_A_Scope()
    {
        _scopeProvider.SetupGet(x => x.Context).Returns(Mock.Of<IScopeContext>());
        _service.GetById(MissingId, false);
        VerifyLookups(MissingId, Times.Once());

        _scopeProvider.SetupGet(x => x.Context).Returns((IScopeContext?)null);
        _service.GetById(MissingId, false);
        VerifyLookups(MissingId, Times.Exactly(2));

        _scopeProvider.SetupGet(x => x.Context).Returns(Mock.Of<IScopeContext>());
        _service.GetById(MissingId, false);
        VerifyLookups(MissingId, Times.Exactly(3));
    }

    [Test]
    public void Existing_Id_Is_Always_Resolved_Through_The_Id_Key_Map()
    {
        IPublishedContent content = SetupConvertedContent(out Guid key);
        SetupExisting(1, key);

        Assert.That(_service.GetById(1, false), Is.SameAs(content));
        Assert.That(_service.GetById(1, false), Is.SameAs(content));

        VerifyLookups(1, Times.Exactly(2));
    }

    private void SetupExisting(int id, Guid key)
        => _idKeyMap.Setup(x => x.GetKeyForId(id, UmbracoObjectTypes.Document)).Returns(Attempt.Succeed(key));

    private IPublishedContent SetupConvertedContent(out Guid key)
    {
        key = Guid.NewGuid();
        IPublishedContent? content = Mock.Of<IPublishedContent>();
        _convertedCache.Setup(x => x.TryGet(It.IsAny<string>(), out content)).Returns(true);
        return content!;
    }

    private void VerifyLookups(int id, Times times)
        => _idKeyMap.Verify(x => x.GetKeyForId(id, UmbracoObjectTypes.Document), times);

    private DocumentCacheService CreateService()
    {
        var cacheFactory = new Mock<IConvertedPublishedContentCacheFactory>();
        cacheFactory
            .Setup(x => x.Create<string>(It.IsAny<int?>(), It.IsAny<string>()))
            .Returns(_convertedCache.Object);

        return new DocumentCacheService(
            Mock.Of<IDatabaseCacheRepository>(),
            _idKeyMap.Object,
            _scopeProvider.Object,
            Mock.Of<Microsoft.Extensions.Caching.Hybrid.HybridCache>(),
            Mock.Of<IPublishedContentFactory>(),
            Mock.Of<ICacheNodeFactory>(),
            [],
            new OptionsWrapper<CacheSettings>(_cacheSettings),
            Mock.Of<IPublishedModelFactory>(),
            Mock.Of<IPreviewService>(),
            Mock.Of<IDocumentPublishStatusQueryService>(),
            NullLogger<DocumentCacheService>.Instance,
            cacheFactory.Object,
            Mock.Of<IPreviewAccessEvaluator>(),
            Mock.Of<IContentCacheDataSerializerFactory>(),
            new AppCaches(new DeepCloneAppCache(new ObjectCacheAppCache()), NoAppCache.Instance, new IsolatedCaches(_ => NoAppCache.Instance)));
    }
}
