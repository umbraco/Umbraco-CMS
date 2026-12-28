// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Tests.UnitTests.TestHelpers;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Events;

[TestFixture]
public class EventAggregatorTests
{
    private const int A = 3;
    private const int B = 5;
    private const int C = 7;
    private IUmbracoBuilder _builder;

    [SetUp]
    public void Setup()
    {
        var register = TestHelper.GetServiceCollection();
        _builder = new UmbracoBuilder(register, Mock.Of<IConfiguration>(), TestHelper.GetMockedTypeLoader());
    }

    [Test]
    public void CanPublish()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerA>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerB>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerC>();
        _builder.AddNotificationHandler<ChildNotification, NotificationHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notification = new Notification();
#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish(notification);
#pragma warning restore CS0618 // Type or member is obsolete

        var childNotification = new ChildNotification();
#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish(childNotification);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.AreEqual(A + B + C, notification.SubscriberCount, "Notification should be handled by all 3 registered INotificationHandlers (A, B and C).");
        Assert.AreEqual(A, childNotification.SubscriberCount, "ChildNotification should only be handled by a single registered INotificationHandler (A).");
    }

    [Test]
    public async Task CanPublishAsync()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerA>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerB>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerC>();
        _builder.AddNotificationAsyncHandler<ChildNotification, NotificationAsyncHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notification = new Notification();
        await aggregator.PublishAsync(notification);

        var childNotification = new ChildNotification();
        await aggregator.PublishAsync(childNotification);

        Assert.AreEqual(A + B + C, notification.SubscriberCount, "Notification should be handled by all 3 registered INotificationAsyncHandlers (A, B and C).");
        Assert.AreEqual(A, childNotification.SubscriberCount, "ChildNotification should only be handled by a single registered INotificationAsyncHandler (A).");
    }

    [Test]
    public void CanPublishMultiple()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerA>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerB>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerC>();
        _builder.AddNotificationHandler<ChildNotification, NotificationHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notifications = new Notification[]
        {
            new Notification(),
            new Notification(),
            new ChildNotification()
        };
#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish(notifications);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.AreEqual(A + B + C, notifications[0].SubscriberCount, "Notification should be handled by all 3 registered INotificationHandlers (A, B and C).");
        Assert.AreEqual(A + B + C, notifications[1].SubscriberCount, "Notification should be handled by all 3 registered INotificationHandlers (A, B and C).");
        Assert.AreEqual(A, notifications[2].SubscriberCount, "ChildNotification should only be handled by a single registered INotificationHandler (A).");
    }

    [Test]
    public async Task CanPublishMultipleAsync()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerA>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerB>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerC>();
        _builder.AddNotificationAsyncHandler<ChildNotification, NotificationAsyncHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notifications = new Notification[]
        {
            new Notification(),
            new Notification(),
            new ChildNotification()
        };
        await aggregator.PublishAsync(notifications);

        Assert.AreEqual(A + B + C, notifications[0].SubscriberCount, "Notification should be handled by all 3 registered INotificationAsyncHandlers (A, B and C).");
        Assert.AreEqual(A + B + C, notifications[1].SubscriberCount, "Notification should be handled by all 3 registered INotificationAsyncHandlers (A, B and C).");
        Assert.AreEqual(A, notifications[2].SubscriberCount, "ChildNotification should only be handled by a single registered INotificationAsyncHandler (A).");
    }

    [Test]
    public void CanPublishDistributedCache()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerA>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerB>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerC>();
        _builder.AddNotificationHandler<ChildNotification, NotificationHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notification = new Notification();
#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish<INotification, IDistributedCacheNotificationHandler>(notification);
#pragma warning restore CS0618 // Type or member is obsolete

        var childNotification = new ChildNotification();
