// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Net;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Web.Common.Security;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Security;

/// <summary>
///     Verifies that when an external login provider's <c>OnExternalLogin</c> callback refuses a sign-in,
///     auto-linking leaves no back-office user or member behind for a new identity, and never removes a
///     user or member that already existed, whether linked to the provider or matched by email.
/// </summary>
/// <remarks>
///     The sign-in managers run against the real user and member stores, so these tests confirm that the
///     record is removed from the database. The back-office user store only disables users on delete,
///     which a mocked store would not reveal.
/// </remarks>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ExternalLoginAutoLinkRefusalTests : UmbracoIntegrationTest
{
    private const string Provider = "TestProvider";
    private const string ProviderKey = "provider-key";
    private const string Email = "refused@example.com";

    private IUserService UserService => GetRequiredService<IUserService>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private BackOfficeUserManager BackOfficeUserManager => GetRequiredService<BackOfficeUserManager>();

    private MemberManager MemberManager => (MemberManager)GetRequiredService<IMemberManager>();

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder.AddBackOfficeIdentity();

    [Test]
    public async Task Refused_External_Login_Leaves_No_User_Behind()
    {
        // Arrange
        var userCountBefore = UserService.GetCount(MemberCountType.All);
        BackOfficeSignInManager sut = CreateBackOfficeSignInManager(
            new ExternalSignInAutoLinkOptions(autoLinkExternalAccount: true, defaultUserGroups: ["editor"])
            {
                OnAutoLinking = (user, _) => user.IsApproved = true,
                OnExternalLogin = (_, _) => false,
            });

        // Act
        SignInResult result = await sut.ExternalLoginSignInAsync(CreateExternalLoginInfo(), false);

        // Assert
        Assert.AreSame(ExternalLoginSignInResult.NotAllowed, result);
        Assert.IsNull(UserService.GetByEmail(Email));
        Assert.AreEqual(userCountBefore, UserService.GetCount(MemberCountType.All));
    }

    [Test]
    public async Task Refused_External_Login_Keeps_An_Existing_User_With_The_Same_Email()
    {
        // Arrange
        IUser existingUser = CreateUser();
        BackOfficeSignInManager sut = CreateBackOfficeSignInManager(RefusingAutoLinkOptions());

        // Act
        SignInResult result = await sut.ExternalLoginSignInAsync(CreateExternalLoginInfo(), false);

        // Assert
        Assert.AreSame(ExternalLoginSignInResult.NotAllowed, result);
        Assert.AreEqual(existingUser.Id, UserService.GetByEmail(Email)?.Id);
    }

    [Test]
    public async Task Refused_External_Login_Keeps_A_Linked_User()
    {
        // Arrange
        IUser existingUser = CreateUser();
        BackOfficeIdentityUser? identityUser = await BackOfficeUserManager.FindByIdAsync(existingUser.Id.ToString());
        await BackOfficeUserManager.AddLoginAsync(identityUser!, new UserLoginInfo(Provider, ProviderKey, Provider));
        BackOfficeSignInManager sut = CreateBackOfficeSignInManager(RefusingAutoLinkOptions());

        // Act
        SignInResult result = await sut.ExternalLoginSignInAsync(CreateExternalLoginInfo(), false);

        // Assert
        Assert.AreSame(ExternalLoginSignInResult.NotAllowed, result);
        Assert.AreEqual(existingUser.Id, UserService.GetByEmail(Email)?.Id);
    }

    [Test]
    public async Task Refused_External_Login_Leaves_No_Member_Behind()
    {
        // Arrange
        var memberCountBefore = await MemberService.CountAsync(MemberCountType.All, CancellationToken.None);
        MemberSignInManager sut = CreateMemberSignInManager(RefusingMemberAutoLinkOptions());

        // Act
        SignInResult result = await sut.ExternalLoginSignInAsync(CreateExternalLoginInfo(), false);

        // Assert
        Assert.AreSame(MemberSignInManager.ExternalLoginSignInResult.NotAllowed, result);
        Assert.IsNull(await MemberService.GetByEmailAsync(Email, CancellationToken.None));
        Assert.AreEqual(memberCountBefore, await MemberService.CountAsync(MemberCountType.All, CancellationToken.None));
    }

    [Test]
    public async Task Refused_External_Login_Keeps_An_Existing_Member_With_The_Same_Email()
    {
        // Arrange
        Attempt<IMember?, ContentSaveOperationStatus> createAttempt = await MemberService.CreateAndSaveAsync(Email, Email, "Existing Member", "Member", true, Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.IsTrue(createAttempt.Success);
        IMember existingMember = createAttempt.Result!;
        MemberSignInManager sut = CreateMemberSignInManager(RefusingMemberAutoLinkOptions());

        // Act
        SignInResult result = await sut.ExternalLoginSignInAsync(CreateExternalLoginInfo(), false);

        // Assert
        Assert.AreSame(MemberSignInManager.ExternalLoginSignInResult.NotAllowed, result);
        Assert.AreEqual(existingMember.Key, (await MemberService.GetByEmailAsync(Email, CancellationToken.None))?.Key);
    }

    [Test]
    public async Task Refused_External_Login_Keeps_A_Linked_Member()
    {
        // Arrange
        Attempt<IMember?, ContentSaveOperationStatus> createAttempt = await MemberService.CreateAndSaveAsync(Email, Email, "Existing Member", "Member", true, Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.IsTrue(createAttempt.Success);
        IMember existingMember = createAttempt.Result!;
        MemberIdentityUser? identityUser = await MemberManager.FindByIdAsync(existingMember.Id.ToString());
        await MemberManager.AddLoginAsync(identityUser!, new UserLoginInfo(Provider, ProviderKey, Provider));
        MemberSignInManager sut = CreateMemberSignInManager(RefusingMemberAutoLinkOptions());

        // Act
        SignInResult result = await sut.ExternalLoginSignInAsync(CreateExternalLoginInfo(), false);

        // Assert
        Assert.AreSame(MemberSignInManager.ExternalLoginSignInResult.NotAllowed, result);
        Assert.AreEqual(existingMember.Key, (await MemberService.GetByEmailAsync(Email, CancellationToken.None))?.Key);
    }

    private IUser CreateUser()
    {
        IUser user = new UserBuilder().WithEmail(Email).WithUsername(Email).Build();
        UserService.Save(user);
        return user;
    }

    private static ExternalSignInAutoLinkOptions RefusingAutoLinkOptions()
        => new(autoLinkExternalAccount: true) { OnExternalLogin = (_, _) => false };

    private static MemberExternalSignInAutoLinkOptions RefusingMemberAutoLinkOptions()
        => new(autoLinkExternalAccount: true) { OnExternalLogin = (_, _) => false };

    private BackOfficeSignInManager CreateBackOfficeSignInManager(ExternalSignInAutoLinkOptions autoLinkOptions)
    {
        var providerOptions = new BackOfficeExternalLoginProviderOptions { AutoLinkOptions = autoLinkOptions };
        var scheme = new BackOfficeExternalLoginProviderScheme(
            new BackOfficeExternalLoginProvider(
                Provider,
                Mock.Of<IOptionsMonitor<BackOfficeExternalLoginProviderOptions>>(x => x.Get(Provider) == providerOptions)),
            new AuthenticationScheme(Provider, Provider, typeof(IAuthenticationHandler)));

        return new BackOfficeSignInManager(
            BackOfficeUserManager,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IBackOfficeExternalLoginProviders>(x =>
                x.GetAsync(Provider) == Task.FromResult<BackOfficeExternalLoginProviderScheme?>(scheme)),
            Mock.Of<IUserClaimsPrincipalFactory<BackOfficeIdentityUser>>(),
            Options.Create(new IdentityOptions()),
            Options.Create(new GlobalSettings()),
            Mock.Of<ILogger<SignInManager<BackOfficeIdentityUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<BackOfficeIdentityUser>>(),
            Mock.Of<IEventAggregator>(),
            Options.Create(new SecuritySettings()),
            Options.Create(new BackOfficeAuthenticationTypeSettings()),
            Mock.Of<IRequestCache>(),
            UserService);
    }

    private MemberSignInManager CreateMemberSignInManager(MemberExternalSignInAutoLinkOptions autoLinkOptions)
    {
        var providerOptions = new MemberExternalLoginProviderOptions { AutoLinkOptions = autoLinkOptions };
        var scheme = new MemberExternalLoginProviderScheme(
            new MemberExternalLoginProvider(
                Provider,
                Mock.Of<IOptionsMonitor<MemberExternalLoginProviderOptions>>(x => x.Get(Provider) == providerOptions)),
            new AuthenticationScheme(Provider, Provider, typeof(IAuthenticationHandler)));

        return new MemberSignInManager(
            MemberManager,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<MemberIdentityUser>>(),
            Options.Create(new IdentityOptions()),
            Mock.Of<ILogger<SignInManager<MemberIdentityUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<MemberIdentityUser>>(),
            Mock.Of<IMemberExternalLoginProviders>(x =>
                x.GetAsync(Provider) == Task.FromResult<MemberExternalLoginProviderScheme?>(scheme)),
            Mock.Of<IEventAggregator>(),
            Options.Create(new SecuritySettings()),
            Mock.Of<IRequestCache>(),
            Mock.Of<IIpResolver>());
    }

    private static ExternalLoginInfo CreateExternalLoginInfo()
        => new(
            new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Email, Email),
                new Claim(ClaimTypes.Name, "Refused Person"),
            ])),
            Provider,
            ProviderKey,
            Provider);
}
