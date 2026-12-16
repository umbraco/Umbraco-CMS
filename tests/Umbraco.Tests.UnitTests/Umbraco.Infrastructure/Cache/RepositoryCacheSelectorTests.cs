// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Cache;

[TestFixture]
public class RepositoryCacheSelectorTests
{
    private readonly IAppPolicyCache _globalCache = Mock.Of<IAppPolicyCache>();

    [Test]
    public void Can_Select_Global_Cache_In_Default_Mode()
    {
        IScope scope = CreateScope(RepositoryCacheMode.Default, out _);

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope, _globalCache);

        Assert.AreSame(_globalCache, cache);
    }

    [Test]
    public void Can_Select_Scope_Isolated_Cache_In_Scoped_Mode()
    {
        IScope scope = CreateScope(RepositoryCacheMode.Scoped, out IsolatedCaches isolatedCaches);

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope, _globalCache);

        Assert.AreSame(isolatedCaches.GetOrCreate<IContent>(), cache);
        Assert.AreNotSame(_globalCache, cache);
    }

    [Test]
    public void Can_Select_No_Cache_In_None_Mode()
    {
        IScope scope = CreateScope(RepositoryCacheMode.None, out _);

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope, _globalCache);

        Assert.AreSame(NoAppCache.Instance, cache);
    }

    [Test]
    public void Cannot_Select_Without_A_Scope()
        => Assert.Throws<NotSupportedException>(() => RepositoryCacheSelector.Select<IContent>(null, _globalCache));

    [Test]
    public void Cannot_Select_In_Unspecified_Mode()
    {
        IScope scope = CreateScope(RepositoryCacheMode.Unspecified, out _);

        Assert.Throws<NotSupportedException>(() => RepositoryCacheSelector.Select<IContent>(scope, _globalCache));
    }

    [Test]
    public void Can_Select_Global_Cache_In_Default_Mode_For_A_Core_Scope_That_Keeps_No_Caches()
    {
        ICoreScope scope = CreateCoreScope(RepositoryCacheMode.Default, out _).Object;

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope, _globalCache);

        Assert.AreSame(_globalCache, cache);
    }

    [Test]
    public void Can_Select_The_Cache_A_Core_Scope_Keeps_In_Default_Mode()
    {
        IAppPolicyCache scopeCache = Mock.Of<IAppPolicyCache>();
        Mock<ICoreScope> scope = CreateCoreScope(RepositoryCacheMode.Default, out _);
        scope.As<IRepositoryCacheScope>().Setup(x => x.GetRepositoryCache<IContent>(_globalCache)).Returns(scopeCache);

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope.Object, _globalCache);

        Assert.AreSame(scopeCache, cache);
    }

    [Test]
    public void Can_Select_Scope_Isolated_Cache_In_Scoped_Mode_For_A_Core_Scope()
    {
        Mock<ICoreScope> scope = CreateCoreScope(RepositoryCacheMode.Scoped, out IsolatedCaches isolatedCaches);
        scope.As<IRepositoryCacheScope>();

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope.Object, _globalCache);

        Assert.AreSame(isolatedCaches.GetOrCreate<IContent>(), cache);
    }

    [Test]
    public void Can_Select_No_Cache_In_None_Mode_For_A_Core_Scope()
    {
        Mock<ICoreScope> scope = CreateCoreScope(RepositoryCacheMode.None, out _);
        scope.As<IRepositoryCacheScope>();

        IAppPolicyCache cache = RepositoryCacheSelector.Select<IContent>(scope.Object, _globalCache);

        Assert.AreSame(NoAppCache.Instance, cache);
    }

    [Test]
    public void Cannot_Select_Without_A_Core_Scope()
        => Assert.Throws<NotSupportedException>(() => RepositoryCacheSelector.Select<IContent>((ICoreScope?)null, _globalCache));

    private static Mock<ICoreScope> CreateCoreScope(RepositoryCacheMode repositoryCacheMode, out IsolatedCaches isolatedCaches)
    {
        isolatedCaches = new IsolatedCaches(_ => Mock.Of<IAppPolicyCache>());

        var scope = new Mock<ICoreScope>();
        scope.Setup(x => x.RepositoryCacheMode).Returns(repositoryCacheMode);
        scope.Setup(x => x.IsolatedCaches).Returns(isolatedCaches);
        return scope;
    }

    private static IScope CreateScope(RepositoryCacheMode repositoryCacheMode, out IsolatedCaches isolatedCaches)
    {
        isolatedCaches = new IsolatedCaches(_ => Mock.Of<IAppPolicyCache>());

        var scope = new Mock<IScope>();
        scope.Setup(x => x.RepositoryCacheMode).Returns(repositoryCacheMode);
        scope.Setup(x => x.IsolatedCaches).Returns(isolatedCaches);
        return scope.Object;
    }
}
