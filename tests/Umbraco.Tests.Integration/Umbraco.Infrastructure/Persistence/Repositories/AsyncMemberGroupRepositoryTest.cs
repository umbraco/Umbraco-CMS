using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AsyncMemberGroupRepositoryTest : UmbracoIntegrationTest
{
    private const int CreatorUserId = -1;

    private readonly Mock<ILogger<AsyncMemberGroupRepository>> _logger = new();

    private IMemberType? _memberType;

    [SetUp]
    public void ForgetMemberType() => _memberType = null;

    private IAsyncMemberGroupRepository Repository => GetRequiredService<IAsyncMemberGroupRepository>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    private IExternalMemberService ExternalMemberService => GetRequiredService<IExternalMemberService>();

    private IRelationService RelationService => GetRequiredService<IRelationService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.Services.AddUnique<ILogger<AsyncMemberGroupRepository>>(_ => _logger.Object);

    [Test]
    public async Task Save_Of_A_New_Group_Writes_A_Root_Level_Node_Of_The_Member_Group_Type()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");

        NodeDto node = await ExecuteAsync(db => db.Nodes.SingleAsync(candidate => candidate.UniqueId == group.Key));

        Assert.Multiple(() =>
        {
            Assert.That(group.HasIdentity, Is.True);
            Assert.That(node.NodeId, Is.EqualTo(group.Id));
            Assert.That(node.NodeObjectType, Is.EqualTo(Constants.ObjectTypes.MemberGroup));
            Assert.That(node.ParentId, Is.EqualTo(Constants.System.Root));
            Assert.That(node.Path, Is.EqualTo($"{Constants.System.RootString},{group.Id}"));
            Assert.That(node.Level, Is.Zero);
            Assert.That(node.SortOrder, Is.Zero);
            Assert.That(node.Trashed, Is.False);
            Assert.That(node.Text, Is.EqualTo("Editors"));
            Assert.That(node.UserId, Is.EqualTo(CreatorUserId));
            Assert.That(node.CreateDate, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task Save_Of_A_New_Group_Without_A_Creator_Stores_No_Creator()
    {
        var group = new MemberGroup { Name = "Editors" };

        await WithRepositoryAsync(repository => repository.SaveAsync(group, CancellationToken.None));

        NodeDto node = await ExecuteAsync(db => db.Nodes.SingleAsync(candidate => candidate.NodeId == group.Id));
        Assert.That(node.UserId, Is.Null);
    }

    [Test]
    public async Task Save_Of_An_Existing_Group_Writes_The_Name_And_The_Creator()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        group.Name = "Authors";
        group.CreatorId = 0;

        await WithRepositoryAsync(repository => repository.SaveAsync(group, CancellationToken.None));

        NodeDto node = await ExecuteAsync(db => db.Nodes.SingleAsync(candidate => candidate.NodeId == group.Id));
        IMemberGroup? fetched = await WithRepositoryAsync(repository => repository.GetAsync(group.Key, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(node.Text, Is.EqualTo("Authors"));
            Assert.That(node.UserId, Is.Null);
            Assert.That(fetched!.Name, Is.EqualTo("Authors"));
            Assert.That(fetched.CreatorId, Is.Zero);
        });
    }

    [Test]
    public async Task A_Group_Read_And_Saved_Again_Keeps_Its_Creator()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");

        IMemberGroup fetched = (await WithRepositoryAsync(repository => repository.GetAsync(group.Key, CancellationToken.None)))!;
        fetched.Name = "Authors";
        await WithRepositoryAsync(repository => repository.SaveAsync(fetched, CancellationToken.None));

        NodeDto node = await ExecuteAsync(db => db.Nodes.SingleAsync(candidate => candidate.NodeId == group.Id));

        Assert.Multiple(() =>
        {
            Assert.That(fetched.CreatorId, Is.EqualTo(CreatorUserId));
            Assert.That(node.Text, Is.EqualTo("Authors"));
            Assert.That(node.UserId, Is.EqualTo(CreatorUserId), "saving a group that was read must not clear its creator");
        });
    }

    [Test]
    public async Task Reads_By_Key_Find_The_Groups()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");

        (IMemberGroup? byKey, IEnumerable<IMemberGroup> many, IEnumerable<IMemberGroup> all, bool exists, bool missing) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetAsync(editors.Key, CancellationToken.None),
            await repository.GetManyAsync([editors.Key, authors.Key], CancellationToken.None),
            await repository.GetAllAsync(CancellationToken.None),
            await repository.ExistsAsync(authors.Key, CancellationToken.None),
            await repository.ExistsAsync(Guid.NewGuid(), CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byKey!.Name, Is.EqualTo("Editors"));
            Assert.That(byKey.CreateDate.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(many.Select(group => group.Name), Is.EquivalentTo(new[] { "Editors", "Authors" }));
            Assert.That(all.Select(group => group.Key), Is.EquivalentTo(new[] { editors.Key, authors.Key }));
            Assert.That(exists, Is.True);
            Assert.That(missing, Is.False);
        });
    }

    [Test]
    public async Task GetByNameAsync_Finds_The_Group_With_That_Name()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");

        (IMemberGroup? found, IMemberGroup? otherCase, IMemberGroup? notFound) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByNameAsync("Editors", CancellationToken.None),
            await repository.GetByNameAsync("EDITORS", CancellationToken.None),
            await repository.GetByNameAsync("Nobody", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(found!.Key, Is.EqualTo(editors.Key));
            Assert.That(otherCase!.Key, Is.EqualTo(editors.Key), "the name matches whatever its case");
            Assert.That(notFound, Is.Null);
        });
    }

    [Test]
    public async Task GetMemberGroupsForMemberAsync_Finds_The_Groups_By_Member_Key_And_By_Username()
    {
        await CreateGroupAsync("Editors");
        await CreateGroupAsync("Authors");
        await CreateGroupAsync("Readers");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors", "Authors"], CancellationToken.None));

        (IEnumerable<IMemberGroup> byKey, IEnumerable<IMemberGroup> byUsername, IEnumerable<IMemberGroup> unknownKey, IEnumerable<IMemberGroup> unknownUsername) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetMemberGroupsForMemberAsync(member.Key, CancellationToken.None),
            await repository.GetMemberGroupsForMemberAsync("mapped", CancellationToken.None),
            await repository.GetMemberGroupsForMemberAsync(Guid.NewGuid(), CancellationToken.None),
            await repository.GetMemberGroupsForMemberAsync("nobody", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byKey.Select(group => group.Name), Is.EquivalentTo(new[] { "Editors", "Authors" }));
            Assert.That(byUsername.Select(group => group.Name), Is.EquivalentTo(new[] { "Editors", "Authors" }));
            Assert.That(unknownKey, Is.Empty);
            Assert.That(unknownUsername, Is.Empty);
        });
    }

    [Test]
    public async Task AssignRolesAsync_Adds_Only_The_Links_That_Are_Missing_And_Collapses_Duplicate_Keys()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        IMember member = await CreateMemberAsync("mapped");

        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None));
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key, member.Key], ["Editors", "Authors"], CancellationToken.None));

        List<int> groupIds = await ReadLinkedGroupIdsAsync(member.Id);
        Assert.That(groupIds, Is.EquivalentTo(new[] { editors.Id, authors.Id }));
    }

    [Test]
    public async Task AssignRolesAsync_Matches_Role_Names_Case_Insensitively()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");

        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["EDITORS"], CancellationToken.None));
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["editors"], CancellationToken.None));

        List<int> groupIds = await ReadLinkedGroupIdsAsync(member.Id);
        Assert.That(groupIds, Is.EqualTo(new[] { editors.Id }));
    }

    [Test]
    public async Task ReplaceRolesAsync_Removes_Every_Existing_Link_Before_Assigning()
    {
        await CreateGroupAsync("Editors");
        await CreateGroupAsync("Authors");
        IMemberGroup readers = await CreateGroupAsync("Readers");
        IMember member = await CreateMemberAsync("mapped");
        IMember other = await CreateMemberAsync("other");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key, other.Key], ["Editors", "Authors"], CancellationToken.None));

        await WithRepositoryAsync(repository => repository.ReplaceRolesAsync([member.Key], ["Readers"], CancellationToken.None));

        Assert.Multiple(async () =>
        {
            Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.EqualTo(new[] { readers.Id }));
            Assert.That(await ReadLinkedGroupIdsAsync(other.Id), Has.Count.EqualTo(2), "the other member keeps its roles");
        });
    }

    [Test]
    public async Task DissociateRolesAsync_Removes_The_Named_Links_And_Ignores_Unknown_Names_And_Keys()
    {
        await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors", "Authors"], CancellationToken.None));

        await WithRepositoryAsync(repository => repository.DissociateRolesAsync([member.Key, Guid.NewGuid()], ["editors", "Nobody"], CancellationToken.None));

        List<int> groupIds = await ReadLinkedGroupIdsAsync(member.Id);
        Assert.That(groupIds, Is.EqualTo(new[] { authors.Id }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Assign_And_Replace_Throw_For_A_Role_No_Group_Has_And_Write_Nothing(bool replace)
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        await CreateGroupAsync("Authors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None));

        InvalidOperationException exception = await CompleteScopeAndCatchAsync(repository => replace
            ? repository.ReplaceRolesAsync([member.Key], ["Authors", "Nobody"], CancellationToken.None)
            : repository.AssignRolesAsync([member.Key], ["Authors", "Nobody"], CancellationToken.None));

        Assert.Multiple(async () =>
        {
            Assert.That(exception.Message, Does.Contain("Nobody"));
            Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.EqualTo(new[] { editors.Id }), "the member's links are untouched when a role is unknown, even though the scope completed");
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Assign_And_Replace_Skip_A_Key_No_Member_Has_And_Write_For_The_Members_That_Exist(bool replace)
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None));
        Guid unknownKey = Guid.NewGuid();

        await WithRepositoryAsync(repository => replace
            ? repository.ReplaceRolesAsync([unknownKey, member.Key], ["Authors"], CancellationToken.None)
            : repository.AssignRolesAsync([unknownKey, member.Key], ["Authors"], CancellationToken.None));

        int[] expected = replace ? new[] { authors.Id } : new[] { editors.Id, authors.Id };
        Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.EqualTo(expected), "a key no member has must not stop the roles being written for the members that exist");
        _logger.Verify(
            logger => logger.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(unknownKey.ToString())),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once,
            "the skipped key is logged");
    }

    [Test]
    public async Task Non_Ascii_Role_Names_Resolve_By_Their_Exact_Spelling()
    {
        IMemberGroup economy = await CreateGroupAsync("Økonomi");
        IMember member = await CreateMemberAsync("mapped");

        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Økonomi"], CancellationToken.None));
        (IMemberGroup? byName, IEnumerable<IMemberGroup> byNames) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByNameAsync("Økonomi", CancellationToken.None),
            await repository.GetByNamesAsync(["Økonomi"], CancellationToken.None)));

        Assert.Multiple(async () =>
        {
            Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.EqualTo(new[] { economy.Id }));
            Assert.That(byName!.Key, Is.EqualTo(economy.Key));
            Assert.That(byNames.Select(group => group.Key), Is.EqualTo(new[] { economy.Key }));
        });
    }

    [Test]
    public async Task Duplicate_Role_Names_In_One_Call_Produce_One_Link()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");

        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors", "EDITORS", "editors"], CancellationToken.None));

        Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.EqualTo(new[] { editors.Id }));
    }

    [Test]
    public async Task ReplaceRolesAsync_With_No_Roles_Leaves_The_Members_With_None()
    {
        await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None));

        await WithRepositoryAsync(repository => repository.ReplaceRolesAsync([member.Key], [], CancellationToken.None));

        Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.Empty);
    }

    [Test]
    public async Task Role_Calls_With_No_Members_Do_Nothing()
    {
        await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None));

        await WithRepositoryAsync(async repository =>
        {
            await repository.AssignRolesAsync([], ["Editors"], CancellationToken.None);
            await repository.ReplaceRolesAsync([], ["Editors"], CancellationToken.None);
            await repository.DissociateRolesAsync([], ["Editors"], CancellationToken.None);
        });

        Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Reads_By_Key_Ignore_Nodes_Of_Other_Object_Types()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");

        (IMemberGroup? byMemberKey, bool memberExists, IEnumerable<IMemberGroup> all) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetAsync(member.Key, CancellationToken.None),
            await repository.ExistsAsync(member.Key, CancellationToken.None),
            await repository.GetAllAsync(CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byMemberKey, Is.Null);
            Assert.That(memberExists, Is.False);
            Assert.That(all.Select(group => group.Key), Is.EqualTo(new[] { editors.Key }));
        });
    }

    [Test]
    public async Task GetByNamesAsync_Returns_The_Groups_That_Exist_And_Leaves_Unknown_Names_Out()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        await CreateGroupAsync("Readers");

        IEnumerable<IMemberGroup> found = await WithRepositoryAsync(repository =>
            repository.GetByNamesAsync(["editors", "Authors", "Nobody"], CancellationToken.None));

        Assert.That(found.Select(group => group.Key), Is.EquivalentTo(new[] { editors.Key, authors.Key }));
    }

    [Test]
    public async Task Delete_Removes_The_Node_And_Its_Links_Relations_And_Notifications()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        IMemberGroup other = await CreateGroupAsync("Authors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors", "Authors"], CancellationToken.None));
        ExternalMemberIdentity external = (await ExternalMemberService.CreateAsync(new ExternalMemberIdentityBuilder()
            .WithEmail("external@example.com")
            .WithUserName("external")
            .Build(), null, CancellationToken.None)).Result;
        Assert.That((await ExternalMemberService.AssignRolesAsync(external.Key, ["Editors"], CancellationToken.None)).Success, Is.True);
        await RelationService.RelateAsync(group.Id, member.Id, Constants.Conventions.RelationTypes.RelatedDocumentAlias);
        await RelationService.RelateAsync(member.Id, group.Id, Constants.Conventions.RelationTypes.RelatedDocumentAlias);
        await ExecuteAsync(async db =>
        {
            db.User2NodeNotifies.Add(new User2NodeNotifyDto { UserId = CreatorUserId, NodeId = group.Id, Action = "F" });
            return await db.SaveChangesAsync();
        });

        await WithRepositoryAsync(repository => repository.DeleteAsync(group, CancellationToken.None));

        (int nodes, int memberLinks, int externalLinks, int relations, int notifications, int otherLinks) = await ExecuteAsync(async db =>
        (
            await db.Nodes.CountAsync(node => node.NodeId == group.Id),
            await db.Member2MemberGroups.CountAsync(link => link.MemberGroup == group.Id),
            await db.ExternalMember2MemberGroups.CountAsync(link => link.MemberGroupId == group.Id),
            await db.Relations.CountAsync(relation => relation.ParentId == group.Id || relation.ChildId == group.Id),
            await db.User2NodeNotifies.CountAsync(notify => notify.NodeId == group.Id),
            await db.Member2MemberGroups.CountAsync(link => link.MemberGroup == other.Id)));

        Assert.Multiple(() =>
        {
            Assert.That(nodes, Is.Zero);
            Assert.That(memberLinks, Is.Zero);
            Assert.That(externalLinks, Is.Zero);
            Assert.That(relations, Is.Zero);
            Assert.That(notifications, Is.Zero);
            Assert.That(otherLinks, Is.EqualTo(1), "the member's link to the other group survives");
            Assert.That(group.DeleteDate, Is.Not.Null);
        });
    }

    [Test]
    public async Task Links_Removed_And_Added_Again_In_One_Scope_Do_Not_Collide_With_Tracked_Rows()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup authors = await CreateGroupAsync("Authors");
        IMember member = await CreateMemberAsync("mapped");

        await WithRepositoryAsync(async repository =>
        {
            await repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None);
            await repository.ReplaceRolesAsync([member.Key], ["Editors", "Authors"], CancellationToken.None);
            await repository.DissociateRolesAsync([member.Key], ["Authors"], CancellationToken.None);
            await repository.AssignRolesAsync([member.Key], ["Authors"], CancellationToken.None);
        });

        List<int> groupIds = await ReadLinkedGroupIdsAsync(member.Id);
        Assert.That(groupIds, Is.EquivalentTo(new[] { editors.Id, authors.Id }));
    }

    [Test]
    public async Task A_Group_Deleted_And_Saved_Again_In_One_Scope_Does_Not_Collide_With_The_Tracked_Node()
    {
        Guid key = Guid.NewGuid();

        await WithRepositoryAsync(async repository =>
        {
            var first = new MemberGroup { Key = key, Name = "Editors", CreatorId = CreatorUserId };
            await repository.SaveAsync(first, CancellationToken.None);
            await repository.DeleteAsync(first, CancellationToken.None);
            await repository.SaveAsync(new MemberGroup { Key = key, Name = "Authors", CreatorId = CreatorUserId }, CancellationToken.None);
        });

        string? name = await ExecuteAsync(db => db.Nodes.Where(node => node.UniqueId == key).Select(node => node.Text).SingleAsync());
        Assert.That(name, Is.EqualTo("Authors"));
    }

    [Test]
    public async Task A_Name_Several_Groups_Match_Resolves_To_The_First_Created()
    {
        IMemberGroup firstCreated = await CreateGroupAsync("Editors");
        await CreateGroupAsync("editors");
        IMember assigned = await CreateMemberAsync("assigned");
        IMember replaced = await CreateMemberAsync("replaced");

        IMemberGroup? byName = await WithRepositoryAsync(repository => repository.GetByNameAsync("editors", CancellationToken.None));
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([assigned.Key], ["editors"], CancellationToken.None));
        await WithRepositoryAsync(repository => repository.ReplaceRolesAsync([replaced.Key], ["editors"], CancellationToken.None));

        Assert.Multiple(async () =>
        {
            Assert.That(byName!.Key, Is.EqualTo(firstCreated.Key), "the first created group wins, not the one spelled exactly like the name");
            Assert.That(await ReadLinkedGroupIdsAsync(assigned.Id), Is.EqualTo(new[] { firstCreated.Id }));
            Assert.That(await ReadLinkedGroupIdsAsync(replaced.Id), Is.EqualTo(new[] { firstCreated.Id }));
        });
    }

    [Test]
    public async Task DissociateRolesAsync_Removes_The_Links_To_Every_Group_The_Name_Matches()
    {
        await CreateGroupAsync("Editors");
        await CreateGroupAsync("editors");
        IMember member = await CreateMemberAsync("mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["editors"], CancellationToken.None));
        await ExecuteAsync(async db =>
        {
            int newest = await db.Nodes.Where(node => node.Text == "editors").MaxAsync(node => node.NodeId);
            await db.Member2MemberGroups.Where(link => link.Member == member.Id).ExecuteDeleteAsync();
            db.Member2MemberGroups.Add(new Member2MemberGroupDto { Member = member.Id, MemberGroup = newest });
            return await db.SaveChangesAsync();
        });

        await WithRepositoryAsync(repository => repository.DissociateRolesAsync([member.Key], ["Editors"], CancellationToken.None));

        Assert.That(await ReadLinkedGroupIdsAsync(member.Id), Is.Empty, "removing a role removes it from every group the name matches, not only the oldest");
    }

    [Test]
    public async Task GetMemberGroupsForMemberAsync_By_Username_Returns_Each_Group_Once()
    {
        await CreateGroupAsync("Editors");
        IMember first = await CreateMemberAsync("first");
        IMember second = await CreateMemberAsync("second");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([first.Key, second.Key], ["Editors"], CancellationToken.None));
        await ExecuteAsync(async db =>
        {
            await db.Members.Where(member => member.NodeId == first.Id).ExecuteUpdateAsync(setters => setters.SetProperty(member => member.LoginName, "Bob"));
            return await db.Members.Where(member => member.NodeId == second.Id).ExecuteUpdateAsync(setters => setters.SetProperty(member => member.LoginName, "bob"));
        });

        IEnumerable<IMemberGroup> groups = await WithRepositoryAsync(repository => repository.GetMemberGroupsForMemberAsync("bob", CancellationToken.None));

        Assert.That(groups.Select(group => group.Name), Is.EqualTo(new[] { "Editors" }), "two usernames that differ only in case must not return a group twice");
    }

    [Test]
    public async Task Reads_Match_A_Group_Name_Or_Username_Whatever_Its_Case_Where_The_Columns_Are_Case_Sensitive()
    {
        IgnoreWhereAColumnCannotBeMadeCaseSensitive();
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("Mapped");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None));
        await MakeNamesAndUsernamesCaseSensitiveAsync();

        (IMemberGroup? byName, IEnumerable<IMemberGroup> byNames, IEnumerable<IMemberGroup> byUsername) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByNameAsync("eDITORS", CancellationToken.None),
            await repository.GetByNamesAsync(["eDITORS", "nobody"], CancellationToken.None),
            await repository.GetMemberGroupsForMemberAsync("mAPPED", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byName?.Key, Is.EqualTo(editors.Key));
            Assert.That(byNames.Select(group => group.Key), Is.EqualTo(new[] { editors.Key }));
            Assert.That(byUsername.Select(group => group.Key), Is.EqualTo(new[] { editors.Key }));
        });
    }

    [Test]
    public async Task Role_Calls_Match_A_Role_Name_Whatever_Its_Case_Where_The_Column_Is_Case_Sensitive()
    {
        IgnoreWhereAColumnCannotBeMadeCaseSensitive();
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMember assigned = await CreateMemberAsync("assigned");
        IMember replaced = await CreateMemberAsync("replaced");
        IMember dissociated = await CreateMemberAsync("dissociated");
        await WithRepositoryAsync(repository => repository.AssignRolesAsync([dissociated.Key], ["Editors"], CancellationToken.None));
        await MakeNamesAndUsernamesCaseSensitiveAsync();

        await WithRepositoryAsync(repository => repository.DissociateRolesAsync([dissociated.Key], ["eDITORS"], CancellationToken.None));
        List<int> afterDissociating = await ReadLinkedGroupIdsAsync(dissociated.Id);
        Assert.That(afterDissociating, Is.Empty);

        await WithRepositoryAsync(repository => repository.AssignRolesAsync([assigned.Key], ["eDITORS"], CancellationToken.None));
        await WithRepositoryAsync(repository => repository.ReplaceRolesAsync([replaced.Key], ["EDITORS"], CancellationToken.None));

        Assert.Multiple(async () =>
        {
            Assert.That(await ReadLinkedGroupIdsAsync(assigned.Id), Is.EqualTo(new[] { editors.Id }));
            Assert.That(await ReadLinkedGroupIdsAsync(replaced.Id), Is.EqualTo(new[] { editors.Id }));
        });
    }

    [Test]
    public async Task DeleteAsync_Finds_The_Group_By_Its_Key()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        var keyOnly = new MemberGroup { Key = group.Key, Name = "Editors" };

        await WithRepositoryAsync(repository => repository.DeleteAsync(keyOnly, CancellationToken.None));

        Assert.That(await ExecuteAsync(db => db.Nodes.CountAsync(node => node.UniqueId == group.Key)), Is.Zero);
    }

    [Test]
    public async Task SaveAsync_And_DeleteAsync_Touch_Only_The_Member_Group_The_Key_Names()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");
        var mismatched = new MemberGroup { Id = member.Id, Key = group.Key, Name = "Authors" };

        await WithRepositoryAsync(repository => repository.SaveAsync(mismatched, CancellationToken.None));
        string? memberNodeText = await ExecuteAsync(db => db.Nodes.Where(node => node.NodeId == member.Id).Select(node => node.Text).SingleAsync());
        string? groupNodeText = await ExecuteAsync(db => db.Nodes.Where(node => node.UniqueId == group.Key).Select(node => node.Text).SingleAsync());

        await WithRepositoryAsync(repository => repository.DeleteAsync(mismatched, CancellationToken.None));
        bool memberNodeExists = await ExecuteAsync(db => db.Nodes.AnyAsync(node => node.NodeId == member.Id));
        bool groupNodeExists = await ExecuteAsync(db => db.Nodes.AnyAsync(node => node.UniqueId == group.Key));

        Assert.Multiple(() =>
        {
            Assert.That(memberNodeText, Is.EqualTo("mapped"), "a save must not rename a node of another type");
            Assert.That(groupNodeText, Is.EqualTo("Authors"));
            Assert.That(memberNodeExists, Is.True, "a delete must not remove a node of another type");
            Assert.That(groupNodeExists, Is.False);
        });
    }

    [Test]
    public async Task SaveAsync_Of_A_Group_Whose_Row_Is_Gone_Throws()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        await ExecuteAsync(db => db.Nodes.Where(node => node.UniqueId == group.Key).ExecuteDeleteAsync());
        group.Name = "Authors";

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            WithRepositoryAsync(repository => repository.SaveAsync(group, CancellationToken.None)));
    }

    [Test]
    public async Task Role_Calls_Over_More_Keys_Than_The_Parameter_Limit_Are_Batched()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMember member = await CreateMemberAsync("mapped");
        List<Guid> manyKeys = [.. Enumerable.Range(0, Constants.Sql.MaxParameterCount + 500).Select(_ => Guid.NewGuid()), member.Key];

        await WithRepositoryAsync(repository => repository.AssignRolesAsync(manyKeys, ["Editors"], CancellationToken.None));
        List<int> afterAssign = await ReadLinkedGroupIdsAsync(member.Id);
        await WithRepositoryAsync(repository => repository.DissociateRolesAsync(manyKeys, ["Editors"], CancellationToken.None));
        List<int> afterDissociate = await ReadLinkedGroupIdsAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(afterAssign, Is.EqualTo(new[] { editors.Id }), "the keys are resolved in batches, so the member in the last batch is found");
            Assert.That(afterDissociate, Is.Empty);
        });
    }

    [Test]
    public async Task GetByNamesAsync_Over_More_Names_Than_The_Parameter_Limit_Is_Batched()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        List<string> manyNames = [.. Enumerable.Range(0, Constants.Sql.MaxParameterCount + 500).Select(index => $"Group {index}"), "Editors"];

        IEnumerable<IMemberGroup> found = await WithRepositoryAsync(repository => repository.GetByNamesAsync(manyNames, CancellationToken.None));

        Assert.That(found.Select(group => group.Key), Is.EqualTo(new[] { editors.Key }));
    }

    private async Task<IMemberGroup> CreateGroupAsync(string name)
    {
        var group = new MemberGroup { Name = name, CreatorId = CreatorUserId };
        await WithRepositoryAsync(repository => repository.SaveAsync(group, CancellationToken.None));
        return group;
    }

    private async Task<IMember> CreateMemberAsync(string username)
    {
        if (_memberType is null)
        {
            _memberType = MemberTypeBuilder.CreateSimpleMemberType();
            await MemberTypeService.CreateAsync(_memberType, Constants.Security.SuperUserKey);
        }

        IMember member = MemberBuilder.CreateSimpleMember(_memberType, username, $"{username}@example.com", "secret", username);
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        return member;
    }

    private static void IgnoreWhereAColumnCannotBeMadeCaseSensitive()
    {
        if (BaseTestDatabase.IsSqlite())
        {
            Assert.Ignore("SQLite cannot change the collation of a column, and its text columns are created case-insensitive.");
        }
    }

    // A column an index covers cannot change collation. An index keyed on one of the two columns is dropped; one that
    // only includes it is rebuilt without its included columns, which also works for an index a foreign key relies on.
    private Task<int> MakeNamesAndUsernamesCaseSensitiveAsync() =>
        ExecuteAsync(db => db.Database.ExecuteSqlRawAsync(
            $"""
            DECLARE @statements nvarchar(max);
            SELECT @statements = STRING_AGG(CAST(
                CASE WHEN covered.isIncluded = 0
                    THEN N'DROP INDEX ' + QUOTENAME(indexes.name) + N' ON ' + QUOTENAME(OBJECT_NAME(indexes.object_id)) + N';'
                    ELSE N'CREATE ' + CASE WHEN indexes.is_unique = 1 THEN N'UNIQUE ' ELSE N'' END + N'INDEX ' + QUOTENAME(indexes.name)
                        + N' ON ' + QUOTENAME(OBJECT_NAME(indexes.object_id)) + N' (' + keyColumns.list + N') WITH (DROP_EXISTING = ON);'
                END AS nvarchar(max)), N' ')
            FROM sys.indexes AS indexes
            CROSS APPLY (
                SELECT TOP (1) indexColumns.is_included_column AS isIncluded
                FROM sys.index_columns AS indexColumns
                JOIN sys.columns AS columns ON columns.object_id = indexColumns.object_id AND columns.column_id = indexColumns.column_id
                WHERE indexColumns.object_id = indexes.object_id AND indexColumns.index_id = indexes.index_id
                    AND ((indexes.object_id = OBJECT_ID(N'{NodeDto.TableName}') AND columns.name = N'{NodeDto.TextColumnName}')
                        OR (indexes.object_id = OBJECT_ID(N'{MemberDto.TableName}') AND columns.name = N'{MemberDto.LoginNameColumnName}'))
            ) AS covered
            CROSS APPLY (
                SELECT STRING_AGG(QUOTENAME(columns.name), N', ') WITHIN GROUP (ORDER BY indexColumns.key_ordinal) AS list
                FROM sys.index_columns AS indexColumns
                JOIN sys.columns AS columns ON columns.object_id = indexColumns.object_id AND columns.column_id = indexColumns.column_id
                WHERE indexColumns.object_id = indexes.object_id AND indexColumns.index_id = indexes.index_id AND indexColumns.is_included_column = 0
            ) AS keyColumns;
            EXEC sp_executesql @statements;
            ALTER TABLE [{NodeDto.TableName}] ALTER COLUMN [{NodeDto.TextColumnName}] nvarchar(255) COLLATE Latin1_General_100_CS_AS NULL;
            ALTER TABLE [{MemberDto.TableName}] ALTER COLUMN [{MemberDto.LoginNameColumnName}] nvarchar(1000) COLLATE Latin1_General_100_CS_AS NOT NULL;
            """));

    private Task<List<int>> ReadLinkedGroupIdsAsync(int memberId) =>
        ExecuteAsync(db => db.Member2MemberGroups
            .Where(link => link.Member == memberId)
            .Select(link => link.MemberGroup)
            .OrderBy(groupId => groupId)
            .ToListAsync());

    private async Task<InvalidOperationException> CompleteScopeAndCatchAsync(Func<IAsyncMemberGroupRepository, Task> action)
    {
        InvalidOperationException? caught = null;
        await WithRepositoryAsync(async repository =>
        {
            try
            {
                await action(repository);
            }
            catch (InvalidOperationException exception)
            {
                caught = exception;
            }
        });

        Assert.That(caught, Is.Not.Null, "the call must throw");
        return caught!;
    }

    private Task WithRepositoryAsync(Func<IAsyncMemberGroupRepository, Task> action) =>
        WithRepositoryAsync(async repository =>
        {
            await action(repository);
            return true;
        });

    private async Task<T> WithRepositoryAsync<T>(Func<IAsyncMemberGroupRepository, Task<T>> action)
    {
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await action(Repository);
        scope.Complete();
        return result;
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
