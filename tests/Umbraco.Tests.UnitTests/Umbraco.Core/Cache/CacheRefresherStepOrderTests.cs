// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Collections.Concurrent;
using System.Reflection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Cache;

/// <summary>
/// Verifies that a refresher runs the same steps, one at a time and in the same order, whether it is awaited or not.
/// </summary>
[TestFixture]
public class CacheRefresherStepOrderTests
{
    private static readonly Guid _key = Guid.NewGuid();

    private StepLog _log = null!;

    [SetUp]
    public void SetUp() => _log = new StepLog();

    [TestCase(TreeChangeTypes.RefreshAll)]
    [TestCase(TreeChangeTypes.RefreshNode)]
    [TestCase(TreeChangeTypes.RefreshBranch)]
    [TestCase(TreeChangeTypes.Remove)]
    public async Task Content(TreeChangeTypes changeTypes) =>
        await AssertSameSteps(
            CreateContentRefresher(),
            [
                new ContentCacheRefresher.JsonPayload { Id = 1, Key = _key, ChangeTypes = changeTypes, PublishedCultures = ["en-US"] },
                new ContentCacheRefresher.JsonPayload { Id = 2, Key = Guid.NewGuid(), ChangeTypes = changeTypes, UnpublishedCultures = ["en-US"] },
            ]);

    [Test]
    public async Task Content_Removal_Cleans_Up_Routing_Before_Navigation()
    {
        await CreateContentRefresher().RefreshAsync([new ContentCacheRefresher.JsonPayload { Id = 1, Key = _key, ChangeTypes = TreeChangeTypes.Remove }]);

        CollectionAssert.AreEqual(
            new[]
            {
                "IDocumentUrlService.DeleteUrlsFromCache",
                "IDocumentUrlAliasService.DeleteAliasesFromCache",
                "IPublishStatusManagementService.Remove",
                "IDocumentNavigationManagementService.MoveToBin",
                "IDocumentNavigationManagementService.RemoveFromBin",
                "IDocumentCacheService.RemoveFromMemoryCache",
                "IDomainService.GetAll",
                "IEventAggregator.Publish",
            },
            _log.Started);
    }

    [Test]
    public async Task Content_Refresh_All_Loads_Status_Then_Navigation_Then_Cache_Then_Routing()
    {
        await CreateContentRefresher().RefreshAsync([new ContentCacheRefresher.JsonPayload { ChangeTypes = TreeChangeTypes.RefreshAll }]);

        CollectionAssert.AreEqual(
            new[]
            {
                "IPublishedContentTypeCache.ClearAll",
                "IPublishStatusManagementService.Initialize",
                "IDocumentNavigationManagementService.Rebuild",
                "IDocumentNavigationManagementService.RebuildBin",
                "IDocumentCacheService.ClearMemoryCache",
                "IDocumentUrlService.Init",
                "IDocumentUrlAliasService.Init",
                "IEventAggregator.Publish",
            },
            _log.Started);
    }

    [TestCase(TreeChangeTypes.RefreshAll)]
    [TestCase(TreeChangeTypes.RefreshNode)]
    [TestCase(TreeChangeTypes.RefreshBranch)]
    [TestCase(TreeChangeTypes.Remove)]
    public async Task Media(TreeChangeTypes changeTypes) =>
        await AssertSameSteps(
            new MediaCacheRefresher(
                AppCaches.NoCache,
                Mock.Of<IJsonSerializer>(),
                Mock.Of<IIdKeyMap>(),
                Step<IEventAggregator>(),
                NotificationFactory(),
                Step<IMediaNavigationQueryService>(),
                Step<IMediaNavigationManagementService>(),
                Step<IMediaService>(),
                Step<IMediaCacheService>(),
                CacheManager()),
            [new MediaCacheRefresher.JsonPayload(1, _key, changeTypes), new MediaCacheRefresher.JsonPayload(2, Guid.NewGuid(), changeTypes)]);

    [TestCase(false)]
    [TestCase(true)]
    public async Task ContentType(bool useAutoFactory) =>
        await AssertSameSteps(
            new ContentTypeCacheRefresher(
                AppCaches.NoCache,
                Mock.Of<IJsonSerializer>(),
                Mock.Of<IIdKeyMap>(),
                Mock.Of<IContentTypeCommonRepository>(),
                Step<IEventAggregator>(),
                NotificationFactory(),
                ModelFactory(useAutoFactory),
                Step<IPublishedContentTypeFactory>(),
                Step<IDocumentCacheService>(),
                Step<IPublishedContentTypeCache>(),
                Step<IMediaCacheService>(),
                CacheManager()),
            [
                new ContentTypeCacheRefresher.JsonPayload(nameof(IContentType), 1, ContentTypeChangeTypes.RefreshMain),
                new ContentTypeCacheRefresher.JsonPayload(nameof(IMediaType), 2, ContentTypeChangeTypes.RefreshMain),
            ]);

    [TestCase(false)]
    [TestCase(true)]
    public async Task DataType(bool useAutoFactory) =>
        await AssertSameSteps(
            new DataTypeCacheRefresher(
                AppCaches.NoCache,
                Mock.Of<IJsonSerializer>(),
                Mock.Of<IIdKeyMap>(),
                Step<IEventAggregator>(),
                NotificationFactory(),
                ModelFactory(useAutoFactory),
                Step<IPublishedContentTypeFactory>(),
                Step<IPublishedContentTypeCache>(),
                Step<IDocumentCacheService>(),
                Step<IMediaCacheService>(),
                Mock.Of<IContentTypeCommonRepository>(),
                Mock.Of<IDataTypeConfigurationCache>(),
                CacheManager()),
            [new DataTypeCacheRefresher.JsonPayload(1, _key, false)]);

