using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Models.Entities;
using Umbraco.Cms.Api.Management.Services.Entities;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Management.Services;

[TestFixture]
internal class UserStartNodeTreeFilterServiceTests
{
    private readonly Mock<IUserStartNodeEntitiesService> _userStartNodeEntitiesServiceMock = new(MockBehavior.Strict);
    private readonly Mock<IDataTypeService> _dataTypeServiceMock = new(MockBehavior.Strict);

    [Test]
    public void ShouldBypassStartNodeFiltering_Returns_True_When_User_Has_Root_Access()
    {
        var sut = CreateService([Constants.System.Root], []);

        Assert.That(sut.ShouldBypassStartNodeFiltering(), Is.True);
    }

    [Test]
    public void ShouldBypassStartNodeFiltering_Returns_False_When_User_Has_No_Root_Access()
    {
        var sut = CreateService([1234], []);

        Assert.That(sut.ShouldBypassStartNodeFiltering(), Is.False);
    }

    [Test]
    public void ShouldBypassStartNodeFiltering_Returns_True_When_DataType_Ignores_Start_Nodes()
    {
        var dataTypeKey = Guid.NewGuid();
        SetupDataTypeIgnoringStartNodes(dataTypeKey, true);

        var sut = CreateService([1234], []);

        Assert.That(sut.ShouldBypassStartNodeFiltering(dataTypeKey), Is.True);
    }

    [Test]
    public void ShouldBypassStartNodeFiltering_Returns_False_When_DataType_Does_Not_Ignore_Start_Nodes()
    {
        var dataTypeKey = Guid.NewGuid();
        SetupDataTypeIgnoringStartNodes(dataTypeKey, false);

        var sut = CreateService([1234], []);

        Assert.That(sut.ShouldBypassStartNodeFiltering(dataTypeKey), Is.False);
    }

    [Test]
    public void MapWithAccessFiltering_Returns_Mapped_Entities_Based_On_Access()
    {
        var sut = CreateService([1234], []);

        var entityWithAccess = CreateEntity(Guid.NewGuid());
        var entityWithoutAccess = CreateEntity(Guid.NewGuid());
        var entityNotInMap = CreateEntity(Guid.NewGuid());

        var entities = new[] { entityWithAccess, entityWithoutAccess, entityNotInMap };
        var accessMap = new Dictionary<Guid, bool>
        {
            { entityWithAccess.Key, true },
            { entityWithoutAccess.Key, false },
        };

        var result = sut.MapWithAccessFiltering(
            entities,
            accessMap,
            e => $"access:{e.Key}",
            e => $"no-access:{e.Key}");

        Assert.That(result, Has.Length.EqualTo(2));
        Assert.That(result[0], Is.EqualTo($"access:{entityWithAccess.Key}"));
        Assert.That(result[1], Is.EqualTo($"no-access:{entityWithoutAccess.Key}"));
    }

