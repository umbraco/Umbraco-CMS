// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Services;

[TestFixture]
public class MemberEditingServiceTests
{
    [Test]
    public async Task CreateAsync_Allows_Any_Username_Characters_When_AllowedUserNameCharacters_Is_Empty()
    {
        var sut = CreateSut(allowedUserNameCharacters: string.Empty);
        var model = CreateMemberModel(username: "user!#ü");

        var result = await sut.CreateAsync(model, Mock.Of<IUser>());

        Assert.AreNotEqual(MemberEditingOperationStatus.InvalidUsername, result.Status.MemberEditingOperationStatus);
        Assert.AreEqual(MemberEditingOperationStatus.MemberTypeNotFound, result.Status.MemberEditingOperationStatus);
    }

    [Test]
    public async Task CreateAsync_Rejects_Disallowed_Username_Characters_When_AllowedUserNameCharacters_Is_Configured()
    {
        var sut = CreateSut(allowedUserNameCharacters: "abc");
        var model = CreateMemberModel(username: "xyz");

        var result = await sut.CreateAsync(model, Mock.Of<IUser>());

        Assert.AreEqual(MemberEditingOperationStatus.InvalidUsername, result.Status.MemberEditingOperationStatus);
    }

    private static MemberEditingService CreateSut(string allowedUserNameCharacters)
    {
        var memberManager = new Mock<IMemberManager>();
        memberManager
            .Setup(x => x.ValidatePasswordAsync(It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);

        var securitySettings = Options.Create(new SecuritySettings
        {
            AllowedUserNameCharacters = allowedUserNameCharacters,
        });

        return new MemberEditingService(
            Mock.Of<IMemberService>(),
            Mock.Of<IMemberTypeService>(),
            Mock.Of<IMemberContentEditingService>(),
            memberManager.Object,
            Mock.Of<ITwoFactorLoginService>(),
            Mock.Of<IPasswordChanger<MemberIdentityUser>>(),
            NullLogger<MemberEditingService>.Instance,
            Mock.Of<IMemberGroupService>(),
            securitySettings,
            Mock.Of<IExternalMemberService>());
    }

    private static MemberCreateModel CreateMemberModel(string username) =>
        new()
        {
            Username = username,
            Email = "member@example.com",
            Password = "Password123!",
            Variants = [new VariantModel { Name = "Test Member" }],
        };
}
