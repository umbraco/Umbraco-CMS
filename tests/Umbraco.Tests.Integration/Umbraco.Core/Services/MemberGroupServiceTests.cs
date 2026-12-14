using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
///     Tests covering the MemberGroupService
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MemberGroupServiceTests : UmbracoIntegrationTest
{
    private IMemberGroupService MemberGroupService => GetRequiredService<IMemberGroupService>();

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
            await GetRequiredService<IAsyncMemberGroupRepository>().SaveAsync(new MemberGroup { Name = "EDITORS", CreatorId = -1 }, CancellationToken.None);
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
}
