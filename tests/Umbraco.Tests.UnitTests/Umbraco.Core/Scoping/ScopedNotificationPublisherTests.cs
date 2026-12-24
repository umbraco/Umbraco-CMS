using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DistributedLocking;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Hosting;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Scoping;

[TestFixture]
public class ScopedNotificationPublisherTests
{
    [Test]
    public void ScopeUsesInjectedNotificationPublisher()
    {
        var notificationPublisherMock = new Mock<IScopedNotificationPublisher>();
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);

        using (ICoreScope scope = scopeProvider.CreateScope(notificationPublisher: notificationPublisherMock.Object))
        {
            scope.Notifications.Publish(Mock.Of<INotification>());
#pragma warning disable CS0618 // Type or member is obsolete
            scope.Notifications.PublishCancelable(Mock.Of<ICancelableNotification>());
#pragma warning restore CS0618 // Type or member is obsolete

            notificationPublisherMock.Verify(x => x.Publish(It.IsAny<INotification>()), Times.Once);
#pragma warning disable CS0618 // Type or member is obsolete
            notificationPublisherMock.Verify(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()), Times.Once);
#pragma warning restore CS0618 // Type or member is obsolete

            // Ensure that the custom scope provider is till used in inner scope.
            using (ICoreScope innerScope = scopeProvider.CreateScope())
            {
                innerScope.Notifications.Publish(Mock.Of<INotification>());
#pragma warning disable CS0618 // Type or member is obsolete
                innerScope.Notifications.PublishCancelable(Mock.Of<ICancelableNotification>());
#pragma warning restore CS0618 // Type or member is obsolete

                notificationPublisherMock.Verify(x => x.Publish(It.IsAny<INotification>()), Times.Exactly(2));
#pragma warning disable CS0618 // Type or member is obsolete
                notificationPublisherMock.Verify(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()), Times.Exactly(2));
#pragma warning restore CS0618 // Type or member is obsolete
            }

            // Ensure scope exit is not called until outermost scope is being disposed
#pragma warning disable CS0618 // Type or member is obsolete
            notificationPublisherMock.Verify(x => x.ScopeExit(It.IsAny<bool>()), Times.Never());
#pragma warning restore CS0618 // Type or member is obsolete
        }

#pragma warning disable CS0618 // Type or member is obsolete
        notificationPublisherMock.Verify(x => x.ScopeExit(It.IsAny<bool>()), Times.Once());
#pragma warning restore CS0618 // Type or member is obsolete

        // Ensure that the event aggregator isn't used directly.
#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregatorMock.Verify(x => x.Publish(It.IsAny<INotification>()), Times.Never);
        eventAggregatorMock.Verify(x => x.PublishCancelable(It.IsAny<ICancelableNotification>()), Times.Never);
#pragma warning restore CS0618 // Type or member is obsolete
    }

    [Test]
    public void SpecifyingNotificationPublishInInnerScopeCausesError()
    {
        var notificationPublisherMock = new Mock<IScopedNotificationPublisher>();
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);

        using (var scope = scopeProvider.CreateScope())
        {
            Assert.Throws<ArgumentException>(() =>
                scopeProvider.CreateScope(notificationPublisher: notificationPublisherMock.Object));
        }
    }

    [Test]
    public async Task Disposing_Scope_Asynchronously_Publishes_Scoped_Notifications_Asynchronously()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);
        ICoreScope? ambientScopeDuringPublish = null;
        eventAggregatorMock
            .Setup(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await Task.Yield();
                ambientScopeDuringPublish = scopeProvider.AmbientScope;
            });

        await using (ICoreScope scope = scopeProvider.CreateScope())
        {
            scope.Notifications.Publish(Mock.Of<INotification>());
            scope.Complete();
        }

        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Once);
#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregatorMock.Verify(x => x.Publish<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>()), Times.Never);
#pragma warning restore CS0618 // Type or member is obsolete
        Assert.That(ambientScopeDuringPublish, Is.Null);
        Assert.That(scopeProvider.AmbientScope, Is.Null);
        Assert.That(scopeProvider.AmbientContext, Is.Null);
    }

    [Test]
    public void Disposing_Scope_Synchronously_Publishes_Scoped_Notifications_Synchronously()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);

        using (ICoreScope scope = scopeProvider.CreateScope())
        {
            scope.Notifications.Publish(Mock.Of<INotification>());
            scope.Complete();
        }

