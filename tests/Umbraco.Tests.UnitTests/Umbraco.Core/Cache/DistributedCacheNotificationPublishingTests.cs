// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Cms.Infrastructure.Sync;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Cache;

[TestFixture]
public class DistributedCacheNotificationPublishingTests
{
    [Test]
    public async Task Publishing_Asynchronously_Does_Not_Block_On_The_Cache_Refresh()
    {
        var clearing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var documentCacheService = new Mock<IDocumentCacheService>();
        documentCacheService.Setup(x => x.ClearMemoryCacheAsync(It.IsAny<CancellationToken>())).Returns(clearing.Task);
        ServiceProvider services = CreateServices(documentCacheService.Object);
        var notification = new ContentTreeChangeNotification(
            Mock.Of<IContent>(x => x.Id == 1 && x.Key == Guid.NewGuid()),
            TreeChangeTypes.RefreshAll,
            new EventMessages());

        try
        {
            // The task is only handed back once the calling thread is free again, so blocking anywhere makes this time out.
            Task publishing = await Task.Factory
                .StartNew(() => services.GetRequiredService<IEventAggregator>().PublishAsync(notification), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)
                .WaitAsync(TimeSpan.FromSeconds(10));

            Assert.IsFalse(publishing.IsCompleted, "Publishing should wait for the refresh to complete.");

            clearing.SetResult();
            await publishing.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            clearing.TrySetResult();
        }

        documentCacheService.Verify(x => x.ClearMemoryCacheAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Handlers_Run_Once_And_Keep_Their_Order_When_Published_Asynchronously()
    {
        var calls = new List<string>();
        ServiceProvider services = new ServiceCollection()
            .AddSingleton<INotificationAsyncHandler<TestNotification>>(new AsyncHandler(calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new Handler("first", calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new AwaitedCacheHandler(calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new Handler("second", calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new SynchronousCacheHandler(calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new Handler("third", calls))
            .BuildServiceProvider();
        var aggregator = new EventAggregator(services.GetService);

        await aggregator.PublishAsync(new TestNotification());

        CollectionAssert.AreEqual(new[] { "first", "awaited", "second", "synchronous", "third", "async" }, calls);
    }

    [Test]
    public void Handlers_Run_Once_And_Keep_Their_Order_When_Published_Synchronously()
    {
        var calls = new List<string>();
        ServiceProvider services = new ServiceCollection()
            .AddSingleton<INotificationHandler<TestNotification>>(new Handler("first", calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new AwaitedCacheHandler(calls))
            .AddSingleton<INotificationHandler<TestNotification>>(new Handler("second", calls))
            .BuildServiceProvider();
        var aggregator = new EventAggregator(services.GetService);

#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish(new TestNotification());
#pragma warning restore CS0618 // Type or member is obsolete

        CollectionAssert.AreEqual(new[] { "first", "not awaited", "second" }, calls);
    }

    private static ServiceProvider CreateServices(IDocumentCacheService documentCacheService)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IEventAggregator>(x => new EventAggregator(x.GetService));
        services.AddSingleton<IServerMessenger, LocalMessenger>();
        services.AddSingleton(x => new CacheRefresherCollection(() => [CreateRefresher(x.GetRequiredService<IEventAggregator>(), documentCacheService)]));
        services.AddSingleton<global::Umbraco.Cms.Core.Cache.DistributedCache>();
        services.AddTransient<INotificationHandler<ContentTreeChangeNotification>, ContentTreeChangeDistributedCacheNotificationHandler>();
        return services.BuildServiceProvider();
    }

    private static ContentCacheRefresher CreateRefresher(IEventAggregator eventAggregator, IDocumentCacheService documentCacheService) =>
        new(
            AppCaches.NoCache,
            Mock.Of<IJsonSerializer>(),
            Mock.Of<IIdKeyMap>(),
            Mock.Of<IDomainService>(),
            eventAggregator,
            Mock.Of<ICacheRefresherNotificationFactory>(x =>
                x.Create<ContentCacheRefresherNotification>(It.IsAny<object>(), It.IsAny<MessageType>()) == new ContentCacheRefresherNotification(new object(), MessageType.RefreshByPayload)),
            Mock.Of<IDocumentUrlService>(),
            Mock.Of<IDocumentUrlAliasService>(),
            Mock.Of<IDomainCacheService>(),
            Mock.Of<IDocumentNavigationQueryService>(),
            Mock.Of<IDocumentNavigationManagementService>(),
            Mock.Of<IContentService>(),
            Mock.Of<IPublishStatusManagementService>(),
            documentCacheService,
            Mock.Of<ICacheManager>(x => x.ElementsCache == Mock.Of<IAppCache>()),
            Mock.Of<IPublishedContentTypeCache>());

    public class TestNotification : INotification;

    private sealed class LocalMessenger() : ServerMessengerBase(false, new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()))
    {
        public override void Sync()
        {
        }

        public override void SendMessages()
        {
        }

        protected override void DeliverRemote(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
        {
        }
    }

    private sealed class Handler(string name, List<string> calls) : INotificationHandler<TestNotification>
    {
        public void Handle(TestNotification notification) => calls.Add(name);
    }

    private sealed class AsyncHandler(List<string> calls) : INotificationAsyncHandler<TestNotification>
    {
        public Task HandleAsync(TestNotification notification, CancellationToken cancellationToken)
        {
            calls.Add("async");
            return Task.CompletedTask;
        }
    }

    private sealed class SynchronousCacheHandler(List<string> calls) : DistributedCacheNotificationHandlerBase<int, TestNotification>
    {
        protected override IEnumerable<int> GetEntities(TestNotification notification) => [1];

        [Obsolete("Overrides an obsolete member.")]
        protected override void Handle(IEnumerable<int> entities) => calls.Add("synchronous");
    }

    private sealed class AwaitedCacheHandler(List<string> calls) : DistributedCacheNotificationHandlerBase<int, TestNotification>
    {
        protected override IEnumerable<int> GetEntities(TestNotification notification) => [1];

        [Obsolete("Overrides an obsolete member.")]
        protected override void Handle(IEnumerable<int> entities) => calls.Add("not awaited");

        protected override async Task HandleAsync(IEnumerable<int> entities, IDictionary<string, object?> state)
        {
            await Task.Delay(1);
            calls.Add("awaited");
        }
    }
}