#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish<INotification, IDistributedCacheNotificationHandler>(childNotification);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.AreEqual(B, notification.SubscriberCount, "Notification should only be handled by a single registered IDistributedCacheNotificationHandler (B).");
        Assert.AreEqual(0, childNotification.SubscriberCount, "ChildNotification should not be handled, since it has no registered IDistributedCacheNotificationHandler.");
    }

    [Test]
    public async Task CanPublishDistributedCacheAsync()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerA>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerB>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerC>();
        _builder.AddNotificationAsyncHandler<ChildNotification, NotificationAsyncHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notification = new Notification();
        await aggregator.PublishAsync<INotification, IDistributedCacheNotificationHandler>(notification);

        var childNotification = new ChildNotification();
        await aggregator.PublishAsync<INotification, IDistributedCacheNotificationHandler>(childNotification);

        Assert.AreEqual(B, notification.SubscriberCount, "Notification should only be handled by a single registered IDistributedCacheNotificationHandler (B).");
        Assert.AreEqual(0, childNotification.SubscriberCount, "ChildNotification should not be handled, since it has no registered IDistributedCacheNotificationHandler.");
    }

    [Test]
    public void CanPublishMultipleDistributedCache()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerA>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerB>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerC>();
        _builder.AddNotificationHandler<ChildNotification, NotificationHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notifications = new Notification[]
        {
            new Notification(),
            new Notification(),
            new ChildNotification()
        };
