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

    [TestCase(false)]
    [TestCase(true)]
    public void Disposing_Attached_Detached_Scope_Restores_Original_Ambient_Scope_And_Detaches(bool notificationHandlerThrows)
    {
        using IEfCoreScope<TestUmbracoDbContext> scope = EfCoreScopeProvider.CreateScope();
        IScopeContext? context = EfCoreScopeProvider.AmbientScopeContext;
        IEfCoreScope<TestUmbracoDbContext> detached = CreateAttachedDetachedScope(notificationHandlerThrows);

        Assert.That(detached.Dispose, notificationHandlerThrows ? Throws.InvalidOperationException : Throws.Nothing);

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Disposing_Attached_Detached_Scope_Asynchronously_Restores_Original_Ambient_Scope_And_Detaches(bool notificationHandlerThrows)
    {
        await using IEfCoreScope<TestUmbracoDbContext> scope = EfCoreScopeProvider.CreateScope();
        IScopeContext? context = EfCoreScopeProvider.AmbientScopeContext;
        IEfCoreScope<TestUmbracoDbContext> detached = CreateAttachedDetachedScope(notificationHandlerThrows);

        Assert.That(async () => await detached.DisposeAsync(), notificationHandlerThrows ? Throws.InvalidOperationException : Throws.Nothing);

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    private IEfCoreScope<TestUmbracoDbContext> CreateAttachedDetachedScope(bool publishThrowingNotification)
    {
        IEfCoreScope<TestUmbracoDbContext> detached = EfCoreScopeProvider.CreateDetachedScope();
        EfCoreScopeProvider.AttachScope(detached);
        Assert.AreSame(detached, EfCoreScopeAccessor.AmbientScope);

        if (publishThrowingNotification)
        {
            detached.Notifications.Publish(new ThrowingNotification());
        }

        detached.Complete();
        return detached;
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