    [TestCase(LanguageCacheRefresher.JsonPayload.LanguageChangeType.Add)]
    [TestCase(LanguageCacheRefresher.JsonPayload.LanguageChangeType.Update)]
    [TestCase(LanguageCacheRefresher.JsonPayload.LanguageChangeType.Remove)]
    public async Task Language(LanguageCacheRefresher.JsonPayload.LanguageChangeType changeType) =>
        await AssertSameSteps(
            new LanguageCacheRefresher(
                AppCaches.NoCache,
                Mock.Of<IJsonSerializer>(),
                Step<IEventAggregator>(),
                Step<IDomainCacheService>(),
                NotificationFactory(),
                Step<IPublishStatusManagementService>(),
                Mock.Of<IDefaultCultureAccessor>()),
            [new LanguageCacheRefresher.JsonPayload(1, "en-US", changeType), new LanguageCacheRefresher.JsonPayload(2, "da-DK", changeType)]);

    private async Task AssertSameSteps<TPayload>(IPayloadCacheRefresher<TPayload> refresher, TPayload[] payloads)
    {
        refresher.Refresh(payloads);
        var synchronous = _log.Take();

        await refresher.RefreshAsync(payloads);
        var asynchronous = _log.Take();

        CollectionAssert.IsNotEmpty(synchronous);
        CollectionAssert.AreEqual(synchronous, asynchronous);
    }

    private ContentCacheRefresher CreateContentRefresher() =>
        new(
            AppCaches.NoCache,
            Mock.Of<IJsonSerializer>(),
            Mock.Of<IIdKeyMap>(),
            Step<IDomainService>(),
            Step<IEventAggregator>(),
            NotificationFactory(),
            Step<IDocumentUrlService>(),
            Step<IDocumentUrlAliasService>(),
            Step<IDomainCacheService>(),
            Step<IDocumentNavigationQueryService>(),
            Step<IDocumentNavigationManagementService>(),
            Step<IContentService>(),
            Step<IPublishStatusManagementService>(),
            Step<IDocumentCacheService>(),
            CacheManager(),
            Step<IPublishedContentTypeCache>());

    private T Step<T>()
        where T : class
        => StepProxy.Create<T>(_log);

    private static ICacheManager CacheManager() => Mock.Of<ICacheManager>(x => x.ElementsCache == Mock.Of<IAppCache>());

    private static ICacheRefresherNotificationFactory NotificationFactory() => new ActivatorNotificationFactory();

    private static IPublishedModelFactory ModelFactory(bool auto) => auto
        ? Mock.Of<IAutoPublishedModelFactory>(x => x.SyncRoot == new object())
        : Mock.Of<IPublishedModelFactory>();

    private sealed class ActivatorNotificationFactory : ICacheRefresherNotificationFactory
    {
        public TNotification Create<TNotification>(object msgObject, MessageType type)
            where TNotification : CacheRefresherNotification
            => (TNotification)Activator.CreateInstance(typeof(TNotification), msgObject, type)!;
    }

    private sealed class StepLog
    {
        private readonly ConcurrentQueue<string> _entries = new();

        public string[] Started => _entries.Where(x => x.EndsWith(" completed", StringComparison.Ordinal) is false).ToArray();

        public void Add(string entry) => _entries.Enqueue(entry);

        public string[] Take()
        {
            var entries = _entries.ToArray();
            _entries.Clear();
            return entries;
        }
    }

    /// <summary>
    /// Logs each call, and the completion of each asynchronous call after it has moved to another thread.
    /// </summary>
    public class StepProxy : DispatchProxy
    {
        private StepLog _log = null!;
        private string _name = null!;

        internal static T Create<T>(object log)
            where T : class
        {
            T proxy = Create<T, StepProxy>();
            var step = (StepProxy)(object)proxy;
            step._log = (StepLog)log;
            step._name = typeof(T).Name;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name.StartsWith("TryGetDescendants", StringComparison.Ordinal))
            {
                args![1] = new[] { _key };
                return true;
            }

            var entry = $"{_name}.{(targetMethod.Name.EndsWith("Async", StringComparison.Ordinal) ? targetMethod.Name[..^5] : targetMethod.Name)}";
            _log.Add(entry);

            if (targetMethod.ReturnType == typeof(Task))
            {
                return CompleteLater(entry);
            }

            // The aggregator is the one dependency called through a different method on each path.
            if (_name == nameof(IEventAggregator))
            {
                _log.Add($"{entry} completed");
            }

            return targetMethod.Name switch
            {
                nameof(IDomainService.GetAll) => Array.Empty<IDomain>(),
                nameof(IPublishedContentTypeCache.ClearByDataTypeId) => new[]
                {
                    Mock.Of<IPublishedContentType>(x => x.Id == 1 && x.ItemType == PublishedItemType.Content),
                    Mock.Of<IPublishedContentType>(x => x.Id == 2 && x.ItemType == PublishedItemType.Media),
                },
                _ => targetMethod.ReturnType.IsValueType && targetMethod.ReturnType != typeof(void)
                    ? Activator.CreateInstance(targetMethod.ReturnType)
                    : null,
            };
        }

        private async Task CompleteLater(string entry)
        {
            await Task.Delay(1).ConfigureAwait(false);
            _log.Add($"{entry} completed");
        }
    }
}
