using System.Data;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class IdKeyMapTests
{
    private static IdKeyMap GetIdKeyMap()
        => new IdKeyMap(Mock.Of<ICoreScopeProvider>(), Mock.Of<IIdKeyMapRepository>());

    private static IdKeyMap GetIdKeyMap(out Mock<IIdKeyMapRepository> repository)
        => GetIdKeyMap(out repository, out _);

    private static IdKeyMap GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider)
    {
        repository = new Mock<IIdKeyMapRepository>();

        scopeProvider = new Mock<ICoreScopeProvider>();
        scopeProvider
            .Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher>(),
                It.IsAny<IScopedNotificationPublisher>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(Mock.Of<ICoreScope>());

        return new IdKeyMap(scopeProvider.Object, repository.Object);
    }

    [Test]
    public void Can_Resolve_Content_Recycle_Bin_Id_From_Key()
    {
        var result = GetIdKeyMap().GetIdForKey(Constants.System.RecycleBinContentKey, UmbracoObjectTypes.Document);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.EqualTo(Constants.System.RecycleBinContent));
    }

    [Test]
    public void Can_Resolve_Media_Recycle_Bin_Id_From_Key()
    {
        var result = GetIdKeyMap().GetIdForKey(Constants.System.RecycleBinMediaKey, UmbracoObjectTypes.Media);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.EqualTo(Constants.System.RecycleBinMedia));
    }

    [TestCase(UmbracoObjectTypes.Element)]
    [TestCase(UmbracoObjectTypes.ElementContainer)]
    public void Can_Resolve_Element_Recycle_Bin_Id_From_Key(UmbracoObjectTypes objectType)
    {
        var result = GetIdKeyMap().GetIdForKey(Constants.System.RecycleBinElementKey, objectType);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.EqualTo(Constants.System.RecycleBinElement));
    }

    [Test]
    public void Can_Resolve_Content_Recycle_Bin_Key_From_Id()
    {
        var result = GetIdKeyMap().GetKeyForId(Constants.System.RecycleBinContent, UmbracoObjectTypes.Document);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.EqualTo(Constants.System.RecycleBinContentKey));
    }

    [Test]
    public void Can_Resolve_Media_Recycle_Bin_Key_From_Id()
    {
        var result = GetIdKeyMap().GetKeyForId(Constants.System.RecycleBinMedia, UmbracoObjectTypes.Media);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.EqualTo(Constants.System.RecycleBinMediaKey));
    }

    [TestCase(UmbracoObjectTypes.Element)]
    [TestCase(UmbracoObjectTypes.ElementContainer)]
    public void Can_Resolve_Element_Recycle_Bin_Key_From_Id(UmbracoObjectTypes objectType)
    {
        var result = GetIdKeyMap().GetKeyForId(Constants.System.RecycleBinElement, objectType);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.EqualTo(Constants.System.RecycleBinElementKey));
    }

    [Test]
    public void Can_Resolve_Both_Directions_From_Populated_Pairs_Without_Hitting_The_Repository()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository);

        idKeyMap.PopulateCache([(1234, key)], UmbracoObjectTypes.Document);

        Assert.Multiple(() =>
        {
            Attempt<int> idAttempt = idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document);
            Assert.That(idAttempt.Success, Is.True);
            Assert.That(idAttempt.Result, Is.EqualTo(1234));

            Attempt<Guid> keyAttempt = idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Document);
            Assert.That(keyAttempt.Success, Is.True);
            Assert.That(keyAttempt.Result, Is.EqualTo(key));
        });

        repository.Verify(
            x => x.GetIdForKey(It.IsAny<Guid>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
        repository.Verify(
            x => x.GetIdForKey(It.IsAny<int>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
    }

    [Test]
    public void Can_Resolve_Both_Directions_From_A_Single_Populated_Pair_Without_Hitting_The_Repository()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository);

        idKeyMap.PopulateCache(4321, key, UmbracoObjectTypes.Media);

        Assert.Multiple(() =>
        {
            Attempt<int> idAttempt = idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Media);
            Assert.That(idAttempt.Success, Is.True);
            Assert.That(idAttempt.Result, Is.EqualTo(4321));

            Attempt<Guid> keyAttempt = idKeyMap.GetKeyForId(4321, UmbracoObjectTypes.Media);
            Assert.That(keyAttempt.Success, Is.True);
            Assert.That(keyAttempt.Result, Is.EqualTo(key));
        });

        repository.Verify(
            x => x.GetIdForKey(It.IsAny<Guid>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
        repository.Verify(
            x => x.GetIdForKey(It.IsAny<int>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
    }

    [Test]
    public void Cannot_Resolve_Populated_Pair_Under_A_Different_Object_Type()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository);

        idKeyMap.PopulateCache(1234, key, UmbracoObjectTypes.Document);

        // The entries are keyed by identifier alone, so the object type on the value has to be what rejects
        // the mismatch and sends the lookup on to the repository.
        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Media).Success, Is.False);
        Assert.That(idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Media).Success, Is.False);

        repository.Verify(x => x.GetIdForKey(key, UmbracoObjectTypes.Media), Times.Once);
        repository.Verify(x => x.GetIdForKey(1234, UmbracoObjectTypes.Media), Times.Once);
    }

    [Test]
    public void Can_Populate_Cache_Without_Overriding_Recycle_Bin_Identifiers()
    {
        IdKeyMap idKeyMap = GetIdKeyMap(out _);

        idKeyMap.PopulateCache(Constants.System.RecycleBinContent, Guid.NewGuid(), UmbracoObjectTypes.Document);

        Attempt<Guid> keyAttempt = idKeyMap.GetKeyForId(Constants.System.RecycleBinContent, UmbracoObjectTypes.Document);
        Assert.That(keyAttempt.Success, Is.True);
        Assert.That(keyAttempt.Result, Is.EqualTo(Constants.System.RecycleBinContentKey));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Can_Resolve_Pair_Read_Inside_A_Scope_Only_After_The_Scope_Completes(bool complete)
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider);
        IScopeContext? scopeContext = new ScopeContext();
        scopeProvider.Setup(x => x.Context).Returns(() => scopeContext);
        repository.Setup(x => x.GetIdForKey(key, UmbracoObjectTypes.Document)).Returns(1234);

        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result, Is.EqualTo(1234));

        // the pair can be uncommitted, so it isn't added while the scope is open
        repository.Setup(x => x.GetIdForKey(key, UmbracoObjectTypes.Document)).Returns((int?)null);
        IScopeContext openScopeContext = scopeContext;
        scopeContext = null;
        Assert.That(idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Document).Success, Is.False);

        openScopeContext.ScopeExit(complete);

        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Success, Is.EqualTo(complete));
        Assert.That(idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Document).Success, Is.EqualTo(complete));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Can_Resolve_Pair_Populated_Inside_A_Scope_Only_After_The_Scope_Completes(bool complete)
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out _, out Mock<ICoreScopeProvider> scopeProvider);
        IScopeContext? scopeContext = new ScopeContext();
        scopeProvider.Setup(x => x.Context).Returns(() => scopeContext);

        idKeyMap.PopulateCache(1234, key, UmbracoObjectTypes.Document);
        idKeyMap.PopulateCache([(4321, Guid.NewGuid())], UmbracoObjectTypes.Document);
        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result, Is.EqualTo(1234));

        IScopeContext openScopeContext = scopeContext;
        scopeContext = null;
        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Success, Is.False);
        Assert.That(idKeyMap.GetKeyForId(4321, UmbracoObjectTypes.Document).Success, Is.False);

        openScopeContext.ScopeExit(complete);

        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Success, Is.EqualTo(complete));
        Assert.That(idKeyMap.GetKeyForId(4321, UmbracoObjectTypes.Document).Success, Is.EqualTo(complete));
    }

    [Test]
    public void Can_Resolve_Pair_Read_Inside_A_Scope_From_That_Scope()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider);
        scopeProvider.Setup(x => x.Context).Returns(new ScopeContext());
        repository.Setup(x => x.GetIdForKey(key, UmbracoObjectTypes.Document)).Returns(1234);

        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result, Is.EqualTo(1234));
        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result, Is.EqualTo(1234));
        Assert.That(idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Document).Result, Is.EqualTo(key));

        repository.Verify(x => x.GetIdForKey(key, UmbracoObjectTypes.Document), Times.Once);
        repository.Verify(x => x.GetIdForKey(It.IsAny<int>(), It.IsAny<UmbracoObjectTypes>()), Times.Never);
    }

    [Test]
    public void Cannot_Resolve_Pair_Read_Inside_A_Scope_After_Clearing_It()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider);
        var scopeContext = new ScopeContext();
        scopeProvider.Setup(x => x.Context).Returns(scopeContext);
        repository.Setup(x => x.GetIdForKey(1234, UmbracoObjectTypes.Document)).Returns(key);

        Assert.That(idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Document).Result, Is.EqualTo(key));
        idKeyMap.ClearCache(key);
        scopeContext.ScopeExit(true);

        repository.Setup(x => x.GetIdForKey(1234, UmbracoObjectTypes.Document)).Returns((Guid?)null);
        Assert.That(idKeyMap.GetKeyForId(1234, UmbracoObjectTypes.Document).Success, Is.False);
        Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Success, Is.False);
    }

    [Test]
    public void Can_Populate_Cache_Concurrently_While_Reading()
    {
        const int Count = 500;
        IdKeyMap idKeyMap = GetIdKeyMap(out _);
        var pairs = Enumerable.Range(1, Count).Select(id => (Id: id, Key: Guid.NewGuid())).ToArray();

        Assert.DoesNotThrow(() => Parallel.ForEach(pairs, pair =>
        {
            idKeyMap.PopulateCache(pair.Id, pair.Key, UmbracoObjectTypes.Document);
            idKeyMap.GetIdForKey(pair.Key, UmbracoObjectTypes.Document);
            idKeyMap.PopulateCache(pair.Id, pair.Key, UmbracoObjectTypes.Document);
        }));

        foreach ((int id, Guid key) in pairs)
        {
            Assert.That(idKeyMap.GetIdForKey(key, UmbracoObjectTypes.Document).Result, Is.EqualTo(id));
            Assert.That(idKeyMap.GetKeyForId(id, UmbracoObjectTypes.Document).Result, Is.EqualTo(key));
        }
    }
}