#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregatorMock.Verify(x => x.Publish<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>()), Times.Once);
#pragma warning restore CS0618 // Type or member is obsolete
        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Disposing_Uncompleted_Scope_Asynchronously_Does_Not_Publish_Scoped_Notifications()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);

        await using (ICoreScope scope = scopeProvider.CreateScope())
        {
            scope.Notifications.Publish(Mock.Of<INotification>());
        }

        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Never);
#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregatorMock.Verify(x => x.Publish<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>()), Times.Never);
#pragma warning restore CS0618 // Type or member is obsolete
        Assert.That(scopeProvider.AmbientScope, Is.Null);
    }

    [Test]
    public async Task Disposing_Nested_Scope_Asynchronously_Publishes_Scoped_Notifications_Only_When_The_Outermost_Scope_Exits()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);

        await using (ICoreScope scope = scopeProvider.CreateScope())
        {
            await using (ICoreScope innerScope = scopeProvider.CreateScope())
            {
                innerScope.Notifications.Publish(Mock.Of<INotification>());
                innerScope.Complete();
            }

            eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Never);
            Assert.That(scopeProvider.AmbientScope, Is.SameAs(scope));
            scope.Complete();
        }

        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(scopeProvider.AmbientScope, Is.Null);
    }

    [Test]
    public async Task Disposing_Scope_Asynchronously_Throws_Handler_Exceptions_After_Exiting_The_Scope()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);
        var handlerException = new InvalidOperationException("Handler failed.");
        eventAggregatorMock
            .Setup(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(handlerException);

        await Assert.ThatAsync(
            async () =>
            {
                await using ICoreScope scope = scopeProvider.CreateScope();
                scope.Notifications.Publish(Mock.Of<INotification>());
                scope.Complete();
            },
            Throws.TypeOf<AggregateException>()
                .With.Property(nameof(AggregateException.InnerExceptions)).EqualTo(new[] { handlerException }));

        Assert.That(scopeProvider.AmbientScope, Is.Null);
    }

    [Test]
    public async Task Exiting_Scope_Asynchronously_Uses_Overridden_Synchronous_Publishing()
    {
        var eventAggregatorMock = new Mock<IEventAggregator>();
        var publisher = new SynchronousScopedNotificationPublisher(eventAggregatorMock.Object);
        publisher.Publish(Mock.Of<INotification>());

        await publisher.ScopeExitAsync(true);

        Assert.That(publisher.PublishedCount, Is.EqualTo(1));
        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Disposing_Scope_Asynchronously_Publishes_Scoped_Notifications_And_Rethrows_When_Exiting_The_Scope_Context_Fails()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);
        var enlistedException = new InvalidOperationException("Enlisted action failed.");

        AggregateException? exception = Assert.ThrowsAsync<AggregateException>(async () =>
        {
            await using ICoreScope scope = scopeProvider.CreateScope();
            scopeProvider.Context!.Enlist("test", _ => throw enlistedException);
            scope.Notifications.Publish(Mock.Of<INotification>());
            scope.Complete();
        });

        Assert.That(exception!.Flatten().InnerExceptions.Single(), Is.SameAs(enlistedException));
        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(scopeProvider.AmbientScope, Is.Null);
        Assert.That(scopeProvider.AmbientContext, Is.Null);
    }

    [Test]
    public void Disposing_Scope_Asynchronously_Throws_Exceptions_Of_Every_Exit_Step()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);
        var enlistedException = new InvalidOperationException("Enlisted action failed.");
        var handlerException = new InvalidOperationException("Handler failed.");
        eventAggregatorMock
            .Setup(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(handlerException);

        AggregateException? exception = Assert.ThrowsAsync<AggregateException>(async () =>
        {
            await using ICoreScope scope = scopeProvider.CreateScope();
            scopeProvider.Context!.Enlist("test", _ => throw enlistedException);
            scope.Notifications.Publish(Mock.Of<INotification>());
            scope.Complete();
        });

        Assert.That(exception!.Flatten().InnerExceptions, Is.EquivalentTo(new[] { enlistedException, handlerException }));
        Assert.That(scopeProvider.AmbientScope, Is.Null);
        Assert.That(scopeProvider.AmbientContext, Is.Null);
    }

    [Test]
    public async Task Disposing_Detachable_Scope_Asynchronously_Publishes_Scoped_Notifications_Synchronously_And_Restores_The_Original_Scope()
    {
        var scopeProvider = GetScopeProvider(out var eventAggregatorMock);

        using (ICoreScope originalScope = scopeProvider.CreateScope())
        {
            var detachedScope = scopeProvider.CreateDetachedScope();
            scopeProvider.AttachScope(detachedScope);
            detachedScope.Notifications.Publish(Mock.Of<INotification>());
            detachedScope.Complete();

            await detachedScope.DisposeAsync();

#pragma warning disable CS0618 // Type or member is obsolete
            eventAggregatorMock.Verify(x => x.Publish<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>()), Times.Once);
#pragma warning restore CS0618 // Type or member is obsolete
            eventAggregatorMock.Verify(x => x.PublishAsync<INotification, INotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Never);
            Assert.That(scopeProvider.AmbientScope, Is.SameAs(originalScope));
            originalScope.Complete();
        }

        Assert.That(scopeProvider.AmbientScope, Is.Null);
    }

    [Test]
    public void Publishing_Cancelable_Notification_Publishes_Immediately_To_Matching_Handlers_Only()
    {
        var publisher = new ScopedNotificationPublisher<IDistributedCacheNotificationHandler>(CreateEventAggregator(out List<string> handled));

#pragma warning disable CS0618 // Type or member is obsolete
        var cancelled = publisher.PublishCancelable(new TestCancelableNotification());
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.That(cancelled, Is.False);
        Assert.That(handled, Is.EquivalentTo(new[] { nameof(DistributedCacheHandler), nameof(DistributedCacheAsyncHandler) }));

#pragma warning disable CS0618 // Type or member is obsolete
        publisher.ScopeExit(true);
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.That(handled, Has.Count.EqualTo(2), "Cancelable notifications must not be published again on scope exit.");
    }

    [Test]
    public async Task Publishing_Cancelable_Notification_Asynchronously_Publishes_Immediately_To_Matching_Handlers_Only()
    {
        var publisher = new ScopedNotificationPublisher<IDistributedCacheNotificationHandler>(CreateEventAggregator(out List<string> handled));

        var cancelled = await publisher.PublishCancelableAsync(new TestCancelableNotification());

        Assert.That(cancelled, Is.False);
        Assert.That(handled, Is.EquivalentTo(new[] { nameof(DistributedCacheHandler), nameof(DistributedCacheAsyncHandler) }));

        await publisher.ScopeExitAsync(true);

        Assert.That(handled, Has.Count.EqualTo(2), "Cancelable notifications must not be published again on scope exit.");
    }

    [Test]
    public void Publishing_Cancelable_Notification_Returns_Cancel_Set_By_Matching_Handler()
    {
        var publisher = new ScopedNotificationPublisher<IDistributedCacheNotificationHandler>(CreateEventAggregator(out _));

#pragma warning disable CS0618 // Type or member is obsolete
        var cancelled = publisher.PublishCancelable(new TestCancelableNotification { CancelInHandler = true });
#pragma warning restore CS0618 // Type or member is obsolete

        Assert.That(cancelled, Is.True);
    }

    [Test]
    public async Task Publishing_Cancelable_Notification_Asynchronously_Returns_Cancel_Set_By_Matching_Handler()
    {
        var publisher = new ScopedNotificationPublisher<IDistributedCacheNotificationHandler>(CreateEventAggregator(out _));

        var cancelled = await publisher.PublishCancelableAsync(new TestCancelableNotification { CancelInHandler = true });

        Assert.That(cancelled, Is.True);
    }

    [Test]
    public async Task Publishing_Cancelable_Notification_With_Default_Publisher_Publishes_To_All_Handlers()
    {
        var publisher = new ScopedNotificationPublisher(CreateEventAggregator(out List<string> handled));

        await publisher.PublishCancelableAsync(new TestCancelableNotification());

        Assert.That(handled, Is.EquivalentTo(new[] { nameof(DistributedCacheHandler), nameof(DistributedCacheAsyncHandler), nameof(Handler) }));
    }

    [Test]
    public async Task Publishing_Cancelable_Notification_On_Scope_Exit_Publishes_To_Matching_Handlers_When_The_Scope_Exits()
    {
#pragma warning disable CS0618 // Type or member is obsolete
        var publisher = new ScopedNotificationPublisher<IDistributedCacheNotificationHandler>(CreateEventAggregator(out List<string> handled), true);
#pragma warning restore CS0618 // Type or member is obsolete

        await publisher.PublishCancelableAsync(new TestCancelableNotification());

        Assert.That(handled, Is.Empty);

        await publisher.ScopeExitAsync(true);

        Assert.That(handled, Is.EquivalentTo(new[] { nameof(DistributedCacheHandler), nameof(DistributedCacheAsyncHandler) }));
    }

    [Test]
    public async Task Publishing_Cancelable_Notification_Asynchronously_Uses_Overridden_Synchronous_Publishing()
    {
        var eventAggregatorMock = new Mock<IEventAggregator>();
        var publisher = new SynchronousCancelableScopedNotificationPublisher(eventAggregatorMock.Object);

        await publisher.PublishCancelableAsync(new TestCancelableNotification());

        Assert.That(publisher.PublishedCount, Is.EqualTo(1));
        eventAggregatorMock.Verify(x => x.PublishAsync<INotification, IDistributedCacheNotificationHandler>(It.IsAny<IEnumerable<INotification>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static EventAggregator CreateEventAggregator(out List<string> handled)
    {
        handled = [];

        var services = new ServiceCollection();
        services.AddSingleton(handled);
        services.AddTransient<INotificationHandler<TestCancelableNotification>, DistributedCacheHandler>();
        services.AddTransient<INotificationAsyncHandler<TestCancelableNotification>, DistributedCacheAsyncHandler>();
        services.AddTransient<INotificationHandler<TestCancelableNotification>, Handler>();

        ServiceProvider serviceProvider = services.BuildServiceProvider();
        return new EventAggregator(type => serviceProvider.GetService(type)!);
    }

    public sealed class TestCancelableNotification : ICancelableNotification
    {
        public bool Cancel { get; set; }

        public bool CancelInHandler { get; init; }
    }

    public sealed class DistributedCacheHandler(List<string> handled) : IDistributedCacheNotificationHandler<TestCancelableNotification>
    {
        public void Handle(TestCancelableNotification notification)
        {
            handled.Add(nameof(DistributedCacheHandler));
            notification.Cancel |= notification.CancelInHandler;
        }
    }

    public sealed class DistributedCacheAsyncHandler(List<string> handled) : INotificationAsyncHandler<TestCancelableNotification>, IDistributedCacheNotificationHandler
    {
        public Task HandleAsync(TestCancelableNotification notification, CancellationToken cancellationToken)
        {
            handled.Add(nameof(DistributedCacheAsyncHandler));
            return Task.CompletedTask;
        }
    }

    public sealed class Handler(List<string> handled) : INotificationHandler<TestCancelableNotification>
    {
        public void Handle(TestCancelableNotification notification) => handled.Add(nameof(Handler));
    }

    private sealed class SynchronousCancelableScopedNotificationPublisher : ScopedNotificationPublisher<IDistributedCacheNotificationHandler>
    {
        public SynchronousCancelableScopedNotificationPublisher(IEventAggregator eventAggregator)
            : base(eventAggregator)
        {
        }

        public int PublishedCount { get; private set; }

#pragma warning disable CS0672 // Member overrides obsolete member
        protected override void PublishCancelableNotification(ICancelableNotification notification)
            => PublishedCount++;
#pragma warning restore CS0672 // Member overrides obsolete member
    }

    private sealed class SynchronousScopedNotificationPublisher : ScopedNotificationPublisher
    {
        public SynchronousScopedNotificationPublisher(IEventAggregator eventAggregator)
            : base(eventAggregator)
        {
        }

        public int PublishedCount { get; private set; }

#pragma warning disable CS0672 // Member overrides obsolete member
        protected override void PublishScopedNotifications(IList<INotification> notifications)
            => PublishedCount += notifications.Count;
#pragma warning restore CS0672 // Member overrides obsolete member
    }

    private ScopeProvider GetScopeProvider(out Mock<IEventAggregator> eventAggregatorMock)
    {
        var loggerFactory = NullLoggerFactory.Instance;

        var fileSystems = new FileSystems(
            loggerFactory,
            Mock.Of<IIOHelper>(),
            Options.Create(new GlobalSettings()),
            Mock.Of<IHostingEnvironment>());

        var mediaFileManager = new MediaFileManager(
            Mock.Of<IFileSystem>(),
            Mock.Of<IMediaPathScheme>(),
            loggerFactory.CreateLogger<MediaFileManager>(),
            Mock.Of<IShortStringHelper>(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<Lazy<ICoreScopeProvider>>());

        eventAggregatorMock = new Mock<IEventAggregator>();

        return new ScopeProvider(
            new AmbientScopeStack(),
            new AmbientScopeContextStack(),
            Mock.Of<IDistributedLockingMechanismFactory>(),
            Mock.Of<IUmbracoDatabaseFactory>(),
            fileSystems,
            new TestOptionsMonitor<DebugSettings>(new DebugSettings()),
            mediaFileManager,
            loggerFactory,

            eventAggregatorMock.Object);
    }
}
