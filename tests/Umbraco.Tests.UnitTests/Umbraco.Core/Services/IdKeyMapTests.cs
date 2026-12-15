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
    public async Task Can_Resolve_Content_Recycle_Bin_Id_From_Key()
    {
        var result = await GetIdKeyMap().GetIdForKeyAsync(Constants.System.RecycleBinContentKey, UmbracoObjectTypes.Document);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Constants.System.RecycleBinContent, result.Result);
    }

    [Test]
    public async Task Can_Resolve_Media_Recycle_Bin_Id_From_Key()
    {
        var result = await GetIdKeyMap().GetIdForKeyAsync(Constants.System.RecycleBinMediaKey, UmbracoObjectTypes.Media);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Constants.System.RecycleBinMedia, result.Result);
    }

    [TestCase(UmbracoObjectTypes.Element)]
    [TestCase(UmbracoObjectTypes.ElementContainer)]
    public async Task Can_Resolve_Element_Recycle_Bin_Id_From_Key(UmbracoObjectTypes objectType)
    {
        var result = await GetIdKeyMap().GetIdForKeyAsync(Constants.System.RecycleBinElementKey, objectType);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Constants.System.RecycleBinElement, result.Result);
    }

    [Test]
    public async Task Can_Resolve_Content_Recycle_Bin_Key_From_Id()
    {
        var result = await GetIdKeyMap().GetKeyForIdAsync(Constants.System.RecycleBinContent, UmbracoObjectTypes.Document);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Constants.System.RecycleBinContentKey, result.Result);
    }

    [Test]
    public async Task Can_Resolve_Media_Recycle_Bin_Key_From_Id()
    {
        var result = await GetIdKeyMap().GetKeyForIdAsync(Constants.System.RecycleBinMedia, UmbracoObjectTypes.Media);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Constants.System.RecycleBinMediaKey, result.Result);
    }

    [TestCase(UmbracoObjectTypes.Element)]
    [TestCase(UmbracoObjectTypes.ElementContainer)]
    public async Task Can_Resolve_Element_Recycle_Bin_Key_From_Id(UmbracoObjectTypes objectType)
    {
        var result = await GetIdKeyMap().GetKeyForIdAsync(Constants.System.RecycleBinElement, objectType);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Constants.System.RecycleBinElementKey, result.Result);
    }

    [Test]
    public async Task Can_Resolve_Both_Directions_From_Populated_Pairs_Without_Hitting_The_Repository()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository);

        idKeyMap.PopulateCache([(1234, key)], UmbracoObjectTypes.Document);

        Attempt<int> idAttempt = await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document);
        Attempt<Guid> keyAttempt = await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(idAttempt.Success);
            Assert.AreEqual(1234, idAttempt.Result);

            Assert.IsTrue(keyAttempt.Success);
            Assert.AreEqual(key, keyAttempt.Result);
        });

        repository.Verify(
            x => x.GetIdForKeyAsync(It.IsAny<Guid>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
        repository.Verify(
            x => x.GetKeyForIdAsync(It.IsAny<int>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
    }

    [Test]
    public async Task Can_Resolve_Both_Directions_From_A_Single_Populated_Pair_Without_Hitting_The_Repository()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository);

        idKeyMap.PopulateCache(4321, key, UmbracoObjectTypes.Media);

        Attempt<int> idAttempt = await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Media);
        Attempt<Guid> keyAttempt = await idKeyMap.GetKeyForIdAsync(4321, UmbracoObjectTypes.Media);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(idAttempt.Success);
            Assert.AreEqual(4321, idAttempt.Result);

            Assert.IsTrue(keyAttempt.Success);
            Assert.AreEqual(key, keyAttempt.Result);
        });

        repository.Verify(
            x => x.GetIdForKeyAsync(It.IsAny<Guid>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
        repository.Verify(
            x => x.GetKeyForIdAsync(It.IsAny<int>(), It.IsAny<UmbracoObjectTypes>()),
            Times.Never);
    }

    [Test]
    public async Task Cannot_Resolve_Populated_Pair_Under_A_Different_Object_Type()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository);

        idKeyMap.PopulateCache(1234, key, UmbracoObjectTypes.Document);

        // The entries are keyed by identifier alone, so the object type on the value has to be what rejects
        // the mismatch and sends the lookup on to the repository.
        Assert.IsFalse((await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Media)).Success);
        Assert.IsFalse((await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Media)).Success);

        repository.Verify(x => x.GetIdForKeyAsync(key, UmbracoObjectTypes.Media), Times.Once);
        repository.Verify(x => x.GetKeyForIdAsync(1234, UmbracoObjectTypes.Media), Times.Once);
    }

    [Test]
    public async Task Can_Populate_Cache_Without_Overriding_Recycle_Bin_Identifiers()
    {
        IdKeyMap idKeyMap = GetIdKeyMap(out _);

        idKeyMap.PopulateCache(Constants.System.RecycleBinContent, Guid.NewGuid(), UmbracoObjectTypes.Document);

        Attempt<Guid> keyAttempt = await idKeyMap.GetKeyForIdAsync(Constants.System.RecycleBinContent, UmbracoObjectTypes.Document);
        Assert.IsTrue(keyAttempt.Success);
        Assert.AreEqual(Constants.System.RecycleBinContentKey, keyAttempt.Result);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Resolve_Pair_Read_Inside_A_Scope_Only_After_The_Scope_Completes(bool complete)
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider);
        IScopeContext? scopeContext = new ScopeContext();
        scopeProvider.Setup(x => x.Context).Returns(() => scopeContext);
        repository.Setup(x => x.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).ReturnsAsync(1234);

        Assert.AreEqual(1234, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Result);

        // the pair can be uncommitted, so it isn't added while the scope is open
        repository.Setup(x => x.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).ReturnsAsync((int?)null);
        IScopeContext openScopeContext = scopeContext;
        scopeContext = null;
        Assert.IsFalse((await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).Success);

        openScopeContext.ScopeExit(complete);

        Assert.AreEqual(complete, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Success);
        Assert.AreEqual(complete, (await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).Success);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Resolve_Pair_Populated_Inside_A_Scope_Only_After_The_Scope_Completes(bool complete)
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out _, out Mock<ICoreScopeProvider> scopeProvider);
        IScopeContext? scopeContext = new ScopeContext();
        scopeProvider.Setup(x => x.Context).Returns(() => scopeContext);

        idKeyMap.PopulateCache(1234, key, UmbracoObjectTypes.Document);
        idKeyMap.PopulateCache([(4321, Guid.NewGuid())], UmbracoObjectTypes.Document);
        Assert.AreEqual(1234, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Result);

        IScopeContext openScopeContext = scopeContext;
        scopeContext = null;
        Assert.IsFalse((await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Success);
        Assert.IsFalse((await idKeyMap.GetKeyForIdAsync(4321, UmbracoObjectTypes.Document)).Success);

        openScopeContext.ScopeExit(complete);

        Assert.AreEqual(complete, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Success);
        Assert.AreEqual(complete, (await idKeyMap.GetKeyForIdAsync(4321, UmbracoObjectTypes.Document)).Success);
    }

    [Test]
    public async Task Can_Resolve_Pair_Read_Inside_A_Scope_From_That_Scope()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider);
        scopeProvider.Setup(x => x.Context).Returns(new ScopeContext());
        repository.Setup(x => x.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).ReturnsAsync(1234);

        Assert.AreEqual(1234, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Result);
        Assert.AreEqual(1234, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Result);
        Assert.AreEqual(key, (await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).Result);

        repository.Verify(x => x.GetIdForKeyAsync(key, UmbracoObjectTypes.Document), Times.Once);
        repository.Verify(x => x.GetKeyForIdAsync(It.IsAny<int>(), It.IsAny<UmbracoObjectTypes>()), Times.Never);
    }

    [Test]
    public async Task Cannot_Resolve_Pair_Read_Inside_A_Scope_After_Clearing_It()
    {
        var key = Guid.NewGuid();
        IdKeyMap idKeyMap = GetIdKeyMap(out Mock<IIdKeyMapRepository> repository, out Mock<ICoreScopeProvider> scopeProvider);
        var scopeContext = new ScopeContext();
        scopeProvider.Setup(x => x.Context).Returns(scopeContext);
        repository.Setup(x => x.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).ReturnsAsync(key);

        Assert.AreEqual(key, (await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).Result);
        idKeyMap.ClearCache(key);
        scopeContext.ScopeExit(true);

        repository.Setup(x => x.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).ReturnsAsync((Guid?)null);
        Assert.IsFalse((await idKeyMap.GetKeyForIdAsync(1234, UmbracoObjectTypes.Document)).Success);
        Assert.IsFalse((await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Success);
    }

    [Test]
    public async Task Can_Populate_Cache_Concurrently_While_Reading()
    {
        const int Count = 500;
        IdKeyMap idKeyMap = GetIdKeyMap(out _);
        var pairs = Enumerable.Range(1, Count).Select(id => (Id: id, Key: Guid.NewGuid())).ToArray();

        Assert.DoesNotThrow(() => Parallel.ForEach(pairs, pair =>
        {
            idKeyMap.PopulateCache(pair.Id, pair.Key, UmbracoObjectTypes.Document);
            idKeyMap.GetIdForKeyAsync(pair.Key, UmbracoObjectTypes.Document).GetAwaiter().GetResult();
            idKeyMap.PopulateCache(pair.Id, pair.Key, UmbracoObjectTypes.Document);
        }));

        foreach ((int id, Guid key) in pairs)
        {
            Assert.AreEqual(id, (await idKeyMap.GetIdForKeyAsync(key, UmbracoObjectTypes.Document)).Result);
            Assert.AreEqual(key, (await idKeyMap.GetKeyForIdAsync(id, UmbracoObjectTypes.Document)).Result);
        }
    }
}
