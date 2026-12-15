using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
///     Tests covering the MemberGroupService
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MemberGroupServiceTests : UmbracoIntegrationTest
{
    private IMemberGroupService MemberGroupService => GetRequiredService<IMemberGroupService>();

    private IExternalMemberService ExternalMemberService => GetRequiredService<IExternalMemberService>();

    private IUserGroupService UserGroupService => GetRequiredService<IUserGroupService>();

    [Test]
    public async Task Can_Create_MemberGroup()
    {
        var memberGroup = new MemberGroup
        {
            Name = "TestGroup",
        };
        await MemberGroupService.CreateAsync(memberGroup, CancellationToken.None);

        var fetchedGroup = await MemberGroupService.GetAsync(memberGroup.Key, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsNotNull(fetchedGroup);
            Assert.AreEqual(fetchedGroup, memberGroup);
        });
    }

    [Test]
    public async Task Get_By_Names_Returns_The_Group_Each_Name_Resolves_To_On_Its_Own()
    {
        var editors = new MemberGroup { Name = "Editors" };
        var authors = new MemberGroup { Name = "Authors" };
        await MemberGroupService.CreateAsync(editors, CancellationToken.None);
        await MemberGroupService.CreateAsync(authors, CancellationToken.None);
        await MemberGroupService.CreateAsync(new MemberGroup { Name = "Others" }, CancellationToken.None);

        // The service refuses a duplicate name, so the later group with the same name is written by the repository.
        using (ICoreScope scope = GetRequiredService<ICoreScopeProvider>().CreateCoreScope())
        {
            await GetRequiredService<IMemberGroupRepository>().SaveAsync(new MemberGroup { Name = "EDITORS", CreatorId = -1 }, CancellationToken.None);
            scope.Complete();
        }

        IEnumerable<IMemberGroup> groups = await MemberGroupService.GetByNamesAsync(["editors", "AUTHORS", "Missing"], CancellationToken.None);
        IMemberGroup? editorsAlone = await MemberGroupService.GetByNameAsync("editors", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(groups.Select(group => group.Key), Is.EquivalentTo(new[] { editors.Key, authors.Key }));
            Assert.That(editorsAlone!.Key, Is.EqualTo(editors.Key));
        });
    }

    [Test]
    public async Task Can_Create_MemberGroup_With_Key()
    {
        Guid key = Guid.NewGuid();
        var memberGroup = new MemberGroup
        {
            Name = "TestGroup",
            Key = key,
        };
        await MemberGroupService.CreateAsync(memberGroup, CancellationToken.None);

        var fetchedGroup = await MemberGroupService.GetAsync(memberGroup.Key, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsNotNull(fetchedGroup);
            Assert.AreEqual(key, fetchedGroup.Key);
            Assert.AreEqual(fetchedGroup, memberGroup);
        });
    }

    [Test]
    public async Task Can_Update_MemberGroup()
    {
        const string updatedName = "UpdatedName";
        var memberGroup = new MemberGroup
        {
            Name = "TestGroup",
        };
        await MemberGroupService.CreateAsync(memberGroup, CancellationToken.None);

        memberGroup.Name = updatedName;
        await MemberGroupService.UpdateAsync(memberGroup, CancellationToken.None);

        var fetchedGroup = await MemberGroupService.GetAsync(memberGroup.Key, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsNotNull(fetchedGroup);
            Assert.AreEqual(fetchedGroup.Name, updatedName);
            Assert.AreEqual(fetchedGroup, memberGroup);
        });
    }

    [Test]
    public async Task Can_Delete_MemberGroup()
    {
        var memberGroup = new MemberGroup
        {
            Name = "TestGroup",
        };
        await MemberGroupService.CreateAsync(memberGroup, CancellationToken.None);

        var fetchedGroup = await MemberGroupService.GetAsync(memberGroup.Key, CancellationToken.None);

        Assert.IsNotNull(fetchedGroup);

        await MemberGroupService.DeleteAsync(memberGroup.Key, CancellationToken.None);

        // re-get
        fetchedGroup = await MemberGroupService.GetAsync(memberGroup.Key, CancellationToken.None);

        Assert.IsNull(fetchedGroup);
    }

    [Test]
    public async Task Cannot_Create_MemberGroup_With_Duplicate_Name()
    {
        const string name = "TestGroup";
        var memberGroupOne = new MemberGroup
        {
            Name = name,
        };
        var memberGroupTwo = new MemberGroup
        {
            Name = name,
        };
        var attemptOne = await MemberGroupService.CreateAsync(memberGroupOne, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(attemptOne.Success);
            Assert.AreEqual(MemberGroupOperationStatus.Success, attemptOne.Status);
        });

        var attemptTwo = await MemberGroupService.CreateAsync(memberGroupTwo, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(attemptTwo.Success);
            Assert.AreEqual(MemberGroupOperationStatus.DuplicateName, attemptTwo.Status);
        });
    }

    [Test]
    public async Task Can_Get_MemberGroups_By_Keys()
    {
        var groupOne = new MemberGroup { Name = "GroupOne" };
        var groupTwo = new MemberGroup { Name = "GroupTwo" };
        var groupThree = new MemberGroup { Name = "GroupThree" };
        await MemberGroupService.CreateAsync(groupOne, CancellationToken.None);
        await MemberGroupService.CreateAsync(groupTwo, CancellationToken.None);
        await MemberGroupService.CreateAsync(groupThree, CancellationToken.None);

        IMemberGroup[] result = (await MemberGroupService.GetAsync([groupOne.Key, groupThree.Key], CancellationToken.None)).ToArray();

        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, result.Length);
            Assert.IsTrue(result.Any(x => x.Key == groupOne.Key));
            Assert.IsTrue(result.Any(x => x.Key == groupThree.Key));
            Assert.IsFalse(result.Any(x => x.Key == groupTwo.Key));
        });
    }

    [Test]
    public async Task Cannot_Update_MemberGroup_With_Duplicate_Name()
    {
        const string name = "TestGroup";
        var memberGroupOne = new MemberGroup
        {
            Name = name,
        };
        var memberGroupTwo = new MemberGroup
        {
            Name = "TestGroupTwo",
        };
        var attemptOne = await MemberGroupService.CreateAsync(memberGroupOne, CancellationToken.None);
        var attemptTwo = await MemberGroupService.CreateAsync(memberGroupTwo, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(attemptOne.Success);
            Assert.AreEqual(MemberGroupOperationStatus.Success, attemptOne.Status);
            Assert.IsTrue(attemptTwo.Success);
            Assert.AreEqual(MemberGroupOperationStatus.Success, attemptTwo.Status);
        });

        // Update to already existing name.
        memberGroupTwo.Name = name;
        var updateAttempt = await MemberGroupService.UpdateAsync(memberGroupTwo, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(updateAttempt.Success);
            Assert.AreEqual(MemberGroupOperationStatus.DuplicateName, updateAttempt.Status);
        });
    }

    [Test]
    public async Task Can_Delete_MemberGroup_Assigned_To_External_Member()
    {
        var memberGroup = new MemberGroup
        {
            Name = "TestGroup",
        };
        await MemberGroupService.CreateAsync(memberGroup, CancellationToken.None);

        var createAttempt = await ExternalMemberService.CreateAsync(new ExternalMemberIdentityBuilder()
            .WithEmail("external@example.com")
            .WithUserName("external@example.com")
            .WithName("External Member")
            .Build(), externalLogin: null, CancellationToken.None);
        Assert.IsTrue(createAttempt.Success);
        var assignAttempt = await ExternalMemberService.AssignRolesAsync(createAttempt.Result.Key, ["TestGroup"], CancellationToken.None);
        Assert.IsTrue(assignAttempt.Success);

        var deleteAttempt = await MemberGroupService.DeleteAsync(memberGroup.Key, CancellationToken.None);

        var fetchedGroup = await MemberGroupService.GetAsync(memberGroup.Key, CancellationToken.None);
        var roles = await ExternalMemberService.GetRolesAsync(createAttempt.Result.Key, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(deleteAttempt.Success);
            Assert.IsNull(fetchedGroup);
            Assert.IsEmpty(roles);
        });
    }

    [Test]
    public async Task Deleting_MemberGroup_Keeps_Permissions_Of_User_Group_With_Same_Id()
    {
        // A member group is a node and a user group is not, so nothing stops a member group's node id from
        // equalling a user group's id. The ids are forced to collide here to prove one delete leaves the other alone.
        IUserGroup userGroup = (await UserGroupService.GetAsync(Constants.Security.AdminGroupAlias))!;
        var memberGroupKey = Guid.NewGuid();
        int permissionsBefore;
        int granularPermissionsBefore;

        using (IScope scope = ScopeProvider.CreateScope())
        {
            var quotedNodeTable = scope.SqlContext.SqlSyntax.GetQuotedTableName(NodeDto.TableName);
            var supportsIdentityInsert = scope.SqlContext.SqlSyntax.SupportsIdentityInsert();
            if (supportsIdentityInsert)
            {
                scope.Database.Execute($"SET IDENTITY_INSERT {quotedNodeTable} ON");
            }

            scope.Database.Insert(
                NodeDto.TableName,
                NodeDto.PrimaryKeyColumnName,
                false,
                new NodeDto
                {
                    NodeId = userGroup.Id,
                    UniqueId = memberGroupKey,
                    ParentId = Constants.System.Root,
                    Level = 0,
                    Path = $"{Constants.System.RootString},{userGroup.Id}",
                    SortOrder = 0,
                    Trashed = false,
                    Text = "Same Id Group",
                    NodeObjectType = Constants.ObjectTypes.MemberGroup,
                    CreateDate = DateTime.UtcNow,
                });

            if (supportsIdentityInsert)
            {
                scope.Database.Execute($"SET IDENTITY_INSERT {quotedNodeTable} OFF");
            }

            scope.Database.Insert(new UserGroup2GranularPermissionDto
            {
                UserGroupKey = userGroup.Key,
                UniqueId = null,
                Permission = "Umb.Document.Read",
                Context = "Document",
            });

            permissionsBefore = CountPermissions(scope, UserGroup2PermissionDto.TableName, userGroup.Key);
            granularPermissionsBefore = CountPermissions(scope, UserGroup2GranularPermissionDto.TableName, userGroup.Key);
            scope.Complete();
        }

        var deleteAttempt = await MemberGroupService.DeleteAsync(memberGroupKey, CancellationToken.None);

        int permissionsAfter;
        int granularPermissionsAfter;
        using (IScope scope = ScopeProvider.CreateScope())
        {
            permissionsAfter = CountPermissions(scope, UserGroup2PermissionDto.TableName, userGroup.Key);
            granularPermissionsAfter = CountPermissions(scope, UserGroup2GranularPermissionDto.TableName, userGroup.Key);
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.IsTrue(deleteAttempt.Success);
            Assert.Greater(permissionsBefore, 0);
            Assert.Greater(granularPermissionsBefore, 0);
            Assert.AreEqual(permissionsBefore, permissionsAfter);
            Assert.AreEqual(granularPermissionsBefore, granularPermissionsAfter);
        });
    }

    private static int CountPermissions(IScope scope, string tableName, Guid userGroupKey)
    {
        var quotedTable = scope.SqlContext.SqlSyntax.GetQuotedTableName(tableName);
        var quotedColumn = scope.SqlContext.SqlSyntax.GetQuotedColumnName("userGroupKey");
        return scope.Database.ExecuteScalar<int>($"SELECT COUNT(*) FROM {quotedTable} WHERE {quotedColumn} = @0", userGroupKey);
    }
}
