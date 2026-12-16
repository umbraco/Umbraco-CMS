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
public class DefaultRepositoryCachePolicyCultureTests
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

        CollectionAssert.AreEqual(new[] { "uRepo_AuditItem_-1" }, cachedKeys);
    }
}
