using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Preview;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Preview;

[TestFixture]
public class PreviewAccessEvaluatorTests
{
    private const int StartNodeId = 1000;
    private const string InsideStartNodePath = "-1,1000,1001";
    private const string OutsideStartNodePath = "-1,2000,2001";

    private readonly Guid _userKey = Guid.NewGuid();
    private readonly Dictionary<Guid, string> _elementPaths = [];

    [Test]
    public void Allows_Any_Document_Outside_A_Preview_Session()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(user: null, out _, isInPreviewSession: false);

        Assert.That(evaluator.CanPreviewDocument(Content(OutsideStartNodePath)), Is.True);
    }

    [Test]
    public void Refuses_Any_Document_In_A_Preview_Session_Without_A_User()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(user: null, out _);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Refuses_Any_Document_In_A_Preview_Session_For_A_Disabled_User()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(isApproved: false), out _);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Refuses_Any_Document_In_A_Preview_Session_For_A_Locked_Out_User()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(isLockedOut: true), out _);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Allows_Document_Inside_Start_Node()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out _);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.True);
    }

    [Test]
    public void Refuses_Document_Outside_Start_Node()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out _);

        Assert.That(evaluator.CanPreviewDocument(Content(OutsideStartNodePath)), Is.False);
    }

    [Test]
    public void Refuses_Document_Without_Browse_Permission()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out _, permissions: [ActionUpdate.ActionLetter]);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Refuses_Document_Without_Content_Section_Access()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(sections: [Constants.Applications.Settings]), out _);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Does_Not_Load_Permissions_Without_Content_Or_Library_Section_Access()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(
            CreateUser(sections: [Constants.Applications.Settings]),
            out Mock<IUserService> userService);

        evaluator.CanPreviewDocument(Content(InsideStartNodePath));
        evaluator.CanPreviewElement(Element(InsideStartNodePath));

        userService.Verify(x => x.GetPermissions(It.IsAny<IUser>(), It.IsAny<int[]>()), Times.Never);
    }

    [Test]
    public void Evaluates_Each_Path_Once_Per_Request()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out Mock<IUserService> userService);

        evaluator.CanPreviewDocument(Content(InsideStartNodePath));
        evaluator.CanPreviewDocument(Content(InsideStartNodePath));

        userService.Verify(x => x.GetPermissions(It.IsAny<IUser>(), It.IsAny<int[]>()), Times.Once);
    }

    [Test]
    public void Loads_Permissions_Once_Per_Request_For_Different_Paths()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out Mock<IUserService> userService);

        evaluator.CanPreviewDocument(Content(InsideStartNodePath));
        evaluator.CanPreviewDocument(Content("-1,1000,1002"));
        evaluator.CanPreviewElement(Element("-1,1000,1003"));

        userService.Verify(x => x.GetPermissions(It.IsAny<IUser>(), It.IsAny<int[]>()), Times.Once);
        userService.Verify(x => x.GetPermissionsForPath(It.IsAny<IUser>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(ActionBrowse.ActionLetter, ActionUpdate.ActionLetter, false)]
    [TestCase(ActionUpdate.ActionLetter, ActionBrowse.ActionLetter, true)]
    public void Prefers_Permission_Set_On_An_Ancestor_Over_The_Group_Default(
        string defaultPermission,
        string ancestorPermission,
        bool expected)
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(
            CreateUser(defaultPermissions: [defaultPermission]),
            out _,
            permissions: [ancestorPermission]);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.EqualTo(expected));
    }

    [Test]
    public void Falls_Back_To_The_Group_Default_For_A_Path_Without_Set_Permissions()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(
            CreateUser(defaultPermissions: [ActionBrowse.ActionLetter]),
            out _,
            permissions: [ActionUpdate.ActionLetter],
            permissionNodeId: 2000);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.True);
    }

    [Test]
    public void Combines_The_Permissions_Of_All_The_Users_Groups()
    {
        // Group 1 loses browse on the ancestor; group 2 keeps it by default.
        PreviewAccessEvaluator evaluator = CreateEvaluator(
            CreateUser(groups: [Group(1, ActionBrowse.ActionLetter), Group(2, ActionBrowse.ActionLetter)]),
            out _,
            permissions: [ActionUpdate.ActionLetter]);

        Assert.That(evaluator.CanPreviewDocument(Content(InsideStartNodePath)), Is.True);
    }

    [Test]
    public void Allows_Any_Element_Outside_A_Preview_Session()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(user: null, out _, isInPreviewSession: false);

        Assert.That(evaluator.CanPreviewElement(Element(OutsideStartNodePath)), Is.True);
    }

    [Test]
    public void Refuses_Any_Element_In_A_Preview_Session_Without_A_User()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(user: null, out _);

        Assert.That(evaluator.CanPreviewElement(Element(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Refuses_Any_Element_In_A_Preview_Session_For_A_Disabled_User()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(isApproved: false), out _);

        Assert.That(evaluator.CanPreviewElement(Element(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Allows_Element_Inside_Element_Start_Node()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out _);

        Assert.That(evaluator.CanPreviewElement(Element(InsideStartNodePath)), Is.True);
    }

    [Test]
    public void Refuses_Element_Outside_Element_Start_Node()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out _);

        Assert.That(evaluator.CanPreviewElement(Element(OutsideStartNodePath)), Is.False);
    }

    [Test]
    public void Refuses_Element_With_Only_Document_Browse_Permission()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(), out _, permissions: [ActionBrowse.ActionLetter]);

        Assert.That(evaluator.CanPreviewElement(Element(InsideStartNodePath)), Is.False);
    }

    [Test]
    public void Allows_Element_For_A_User_With_Only_Library_Section_Access()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(sections: [Constants.Applications.Library]), out _);

        Assert.That(evaluator.CanPreviewElement(Element(InsideStartNodePath)), Is.True);
    }

    [Test]
    public void Refuses_Element_Without_Library_Section_Access()
    {
        PreviewAccessEvaluator evaluator = CreateEvaluator(CreateUser(sections: [Constants.Applications.Content]), out _);

        Assert.That(evaluator.CanPreviewElement(Element(InsideStartNodePath)), Is.False);
    }

    private IPublishedElement Element(string path)
    {
        var key = Guid.NewGuid();
        _elementPaths[key] = path;
        return Mock.Of<IPublishedElement>(x => x.Key == key);
    }

    private static IPublishedContent Content(string path)
        => Mock.Of<IPublishedContent>(x => x.Path == path && x.Key == Guid.NewGuid());

    private static IReadOnlyUserGroup Group(int id, params string[] defaultPermissions)
        => Mock.Of<IReadOnlyUserGroup>(x => x.Id == id
            && x.StartContentId == StartNodeId
            && x.StartElementId == StartNodeId
            && x.Permissions == new HashSet<string>(defaultPermissions));

    private IUser CreateUser(
        string[]? sections = null,
        string[]? defaultPermissions = null,
        IReadOnlyUserGroup[]? groups = null,
        bool isApproved = true,
        bool isLockedOut = false)
    {
        groups ??= [Group(1, defaultPermissions ?? [])];

        var user = new Mock<IUser>();
        user.SetupGet(x => x.Key).Returns(_userKey);
        user.SetupGet(x => x.Id).Returns(1234);
        user.SetupGet(x => x.IsApproved).Returns(isApproved);
        user.SetupGet(x => x.IsLockedOut).Returns(isLockedOut);
        user.SetupGet(x => x.AllowedSections).Returns(sections ?? [Constants.Applications.Content, Constants.Applications.Library]);
        user.SetupGet(x => x.Groups).Returns(groups);
        user.SetupGet(x => x.StartContentIds).Returns([]);
        user.SetupGet(x => x.StartElementIds).Returns([]);
        return user.Object;
    }

    private PreviewAccessEvaluator CreateEvaluator(
        IUser? user,
        out Mock<IUserService> userService,
        string[]? permissions = null,
        int permissionNodeId = StartNodeId,
        bool isInPreviewSession = true)
    {
        var previewSessionService = Mock.Of<IPreviewSessionService>(x => x.IsActive() == isInPreviewSession);
        var backOfficeSecurityAccessor = Mock.Of<IBackOfficeSecurityAccessor>(
            x => x.BackOfficeSecurity == Mock.Of<IBackOfficeSecurity>(security => security.CurrentUser == user));

        userService = new Mock<IUserService>();
        userService
            .Setup(x => x.GetPermissions(It.IsAny<IUser>(), It.IsAny<int[]>()))
            .Returns(new EntityPermissionCollection(
                [new EntityPermission(1, permissionNodeId, new HashSet<string>(permissions ?? [ActionBrowse.ActionLetter, ActionElementBrowse.ActionLetter]))]));

        var entityService = new Mock<IEntityService>();
        entityService
            .Setup(x => x.GetAllPaths(UmbracoObjectTypes.Document, It.IsAny<int[]>()))
            .Returns((UmbracoObjectTypes _, int[] ids) => ids.Select(id => new TreeEntityPath { Id = id, Path = $"-1,{id}" }));
        entityService
            .Setup(x => x.GetAllPaths(UmbracoObjectTypes.ElementContainer, It.IsAny<int[]>()))
            .Returns((UmbracoObjectTypes _, int[] ids) => ids.Select(id => new TreeEntityPath { Id = id, Path = $"-1,{id}" }));
        entityService
            .Setup(x => x.GetAllPaths(UmbracoObjectTypes.Element, It.IsAny<Guid[]>()))
            .Returns((UmbracoObjectTypes _, Guid[] keys) => keys
                .Where(_elementPaths.ContainsKey)
                .Select(key => new TreeEntityPath { Id = 0, Path = _elementPaths[key] }));

        // A request cache is required for the per-request memoization to be observable.
        var appCaches = new AppCaches(NoAppCache.Instance, new DictionaryAppCache(), new IsolatedCaches(_ => NoAppCache.Instance));

        return new PreviewAccessEvaluator(
            previewSessionService,
            backOfficeSecurityAccessor,
            userService.Object,
            entityService.Object,
            appCaches);
    }
}
