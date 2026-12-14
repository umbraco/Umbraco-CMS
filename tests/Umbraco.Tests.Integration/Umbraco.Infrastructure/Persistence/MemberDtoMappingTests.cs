using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence;

/// <summary>
///     Verifies that the EF Core member, member group link, external member and external login mappings read the
///     tables as the existing persistence layer writes them.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MemberDtoMappingTests : UmbracoIntegrationTest
{
    private static readonly DateTime LastLogin = new(2026, 11, 30, 10, 15, 0, DateTimeKind.Utc);
    private static readonly DateTime LastLockout = new(2026, 11, 29, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LastPasswordChange = new(2026, 11, 28, 12, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime EmailConfirmed = new(2026, 11, 27, 9, 45, 0, DateTimeKind.Utc);
    private const string MemberEmail = "mapped@example.com";
    private const string MemberUsername = "mapped";

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    private IMemberGroupService MemberGroupService => GetRequiredService<IMemberGroupService>();

    private IExternalMemberService ExternalMemberService => GetRequiredService<IExternalMemberService>();

    private IExternalLoginWithKeyService ExternalLoginService => GetRequiredService<IExternalLoginWithKeyService>();

    [Test]
    public async Task Member_Tables_Read_Back_Through_EF_Core()
    {
        IMember member = await CreateMemberAsync();
        member.IsApproved = false;
        member.IsLockedOut = true;
        member.FailedPasswordAttempts = 3;
        member.EmailConfirmedDate = EmailConfirmed;
        member.LastLoginDate = LastLogin;
        member.LastLockoutDate = LastLockout;
        member.LastPasswordChangeDate = LastPasswordChange;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        await MemberService.AddRoleAsync("Mapped Role", CancellationToken.None);
        await MemberService.AssignRolesAsync([member.Key], ["Mapped Role"], CancellationToken.None);

        IMember saved = (await MemberService.GetByIdAsync(member.Key, CancellationToken.None))!;
        int groupId = (await MemberGroupService.GetByNameAsync("Mapped Role", CancellationToken.None))!.Id;

        (MemberDto Member, List<Member2MemberGroupDto> Links) rows = await ExecuteAsync(async db =>
        (
            await db.Members.SingleAsync(row => row.NodeId == member.Id),
            await db.Member2MemberGroups.Where(row => row.Member == member.Id).ToListAsync()));

        Assert.Multiple(() =>
        {
            Assert.That(rows.Member.Email, Is.EqualTo(MemberEmail));
            Assert.That(rows.Member.LoginName, Is.EqualTo(MemberUsername));
            Assert.That(rows.Member.Password, Is.EqualTo(saved.RawPasswordValue));
            Assert.That(rows.Member.PasswordConfig, Is.EqualTo(saved.PasswordConfiguration));
            Assert.That(rows.Member.SecurityStampToken, Is.EqualTo(saved.SecurityStamp));
            Assert.That(rows.Member.EmailConfirmedDate, Is.EqualTo(EmailConfirmed));
            Assert.That(rows.Member.FailedPasswordAttempts, Is.EqualTo(3));
            Assert.That(rows.Member.IsLockedOut, Is.True);
            Assert.That(rows.Member.IsApproved, Is.False);
            Assert.That(rows.Member.LastLoginDate, Is.EqualTo(LastLogin));
            Assert.That(rows.Member.LastLockoutDate, Is.EqualTo(LastLockout));
            Assert.That(rows.Member.LastPasswordChangeDate, Is.EqualTo(LastPasswordChange));

            Assert.That(rows.Links, Has.Count.EqualTo(1));
            Assert.That(rows.Links[0].MemberGroup, Is.EqualTo(groupId));
        });
    }

    [Test]
    public async Task Member_Locked_Out_Null_Reads_Back_As_Null_Through_EF_Core_And_As_False_Through_The_Service()
    {
        IMember member = await CreateMemberAsync();
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        using (IScope scope = ScopeProvider.CreateScope())
        {
            scope.Database.Execute(
                $"UPDATE {MemberDto.TableName} SET {MemberDto.IsLockedOutColumnName} = NULL WHERE {MemberDto.PrimaryKeyColumnName} = @0",
                member.Id);
            scope.Complete();
        }

        MemberDto row = await ExecuteAsync(db => db.Members.SingleAsync(candidate => candidate.NodeId == member.Id));
        IMember readBack = (await MemberService.GetByIdAsync(member.Key, CancellationToken.None))!;

        Assert.Multiple(() =>
        {
            Assert.That(row.IsLockedOut, Is.Null);
            Assert.That(readBack.IsLockedOut, Is.False);
        });
    }

    [Test]
    public async Task External_Member_Tables_Read_Back_Through_EF_Core()
    {
        ExternalMemberIdentity identity = new ExternalMemberIdentityBuilder()
            .WithEmail("external@example.com")
            .WithUserName("external")
            .WithName("External Member")
            .WithIsApproved(false)
            .WithIsLockedOut(true)
            .WithProfileData("{\"plan\":\"gold\"}")
            .Build();
        ExternalMemberIdentity created = (await ExternalMemberService.CreateAsync(identity, null, CancellationToken.None)).Result;
        await MemberService.AddRoleAsync("External Role", CancellationToken.None);
        Assert.That((await ExternalMemberService.AssignRolesAsync(created.Key, ["External Role"], CancellationToken.None)).Success, Is.True);

        int groupId = (await MemberGroupService.GetByNameAsync("External Role", CancellationToken.None))!.Id;

        (ExternalMemberDto Member, List<ExternalMember2MemberGroupDto> Links) rows = await ExecuteAsync(async db =>
        (
            await db.ExternalMembers.SingleAsync(row => row.Key == created.Key),
            await db.ExternalMember2MemberGroups.Where(row => row.ExternalMemberId == created.Id).ToListAsync()));

        Assert.Multiple(() =>
        {
            Assert.That(rows.Member.Id, Is.EqualTo(created.Id));
            Assert.That(rows.Member.Email, Is.EqualTo("external@example.com"));
            Assert.That(rows.Member.UserName, Is.EqualTo("external"));
            Assert.That(rows.Member.Name, Is.EqualTo("External Member"));
            Assert.That(rows.Member.IsApproved, Is.False);
            Assert.That(rows.Member.IsLockedOut, Is.True);
            Assert.That(rows.Member.LastLoginDate, Is.Null);
            Assert.That(rows.Member.LastLockoutDate, Is.Null);
            Assert.That(rows.Member.CreateDate, Is.EqualTo(created.CreateDate).Within(TimeSpan.FromSeconds(1)));
            Assert.That(rows.Member.UpdateDate, Is.EqualTo(created.UpdateDate).Within(TimeSpan.FromSeconds(1)));
            Assert.That(rows.Member.SecurityStamp, Is.EqualTo(created.SecurityStamp));
            Assert.That(rows.Member.ProfileData, Is.EqualTo("{\"plan\":\"gold\"}"));

            Assert.That(rows.Links, Has.Count.EqualTo(1));
            Assert.That(rows.Links[0].MemberGroupId, Is.EqualTo(groupId));
        });
    }

    [Test]
    public async Task External_Login_Tables_Read_Back_Through_EF_Core()
    {
        IMember member = await CreateMemberAsync();
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        ExternalLoginService.Save(member.Key, [new ExternalLogin("mapped-provider", "provider-key", "{\"scope\":\"profile\"}")]);
        ExternalLoginService.Save(member.Key, [new ExternalLoginToken("mapped-provider", "access_token", "token-value")]);

        (ExternalLoginDto Login, List<ExternalLoginTokenDto> Tokens) rows = await ExecuteAsync(async db =>
        {
            ExternalLoginDto login = await db.ExternalLogins.SingleAsync(row => row.UserOrMemberKey == member.Key);
            return (login, await db.ExternalLoginTokens.Where(row => row.ExternalLoginId == login.Id).ToListAsync());
        });

        Assert.Multiple(() =>
        {
            Assert.That(rows.Login.LoginProvider, Is.EqualTo("mapped-provider"));
            Assert.That(rows.Login.ProviderKey, Is.EqualTo("provider-key"));
            Assert.That(rows.Login.UserData, Is.EqualTo("{\"scope\":\"profile\"}"));
            Assert.That(rows.Login.CreateDate, Is.Not.EqualTo(default(DateTime)));

            Assert.That(rows.Tokens, Has.Count.EqualTo(1));
            Assert.That(rows.Tokens[0].Name, Is.EqualTo("access_token"));
            Assert.That(rows.Tokens[0].Value, Is.EqualTo("token-value"));
            Assert.That(rows.Tokens[0].CreateDate, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task Unapproved_Member_Inserted_Through_EF_Core_Reads_Back_Unapproved()
    {
        IMember member = await CreateMemberAsync();
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        await ExecuteAsync(async db =>
        {
            MemberDto existing = await db.Members.SingleAsync(row => row.NodeId == member.Id);
            db.Members.Remove(existing);
            await db.SaveChangesAsync();

            db.Members.Add(new MemberDto
            {
                NodeId = member.Id,
                Email = MemberEmail,
                LoginName = MemberUsername,
                Password = existing.Password,
                PasswordConfig = existing.PasswordConfig,
                SecurityStampToken = existing.SecurityStampToken,
                IsLockedOut = false,
                IsApproved = false,
            });
            return await db.SaveChangesAsync();
        });

        MemberDto row = await ExecuteAsync(db => db.Members.SingleAsync(candidate => candidate.NodeId == member.Id));
        IMember readBack = (await MemberService.GetByIdAsync(member.Key, CancellationToken.None))!;

        Assert.Multiple(() =>
        {
            Assert.That(row.IsApproved, Is.False);
            Assert.That(readBack.IsApproved, Is.False);
        });
    }

    [Test]
    public async Task Unapproved_External_Member_Inserted_Through_EF_Core_Reads_Back_Unapproved()
    {
        Guid key = Guid.NewGuid();
        await ExecuteAsync(async db =>
        {
            db.ExternalMembers.Add(new ExternalMemberDto
            {
                Key = key,
                Email = "unapproved@example.com",
                UserName = "unapproved",
                IsApproved = false,
                IsLockedOut = false,
            });
            return await db.SaveChangesAsync();
        });

        ExternalMemberDto row = await ExecuteAsync(db => db.ExternalMembers.SingleAsync(candidate => candidate.Key == key));
        ExternalMemberIdentity identity = (await ExternalMemberService.GetByKeyAsync(key, CancellationToken.None))!;

        Assert.Multiple(() =>
        {
            Assert.That(row.IsApproved, Is.False);
            Assert.That(identity.IsApproved, Is.False);
        });
    }

    private async Task<IMember> CreateMemberAsync()
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        return MemberBuilder.CreateSimpleMember(memberType, "Mapped Member", MemberEmail, "secret", MemberUsername);
    }

    private async Task<T> ExecuteAsync<T>(Func<UmbracoDbContext, Task<T>> action)
    {
        var scopeAccessor = GetRequiredService<IEFCoreScopeAccessor<UmbracoDbContext>>();
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await scopeAccessor.AmbientScope!.ExecuteWithContextAsync(action);
        scope.Complete();
        return result;
    }
}
