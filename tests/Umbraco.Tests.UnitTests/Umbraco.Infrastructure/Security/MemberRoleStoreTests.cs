using Microsoft.AspNetCore.Identity;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Security;

[TestFixture]
public class MemberRoleStoreTests
{
    [SetUp]
    public void SetUp()
    {
        _roleBuilder = new UmbracoIdentityRoleBuilder();
        _groupBuilder = new MemberGroupBuilder();
    }

    private Mock<IMemberGroupService> _mockMemberGroupService;
    private Mock<IIdKeyMap> _mockIdKeyMap;

    private IdentityErrorDescriber ErrorDescriber => new();

    private UmbracoIdentityRoleBuilder _roleBuilder;

    private MemberGroupBuilder _groupBuilder;

    public MemberRoleStore CreateSut()
    {
        _mockMemberGroupService = new Mock<IMemberGroupService>();
        _mockIdKeyMap = new Mock<IIdKeyMap>();
        return new MemberRoleStore(
            _mockMemberGroupService.Object,
            ErrorDescriber,
            _mockIdKeyMap.Object);
    }

    private void SetupIdToKey(int id, Guid key)
    {
        _mockIdKeyMap.Setup(x => x.GetKeyForIdAsync(id, UmbracoObjectTypes.MemberGroup))
            .ReturnsAsync(Attempt.Succeed(key));
    }

    private void SetupIdToKeyFailure(int id)
    {
        _mockIdKeyMap.Setup(x => x.GetKeyForIdAsync(id, UmbracoObjectTypes.MemberGroup))
            .ReturnsAsync(Attempt.Fail<Guid>());
    }

    [Test]
    public async Task GivenICreateAMemberRole_AndTheGroupIsNull_ThenIShouldGetAFailedIdentityResult()
    {
        // arrange
        var sut = CreateSut();
        var fakeCancellationToken = CancellationToken.None;

        // act
        Func<Task> actual = async () => await sut.CreateAsync(null, fakeCancellationToken);

        // assert
        Assert.That(actual, Throws.ArgumentNullException);
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenICreateAMemberRole_AndTheGroupIsPopulatedCorrectly_ThenIShouldGetASuccessResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        var mockMemberGroup = Mock.Of<IMemberGroup>(m =>
            m.Name == "fakeGroupName" && m.CreatorId == 77);

        _mockMemberGroupService
            .Setup(x => x.CreateAsync(It.IsAny<IMemberGroup>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, mockMemberGroup));

        // act
        var identityResult = await sut.CreateAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());
        _mockMemberGroupService.Verify(x => x.CreateAsync(It.IsAny<MemberGroup>(), It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task
        GivenIUpdateAMemberRole_AndTheGroupExistsWithTheSameName_ThenIShouldGetASuccessResultAsyncButNoUpdatesMade()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroupName").WithId("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        var fakeKey = Guid.NewGuid();
        var mockMemberGroup = Mock.Of<IMemberGroup>(m =>
            m.Name == "fakeGroupName" && m.CreatorId == 777 && m.Key == fakeKey);

        SetupIdToKey(777, fakeKey);
        _mockMemberGroupService.Setup(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>())).ReturnsAsync(mockMemberGroup);
        _mockMemberGroupService
            .Setup(x => x.UpdateAsync(mockMemberGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, mockMemberGroup));

        // act
        var identityResult = await sut.UpdateAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());
        _mockMemberGroupService.Verify(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task
        GivenIUpdateAMemberRole_AndTheGroupExistsWithADifferentSameName_ThenIShouldGetASuccessResultAsyncWithUpdatesMade()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroup777").WithId("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        var fakeKey = Guid.NewGuid();
        var mockMemberGroup = Mock.Of<IMemberGroup>(m =>
            m.Name == "fakeGroupName" && m.CreatorId == 777 && m.Key == fakeKey);

        SetupIdToKey(777, fakeKey);
        _mockMemberGroupService.Setup(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>())).ReturnsAsync(mockMemberGroup);
        _mockMemberGroupService
            .Setup(x => x.UpdateAsync(mockMemberGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, mockMemberGroup));

