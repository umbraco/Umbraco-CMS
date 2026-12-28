// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Cache;

[TestFixture]
public class CacheRefresherAsyncContractTests
{
    private Mock<IEventAggregator> _eventAggregator = null!;
    private List<string> _calls = null!;

    [SetUp]
    public void SetUp()
    {
        _eventAggregator = new Mock<IEventAggregator>();
        _calls = [];
    }

    [Test]
    public async Task Interface_Defaults_Call_The_Synchronous_Methods_Once()
    {
        IPayloadCacheRefresher<int> refresher = new BareRefresher(_calls);
        var guid = Guid.NewGuid();

        await refresher.RefreshAllAsync();
        await refresher.RefreshAsync(1);
        await refresher.RefreshAsync(guid);
        await refresher.RemoveAsync(2);
        await refresher.RefreshAsync("json");
        await refresher.RefreshAsync([3]);

        CollectionAssert.AreEqual(new[] { "all", "id 1", $"guid {guid}", "remove 2", "json json", "payload 3" }, _calls);
    }

    [Test]
    public async Task Synchronous_Overrides_Are_Called_Once()
    {
        var refresher = new SynchronousRefresher(_eventAggregator.Object, _calls);
        var guid = Guid.NewGuid();

        await refresher.RefreshAllAsync();
        await refresher.RefreshAsync(1);
        await refresher.RefreshAsync(guid);
        await refresher.RemoveAsync(2);
        await refresher.RefreshAsync([3]);

        CollectionAssert.AreEqual(new[] { "all", "id 1", $"guid {guid}", "remove 2", "payload 3" }, _calls);
        VerifyPublished(synchronous: 5, asynchronous: 0);
    }

    [Test]
    public async Task Json_Reaches_A_Synchronous_Payload_Override_Once()
    {
        var refresher = new SynchronousRefresher(_eventAggregator.Object, _calls);

        await refresher.RefreshAsync("[3]");

        CollectionAssert.AreEqual(new[] { "payload 3" }, _calls);
        VerifyPublished(synchronous: 1, asynchronous: 0);
    }

    [Test]
    public async Task Synchronous_Json_Override_Is_Called_Once()
    {
        var refresher = new SynchronousJsonRefresher(_eventAggregator.Object, _calls);

        await refresher.RefreshAsync("[3]");

        CollectionAssert.AreEqual(new[] { "json [3]" }, _calls);
        VerifyPublished(synchronous: 0, asynchronous: 1);
    }

    [Test]
    public async Task Asynchronous_Override_Can_Call_Its_Base_Without_Running_The_Synchronous_Override()
    {
        var refresher = new AsynchronousRefresher(_eventAggregator.Object, _calls);

        await refresher.RefreshAsync([3]);
        await refresher.RefreshAsync("[4]");

        CollectionAssert.AreEqual(new[] { "async payload 3", "async payload 4" }, _calls);
        VerifyPublished(synchronous: 0, asynchronous: 2);
    }

    [Test]
    public async Task Without_Overrides_The_Notification_Is_Published_Asynchronously()
    {
        var refresher = new PlainRefresher(_eventAggregator.Object);

        await refresher.RefreshAllAsync();
        await refresher.RefreshAsync(1);
        await refresher.RefreshAsync(Guid.NewGuid());
        await refresher.RemoveAsync(2);
        await refresher.RefreshAsync("[3]");
        await refresher.RefreshAsync([3]);

        VerifyPublished(synchronous: 0, asynchronous: 6);
    }

    private void VerifyPublished(int synchronous, int asynchronous)
    {
#pragma warning disable CS0618 // Type or member is obsolete
        _eventAggregator.Verify(x => x.Publish(It.IsAny<CacheRefresherNotification>()), Times.Exactly(synchronous));
#pragma warning restore CS0618 // Type or member is obsolete
        _eventAggregator.Verify(x => x.PublishAsync(It.IsAny<CacheRefresherNotification>(), It.IsAny<CancellationToken>()), Times.Exactly(asynchronous));
    }

    public class TestNotification(object messageObject, MessageType messageType) : CacheRefresherNotification(messageObject, messageType);

    private sealed class BareRefresher(List<string> calls) : IPayloadCacheRefresher<int>
    {
        public Guid RefresherUniqueId { get; } = Guid.NewGuid();

        public string Name => nameof(BareRefresher);

        public void RefreshAll() => calls.Add("all");

        public void Refresh(int id) => calls.Add($"id {id}");

        public void Refresh(Guid id) => calls.Add($"guid {id}");

        public void Remove(int id) => calls.Add($"remove {id}");

        public void Refresh(string json) => calls.Add($"json {json}");

        public void Refresh(int[] payloads) => calls.Add($"payload {payloads.Single()}");
    }

    private class PlainRefresher(IEventAggregator eventAggregator)
        : PayloadCacheRefresherBase<TestNotification, int>(
            AppCaches.NoCache,
            new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
            eventAggregator,
            Mock.Of<ICacheRefresherNotificationFactory>(x =>
                x.Create<TestNotification>(It.IsAny<object>(), It.IsAny<MessageType>()) == new TestNotification(new object(), MessageType.RefreshAll)))
    {
        public override Guid RefresherUniqueId { get; } = Guid.NewGuid();

        public override string Name => GetType().Name;
    }

    private class SynchronousRefresher(IEventAggregator eventAggregator, List<string> calls) : PlainRefresher(eventAggregator)
    {
        protected List<string> Calls { get; } = calls;

        public override void RefreshAll()
        {
            Calls.Add("all");
            base.RefreshAll();
        }

        public override void Refresh(int id)
        {
            Calls.Add($"id {id}");
            base.Refresh(id);
        }

        public override void Refresh(Guid id)
        {
            Calls.Add($"guid {id}");
            base.Refresh(id);
        }

        public override void Remove(int id)
        {
            Calls.Add($"remove {id}");
            base.Remove(id);
        }

        public override void Refresh(int[] payloads)
        {
            Calls.Add($"payload {payloads.Single()}");
            base.Refresh(payloads);
        }
    }

    private sealed class AsynchronousRefresher(IEventAggregator eventAggregator, List<string> calls) : SynchronousRefresher(eventAggregator, calls)
    {
        public override async Task RefreshAsync(int[] payloads)
        {
            await Task.Yield();
            Calls.Add($"async payload {payloads.Single()}");
            await base.RefreshAsync(payloads);
        }
    }

    private sealed class SynchronousJsonRefresher(IEventAggregator eventAggregator, List<string> calls) : PlainRefresher(eventAggregator)
    {
        public override void Refresh(string json)
        {
            calls.Add($"json {json}");
            OnCacheUpdatedAsync(new TestNotification(json, MessageType.RefreshByJson)).GetAwaiter().GetResult();
        }
    }
}
