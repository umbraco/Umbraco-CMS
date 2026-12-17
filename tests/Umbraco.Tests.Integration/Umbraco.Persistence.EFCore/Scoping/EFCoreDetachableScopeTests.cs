using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore.DbContext;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore.Scoping;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewEmptyPerTest)]
internal sealed class EFCoreDetachableScopeTests : UmbracoIntegrationTest
{
    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);

        builder.AddNotificationHandler<ThrowingNotification, ThrowingNotificationHandler>();
    }

    private IEFCoreScopeProvider<TestUmbracoDbContext> EfCoreScopeProvider =>
        GetRequiredService<IEFCoreScopeProvider<TestUmbracoDbContext>>();

    private IEFCoreScopeAccessor<TestUmbracoDbContext> EfCoreScopeAccessor =>
        GetRequiredService<IEFCoreScopeAccessor<TestUmbracoDbContext>>();

    [Test]
    public void Disposing_Attached_Detached_Scope_Restores_Original_Ambient_Scope_And_Detaches()
    {
        using IEfCoreScope<TestUmbracoDbContext> scope = EfCoreScopeProvider.CreateScope();
        IScopeContext? context = EfCoreScopeProvider.AmbientScopeContext;

        IEfCoreScope<TestUmbracoDbContext> detached = EfCoreScopeProvider.CreateDetachedScope();
        EfCoreScopeProvider.AttachScope(detached);

        using (detached)
        {
            Assert.AreSame(detached, EfCoreScopeAccessor.AmbientScope);
            detached.Complete();
        }

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    [Test]
    public async Task Disposing_Attached_Detached_Scope_Asynchronously_Restores_Original_Ambient_Scope_And_Detaches()
    {
        await using IEfCoreScope<TestUmbracoDbContext> scope = EfCoreScopeProvider.CreateScope();
        IScopeContext? context = EfCoreScopeProvider.AmbientScopeContext;

        IEfCoreScope<TestUmbracoDbContext> detached = EfCoreScopeProvider.CreateDetachedScope();
        EfCoreScopeProvider.AttachScope(detached);

        await using (detached)
        {
            Assert.AreSame(detached, EfCoreScopeAccessor.AmbientScope);
            detached.Complete();
        }

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    [Test]
    public void Disposing_Attached_Detached_Scope_Detaches_It_When_Publishing_Scoped_Notifications_Throws()
    {
        using IEfCoreScope<TestUmbracoDbContext> scope = EfCoreScopeProvider.CreateScope();
        IScopeContext? context = EfCoreScopeProvider.AmbientScopeContext;

        IEfCoreScope<TestUmbracoDbContext> detached = EfCoreScopeProvider.CreateDetachedScope();
        EfCoreScopeProvider.AttachScope(detached);
        detached.Notifications.Publish(new ThrowingNotification());
        detached.Complete();

        Assert.Throws<InvalidOperationException>(detached.Dispose);

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    [Test]
    public async Task Disposing_Attached_Detached_Scope_Asynchronously_Detaches_It_When_Publishing_Scoped_Notifications_Throws()
    {
        await using IEfCoreScope<TestUmbracoDbContext> scope = EfCoreScopeProvider.CreateScope();
        IScopeContext? context = EfCoreScopeProvider.AmbientScopeContext;

        IEfCoreScope<TestUmbracoDbContext> detached = EfCoreScopeProvider.CreateDetachedScope();
        EfCoreScopeProvider.AttachScope(detached);
        detached.Notifications.Publish(new ThrowingNotification());
        detached.Complete();

        Assert.ThrowsAsync<InvalidOperationException>(async () => await detached.DisposeAsync());

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    private void AssertOriginalAmbientScopeRestored(
        IEfCoreScope<TestUmbracoDbContext> originalScope,
        IScopeContext? originalContext,
        IEfCoreScope<TestUmbracoDbContext> detached)
    {
        var detachable = (EFCoreDetachableScope<TestUmbracoDbContext>)detached;

        Assert.Multiple(() =>
        {
            Assert.AreSame(originalScope, EfCoreScopeAccessor.AmbientScope);
            Assert.AreSame(originalContext, EfCoreScopeProvider.AmbientScopeContext);
            Assert.IsFalse(detachable.Attached);
            Assert.IsNull(detachable.OriginalScope);
            Assert.IsNull(detachable.OriginalContext);
        });
    }

    private sealed class ThrowingNotification : INotification
    {
    }

    private sealed class ThrowingNotificationHandler : INotificationHandler<ThrowingNotification>
    {
        public void Handle(ThrowingNotification notification) => throw new InvalidOperationException();
    }
}
