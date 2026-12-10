using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ExternalMemberRepositoryTest : UmbracoIntegrationTest
{
    private const int CreatorUserId = -1;

    private static readonly DateTime _created = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    private static readonly DateTime _updated = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    private static readonly DateTime _loggedIn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
    private static readonly DateTime _lockedOut = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);

    private IExternalMemberRepository Repository => GetRequiredService<IExternalMemberRepository>();

    private IAsyncMemberGroupRepository MemberGroupRepository => GetRequiredService<IAsyncMemberGroupRepository>();

    [Test]
    public async Task CreateAsync_Stores_Every_Value_And_Sets_The_Id_On_The_Member()
    {
        var member = new ExternalMemberIdentity
        {
            Email = "hefty@example.com",
            UserName = "hefty",
            Name = "Johnny Hefty",
            IsApproved = false,
            IsLockedOut = true,
            LastLoginDate = _loggedIn,
            LastLockoutDate = _lockedOut,
            CreateDate = _created,
            UpdateDate = _updated,
            SecurityStamp = "stamp",
            ProfileData = "{\"city\":\"Odense\"}",
        };

        await WithRepositoryAsync(repository => repository.CreateAsync(member, CancellationToken.None));

        ExternalMemberDto row = await ReadRowAsync(member.Key);
        Assert.Multiple(() =>
        {
            Assert.That(member.Id, Is.GreaterThan(0));
            Assert.That(row.Id, Is.EqualTo(member.Id));
            Assert.That(row.Email, Is.EqualTo("hefty@example.com"));
            Assert.That(row.UserName, Is.EqualTo("hefty"));
            Assert.That(row.Name, Is.EqualTo("Johnny Hefty"));
            Assert.That(row.IsApproved, Is.False, "a value that differs from the column's default is stored");
            Assert.That(row.IsLockedOut, Is.True);
            Assert.That(row.LastLoginDate, Is.EqualTo(_loggedIn));
            Assert.That(row.LastLockoutDate, Is.EqualTo(_lockedOut));
            Assert.That(row.CreateDate, Is.EqualTo(_created));
            Assert.That(row.UpdateDate, Is.EqualTo(_updated));
            Assert.That(row.SecurityStamp, Is.EqualTo("stamp"));
            Assert.That(row.ProfileData, Is.EqualTo("{\"city\":\"Odense\"}"));
        });
    }

    [Test]
    public async Task CreateAsync_Of_A_Member_Without_Dates_Sets_The_Stored_Dates_On_The_Member()
    {
        var member = new ExternalMemberIdentity { Email = "hefty@example.com", UserName = "hefty" };

        await WithRepositoryAsync(repository => repository.CreateAsync(member, CancellationToken.None));

        ExternalMemberDto row = await ReadRowAsync(member.Key);
        Assert.Multiple(() =>
        {
            Assert.That(row.CreateDate, Is.Not.EqualTo(default(DateTime)));
            Assert.That(row.UpdateDate, Is.Not.EqualTo(default(DateTime)));
            Assert.That(member.CreateDate, Is.EqualTo(row.CreateDate));
            Assert.That(member.CreateDate.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(member.UpdateDate, Is.EqualTo(row.UpdateDate));
        });
    }

    [Test]
    public async Task A_Member_Is_Read_With_Every_Value_It_Was_Stored_With_And_Its_Dates_In_Utc()
    {
        var member = new ExternalMemberIdentity
        {
            Email = "hefty@example.com",
            UserName = "hefty",
            Name = "Johnny Hefty",
            IsApproved = false,
            IsLockedOut = true,
            LastLoginDate = _loggedIn,
            LastLockoutDate = _lockedOut,
            CreateDate = _created,
            UpdateDate = _updated,
            SecurityStamp = "stamp",
            ProfileData = "{\"city\":\"Odense\"}",
        };
        await WithRepositoryAsync(repository => repository.CreateAsync(member, CancellationToken.None));

        (ExternalMemberIdentity? byKey, ExternalMemberIdentity? byUsername, IEnumerable<ExternalMemberIdentity> byKeys, PagedModel<ExternalMemberIdentity> paged) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByKeyAsync(member.Key, CancellationToken.None),
            await repository.GetByUsernameAsync("hefty", CancellationToken.None),
            await repository.GetByKeysAsync([member.Key], CancellationToken.None),
            await repository.GetPagedAsync(0, 10, CancellationToken.None)));

        ExternalMemberIdentity?[] reads = [byKey, byUsername, byKeys.Single(), paged.Items.Single()];
        Assert.Multiple(() =>
        {
            foreach (ExternalMemberIdentity? read in reads)
            {
                Assert.That(read, Is.Not.Null);
                Assert.That(read!.Id, Is.EqualTo(member.Id));
                Assert.That(read.Key, Is.EqualTo(member.Key));
                Assert.That(read.Email, Is.EqualTo("hefty@example.com"));
                Assert.That(read.UserName, Is.EqualTo("hefty"));
                Assert.That(read.Name, Is.EqualTo("Johnny Hefty"));
                Assert.That(read.IsApproved, Is.False);
                Assert.That(read.IsLockedOut, Is.True);
                Assert.That(read.LastLoginDate, Is.EqualTo(_loggedIn));
                Assert.That(read.LastLockoutDate, Is.EqualTo(_lockedOut));
                Assert.That(read.CreateDate, Is.EqualTo(_created));
                Assert.That(read.UpdateDate, Is.EqualTo(_updated));
                Assert.That(read.SecurityStamp, Is.EqualTo("stamp"));
                Assert.That(read.ProfileData, Is.EqualTo("{\"city\":\"Odense\"}"));
                Assert.That(
                    new[] { read.CreateDate.Kind, read.UpdateDate.Kind, read.LastLoginDate!.Value.Kind, read.LastLockoutDate!.Value.Kind },
                    Is.All.EqualTo(DateTimeKind.Utc),
                    "the dates are stored in UTC and must say so");
            }
        });
    }

    [Test]
    public async Task Reads_By_Key_Return_The_Members_That_Exist()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberIdentity jane = await CreateMemberAsync("jane");
        Guid unknown = Guid.NewGuid();

        (ExternalMemberIdentity? byKey, ExternalMemberIdentity? byUnknownKey, IEnumerable<ExternalMemberIdentity> byKeys) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByKeyAsync(hefty.Key, CancellationToken.None),
            await repository.GetByKeyAsync(unknown, CancellationToken.None),
            await repository.GetByKeysAsync([jane.Key, unknown, hefty.Key, jane.Key], CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byKey?.UserName, Is.EqualTo("hefty"));
            Assert.That(byKey?.Id, Is.EqualTo(hefty.Id));
            Assert.That(byUnknownKey, Is.Null);
            Assert.That(byKeys.Select(member => member.Key), Is.EquivalentTo(new[] { hefty.Key, jane.Key }), "an unknown key is left out and a repeated one returns its member once");
        });
    }

    [Test]
    public async Task GetByKeysAsync_Over_More_Keys_Than_The_Parameter_Limit_Is_Batched()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        List<Guid> manyKeys = [.. Enumerable.Range(0, Constants.Sql.MaxParameterCount + 500).Select(_ => Guid.NewGuid()), hefty.Key];

        IEnumerable<ExternalMemberIdentity> found = await WithRepositoryAsync(repository => repository.GetByKeysAsync(manyKeys, CancellationToken.None));

        Assert.That(found.Select(member => member.Key), Is.EqualTo(new[] { hefty.Key }));
    }

    [Test]
    public async Task Lookups_By_Username_And_By_Email_Match_The_Whole_Value_Whatever_Its_Case()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("Hefty", "Hefty@Example.com");

        (ExternalMemberIdentity? byUsername, ExternalMemberIdentity? byEmail, ExternalMemberIdentity? byPartOfTheUsername, ExternalMemberIdentity? byUnknownEmail) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("hEFTY", CancellationToken.None),
            await repository.GetByEmailAsync("hefty@EXAMPLE.com", CancellationToken.None),
            await repository.GetByUsernameAsync("Heft", CancellationToken.None),
            await repository.GetByEmailAsync("nobody@example.com", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byUsername?.Key, Is.EqualTo(hefty.Key));
            Assert.That(byUsername?.UserName, Is.EqualTo("Hefty"), "the member carries the username as it is stored");
            Assert.That(byEmail?.Key, Is.EqualTo(hefty.Key));
            Assert.That(byPartOfTheUsername, Is.Null);
            Assert.That(byUnknownEmail, Is.Null);
        });
    }

    [Test]
    public async Task Lookups_By_Username_And_By_Email_Ignore_Case_Where_The_Columns_Are_Case_Sensitive()
    {
        if (BaseTestDatabase.IsSqlite())
        {
            Assert.Ignore("SQLite cannot change the collation of a column, and its text columns are created case-insensitive.");
        }

        ExternalMemberIdentity hefty = await CreateMemberAsync("Hefty", "Hefty@Example.com");
        ExternalMemberIdentity lowerCase = await CreateMemberAsync("hefty", "hefty@example.com");
        ExternalMemberIdentity emile = await CreateMemberAsync("Émile", "Émile@Example.com");
        await ExecuteAsync(db => db.Database.ExecuteSqlRawAsync(
            $"""
            DROP INDEX [IX_{ExternalMemberDto.TableName}_UserName] ON [{ExternalMemberDto.TableName}];
            DROP INDEX [IX_{ExternalMemberDto.TableName}_Email] ON [{ExternalMemberDto.TableName}];
            ALTER TABLE [{ExternalMemberDto.TableName}] ALTER COLUMN [{ExternalMemberDto.UserNameColumnName}] nvarchar(1000) COLLATE Latin1_General_100_CS_AS NOT NULL;
            ALTER TABLE [{ExternalMemberDto.TableName}] ALTER COLUMN [{ExternalMemberDto.EmailColumnName}] nvarchar(1000) COLLATE Latin1_General_100_CS_AS NOT NULL;
            """));

        (ExternalMemberIdentity? byUsername, ExternalMemberIdentity? byEmail, ExternalMemberIdentity? byTheExactUsername, ExternalMemberIdentity? byTheExactEmail) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("hEFTY", CancellationToken.None),
            await repository.GetByEmailAsync("hefty@EXAMPLE.com", CancellationToken.None),
            await repository.GetByUsernameAsync("hefty", CancellationToken.None),
            await repository.GetByEmailAsync("hefty@example.com", CancellationToken.None)));
        (ExternalMemberIdentity? byANonAsciiUsername, ExternalMemberIdentity? byANonAsciiEmail) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("éMILE", CancellationToken.None),
            await repository.GetByEmailAsync("émile@EXAMPLE.com", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byUsername?.Key, Is.EqualTo(hefty.Key), "a spelling no member has matches whatever its case, the first created first");
            Assert.That(byEmail?.Key, Is.EqualTo(hefty.Key));
            Assert.That(byTheExactUsername?.Key, Is.EqualTo(lowerCase.Key), "a member the database holds equal to the value comes before one that only differs in case");
            Assert.That(byTheExactEmail?.Key, Is.EqualTo(lowerCase.Key));
            Assert.That(byANonAsciiUsername?.Key, Is.EqualTo(emile.Key), "the database decides which letters have two cases, and this one folds every letter");
            Assert.That(byANonAsciiEmail?.Key, Is.EqualTo(emile.Key));
        });
    }

    [Test]
    public async Task A_Username_Or_Email_Several_Members_Have_Resolves_To_The_First_Created()
    {
        ExternalMemberIdentity first = await CreateMemberAsync("twin", "twin@example.com");
        await CreateMemberAsync("twin", "twin@example.com");

        (ExternalMemberIdentity? byUsername, ExternalMemberIdentity? byEmail) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("twin", CancellationToken.None),
            await repository.GetByEmailAsync("twin@example.com", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byUsername?.Key, Is.EqualTo(first.Key));
            Assert.That(byEmail?.Key, Is.EqualTo(first.Key));
        });
    }

    [Test]
    public async Task GetPagedAsync_Orders_By_Username_And_Skips_And_Takes_Exactly_What_Is_Asked()
    {
        foreach (var username in new[] { "delta", "alpha", "echo", "charlie", "bravo" })
        {
            await CreateMemberAsync(username);
        }

        (PagedModel<ExternalMemberIdentity> fromTheSecond, PagedModel<ExternalMemberIdentity> pastTheEnd) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetPagedAsync(1, 3, CancellationToken.None),
            await repository.GetPagedAsync(5, 3, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(fromTheSecond.Total, Is.EqualTo(5));
            Assert.That(fromTheSecond.Items.Select(member => member.UserName), Is.EqualTo(new[] { "bravo", "charlie", "delta" }), "a skip need not be a multiple of the take");
            Assert.That(pastTheEnd.Total, Is.EqualTo(5));
            Assert.That(pastTheEnd.Items, Is.Empty);
        });
    }

    [Test]
    public async Task GetPagedAsync_Pages_Through_Members_With_The_Same_Username_Without_A_Repeat_Or_A_Gap()
    {
        var created = new List<ExternalMemberIdentity>();
        for (var index = 0; index < 5; index++)
        {
            created.Add(await CreateMemberAsync("twin", $"twin{index}@example.com"));
        }

        var paged = new List<int>();
        for (var skip = 0; skip < 5; skip += 2)
        {
            PagedModel<ExternalMemberIdentity> page = await WithRepositoryAsync(repository => repository.GetPagedAsync(skip, 2, CancellationToken.None));
            paged.AddRange(page.Items.Select(member => member.Id));
        }

        Assert.That(paged, Is.EqualTo(created.Select(member => member.Id).Order()), "equal usernames are ordered by id");
    }

    [Test]
    public async Task UpdateAsync_Writes_Every_Value_Of_The_Member_With_That_Key_And_Leaves_The_Others()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberIdentity jane = await CreateMemberAsync("jane");
        var changed = new ExternalMemberIdentity
        {
            Key = hefty.Key,
            Email = "changed@example.com",
            UserName = "changed",
            Name = "Changed",
            IsApproved = false,
            IsLockedOut = true,
            LastLoginDate = _loggedIn,
            LastLockoutDate = _lockedOut,
            CreateDate = _created,
            UpdateDate = _updated,
            SecurityStamp = "changed-stamp",
            ProfileData = "{\"changed\":true}",
        };

        await WithRepositoryAsync(repository => repository.UpdateAsync(changed, CancellationToken.None));

        ExternalMemberDto row = await ReadRowAsync(hefty.Key);
        ExternalMemberDto other = await ReadRowAsync(jane.Key);
        Assert.Multiple(() =>
        {
            Assert.That(row.Id, Is.EqualTo(hefty.Id), "the member is found by its key; the identity carried no id");
            Assert.That(row.Email, Is.EqualTo("changed@example.com"));
            Assert.That(row.UserName, Is.EqualTo("changed"));
            Assert.That(row.Name, Is.EqualTo("Changed"));
            Assert.That(row.IsApproved, Is.False);
            Assert.That(row.IsLockedOut, Is.True);
            Assert.That(row.LastLoginDate, Is.EqualTo(_loggedIn));
            Assert.That(row.LastLockoutDate, Is.EqualTo(_lockedOut));
            Assert.That(row.CreateDate, Is.EqualTo(_created));
            Assert.That(row.UpdateDate, Is.EqualTo(_updated));
            Assert.That(row.SecurityStamp, Is.EqualTo("changed-stamp"));
            Assert.That(row.ProfileData, Is.EqualTo("{\"changed\":true}"));
            Assert.That(other.UserName, Is.EqualTo("jane"));
            Assert.That(other.Email, Is.EqualTo("jane@example.com"));
        });
    }

    [Test]
    public async Task Updates_Of_A_Key_No_Member_Has_Write_Nothing()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberDto before = await ReadRowAsync(hefty.Key);
        var unknown = new ExternalMemberIdentity { Email = "changed@example.com", UserName = "changed", LastLoginDate = _loggedIn, SecurityStamp = "changed", UpdateDate = _updated };

        await WithRepositoryAsync(async repository =>
        {
            await repository.UpdateAsync(unknown, CancellationToken.None);
            await repository.UpdateLoginPropertiesAsync(unknown, CancellationToken.None);
        });

        ExternalMemberDto row = await ReadRowAsync(hefty.Key);
        Assert.Multiple(async () =>
        {
            Assert.That(row.UserName, Is.EqualTo("hefty"));
            Assert.That(row.LastLoginDate, Is.EqualTo(before.LastLoginDate));
            Assert.That(row.SecurityStamp, Is.EqualTo(before.SecurityStamp));
            Assert.That(row.UpdateDate, Is.EqualTo(before.UpdateDate));
            Assert.That(await ExecuteAsync(db => db.ExternalMembers.CountAsync()), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task UpdateLoginPropertiesAsync_Writes_The_Login_Date_And_The_Security_Stamp_Only()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberDto before = await ReadRowAsync(hefty.Key);
        var login = new ExternalMemberIdentity
        {
            Key = hefty.Key,
            Email = "ignored@example.com",
            UserName = "ignored",
            Name = "Ignored",
            IsApproved = false,
            IsLockedOut = true,
            LastLoginDate = _loggedIn,
            LastLockoutDate = _lockedOut,
            CreateDate = _lockedOut,
            UpdateDate = _lockedOut,
            SecurityStamp = "login-stamp",
            ProfileData = "ignored",
        };

        await WithRepositoryAsync(repository => repository.UpdateLoginPropertiesAsync(login, CancellationToken.None));

        ExternalMemberDto row = await ReadRowAsync(hefty.Key);
        Assert.Multiple(() =>
        {
            Assert.That(row.LastLoginDate, Is.EqualTo(_loggedIn));
            Assert.That(row.SecurityStamp, Is.EqualTo("login-stamp"));
            Assert.That(row.UpdateDate, Is.EqualTo(before.UpdateDate), "a login is not a member update");
            Assert.That(row.CreateDate, Is.EqualTo(before.CreateDate));
            Assert.That(row.Email, Is.EqualTo(before.Email));
            Assert.That(row.UserName, Is.EqualTo(before.UserName));
            Assert.That(row.Name, Is.EqualTo(before.Name));
            Assert.That(row.IsApproved, Is.EqualTo(before.IsApproved));
            Assert.That(row.IsLockedOut, Is.EqualTo(before.IsLockedOut));
            Assert.That(row.LastLockoutDate, Is.EqualTo(before.LastLockoutDate));
            Assert.That(row.ProfileData, Is.EqualTo(before.ProfileData));
        });
    }

    [Test]
    public async Task DeleteAsync_Removes_The_Member_And_Its_Roles_And_Leaves_The_Others()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberIdentity jane = await CreateMemberAsync("jane");
        await WithRepositoryAsync(async repository =>
        {
            await repository.AssignRolesAsync(hefty.Key, [editors.Key], CancellationToken.None);
            await repository.AssignRolesAsync(jane.Key, [editors.Key], CancellationToken.None);
        });

        await WithRepositoryAsync(repository => repository.DeleteAsync(hefty.Key, CancellationToken.None));

        (ExternalMemberIdentity? deleted, ExternalMemberIdentity? kept) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByKeyAsync(hefty.Key, CancellationToken.None),
            await repository.GetByKeyAsync(jane.Key, CancellationToken.None)));
        Assert.Multiple(async () =>
        {
            Assert.That(deleted, Is.Null);
            Assert.That(kept, Is.Not.Null);
            Assert.That(await ReadLinkedGroupIdsAsync(hefty.Id), Is.Empty);
            Assert.That(await ReadLinkedGroupIdsAsync(jane.Id), Is.EqualTo(new[] { editors.Id }));
        });
    }

    [Test]
    public async Task DeleteAsync_Of_A_Key_No_Member_Has_Does_Nothing()
    {
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");

        await WithRepositoryAsync(repository => repository.DeleteAsync(Guid.NewGuid(), CancellationToken.None));

        ExternalMemberIdentity? kept = await WithRepositoryAsync(repository => repository.GetByKeyAsync(hefty.Key, CancellationToken.None));
        Assert.That(kept, Is.Not.Null);
    }

    [Test]
    public async Task GetRolesAsync_Returns_The_Names_Of_The_Groups_The_Member_Is_In()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        await CreateGroupAsync("Readers");
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberIdentity jane = await CreateMemberAsync("jane");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync(hefty.Key, [editors.Key, authors.Key], CancellationToken.None));

        (IEnumerable<string> roles, IEnumerable<string> withoutRoles, IEnumerable<string> ofAnUnknownMember) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetRolesAsync(hefty.Key, CancellationToken.None),
            await repository.GetRolesAsync(jane.Key, CancellationToken.None),
            await repository.GetRolesAsync(Guid.NewGuid(), CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(roles, Is.EqualTo(new[] { "Editors", "Authors" }), "in the order the groups were created");
            Assert.That(withoutRoles, Is.Empty);
            Assert.That(ofAnUnknownMember, Is.Empty);
        });
    }

    [Test]
    public async Task AssignRolesAsync_Adds_Only_The_Roles_The_Member_Does_Not_Have()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");

        await WithRepositoryAsync(repository => repository.AssignRolesAsync(hefty.Key, [editors.Key], CancellationToken.None));
        await WithRepositoryAsync(repository => repository.AssignRolesAsync(hefty.Key, [editors.Key, authors.Key, authors.Key], CancellationToken.None));

        Assert.That(await ReadLinkedGroupIdsAsync(hefty.Id), Is.EqualTo(new[] { editors.Id, authors.Id }));
    }

    [Test]
    public async Task AssignRolesAsync_Ignores_A_Member_Key_Or_A_Group_Key_That_Does_Not_Exist()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");

        await WithRepositoryAsync(async repository =>
        {
            await repository.AssignRolesAsync(Guid.NewGuid(), [editors.Key], CancellationToken.None);
            await repository.AssignRolesAsync(hefty.Key, [Guid.NewGuid(), Constants.DataTypes.Guids.TextstringGuid, editors.Key], CancellationToken.None);
        });

        Assert.That(await ReadLinkedGroupIdsAsync(hefty.Id), Is.EqualTo(new[] { editors.Id }), "a key that names no member group, a node of another type included, adds nothing");
    }

    [Test]
    public async Task RemoveRolesAsync_Removes_The_Named_Roles_From_That_Member_Only()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");
        ExternalMemberIdentity jane = await CreateMemberAsync("jane");
        await WithRepositoryAsync(async repository =>
        {
            await repository.AssignRolesAsync(hefty.Key, [editors.Key, authors.Key], CancellationToken.None);
            await repository.AssignRolesAsync(jane.Key, [editors.Key], CancellationToken.None);
        });

        await WithRepositoryAsync(async repository =>
        {
            await repository.RemoveRolesAsync(hefty.Key, [editors.Key, Guid.NewGuid()], CancellationToken.None);
            await repository.RemoveRolesAsync(Guid.NewGuid(), [editors.Key], CancellationToken.None);
        });

        Assert.Multiple(async () =>
        {
            Assert.That(await ReadLinkedGroupIdsAsync(hefty.Id), Is.EqualTo(new[] { authors.Id }));
            Assert.That(await ReadLinkedGroupIdsAsync(jane.Id), Is.EqualTo(new[] { editors.Id }));
        });
    }

    [Test]
    public async Task Roles_Removed_And_Assigned_Again_In_One_Scope_Do_Not_Collide_With_Tracked_Rows()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        ExternalMemberIdentity hefty = await CreateMemberAsync("hefty");

        await WithRepositoryAsync(async repository =>
        {
            await repository.AssignRolesAsync(hefty.Key, [editors.Key], CancellationToken.None);
            await repository.RemoveRolesAsync(hefty.Key, [editors.Key], CancellationToken.None);
            await repository.AssignRolesAsync(hefty.Key, [editors.Key], CancellationToken.None);
        });

        Assert.That(await ReadLinkedGroupIdsAsync(hefty.Id), Is.EqualTo(new[] { editors.Id }));
    }

    private async Task<ExternalMemberIdentity> CreateMemberAsync(string username, string? email = null)
    {
        var member = new ExternalMemberIdentity
        {
            Email = email ?? $"{username}@example.com",
            UserName = username,
            Name = username,
            CreateDate = _created,
            UpdateDate = _created,
        };
        await WithRepositoryAsync(repository => repository.CreateAsync(member, CancellationToken.None));
        return member;
    }

    private async Task<IMemberGroup> CreateGroupAsync(string name)
    {
        var group = new MemberGroup { Name = name, CreatorId = CreatorUserId };
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        await MemberGroupRepository.SaveAsync(group, CancellationToken.None);
        scope.Complete();
        return group;
    }

    private Task<ExternalMemberDto> ReadRowAsync(Guid key) =>
        ExecuteAsync(db => db.ExternalMembers.SingleAsync(member => member.Key == key));

    private Task<List<int>> ReadLinkedGroupIdsAsync(int memberId) =>
        ExecuteAsync(db => db.ExternalMember2MemberGroups
            .Where(link => link.ExternalMemberId == memberId)
            .Select(link => link.MemberGroupId)
            .OrderBy(groupId => groupId)
            .ToListAsync());

    private Task WithRepositoryAsync(Func<IExternalMemberRepository, Task> action) =>
        WithRepositoryAsync(async repository =>
        {
            await action(repository);
            return true;
        });

    private async Task<T> WithRepositoryAsync<T>(Func<IExternalMemberRepository, Task<T>> action)
    {
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await action(Repository);
        scope.Complete();
        return result;
    }

    private async Task<T> ExecuteAsync<T>(Func<UmbracoDbContext, Task<T>> action)
    {
        IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor = GetRequiredService<IEFCoreScopeAccessor<UmbracoDbContext>>();
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await scopeAccessor.AmbientScope!.ExecuteWithContextAsync(action);
        scope.Complete();
        return result;
    }
}
