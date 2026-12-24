// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Collections.Generic;
using System.Globalization;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Cache;

[TestFixture]
public class DefaultCachePolicyTests
{
    private IScopeAccessor DefaultAccessor
    {
        get
        {
            var accessor = new Mock<IScopeAccessor>();
            var scope = new Mock<IScope>();
            scope.Setup(x => x.RepositoryCacheMode).Returns(RepositoryCacheMode.Default);
            accessor.Setup(x => x.AmbientScope).Returns(scope.Object);
            return accessor.Object;
        }
    }

    [Test]
    public void Caches_Single()
    {
        var isCached = false;
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.Insert(It.IsAny<string>(), It.IsAny<Func<object>>(), It.IsAny<TimeSpan?>(), It.IsAny<bool>()))
            .Callback(() => isCached = true);

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());

        var unused = defaultPolicy.Get(1, id => new AuditItem(1, AuditType.Copy, 123, "test", "blah"), o => null);
        Assert.That(isCached, Is.True);
    }

    [Test]
    public void Caches_Entity_With_Negative_Id_Under_Key_Independent_Of_Current_Culture()
    {
        var culture = new CultureInfo("sv-SE");
        Assume.That((-1).ToString(culture), Is.Not.EqualTo("-1"), "The runtime does not format a negative number with a culture-specific minus sign.");

        var cachedKeys = new List<string>();
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.Insert(It.IsAny<string>(), It.IsAny<Func<object>>(), It.IsAny<TimeSpan?>(), It.IsAny<bool>()))
            .Callback((string cacheKey, Func<object> o, TimeSpan? t, bool b) => cachedKeys.Add(cacheKey));

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, int>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());

        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            var unused = defaultPolicy.Get(-1, id => new AuditItem(-1, AuditType.Copy, 123, "test", "blah"), ids => null);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        Assert.That(cachedKeys, Is.EqualTo(new[] { "uRepo_AuditItem_-1" }).AsCollection);
    }

    [Test]
    public void Get_Single_From_Cache()
    {
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.Get(It.IsAny<string>())).Returns(new AuditItem(1, AuditType.Copy, 123, "test", "blah"));

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());

        var found = defaultPolicy.Get(1, id => null, ids => null);
        Assert.That(found, Is.Not.Null);
    }

    [Test]
    public void Caches_Per_Id_For_Get_All()
    {
        var cached = new List<string>();
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.Insert(It.IsAny<string>(), It.IsAny<Func<object>>(), It.IsAny<TimeSpan?>(), It.IsAny<bool>()))
            .Callback((string cacheKey, Func<object> o, TimeSpan? t, bool b) => cached.Add(cacheKey));
        cache.Setup(x => x.SearchByKey(It.IsAny<string>())).Returns(new AuditItem[] { });

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());

        var unused = defaultPolicy.GetAll(
            new object[] { },
            ids => new[]
            {
                new AuditItem(1, AuditType.Copy, 123, "test", "blah"),
                new AuditItem(2, AuditType.Copy, 123, "test", "blah2"),
            });

        Assert.That(cached, Has.Count.EqualTo(2));
    }

    [Test]
    public void Get_All_Without_Ids_From_Cache()
    {
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.SearchByKey(It.IsAny<string>())).Returns(new[]
        {
            new AuditItem(1, AuditType.Copy, 123, "test", "blah"),
            new AuditItem(2, AuditType.Copy, 123, "test", "blah2"),
        });

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());

        var found = defaultPolicy.GetAll(new object[] { }, ids => new[] { (AuditItem)null });
        Assert.That(found, Has.Length.EqualTo(2));
    }

    [Test]
    public void If_CreateOrUpdate_Throws_Cache_Is_Removed()
    {
        var cacheCleared = false;
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.Clear(It.IsAny<string>()))
            .Callback(() => cacheCleared = true);

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());
        try
        {
            defaultPolicy.Update(new AuditItem(1, AuditType.Copy, 123, "test", "blah"), item => throw new Exception("blah!"));
        }
        catch
        {
            // We need this catch or nunit throws up
        }
        finally
        {
            Assert.That(cacheCleared, Is.True);
        }
    }

    [Test]
    public void If_Removes_Throws_Cache_Is_Removed()
    {
        var cacheCleared = false;
        var cache = new Mock<IAppPolicyCache>();
        cache.Setup(x => x.Clear(It.IsAny<string>()))
            .Callback(() => cacheCleared = true);

        var defaultPolicy =
            new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), new SingleServerCacheVersionService(), Mock.Of<ICacheSyncService>());
        try
        {
            defaultPolicy.Delete(new AuditItem(1, AuditType.Copy, 123, "test", "blah"), item => throw new Exception("blah!"));
        }
        catch
        {
            // We need this catch or nunit throws up
        }
        finally
        {
            Assert.That(cacheCleared, Is.True);
        }
    }

    /// <summary>
    ///     Repository reads may run while the scope holds a distributed lock, so the policy must check the cache version
    ///     through the synchronous member and never await the asynchronous one.
    /// </summary>
    [Test]
    public void Get_ChecksTheCacheVersionSynchronously()
    {
        var versionService = new Mock<IRepositoryCacheVersionService>(MockBehavior.Strict);
        versionService.Setup(x => x.IsCacheSynced<AuditItem>()).Returns(true);
        var cache = new Mock<IAppPolicyCache>();
        var policy = new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), versionService.Object, Mock.Of<ICacheSyncService>());

        policy.Get(1, id => new AuditItem(1, AuditType.Copy, 123, "test", "blah"), o => null);

        versionService.Verify(x => x.IsCacheSynced<AuditItem>(), Times.Once);
    }

    [Test]
    public void Update_RegistersTheCacheChangeSynchronously()
    {
        var versionService = new Mock<IRepositoryCacheVersionService>(MockBehavior.Strict);
        versionService.Setup(x => x.SetCacheUpdated<AuditItem>());
        var cache = new Mock<IAppPolicyCache>();
        var policy = new DefaultRepositoryCachePolicy<AuditItem, object>(cache.Object, DefaultAccessor, new RepositoryCachePolicyOptions(), versionService.Object, Mock.Of<ICacheSyncService>());

        policy.Update(new AuditItem(1, AuditType.Copy, 123, "test", "blah"), _ => { });

        versionService.Verify(x => x.SetCacheUpdated<AuditItem>(), Times.Once);
    }
}