#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish<INotification, IDistributedCacheNotificationHandler>(notifications);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.AreEqual(B, notifications[0].SubscriberCount, "Notification should only be handled by a single registered IDistributedCacheNotificationHandler (B).");
        Assert.AreEqual(B, notifications[1].SubscriberCount, "Notification should only be handled by a single registered IDistributedCacheNotificationHandler (B).");
        Assert.AreEqual(0, notifications[2].SubscriberCount, "ChildNotification should not be handled, since it has no registered IDistributedCacheNotificationHandler.");
    }

    [Test]
    public async Task CanPublishMultipleDistributedCacheAsync()
    {
        _builder.Services.AddScoped<Adder>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerA>();
        _builder.AddNotificationAsyncHandler<Notification, NotificationAsyncHandlerB>();
        _builder.AddNotificationHandler<Notification, NotificationHandlerC>();
        _builder.AddNotificationAsyncHandler<ChildNotification, NotificationAsyncHandlerA>();

        var provider = _builder.Services.BuildServiceProvider();
        var aggregator = provider.GetService<IEventAggregator>();

        var notifications = new Notification[]
        {
            new Notification(),
            new Notification(),
            new ChildNotification()
        };
        await aggregator.PublishAsync<INotification, IDistributedCacheNotificationHandler>(notifications);

        Assert.AreEqual(B, notifications[0].SubscriberCount, "Notification should only be handled by a single registered IDistributedCacheNotificationHandler (B).");
        Assert.AreEqual(B, notifications[1].SubscriberCount, "Notification should only be handled by a single registered IDistributedCacheNotificationHandler (B).");
        Assert.AreEqual(0, notifications[2].SubscriberCount, "ChildNotification should not be handled, since it has no registered IDistributedCacheNotificationHandler.");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Handlers_Run_In_Publish_Order_With_Synchronous_Handlers_First_Per_Notification_Type(bool publishAsynchronously)
    {
        var calls = new List<string>();
        IEventAggregator aggregator = CreateRecordingAggregator(calls);

        await PublishAsync(aggregator, publishAsynchronously, new FirstNotification(), new FirstNotification(), new SecondNotification(), new FirstNotification());

        CollectionAssert.AreEqual(
            new[]
            {
                "sync FirstNotification", "sync FirstNotification", "async FirstNotification", "async FirstNotification",
                "sync SecondNotification", "async SecondNotification",
                "sync FirstNotification", "async FirstNotification",
            },
            calls);
    }

    [Test]
    public void Synchronous_Handlers_Run_On_The_Calling_Thread_When_Publishing_Synchronously()
    {
        var threadIds = new List<int>();
        IEventAggregator aggregator = CreateRecordingAggregator([], () => threadIds.Add(Environment.CurrentManagedThreadId));

#pragma warning disable CS0618 // Type or member is obsolete
        aggregator.Publish(new INotification[] { new FirstNotification(), new SecondNotification() });
#pragma warning restore CS0618 // Type or member is obsolete

        CollectionAssert.AreEqual(new[] { Environment.CurrentManagedThreadId, Environment.CurrentManagedThreadId }, threadIds);
    }

    [Test]
    public async Task Cancelling_Skips_Only_The_Remaining_Asynchronous_Handlers()
    {
        var calls = new List<string>();
        using var cancellationTokenSource = new CancellationTokenSource();
        IEventAggregator aggregator = CreateRecordingAggregator(calls, cancellationTokenSource.Cancel);

        await aggregator.PublishAsync(new INotification[] { new FirstNotification(), new SecondNotification() }, cancellationTokenSource.Token);

        CollectionAssert.AreEqual(new[] { "sync FirstNotification", "sync SecondNotification" }, calls);
    }

    private static IEventAggregator CreateRecordingAggregator(List<string> calls, Action? onSynchronousHandler = null)
    {
        ServiceProvider services = new ServiceCollection()
            .AddSingleton<INotificationHandler<FirstNotification>>(new RecordingHandler<FirstNotification>(calls, onSynchronousHandler))
            .AddSingleton<INotificationHandler<SecondNotification>>(new RecordingHandler<SecondNotification>(calls, onSynchronousHandler))
            .AddSingleton<INotificationAsyncHandler<FirstNotification>>(new RecordingAsyncHandler<FirstNotification>(calls))
            .AddSingleton<INotificationAsyncHandler<SecondNotification>>(new RecordingAsyncHandler<SecondNotification>(calls))
            .BuildServiceProvider();

        return new EventAggregator(services.GetService);
    }

    private static async Task PublishAsync(IEventAggregator aggregator, bool publishAsynchronously, params INotification[] notifications)
    {
        if (publishAsynchronously)
        {
            await aggregator.PublishAsync(notifications);
        }
        else
        {
#pragma warning disable CS0618 // Type or member is obsolete
            aggregator.Publish(notifications);
#pragma warning restore CS0618 // Type or member is obsolete
        }
    }

    private sealed class FirstNotification : INotification;

    private sealed class SecondNotification : INotification;

    private sealed class RecordingHandler<TNotification>(List<string> calls, Action? onHandle) : INotificationHandler<TNotification>
        where TNotification : INotification
    {
        public void Handle(TNotification notification)
        {
            calls.Add($"sync {typeof(TNotification).Name}");
            onHandle?.Invoke();
        }
    }

    private sealed class RecordingAsyncHandler<TNotification>(List<string> calls) : INotificationAsyncHandler<TNotification>
        where TNotification : INotification
    {
        public async Task HandleAsync(TNotification notification, CancellationToken cancellationToken)
        {
            // Completes on another thread, so what follows does not stay on the calling thread by accident.
            await Task.Delay(1, CancellationToken.None).ConfigureAwait(false);
            calls.Add($"async {typeof(TNotification).Name}");
        }
    }

    public class Notification : INotification
    {
        public int SubscriberCount { get; set; }
    }

    public class ChildNotification : Notification
    { }

    public class NotificationHandlerA : INotificationHandler<Notification>
    {
        public void Handle(Notification notification) => notification.SubscriberCount += A;
    }

    public class NotificationHandlerB : IDistributedCacheNotificationHandler<Notification>
    {
        public void Handle(Notification notification) => notification.SubscriberCount += B;
    }

    public class NotificationHandlerC : INotificationHandler<Notification>
    {
        private readonly Adder _adder;

        public NotificationHandlerC(Adder adder) => _adder = adder;

        public void Handle(Notification notification) =>
            notification.SubscriberCount = _adder.Add(notification.SubscriberCount, C);
    }

    public class NotificationAsyncHandlerA : INotificationAsyncHandler<Notification>
    {
        public Task HandleAsync(Notification notification, CancellationToken cancellationToken)
        {
            notification.SubscriberCount += A;
            return Task.CompletedTask;
        }
    }

    public class NotificationAsyncHandlerB : INotificationAsyncHandler<Notification>, IDistributedCacheNotificationHandler
    {
        public Task HandleAsync(Notification notification, CancellationToken cancellationToken)
        {
            notification.SubscriberCount += B;
            return Task.CompletedTask;
        }
    }

    public class NotificationAsyncHandlerC : INotificationAsyncHandler<Notification>
    {
        private readonly Adder _adder;

        public NotificationAsyncHandlerC(Adder adder) => _adder = adder;

        public Task HandleAsync(Notification notification, CancellationToken cancellationToken)
        {
            notification.SubscriberCount = _adder.Add(notification.SubscriberCount, C);
            return Task.CompletedTask;
        }
    }

    public class Adder
    {
        public int Add(int a, int b) => a + b;
    }
}
