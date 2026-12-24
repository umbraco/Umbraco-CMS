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

    private IEFCoreScopeProvider<TestUmbracoDbContext> EFCoreScopeProvider =>
        GetRequiredService<IEFCoreScopeProvider<TestUmbracoDbContext>>();

    private IEFCoreScopeAccessor<TestUmbracoDbContext> EFCoreScopeAccessor =>
        GetRequiredService<IEFCoreScopeAccessor<TestUmbracoDbContext>>();

    [TestCase(false)]
    [TestCase(true)]
    public void Disposing_Attached_Detached_Scope_Restores_Original_Ambient_Scope_And_Detaches(bool notificationHandlerThrows)
    {
        using IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope();
        IScopeContext? context = EFCoreScopeProvider.AmbientScopeContext;
        IEFCoreScope<TestUmbracoDbContext> detached = CreateAttachedDetachedScope(notificationHandlerThrows);

        Assert.That(detached.Dispose, notificationHandlerThrows ? Throws.InvalidOperationException : Throws.Nothing);

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Disposing_Attached_Detached_Scope_Asynchronously_Restores_Original_Ambient_Scope_And_Detaches(bool notificationHandlerThrows)
    {
        await using IEFCoreScope<TestUmbracoDbContext> scope = EFCoreScopeProvider.CreateScope();
        IScopeContext? context = EFCoreScopeProvider.AmbientScopeContext;
        IEFCoreScope<TestUmbracoDbContext> detached = CreateAttachedDetachedScope(notificationHandlerThrows);

        Assert.That(async () => await detached.DisposeAsync(), notificationHandlerThrows ? Throws.InvalidOperationException : Throws.Nothing);

        AssertOriginalAmbientScopeRestored(scope, context, detached);
    }

    private IEFCoreScope<TestUmbracoDbContext> CreateAttachedDetachedScope(bool publishThrowingNotification)
    {
        IEFCoreScope<TestUmbracoDbContext> detached = EFCoreScopeProvider.CreateDetachedScope();
        EFCoreScopeProvider.AttachScope(detached);
        Assert.That(EFCoreScopeAccessor.AmbientScope, Is.SameAs(detached));

        if (publishThrowingNotification)
        {
            detached.Notifications.Publish(new ThrowingNotification());
        }

        detached.Complete();
        return detached;
    }

    private void AssertOriginalAmbientScopeRestored(
        IEFCoreScope<TestUmbracoDbContext> originalScope,
        IScopeContext? originalContext,
        IEFCoreScope<TestUmbracoDbContext> detached)
    {
        var detachable = (EFCoreDetachableScope<TestUmbracoDbContext>)detached;

        Assert.Multiple(() =>
        {
            Assert.That(EFCoreScopeAccessor.AmbientScope, Is.SameAs(originalScope));
            Assert.That(EFCoreScopeProvider.AmbientScopeContext, Is.SameAs(originalContext));
            Assert.That(detachable.Attached, Is.False);
            Assert.That(detachable.OriginalScope, Is.Null);
            Assert.That(detachable.OriginalContext, Is.Null);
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
