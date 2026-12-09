// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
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

    private static IScope CreateScope(RepositoryCacheMode repositoryCacheMode, out IsolatedCaches isolatedCaches)
    {
        isolatedCaches = new IsolatedCaches(_ => Mock.Of<IAppPolicyCache>());

        var scope = new Mock<IScope>();
        scope.Setup(x => x.RepositoryCacheMode).Returns(repositoryCacheMode);
        scope.Setup(x => x.IsolatedCaches).Returns(isolatedCaches);
        return scope.Object;
    }
}