        // act
        var identityResult = await sut.UpdateAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());
        _mockMemberGroupService.Verify(x => x.UpdateAsync(It.IsAny<IMemberGroup>(), It.IsAny<CancellationToken>()));
        _mockMemberGroupService.Verify(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task GivenIUpdateAMemberRole_AndTheGroupDoesntExist_ThenIShouldGetAFailureResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        SetupIdToKeyFailure(777);

        // act
        var identityResult = await sut.UpdateAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded == false);
        Assert.IsTrue(identityResult.Errors.Any(x =>
            x.Code == "IdentityMemberGroupNotFound" && x.Description == "Member group not found"));
    }

    [Test]
    public async Task GivenIUpdateAMemberRole_AndTheIdCannotBeParsedToAnInt_ThenIShouldGetAFailureResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("7a77").Build();
        var fakeCancellationToken = CancellationToken.None;

        // act
        var identityResult = await sut.UpdateAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded == false);
        Assert.IsTrue(identityResult.Errors.Any(x =>
            x.Code == "IdentityIdParseError" && x.Description == "Cannot parse ID to int"));
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public void GivenIUpdateAMemberRole_AndTheRoleIsNull_ThenAnExceptionShouldBeThrown()
    {
        // arrange
        var sut = CreateSut();
        var fakeCancellationToken = CancellationToken.None;

        // act
        Func<Task> actual = async () => await sut.UpdateAsync(null, fakeCancellationToken);

        // assert
        Assert.That(actual, Throws.ArgumentNullException);
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task
        GivenIDeleteAMemberRole_AndItExists_ThenTheMemberGroupShouldBeDeleted_AndIShouldGetASuccessResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        var fakeKey = Guid.NewGuid();
        var mockMemberGroup = Mock.Of<IMemberGroup>(m =>
            m.Name == "fakeGroupName" && m.CreatorId == 77 && m.Key == fakeKey);

        SetupIdToKey(777, fakeKey);
        _mockMemberGroupService.Setup(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>())).ReturnsAsync(mockMemberGroup);
        _mockMemberGroupService
            .Setup(x => x.DeleteAsync(fakeKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.SucceedWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.Success, mockMemberGroup));

        // act
        var identityResult = await sut.DeleteAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded);
        Assert.IsTrue(!identityResult.Errors.Any());
        _mockMemberGroupService.Verify(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>()));
        _mockMemberGroupService.Verify(x => x.DeleteAsync(fakeKey, It.IsAny<CancellationToken>()));
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public Task
        GivenIDeleteAMemberRole_AndTheIdCannotBeParsedToAnInt_ThenTheMemberGroupShouldNotBeDeleted_AndIShouldGetAnArgumentException()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("7a77").Build();
        var fakeCancellationToken = CancellationToken.None;

        var mockMemberGroup = Mock.Of<IMemberGroup>(m =>
            m.Name == "fakeGroupName" && m.CreatorId == 77);

        // act
        Assert.ThrowsAsync<ArgumentException>(async () => await sut.DeleteAsync(fakeRole, fakeCancellationToken));
        return Task.CompletedTask;
    }

    [Test]
    public async Task
        GivenIDeleteAMemberRole_AndItDoesntExist_ThenTheMemberGroupShouldNotBeDeleted_AndIShouldGetAFailResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        SetupIdToKeyFailure(777);

        // act
        var identityResult = await sut.DeleteAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.IsTrue(identityResult.Succeeded == false);
        Assert.IsTrue(identityResult.Errors.Any(x =>
            x.Code == "IdentityMemberGroupNotFound" && x.Description == "Member group not found"));
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenIFindAMemberRoleByRoleKey_AndRoleKeyExists_ThenIShouldGetASuccessResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroupName").WithId("777").Build();
        var fakeRoleId = 777;
        var fakeKey = Guid.NewGuid();

        IMemberGroup fakeMemberGroup = _groupBuilder.WithName("fakeGroupName").WithCreatorId(123).WithId(777)
            .WithKey(fakeKey).Build();

        SetupIdToKey(fakeRoleId, fakeKey);
        _mockMemberGroupService.Setup(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>())).ReturnsAsync(fakeMemberGroup);

        // act
        IdentityRole actual = await sut.FindByIdAsync(fakeRole.Id);

        // assert
        Assert.AreEqual(fakeRole.Name, actual.Name);
        Assert.AreEqual(fakeRole.Id, actual.Id);
        _mockMemberGroupService.Verify(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>()));
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public Task GivenIFindAMemberRoleByRoleId_AndIdCannotBeParsedToAnIntOrGuid_ThenIShouldGetAFailureResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithTestName("7a77").Build();
        var fakeCancellationToken = CancellationToken.None;

        // act
        Func<Task> actual = async () => await sut.FindByIdAsync(fakeRole.Id, fakeCancellationToken);

        // assert
        Assert.That(actual, Throws.TypeOf<ArgumentOutOfRangeException>());
        _mockMemberGroupService.VerifyNoOtherCalls();
        return Task.CompletedTask;
    }

    [Test]
    public async Task
        GivenIFindAMemberRoleByRoleId_AndIdCannotBeParsedToAnIntButCanBeToGuid_ThenIShouldGetASuccessResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroupName").WithId("777").Build();

        var fakeRoleGuid = Guid.NewGuid();

        IMemberGroup fakeMemberGroup = _groupBuilder.WithName("fakeGroupName").WithCreatorId(123).WithId(777)
            .WithKey(fakeRoleGuid).Build();

        _mockMemberGroupService.Setup(x => x.GetAsync(fakeRoleGuid, It.IsAny<CancellationToken>())).ReturnsAsync(fakeMemberGroup);

        // act
        IdentityRole actual = await sut.FindByIdAsync(fakeRoleGuid.ToString());

        // assert
        Assert.AreEqual(fakeRole.Name, actual.Name);
        Assert.AreEqual(fakeRole.Id, actual.Id);
        _mockMemberGroupService.Verify(x => x.GetAsync(fakeRoleGuid, It.IsAny<CancellationToken>()));
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task
        GivenIFindAMemberRoleByRoleId_AndIdCannotBeParsedToAGuidButCanBeToInt_ThenIShouldGetASuccessResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroupName").WithId("777").Build();

        var fakeRoleId = 777;
        var fakeKey = Guid.NewGuid();

        IMemberGroup fakeMemberGroup = _groupBuilder.WithName("fakeGroupName").WithCreatorId(123).WithId(777)
            .WithKey(fakeKey).Build();

        SetupIdToKey(fakeRoleId, fakeKey);
        _mockMemberGroupService.Setup(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>())).ReturnsAsync(fakeMemberGroup);

        // act
        IdentityRole actual = await sut.FindByIdAsync(fakeRoleId.ToString());

        // assert
        Assert.AreEqual(fakeRole.Name, actual.Name);
        Assert.AreEqual(fakeRole.Id, actual.Id);
        _mockMemberGroupService.Verify(x => x.GetAsync(fakeKey, It.IsAny<CancellationToken>()));
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenIFindAMemberRoleByRoleName_AndRoleNameExists_ThenIShouldGetASuccessResultAsync()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroupName").WithId("777").Build();

        var mockMemberGroup = Mock.Of<IMemberGroup>(m =>
            m.Name == "fakeGroupName" &&
            m.CreatorId == 123 &&
            m.Id == 777);

        _mockMemberGroupService.Setup(x => x.GetByNameAsync(fakeRole.Name, It.IsAny<CancellationToken>())).ReturnsAsync(mockMemberGroup);

        // act
        IdentityRole actual = await sut.FindByNameAsync(fakeRole.Name);

        // assert
        Assert.AreEqual(fakeRole.Name, actual.Name);
        Assert.AreEqual(fakeRole.Id, actual.Id);
        _mockMemberGroupService.Verify(x => x.GetByNameAsync(fakeRole.Name, It.IsAny<CancellationToken>()));
    }

    [Test]
    public void GivenIFindAMemberRoleByRoleName_AndTheNameIsNull_ThenIShouldGetAnArgumentException()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithId("777").Build();
        var fakeCancellationToken = CancellationToken.None;

        // act
        Func<Task> actual = async () => await sut.FindByNameAsync(fakeRole.Name, fakeCancellationToken);

        // assert
        Assert.That(actual, Throws.ArgumentNullException);
        _mockMemberGroupService.VerifyNoOtherCalls();
    }

    [Test]
    public void GivenIGetAMemberRoleId_AndTheRoleIsNull_ThenIShouldGetAnArgumentException()
    {
        // arrange
        var sut = CreateSut();
        var fakeCancellationToken = CancellationToken.None;

        // act
        Action actual = () => sut.GetRoleIdAsync(null, fakeCancellationToken);

        // assert
        Assert.That(actual, Throws.ArgumentNullException);
    }

    [Test]
    public void GivenIGetAMemberRoleId_AndTheRoleIsNotNull_ThenIShouldGetTheMemberRole()
    {
        // arrange
        var sut = CreateSut();
        var fakeRole = _roleBuilder.WithName("fakeGroupName").WithId("777").Build();
        var fakeRoleId = fakeRole.Id;

        var fakeCancellationToken = CancellationToken.None;

        // act
        var actual = sut.GetRoleIdAsync(fakeRole, fakeCancellationToken);

        // assert
        Assert.AreEqual(fakeRoleId, actual.Result);
    }

    [Test]
    public async Task Create_Fails_When_The_Member_Group_Is_Not_Created()
    {
        var sut = CreateSut();
        var role = _roleBuilder.WithTestName("777").Build();
        _mockMemberGroupService
            .Setup(x => x.CreateAsync(It.IsAny<IMemberGroup>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.DuplicateName, null));

        IdentityResult result = await sut.CreateAsync(role, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(nameof(MemberGroupOperationStatus.DuplicateName), result.Errors.Single().Description);
    }

    [Test]
    public async Task Update_Fails_When_The_Member_Group_Is_Not_Updated()
    {
        var sut = CreateSut();
        var role = _roleBuilder.WithName("renamed").WithId("777").Build();
        var key = Guid.NewGuid();
        var memberGroup = Mock.Of<IMemberGroup>(m => m.Name == "name" && m.Key == key);
        SetupIdToKey(777, key);
        _mockMemberGroupService.Setup(x => x.GetAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync(memberGroup);
        _mockMemberGroupService
            .Setup(x => x.UpdateAsync(memberGroup, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CancelledByNotification, memberGroup));

        IdentityResult result = await sut.UpdateAsync(role, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(nameof(MemberGroupOperationStatus.CancelledByNotification), result.Errors.Single().Description);
    }

    [Test]
    public async Task Delete_Fails_When_The_Member_Group_Is_Not_Deleted()
    {
        var sut = CreateSut();
        var role = _roleBuilder.WithTestName("777").Build();
        var key = Guid.NewGuid();
        var memberGroup = Mock.Of<IMemberGroup>(m => m.Name == "name" && m.Key == key);
        SetupIdToKey(777, key);
        _mockMemberGroupService.Setup(x => x.GetAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync(memberGroup);
        _mockMemberGroupService
            .Setup(x => x.DeleteAsync(key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.FailWithStatus<IMemberGroup?, MemberGroupOperationStatus>(MemberGroupOperationStatus.CancelledByNotification, memberGroup));

        IdentityResult result = await sut.DeleteAsync(role, CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(nameof(MemberGroupOperationStatus.CancelledByNotification), result.Errors.Single().Description);
    }
}