    [Test]
    public void MapWithAccessFiltering_Returns_Empty_When_No_Entities_In_Access_Map()
    {
        var sut = CreateService([1234], []);

        var entity = CreateEntity(Guid.NewGuid());
        var accessMap = new Dictionary<Guid, bool>();

        var result = sut.MapWithAccessFiltering(
            [entity],
            accessMap,
            e => $"access:{e.Key}",
            e => $"no-access:{e.Key}");

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void GetFilteredRootEntities_Delegates_To_UserStartNodeEntitiesService()
    {
        var startNodeIds = new[] { 100, 200 };
        var expected = new[]
        {
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), true),
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), false),
        };

        _userStartNodeEntitiesServiceMock
            .Setup(x => x.RootUserAccessEntities(It.Is<UmbracoObjectTypes[]>(t => t.SequenceEqual(new[] { UmbracoObjectTypes.Document })), startNodeIds))
            .Returns(expected);

        var sut = CreateService(startNodeIds, []);

        var result = sut.GetFilteredRootEntities(out var totalItems);

        Assert.That(result, Has.Length.EqualTo(2));
        Assert.That(totalItems, Is.EqualTo(2));
        Assert.That(result[0].HasAccess, Is.True);
        Assert.That(result[1].HasAccess, Is.False);
    }

    [Test]
    public void GetFilteredChildEntities_Delegates_To_UserStartNodeEntitiesService()
    {
        var startNodePaths = new[] { "-1,100" };
        var parentKey = Guid.NewGuid();
        var ordering = Ordering.By("sortOrder");
        var expected = new[]
        {
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), true),
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), false),
        };
        long totalItems = 2;

        _userStartNodeEntitiesServiceMock
            .Setup(x => x.ChildUserAccessEntities(
                It.Is<UmbracoObjectTypes[]>(t => t.SequenceEqual(new[] { UmbracoObjectTypes.Document })),
                startNodePaths,
                parentKey,
                0,
                50,
                ordering,
                out totalItems))
            .Returns(expected);

        var sut = CreateService([1234], startNodePaths);

        var result = sut.GetFilteredChildEntities(parentKey, 0, 50, ordering, out var total);

        Assert.That(result, Has.Length.EqualTo(2));
        Assert.That(result[0].HasAccess, Is.True);
        Assert.That(result[1].HasAccess, Is.False);
    }

    [Test]
    public void GetFilteredSiblingEntities_Delegates_To_UserStartNodeEntitiesService()
    {
        var startNodePaths = new[] { "-1,100" };
        var target = Guid.NewGuid();
        var ordering = Ordering.By("sortOrder");
        var expected = new[]
        {
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), false),
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), true),
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), false),
        };
        long totalBefore = 1;
        long totalAfter = 2;

        _userStartNodeEntitiesServiceMock
            .Setup(x => x.SiblingUserAccessEntities(
                It.Is<UmbracoObjectTypes[]>(t => t.SequenceEqual(new[] { UmbracoObjectTypes.Document })),
                startNodePaths,
                target,
                5,
                10,
                ordering,
                out totalBefore,
                out totalAfter))
            .Returns(expected);

        var sut = CreateService([1234], startNodePaths);

        var result = sut.GetFilteredSiblingEntities(target, 5, 10, ordering, out _, out _);

        Assert.That(result, Has.Length.EqualTo(3));
        Assert.That(result[0].HasAccess, Is.False);
        Assert.That(result[1].HasAccess, Is.True);
        Assert.That(result[2].HasAccess, Is.False);
    }

    [Test]
    public void GetFilteredRootEntities_Passes_All_TreeObjectTypes_To_UserStartNodeEntitiesService()
    {
        UmbracoObjectTypes[] treeObjectTypes = [UmbracoObjectTypes.Element, UmbracoObjectTypes.ElementContainer];
        var expected = new[]
        {
            new UserAccessEntity(CreateEntity(Guid.NewGuid()), true),
        };

        UmbracoObjectTypes[]? capturedObjectTypes = null;
        _userStartNodeEntitiesServiceMock
            .Setup(x => x.RootUserAccessEntities(It.IsAny<UmbracoObjectTypes[]>(), It.IsAny<int[]>()))
            .Callback<UmbracoObjectTypes[], int[]>((types, _) => capturedObjectTypes = types)
            .Returns(expected);

        var sut = CreateService([100], [], treeObjectTypes);

        sut.GetFilteredRootEntities(out _);

        Assert.That(capturedObjectTypes, Is.EqualTo(treeObjectTypes));
    }

    [Test]
    public void GetFilteredEntities_Returns_Entities_At_Or_Below_A_Start_Node_With_Access()
    {
        var sut = CreateServiceWithStartNodeEntitiesService(["-1,100"]);
        IEntitySlim startNode = CreateEntity(Guid.NewGuid(), "-1,100");
        IEntitySlim descendant = CreateEntity(Guid.NewGuid(), "-1,100,200,300");

        var result = sut.GetFilteredEntities([startNode, descendant]);

        Assert.That(result.Length, Is.EqualTo(2));
        Assert.That(result.All(x => x.HasAccess), Is.True);
    }

    [Test]
    public void GetFilteredEntities_Returns_Ancestors_Of_A_Start_Node_Without_Access()
    {
        var sut = CreateServiceWithStartNodeEntitiesService(["-1,100,200"]);
        IEntitySlim ancestor = CreateEntity(Guid.NewGuid(), "-1,100");

        var result = sut.GetFilteredEntities([ancestor]);

        Assert.That(result.Length, Is.EqualTo(1));
        Assert.That(result[0].Entity.Key, Is.EqualTo(ancestor.Key));
        Assert.That(result[0].HasAccess, Is.False);
    }

    [Test]
    public void GetFilteredEntities_Omits_Entities_Unrelated_To_A_Start_Node()
    {
        var sut = CreateServiceWithStartNodeEntitiesService(["-1,100"]);
        IEntitySlim unrelated = CreateEntity(Guid.NewGuid(), "-1,500,600");
        IEntitySlim sharingIdPrefix = CreateEntity(Guid.NewGuid(), "-1,1001");

        var result = sut.GetFilteredEntities([unrelated, sharingIdPrefix]);

        Assert.That(result, Is.Empty);
    }

    private void SetupDataTypeIgnoringStartNodes(Guid dataTypeKey, bool ignores)
    {
        var dataTypeMock = new Mock<IDataType>();
        dataTypeMock.Setup(d => d.ConfigurationObject).Returns(
            ignores
                ? new StubIgnoreStartNodesConfig { IgnoreUserStartNodes = true }
                : null);
        _dataTypeServiceMock
            .Setup(x => x.GetAsync(dataTypeKey))
            .ReturnsAsync(dataTypeMock.Object);
    }

    private TestUserStartNodeTreeFilterService CreateService(int[] startNodeIds, string[] startNodePaths, UmbracoObjectTypes[]? treeObjectTypes = null) =>
        new(_userStartNodeEntitiesServiceMock.Object, _dataTypeServiceMock.Object, startNodeIds, startNodePaths, treeObjectTypes ?? [UmbracoObjectTypes.Document]);

    private TestUserStartNodeTreeFilterService CreateServiceWithStartNodeEntitiesService(string[] startNodePaths) =>
        new(
            new UserStartNodeEntitiesService(Mock.Of<IEntityService>(), Mock.Of<ICoreScopeProvider>()),
            _dataTypeServiceMock.Object,
            [1234],
            startNodePaths,
            [UmbracoObjectTypes.Document]);

    private static IEntitySlim CreateEntity(Guid key, string path = "")
    {
        var mock = new Mock<IEntitySlim>();
        mock.Setup(e => e.Key).Returns(key);
        mock.Setup(e => e.Path).Returns(path);
        return mock.Object;
    }

    private sealed class TestUserStartNodeTreeFilterService : UserStartNodeTreeFilterService
    {
        private readonly int[] _startNodeIds;
        private readonly string[] _startNodePaths;
        private readonly UmbracoObjectTypes[] _treeObjectTypes;

        public TestUserStartNodeTreeFilterService(
            IUserStartNodeEntitiesService userStartNodeEntitiesService,
            IDataTypeService dataTypeService,
            int[] startNodeIds,
            string[] startNodePaths,
            UmbracoObjectTypes[] treeObjectTypes)
            : base(userStartNodeEntitiesService, dataTypeService)
        {
            _startNodeIds = startNodeIds;
            _startNodePaths = startNodePaths;
            _treeObjectTypes = treeObjectTypes;
        }

        protected override UmbracoObjectTypes[] TreeObjectTypes => _treeObjectTypes;

        protected override int[] CalculateUserStartNodeIds() => _startNodeIds;

        protected override string[] CalculateUserStartNodePaths() => _startNodePaths;
    }

    private class StubIgnoreStartNodesConfig : IIgnoreUserStartNodesConfig
    {
        public bool IgnoreUserStartNodes { get; set; }
    }
}
