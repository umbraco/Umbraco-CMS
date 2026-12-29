using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore.DbContext;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore.Scoping;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewEmptyPerTest)]
internal sealed class EFCoreScopeAsyncDisposeTests : UmbracoIntegrationTest
{
    private IEFCoreScopeProvider<TestUmbracoDbContext> EFCoreScopeProvider => GetRequiredService<IEFCoreScopeProvider<TestUmbracoDbContext>>();

    private IEFCoreScopeAccessor<TestUmbracoDbContext> EFCoreScopeAccessor => GetRequiredService<IEFCoreScopeAccessor<TestUmbracoDbContext>>();

    private IScopeAccessor InfrastructureScopeAccessor => GetRequiredService<IScopeAccessor>();

    private NotificationRecorder Recorder => GetRequiredService<NotificationRecorder>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);

        builder.Services.AddSingleton<NotificationRecorder>();
        builder.Services.AddUnique<IEventAggregator>(serviceProvider => new RecordingEventAggregator(
            new EventAggregator(serviceProvider.GetRequiredService<ServiceFactory>()),
            serviceProvider.GetRequiredService<NotificationRecorder>()));
        builder.AddNotificationAsyncHandler<TestNotification, TestNotificationAsyncHandler>();
    }

    [Test]
    public async Task Disposing_Outermost_Scope_Asynchronously_Publishes_Scoped_Notifications_Asynchronously_After_Exiting_The_Scope()
    {
        await using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            scope.Notifications.Publish(new TestNotification());
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(Recorder.PublishedAsynchronously, Is.EqualTo(1));
            Assert.That(Recorder.PublishedSynchronously, Is.EqualTo(0));
            Assert.That(Recorder.HandledWithoutAmbientScopes, Is.EqualTo(1));
            Assert.That(Recorder.HandledWithAmbientScopes, Is.EqualTo(0));
            Assert.That(EFCoreScopeAccessor.AmbientScope, Is.Null);
            Assert.That(InfrastructureScopeAccessor.AmbientScope, Is.Null);
        });
    }

    [Test]
    public void Disposing_Outermost_Scope_Synchronously_Publishes_Scoped_Notifications_Synchronously()
    {
        using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            scope.Notifications.Publish(new TestNotification());
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(Recorder.PublishedSynchronously, Is.EqualTo(1));
            Assert.That(Recorder.PublishedAsynchronously, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Disposing_Nested_Scope_Asynchronously_Publishes_Scoped_Notifications_Only_When_The_Outermost_Scope_Exits()
    {
        await using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            await using (IEFCoreScope<TestUmbracoDbContext> childScope = EFCoreScopeProvider.CreateScope())
            {
                childScope.Notifications.Publish(new TestNotification());
                childScope.Complete();
            }

            Assert.That(Recorder.PublishedAsynchronously + Recorder.PublishedSynchronously, Is.EqualTo(0));
            Assert.That(EFCoreScopeAccessor.AmbientScope, Is.SameAs(scope));
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(Recorder.PublishedAsynchronously, Is.EqualTo(1));
            Assert.That(Recorder.PublishedSynchronously, Is.EqualTo(0));
            Assert.That(EFCoreScopeAccessor.AmbientScope, Is.Null);
        });
    }

    [Test]
    public async Task Disposing_Scope_Asynchronously_Commits_When_Completed_And_Otherwise_Rolls_Back_Without_Publishing_Scoped_Notifications()
    {
        await using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            await scope.ExecuteWithContextAsync<Task>(async database =>
            {
                await database.Database.ExecuteSqlAsync($"CREATE TABLE tmp (id INT, name NVARCHAR(64))");
                await database.Database.ExecuteSqlAsync($"INSERT INTO tmp (id, name) VALUES (1, 'completed')");
            });
            scope.Complete();
        }

        await using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            await scope.ExecuteWithContextAsync<Task>(async database =>
                await database.Database.ExecuteSqlAsync($"INSERT INTO tmp (id, name) VALUES (2, 'not completed')"));
            scope.Notifications.Publish(new TestNotification());
        }

        Assert.That(Recorder.PublishedAsynchronously + Recorder.PublishedSynchronously, Is.EqualTo(0));

        await using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            await scope.ExecuteWithContextAsync<Task>(async database =>
            {
                var names = await database.Database.SqlQuery<string>($"SELECT name AS Value FROM tmp").ToListAsync();
                Assert.That(names, Has.Count.EqualTo(1).And.Contains("completed"));
            });
            scope.Complete();
        }
    }

    [Test]
    public async Task Disposing_Outermost_Scope_Asynchronously_Disposes_The_Inner_Infrastructure_Scope()
    {
        IScope? infrastructureScope;
        await using (IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope())
        {
            infrastructureScope = InfrastructureScopeAccessor.AmbientScope;
            Assert.That(infrastructureScope, Is.Not.Null);
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(EFCoreScopeAccessor.AmbientScope, Is.Null);
            Assert.That(InfrastructureScopeAccessor.AmbientScope, Is.Null);
            Assert.Throws<ObjectDisposedException>(() => _ = infrastructureScope!.Database);
        });
    }

    private sealed class TestNotification : INotification
    {
    }

    private sealed class NotificationRecorder
    {
        private int _publishedSynchronously;
        private int _publishedAsynchronously;
        private int _handledWithAmbientScopes;
        private int _handledWithoutAmbientScopes;

        public int PublishedSynchronously => _publishedSynchronously;

        public int PublishedAsynchronously => _publishedAsynchronously;

        public int HandledWithAmbientScopes => _handledWithAmbientScopes;

        public int HandledWithoutAmbientScopes => _handledWithoutAmbientScopes;

        public void RecordPublished<TNotification>(IEnumerable<TNotification> notifications, bool asynchronously)
        {
            var count = notifications.OfType<TestNotification>().Count();
            Interlocked.Add(ref asynchronously ? ref _publishedAsynchronously : ref _publishedSynchronously, count);
        }

        public void RecordHandled(bool withAmbientScopes)
            => Interlocked.Increment(ref withAmbientScopes ? ref _handledWithAmbientScopes : ref _handledWithoutAmbientScopes);
    }

    private sealed class TestNotificationAsyncHandler : INotificationAsyncHandler<TestNotification>
    {
        private readonly NotificationRecorder _recorder;
        private readonly IEFCoreScopeAccessor<TestUmbracoDbContext> _efCoreScopeAccessor;
        private readonly IScopeAccessor _scopeAccessor;

        public TestNotificationAsyncHandler(
            NotificationRecorder recorder,
            IEFCoreScopeAccessor<TestUmbracoDbContext> efCoreScopeAccessor,
            IScopeAccessor scopeAccessor)
        {
            _recorder = recorder;
            _efCoreScopeAccessor = efCoreScopeAccessor;
            _scopeAccessor = scopeAccessor;
        }

        public async Task HandleAsync(TestNotification notification, CancellationToken cancellationToken)
        {
            await Task.Yield();
            _recorder.RecordHandled(_efCoreScopeAccessor.AmbientScope is not null || _scopeAccessor.AmbientScope is not null);
        }
    }

    private sealed class RecordingEventAggregator : IEventAggregator
    {
        private readonly IEventAggregator _inner;
        private readonly NotificationRecorder _recorder;

        public RecordingEventAggregator(IEventAggregator inner, NotificationRecorder recorder)
        {
            _inner = inner;
            _recorder = recorder;
        }

#pragma warning disable CS0618 // Type or member is obsolete
        public void Publish<TNotification>(TNotification notification)
            where TNotification : INotification
            => Publish<TNotification, INotificationHandler>(notification.Yield());

        public void Publish<TNotification, TNotificationHandler>(IEnumerable<TNotification> notifications)
            where TNotification : INotification
            where TNotificationHandler : INotificationHandler
        {
            _recorder.RecordPublished(notifications, asynchronously: false);
            _inner.Publish<TNotification, TNotificationHandler>(notifications);
        }

        public bool PublishCancelable<TCancelableNotification>(TCancelableNotification notification)
            where TCancelableNotification : ICancelableNotification
            => _inner.PublishCancelable(notification);
#pragma warning restore CS0618 // Type or member is obsolete

        public Task PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
            => PublishAsync<TNotification, INotificationHandler>(notification.Yield(), cancellationToken);

        public Task PublishAsync<TNotification, TNotificationHandler>(IEnumerable<TNotification> notifications, CancellationToken cancellationToken = default)
            where TNotification : INotification
            where TNotificationHandler : INotificationHandler
        {
            _recorder.RecordPublished(notifications, asynchronously: true);
            return _inner.PublishAsync<TNotification, TNotificationHandler>(notifications, cancellationToken);
        }

        public Task<bool> PublishCancelableAsync<TCancelableNotification>(TCancelableNotification notification)
            where TCancelableNotification : ICancelableNotification
            => _inner.PublishCancelableAsync(notification);
    }
}
