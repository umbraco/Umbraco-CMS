// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Cms.Infrastructure.Sync;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Sync;

[TestFixture]
public class ServerMessengerBaseTests
{
    private Mock<IPayloadCacheRefresher<string>> _refresher = null!;
    private Mock<ICacheRefresher<string>> _typedRefresher = null!;

    [SetUp]
    public void SetUp()
    {
        _refresher = new Mock<IPayloadCacheRefresher<string>>();
        _typedRefresher = _refresher.As<ICacheRefresher<string>>();
    }

    [Test]
    public async Task Asynchronous_Delivery_Awaits_The_Refresher_Before_Distributing()
    {
        var completion = new TaskCompletionSource();
        _refresher.Setup(x => x.RefreshAsync(It.IsAny<string[]>())).Returns(completion.Task);
        var messenger = new Messenger();

        Task delivery = messenger.QueueRefreshAsync(_refresher.Object, new[] { "a" });

        Assert.IsFalse(delivery.IsCompleted);
        CollectionAssert.IsEmpty(messenger.Remote);

        completion.SetResult();
        await delivery;

        CollectionAssert.AreEqual(new[] { MessageType.RefreshByJson }, messenger.Remote);
        _refresher.Verify(x => x.RefreshInternal(It.Is<string[]>(p => p.Single() == "a")), Times.Once);
        _refresher.Verify(x => x.Refresh(It.IsAny<string[]>()), Times.Never);
    }

    [Test]
    public async Task Asynchronous_Delivery_Calls_The_Asynchronous_Refresher_Methods()
    {
        var guid = Guid.NewGuid();
        var messenger = new Messenger();

        await messenger.QueueRefreshAllAsync(_refresher.Object);
        await messenger.QueueRefreshAsync(_refresher.Object, 1);
        await messenger.QueueRefreshAsync(_refresher.Object, guid);
        await messenger.QueueRemoveAsync(_refresher.Object, 2);
        await messenger.QueueRefreshAsync(_refresher.Object, x => x.Length, "abc");
        await messenger.QueueRemoveAsync(_refresher.Object, x => x.Length, "abcd");

        _refresher.Verify(x => x.RefreshAllAsync(), Times.Once);
        _refresher.Verify(x => x.RefreshAsync(1), Times.Once);
        _refresher.Verify(x => x.RefreshAsync(guid), Times.Once);
        _refresher.Verify(x => x.RemoveAsync(2), Times.Once);
        _typedRefresher.Verify(x => x.RefreshAsync("abc"), Times.Once);
        _typedRefresher.Verify(x => x.RemoveAsync("abcd"), Times.Once);
        CollectionAssert.AreEqual(
            new[] { MessageType.RefreshAll, MessageType.RefreshById, MessageType.RefreshById, MessageType.RemoveById, MessageType.RefreshById, MessageType.RemoveById },
            messenger.Remote);
    }

    [Test]
    public void Synchronous_Delivery_Calls_Only_The_Synchronous_Refresher_Methods()
    {
        var messenger = new Messenger();

        messenger.QueueRefreshAll(_refresher.Object);
        messenger.QueueRefresh(_refresher.Object, 1);
        messenger.QueueRefresh(_refresher.Object, new[] { "a" });

        _refresher.Verify(x => x.RefreshAll(), Times.Once);
        _refresher.Verify(x => x.Refresh(1), Times.Once);
        _refresher.Verify(x => x.Refresh(It.IsAny<string[]>()), Times.Once);
        _refresher.Verify(x => x.RefreshAllAsync(), Times.Never);
        _refresher.Verify(x => x.RefreshAsync(It.IsAny<int>()), Times.Never);
        _refresher.Verify(x => x.RefreshAsync(It.IsAny<string[]>()), Times.Never);
    }

    [Test]
    public async Task Synchronous_Delivery_Overrides_Are_Called_Once()
    {
        var messenger = new SynchronousMessenger();

        await messenger.QueueRefreshAllAsync(_refresher.Object);
        await messenger.QueueRefreshAsync(_refresher.Object, new[] { "a" });
        await messenger.QueueRefreshAsync(_refresher.Object, x => x.Length, "abc");

        CollectionAssert.AreEqual(new[] { "message", "payload", "instances" }, messenger.Calls);
        _refresher.Verify(x => x.RefreshAll(), Times.Once);
        _refresher.Verify(x => x.RefreshAllAsync(), Times.Never);
        Assert.AreEqual(3, messenger.Remote.Count);
    }

    [Test]
    public async Task Asynchronous_Delivery_Override_Can_Call_Its_Base_Without_Running_The_Synchronous_Override()
    {
        var messenger = new AsynchronousMessenger();

        await messenger.QueueRefreshAsync(_refresher.Object, new[] { "a" });

        CollectionAssert.AreEqual(new[] { "async payload" }, messenger.Calls);
        _refresher.Verify(x => x.RefreshAsync(It.IsAny<string[]>()), Times.Once);
        Assert.AreEqual(1, messenger.Remote.Count);
    }

    private class Messenger() : ServerMessengerBase(true, new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()))
    {
        public List<string> Calls { get; } = [];

        public List<MessageType> Remote { get; } = [];

        public override void Sync()
        {
        }

        public override void SendMessages()
        {
        }

        protected override void DeliverRemote(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
            => Remote.Add(messageType);
    }

    private class SynchronousMessenger : Messenger
    {
        protected override void Deliver<TPayload>(ICacheRefresher refresher, TPayload[] payload)
        {
            Calls.Add("payload");
            base.Deliver(refresher, payload);
        }

        protected override void Deliver(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
        {
            Calls.Add("message");
            base.Deliver(refresher, messageType, ids, json);
        }

        protected override void Deliver<T>(ICacheRefresher refresher, MessageType messageType, Func<T, object> getId, IEnumerable<T> instances)
        {
            Calls.Add("instances");
            base.Deliver(refresher, messageType, getId, instances);
        }
    }

    private sealed class AsynchronousMessenger : SynchronousMessenger
    {
        protected override async Task DeliverAsync<TPayload>(ICacheRefresher refresher, TPayload[] payload)
        {
            Calls.Add("async payload");
            await base.DeliverAsync(refresher, payload);
        }
    }
}
