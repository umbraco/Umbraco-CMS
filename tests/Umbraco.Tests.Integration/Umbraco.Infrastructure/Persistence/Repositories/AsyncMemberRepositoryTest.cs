using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AsyncMemberRepositoryTest : UmbracoIntegrationTest
{
    private const string CustomPasswordConfiguration = "{\"hashAlgorithm\":\"custom\"}";

    private static readonly DateTime _storedDate = new(2021, 2, 3, 4, 5, 6, DateTimeKind.Utc);

    private IMemberType _memberType = null!;

    private IAsyncMemberRepository Repository => GetRequiredService<IAsyncMemberRepository>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    [SetUp]
    public async Task CreateMemberType()
    {
        _memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await MemberTypeService.CreateAsync(_memberType, Constants.Security.SuperUserKey);
    }

    [Test]
    public async Task GetAsync_Finds_A_Member_By_Its_Key()
    {
        IMember johnny = await CreateMemberAsync("Johnny Hefty", "hefty");
        await CreateMemberAsync("Jane Doe", "jane");

        (IMember? found, IMember? unknown) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetAsync(johnny.Key, CancellationToken.None),
            await repository.GetAsync(Guid.NewGuid(), CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.Not.Null);
            Assert.That(found!.Key, Is.EqualTo(johnny.Key));
            Assert.That(found.Username, Is.EqualTo("hefty"));
            Assert.That(unknown, Is.Null);
        });
    }

    [Test]
    public async Task GetManyAsync_Returns_Only_The_Members_With_The_Given_Keys()
    {
        IMember johnny = await CreateMemberAsync("Johnny Hefty", "hefty");
        IMember jane = await CreateMemberAsync("Jane Doe", "jane");
        await CreateMemberAsync("Left Out", "leftout");

        IEnumerable<IMember> members = await WithRepositoryAsync(repository =>
            repository.GetManyAsync([johnny.Key, jane.Key, Guid.NewGuid()], CancellationToken.None));

        Assert.That(members.Select(member => member.Key), Is.EquivalentTo(new[] { johnny.Key, jane.Key }));
    }

    [Test]
    public async Task GetAllAsync_Returns_Every_Member_And_Nothing_Else()
    {
        IMember johnny = await CreateMemberAsync("Johnny Hefty", "hefty");
        IMember jane = await CreateMemberAsync("Jane Doe", "jane");
        await MemberService.AddRoleAsync("Editors", CancellationToken.None);

        IEnumerable<IMember> members = await WithRepositoryAsync(repository => repository.GetAllAsync(CancellationToken.None));

        Assert.That(members.Select(member => member.Key), Is.EquivalentTo(new[] { johnny.Key, jane.Key }));
    }

    [Test]
    public async Task ExistsAsync_Is_True_Only_For_The_Key_Of_A_Member()
    {
        IMember johnny = await CreateMemberAsync("Johnny Hefty", "hefty");

        (bool member, bool unknown, bool otherKind) = await WithRepositoryAsync(async repository =>
        (
            await repository.ExistsAsync(johnny.Key, CancellationToken.None),
            await repository.ExistsAsync(Guid.NewGuid(), CancellationToken.None),
            await repository.ExistsAsync(_memberType.Key, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(member, Is.True);
            Assert.That(unknown, Is.False);
            Assert.That(otherKind, Is.False, "the key of a node that is not a member is not a member's key");
        });
    }

    [Test]
    public async Task A_Member_Read_Carries_Every_Field_It_Was_Stored_With()
    {
        var emailConfirmedDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var lastLockoutDate = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        var lastLoginDate = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
        var lastPasswordChangeDate = new DateTime(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
        const string PasswordConfiguration = "{\"hashAlgorithm\":\"test\"}";

        Member member = MemberBuilder.CreateSimpleMember(_memberType, "Johnny Hefty", "johnny@example.com", "secret", "hefty");
        member.SecurityStamp = "stamp";
        member.PasswordConfiguration = PasswordConfiguration;
        member.EmailConfirmedDate = emailConfirmedDate;
        member.FailedPasswordAttempts = 3;
        member.IsApproved = false;
        member.IsLockedOut = true;
        member.LastLockoutDate = lastLockoutDate;
        member.LastLoginDate = lastLoginDate;
        member.LastPasswordChangeDate = lastPasswordChangeDate;
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        IMember stored = (await MemberService.GetByIdAsync(member.Key, CancellationToken.None))!;

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(fetched.Id, Is.EqualTo(stored.Id));
            Assert.That(fetched.Key, Is.EqualTo(member.Key));
            Assert.That(fetched.VersionId, Is.EqualTo(stored.VersionId));
            Assert.That(fetched.ContentTypeId, Is.EqualTo(_memberType.Id));
            Assert.That(fetched.ContentTypeAlias, Is.EqualTo(_memberType.Alias));
            Assert.That(fetched.Name, Is.EqualTo("Johnny Hefty"));
            Assert.That(fetched.ParentId, Is.EqualTo(Constants.System.Root));
            Assert.That(fetched.Path, Is.EqualTo($"{Constants.System.RootString},{stored.Id}"));
            Assert.That(fetched.Level, Is.EqualTo(stored.Level));
            Assert.That(fetched.SortOrder, Is.EqualTo(stored.SortOrder));
            Assert.That(fetched.Trashed, Is.False);
            Assert.That(fetched.CreatorId, Is.EqualTo(stored.CreatorId));
            Assert.That(fetched.WriterId, Is.EqualTo(stored.WriterId));
            Assert.That(fetched.CreateDate, Is.EqualTo(stored.CreateDate));
            Assert.That(fetched.CreateDate.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(fetched.UpdateDate, Is.EqualTo(stored.UpdateDate));
            Assert.That(fetched.UpdateDate.Kind, Is.EqualTo(DateTimeKind.Utc));

            Assert.That(fetched.Email, Is.EqualTo("johnny@example.com"));
            Assert.That(fetched.Username, Is.EqualTo("hefty"));
            Assert.That(fetched.RawPasswordValue, Is.EqualTo("secret"));
            Assert.That(fetched.PasswordConfiguration, Is.EqualTo(PasswordConfiguration));
            Assert.That(fetched.SecurityStamp, Is.EqualTo("stamp"));
            Assert.That(fetched.EmailConfirmedDate, Is.EqualTo(emailConfirmedDate));
            Assert.That(fetched.EmailConfirmedDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(fetched.FailedPasswordAttempts, Is.EqualTo(3));
            Assert.That(fetched.IsApproved, Is.False);
            Assert.That(fetched.IsLockedOut, Is.True);
            Assert.That(fetched.LastLockoutDate, Is.EqualTo(lastLockoutDate));
            Assert.That(fetched.LastLockoutDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(fetched.LastLoginDate, Is.EqualTo(lastLoginDate));
            Assert.That(fetched.LastLoginDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(fetched.LastPasswordChangeDate, Is.EqualTo(lastPasswordChangeDate));
            Assert.That(fetched.LastPasswordChangeDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));

            Assert.That(fetched.IsDirty(), Is.False, "a member that was just read has no pending changes");
        });
    }

    [Test]
    public async Task A_Member_Without_Account_Dates_Or_Failed_Attempts_Reads_As_Never_And_Zero()
    {
        IMember member = await CreateMemberAsync("Johnny Hefty", "hefty");
        await ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(row => row.FailedPasswordAttempts, (int?)null)
                .SetProperty(row => row.IsLockedOut, (bool?)null)
                .SetProperty(row => row.EmailConfirmedDate, (DateTime?)null)
                .SetProperty(row => row.LastLockoutDate, (DateTime?)null)
                .SetProperty(row => row.LastLoginDate, (DateTime?)null)
                .SetProperty(row => row.LastPasswordChangeDate, (DateTime?)null)));

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(fetched.FailedPasswordAttempts, Is.Zero);
            Assert.That(fetched.IsLockedOut, Is.False, "a row that holds no lockout value is not locked out");
            Assert.That(fetched.EmailConfirmedDate, Is.Null);
            Assert.That(fetched.LastLockoutDate, Is.Null);
            Assert.That(fetched.LastLoginDate, Is.Null);
            Assert.That(fetched.LastPasswordChangeDate, Is.Null);
        });
    }

    [Test]
    public async Task A_Member_Read_Carries_Its_Property_Values()
    {
        IMember member = await CreateMemberAsync("Johnny Hefty", "hefty");

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(
                fetched.Properties.Select(property => property.Alias),
                Is.EquivalentTo(_memberType.CompositionPropertyTypes.Select(propertyType => propertyType.Alias)),
                "a member has a property for every property type of its member type");
            Assert.That(fetched.GetValue<string>("title"), Is.EqualTo("Johnny Hefty member"));
            Assert.That(fetched.GetValue<string>("bodyText"), Is.EqualTo("Member profile"));
            Assert.That(fetched.GetValue<string>("author"), Is.EqualTo("John Doe"));
        });
    }

    [Test]
    public async Task A_Member_Has_No_Parent_Key()
    {
        IMember member = await CreateMemberAsync("Johnny Hefty", "hefty");

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(fetched.ParentId, Is.EqualTo(Constants.System.Root));
            Assert.That(fetched.ParentKey, Is.Null, "the root is not a parent a member can be found under");
        });
    }

    [Test]
    public async Task The_Member_Name_Is_The_Name_Of_Its_Node()
    {
        IMember member = await CreateMemberAsync("Johnny Hefty", "hefty");
        await ExecuteAsync(db => db.Nodes
            .Where(node => node.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(node => node.Text, "Name on the node")));
        string? versionName = await ExecuteAsync(db => db.ContentVersions
            .Where(contentVersion => contentVersion.NodeId == member.Id)
            .Select(contentVersion => contentVersion.Text)
            .SingleAsync());

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(versionName, Is.EqualTo("Johnny Hefty"));
            Assert.That(fetched.Name, Is.EqualTo("Name on the node"));
        });
    }

    [Test]
    public async Task A_Member_Whose_Node_Has_No_Name_Cannot_Be_Read()
    {
        IMember member = await CreateMemberAsync("Johnny Hefty", "hefty");
        await ExecuteAsync(db => db.Nodes
            .Where(node => node.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(node => node.Text, (string?)null)));

        ArgumentException? exception = Assert.ThrowsAsync<ArgumentException>(() =>
            WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)));

        Assert.That(exception!.Message, Does.StartWith("The member did not have a name"));
    }

    [Test]
    public void RecycleBinKey_Is_Not_Supported() =>
        Assert.Throws<NotSupportedException>(() => _ = Repository.RecycleBinKey);

    [Test]
    public async Task GetRootContentAsync_Returns_Every_Member()
    {
        Member johnny = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        Member jane = await SaveNewMemberAsync("Jane Doe", "jane");
        await MemberService.AddRoleAsync("Editors", CancellationToken.None);

        IEnumerable<IMember> members = await WithRepositoryAsync(repository => repository.GetRootContentAsync(CancellationToken.None));

        Assert.That(members.Select(member => member.Key), Is.EquivalentTo(new[] { johnny.Key, jane.Key }));
    }

    [Test]
    public async Task Recycle_Bin_Reads_Are_Empty()
    {
        await SaveNewMemberAsync("Johnny Hefty", "hefty");

        (IEnumerable<IMember> all, PagedModel<IMember> page) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetRecycleBinAsync(CancellationToken.None),
            await repository.GetPagedRecycleBinAsync(0, 100, Ordering.By("name"), CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(all, Is.Empty);
            Assert.That(page.Total, Is.Zero);
            Assert.That(page.Items, Is.Empty);
        });
    }

    [Test]
    public async Task A_Member_Has_No_Children_Or_Descendants()
    {
        Member johnny = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await SaveNewMemberAsync("Jane Doe", "jane");

        (PagedModel<IMember> children, PagedModel<IMember> descendants, int childCount, int descendantCount) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetChildrenAsync(johnny.Key, 0, 100, null, Ordering.By("name"), CancellationToken.None),
            await repository.GetDescendantsAsync(johnny.Key, 0, 100, Ordering.By("name"), CancellationToken.None),
            await repository.CountChildrenAsync(johnny.Key, CancellationToken.None),
            await repository.CountDescendantsAsync(johnny.Key, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(children.Total, Is.Zero);
            Assert.That(children.Items, Is.Empty);
            Assert.That(descendants.Total, Is.Zero);
            Assert.That(descendants.Items, Is.Empty);
            Assert.That(childCount, Is.Zero);
            Assert.That(descendantCount, Is.Zero);
        });
    }

    [Test]
    public async Task DeleteVersionAsync_Refuses_The_Current_Version()
    {
        IMember member = await CreateMemberAsync("Johnny Hefty", "hefty");

        InvalidOperationException? exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            WithRepositoryAsync(async repository =>
            {
                await repository.DeleteVersionAsync(member.VersionId, CancellationToken.None);
                return true;
            }));

        Assert.That(exception!.Message, Is.EqualTo("Cannot delete the current version."));
    }

    [Test]
    public async Task Every_Persist_Publishes_A_Member_Refresh_Notification()
    {
        var eventAggregator = new Mock<IEventAggregator>();
        AsyncMemberRepository repository = CreateRepository(eventAggregator.Object);
        Member member = BuildMember("Johnny Hefty", "hefty");

        using (IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope())
        {
            await repository.SaveAsync(member, CancellationToken.None);
            VerifyRefreshNotifications(eventAggregator, Times.Once(), "an insert");

            member.Name = "Renamed";
            await repository.SaveAsync(member, CancellationToken.None);
            VerifyRefreshNotifications(eventAggregator, Times.Exactly(2), "an update");

            member.LastLoginDate = _storedDate;
            await repository.UpdateLoginPropertiesAsync(member, CancellationToken.None);
            VerifyRefreshNotifications(eventAggregator, Times.Exactly(3), "a login-properties update");

            scope.Complete();
        }
    }

    [Test]
    public async Task Saving_Applies_No_Name_Rule()
    {
        Member first = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        Member second = await SaveNewMemberAsync("Johnny Hefty", "hefty2");
        Member renamed = await SaveNewMemberAsync("Jane Doe", "jane");
        var nameless = new Member(string.Empty, "nameless@example.com", "nameless", "secret", _memberType);

        renamed.Name = "Johnny Hefty";
        await SaveAsync(renamed);
        await SaveAsync(nameless);

        List<string?> storedNames = await ExecuteAsync(db => db.Nodes
            .Where(node => node.NodeObjectType == Constants.ObjectTypes.Member)
            .OrderBy(node => node.NodeId)
            .Select(node => node.Text)
            .ToListAsync());

        Assert.Multiple(() =>
        {
            Assert.That(first.Name, Is.EqualTo("Johnny Hefty"));
            Assert.That(second.Name, Is.EqualTo("Johnny Hefty"), "a new member keeps a name another member already has");
            Assert.That(renamed.Name, Is.EqualTo("Johnny Hefty"), "an updated member keeps a name another member already has");
            Assert.That(nameless.HasIdentity, Is.True, "a member without a name is not refused at this level");
            Assert.That(storedNames, Is.EqualTo(new[] { "Johnny Hefty", "Johnny Hefty", "Johnny Hefty", string.Empty }));
        });
    }

    [Test]
    public async Task A_Save_Generates_A_Missing_Security_Stamp()
    {
        Member member = BuildMember("Johnny Hefty", "hefty");
        Assert.That(member.SecurityStamp, Is.Null, "precondition: the member is built without a security stamp");

        await SaveAsync(member);
        string? stampOfTheInsert = member.SecurityStamp;
        string? storedByTheInsert = (await ReadMemberRowAsync(member.Id)).SecurityStampToken;

        await ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.SecurityStampToken, (string?)null)));
        IMember withoutStamp = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;
        Assert.That(withoutStamp.SecurityStamp, Is.Null, "precondition: the member is read without a security stamp");

        await SaveAsync(withoutStamp);
        string? storedByTheUpdate = (await ReadMemberRowAsync(member.Id)).SecurityStampToken;

        Assert.Multiple(() =>
        {
            Assert.That(stampOfTheInsert, Is.Not.Null.And.Not.Empty);
            Assert.That(storedByTheInsert, Is.EqualTo(stampOfTheInsert));
            Assert.That(withoutStamp.SecurityStamp, Is.Not.Null.And.Not.Empty);
            Assert.That(storedByTheUpdate, Is.EqualTo(withoutStamp.SecurityStamp));
            Assert.That(storedByTheUpdate, Is.Not.EqualTo(stampOfTheInsert));
        });
    }

    [Test]
    public async Task A_New_Member_Without_A_Password_Is_Stored_With_A_Marked_Password_Nobody_Knows()
    {
        Member first = BuildMember("Johnny Hefty", "hefty", password: string.Empty);
        Member second = BuildMember("Jane Doe", "jane", password: string.Empty);
        Member withPassword = BuildMember("Left Alone", "leftalone");

        await SaveAsync(first);
        await SaveAsync(second);
        await SaveAsync(withPassword);

        string storedForFirst = (await ReadMemberRowAsync(first.Id)).Password;
        string storedForSecond = (await ReadMemberRowAsync(second.Id)).Password;
        string storedWithPassword = (await ReadMemberRowAsync(withPassword.Id)).Password;

        Assert.Multiple(() =>
        {
            Assert.That(storedForFirst, Does.StartWith(Constants.Security.EmptyPasswordPrefix));
            Assert.That(storedForFirst, Has.Length.GreaterThan(Constants.Security.EmptyPasswordPrefix.Length), "the marker is followed by a hash");
            Assert.That(first.RawPasswordValue, Is.EqualTo(storedForFirst), "the entity carries the value that was stored");
            Assert.That(storedForSecond, Does.StartWith(Constants.Security.EmptyPasswordPrefix));
            Assert.That(storedForSecond, Is.Not.EqualTo(storedForFirst), "every member gets its own value");
            Assert.That(storedWithPassword, Is.EqualTo("secret"), "a password the member came with is stored as it is");
        });
    }

    [Test]
    public async Task An_Insert_Stores_The_Members_Password_Configuration_Or_The_Default()
    {
        Member withConfiguration = BuildMember("Johnny Hefty", "hefty");
        withConfiguration.PasswordConfiguration = CustomPasswordConfiguration;
        Member withoutConfiguration = BuildMember("Jane Doe", "jane");
        withoutConfiguration.PasswordConfiguration = null;

        await SaveAsync(withConfiguration);
        await SaveAsync(withoutConfiguration);

        string? storedCustom = (await ReadMemberRowAsync(withConfiguration.Id)).PasswordConfig;
        string? storedDefault = (await ReadMemberRowAsync(withoutConfiguration.Id)).PasswordConfig;

        Assert.Multiple(() =>
        {
            Assert.That(storedCustom, Is.EqualTo(CustomPasswordConfiguration));
            Assert.That(storedDefault, Is.EqualTo(DefaultPasswordConfiguration()), "a member without a configuration gets the one built from the member password settings");
        });
    }

    [Test]
    public async Task A_Blank_Password_Configuration_Is_Stored_As_The_Default()
    {
        Member member = BuildMember("Johnny Hefty", "hefty");
        member.PasswordConfiguration = " ";
        await SaveAsync(member);
        string? afterTheInsert = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        member.PasswordConfiguration = string.Empty;
        member.RawPasswordValue = "new-hash";
        await SaveAsync(member);
        string? afterAPasswordChange = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        Assert.Multiple(() =>
        {
            Assert.That(afterTheInsert, Is.EqualTo(DefaultPasswordConfiguration()));
            Assert.That(afterAPasswordChange, Is.EqualTo(DefaultPasswordConfiguration()));
        });
    }

    [Test]
    public async Task An_Update_Writes_The_Password_Configuration_Only_With_A_Password_Or_To_Replace_A_Blank_Or_Unknown_One()
    {
        Member member = BuildMember("Johnny Hefty", "hefty");
        member.PasswordConfiguration = CustomPasswordConfiguration;
        await SaveAsync(member);

        member.PasswordConfiguration = "{\"hashAlgorithm\":\"ignored\"}";
        await SaveAsync(member);
        string? afterAConfigurationChangeAlone = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        member.PasswordConfiguration = "{\"hashAlgorithm\":\"with-password\"}";
        member.RawPasswordValue = "new-hash";
        await SaveAsync(member);
        string? afterAPasswordChange = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        member.PasswordConfiguration = Constants.Security.UnknownPasswordConfigJson;
        await SaveAsync(member);
        string? afterMarkingItUnknown = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        member.PasswordConfiguration = null;
        await SaveAsync(member);
        string? afterBlankingIt = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        member.RawPasswordValue = "newer-hash";
        await SaveAsync(member);
        string? afterAPasswordChangeWithoutConfiguration = (await ReadMemberRowAsync(member.Id)).PasswordConfig;

        Assert.Multiple(() =>
        {
            Assert.That(afterAConfigurationChangeAlone, Is.EqualTo(CustomPasswordConfiguration), "a configuration is not written without a password");
            Assert.That(afterAPasswordChange, Is.EqualTo("{\"hashAlgorithm\":\"with-password\"}"));
            Assert.That(afterMarkingItUnknown, Is.EqualTo(Constants.Security.UnknownPasswordConfigJson));
            Assert.That(afterBlankingIt, Is.EqualTo(DefaultPasswordConfiguration()));
            Assert.That(afterAPasswordChangeWithoutConfiguration, Is.EqualTo(DefaultPasswordConfiguration()));
        });
    }

    [Test]
    public async Task An_Update_Leaves_The_Member_Columns_That_Did_Not_Change()
    {
        Member member = BuildMember("Johnny Hefty", "hefty");
        member.PasswordConfiguration = CustomPasswordConfiguration;
        await SaveAsync(member);
        await StoreOtherValuesInEveryMemberColumnAsync(member.Id);

        member.FailedPasswordAttempts = 3;
        await SaveAsync(member);

        MemberDto row = await ReadMemberRowAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(row.FailedPasswordAttempts, Is.EqualTo(3), "the column that changed is written");
            Assert.That(row.Email, Is.EqualTo("stored@example.com"));
            Assert.That(row.LoginName, Is.EqualTo("stored"));
            Assert.That(row.Password, Is.EqualTo("stored-password"));
            Assert.That(row.PasswordConfig, Is.EqualTo("{\"hashAlgorithm\":\"stored\"}"));
            Assert.That(row.SecurityStampToken, Is.EqualTo("stored-stamp"));
            Assert.That(row.EmailConfirmedDate, Is.EqualTo(_storedDate));
            Assert.That(row.IsLockedOut, Is.True);
            Assert.That(row.IsApproved, Is.False);
            Assert.That(row.LastLoginDate, Is.EqualTo(_storedDate));
            Assert.That(row.LastLockoutDate, Is.EqualTo(_storedDate));
            Assert.That(row.LastPasswordChangeDate, Is.EqualTo(_storedDate));
        });
    }

    [Test]
    public async Task An_Update_Writes_Every_Member_Column_That_Changed()
    {
        var changedDate = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await StoreOtherValuesInEveryMemberColumnAsync(member.Id);

        member.SecurityStamp = "changed-stamp";
        member.EmailConfirmedDate = changedDate;
        member.FailedPasswordAttempts = 3;
        member.IsApproved = false;
        member.IsApproved = true;
        member.IsLockedOut = true;
        member.IsLockedOut = false;
        member.LastLockoutDate = changedDate;
        member.LastLoginDate = changedDate;
        member.LastPasswordChangeDate = changedDate;
        await SaveAsync(member);
        MemberDto afterTheAccountState = await ReadMemberRowAsync(member.Id);

        member.Email = "changed@example.com";
        member.Username = "changed";
        await SaveAsync(member);
        MemberDto afterTheLogin = await ReadMemberRowAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(afterTheAccountState.SecurityStampToken, Is.EqualTo("changed-stamp"));
            Assert.That(afterTheAccountState.EmailConfirmedDate, Is.EqualTo(changedDate));
            Assert.That(afterTheAccountState.FailedPasswordAttempts, Is.EqualTo(3));
            Assert.That(afterTheAccountState.IsApproved, Is.True);
            Assert.That(afterTheAccountState.IsLockedOut, Is.False);
            Assert.That(afterTheAccountState.LastLockoutDate, Is.EqualTo(changedDate));
            Assert.That(afterTheAccountState.LastLoginDate, Is.EqualTo(changedDate));
            Assert.That(afterTheAccountState.LastPasswordChangeDate, Is.EqualTo(changedDate));
            Assert.That(afterTheLogin.Email, Is.EqualTo("changed@example.com"));
            Assert.That(afterTheLogin.LoginName, Is.EqualTo("changed"));
        });
    }

    [Test]
    public async Task An_Update_Writes_The_Password_Only_When_It_Changed_And_Is_Not_Blank()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");

        member.RawPasswordValue = " ";
        await SaveAsync(member);
        string afterABlankPassword = (await ReadMemberRowAsync(member.Id)).Password;

        await ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Password, "stored-password")));
        member.FailedPasswordAttempts = 3;
        await SaveAsync(member);
        string afterAnUnchangedPassword = (await ReadMemberRowAsync(member.Id)).Password;

        member.RawPasswordValue = "new-hash";
        await SaveAsync(member);
        string afterAChangedPassword = (await ReadMemberRowAsync(member.Id)).Password;

        Assert.Multiple(() =>
        {
            Assert.That(afterABlankPassword, Is.EqualTo("secret"), "a blank password is never written");
            Assert.That(afterAnUnchangedPassword, Is.EqualTo("stored-password"), "a password that did not change is not written");
            Assert.That(afterAChangedPassword, Is.EqualTo("new-hash"));
        });
    }

    [Test]
    public async Task A_Password_Change_Generates_A_New_Security_Stamp_Unless_The_Stamp_Was_Replaced()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        string? original = member.SecurityStamp;

        member.RawPasswordValue = " ";
        await SaveAsync(member);
        string? afterABlankPassword = (await ReadMemberRowAsync(member.Id)).SecurityStampToken;

        member.RawPasswordValue = "new-hash";
        await SaveAsync(member);
        string? generated = member.SecurityStamp;
        string? afterAPasswordChange = (await ReadMemberRowAsync(member.Id)).SecurityStampToken;

        member.RawPasswordValue = "newer-hash";
        member.SecurityStamp = "set-by-the-caller";
        await SaveAsync(member);
        string? afterTheCallerReplacedIt = (await ReadMemberRowAsync(member.Id)).SecurityStampToken;

        Assert.Multiple(() =>
        {
            Assert.That(afterABlankPassword, Is.EqualTo(original), "a blank password is not a password change");
            Assert.That(generated, Is.Not.Null.And.Not.Empty);
            Assert.That(generated, Is.Not.EqualTo(original));
            Assert.That(afterAPasswordChange, Is.EqualTo(generated));
            Assert.That(afterTheCallerReplacedIt, Is.EqualTo("set-by-the-caller"));
            Assert.That(member.SecurityStamp, Is.EqualTo("set-by-the-caller"));
        });
    }

    [Test]
    public async Task A_Change_Of_Email_Or_Username_Clears_The_Email_Confirmation_And_Generates_A_New_Security_Stamp()
    {
        Member member = BuildMember("Johnny Hefty", "hefty");
        member.EmailConfirmedDate = _storedDate;
        await SaveAsync(member);
        string? original = member.SecurityStamp;
        DateTime? confirmedBefore = (await ReadMemberRowAsync(member.Id)).EmailConfirmedDate;

        member.Email = "changed@example.com";
        await SaveAsync(member);
        string? stampOfTheEmailChange = member.SecurityStamp;
        MemberDto afterTheEmailChange = await ReadMemberRowAsync(member.Id);

        member.EmailConfirmedDate = _storedDate.AddDays(1);
        await SaveAsync(member);
        DateTime? confirmedAgain = (await ReadMemberRowAsync(member.Id)).EmailConfirmedDate;

        member.Username = "changed";
        await SaveAsync(member);
        string? stampOfTheUsernameChange = member.SecurityStamp;
        MemberDto afterTheUsernameChange = await ReadMemberRowAsync(member.Id);

        member.Email = "changed-again@example.com";
        member.SecurityStamp = "set-by-the-caller";
        await SaveAsync(member);
        MemberDto afterTheCallerReplacedTheStamp = await ReadMemberRowAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(confirmedBefore, Is.EqualTo(_storedDate), "precondition: the email address was confirmed");
            Assert.That(afterTheEmailChange.EmailConfirmedDate, Is.Null);
            Assert.That(stampOfTheEmailChange, Is.Not.Null.And.Not.EqualTo(original));
            Assert.That(afterTheEmailChange.SecurityStampToken, Is.EqualTo(stampOfTheEmailChange));

            Assert.That(confirmedAgain, Is.EqualTo(_storedDate.AddDays(1)), "precondition: the email address was confirmed again");
            Assert.That(afterTheUsernameChange.EmailConfirmedDate, Is.Null);
            Assert.That(stampOfTheUsernameChange, Is.Not.Null.And.Not.EqualTo(stampOfTheEmailChange));
            Assert.That(afterTheUsernameChange.SecurityStampToken, Is.EqualTo(stampOfTheUsernameChange));

            Assert.That(afterTheCallerReplacedTheStamp.SecurityStampToken, Is.EqualTo("set-by-the-caller"));
        });
    }

    [Test]
    public async Task A_Change_Of_Email_Or_Username_Leaves_The_Entity_Without_An_Email_Confirmation_And_Without_Pending_Changes()
    {
        Member member = BuildMember("Johnny Hefty", "hefty");
        member.EmailConfirmedDate = _storedDate;
        await SaveAsync(member);

        member.Email = "changed@example.com";
        await SaveAsync(member);
        DateTime? afterTheEmailChange = member.EmailConfirmedDate;
        bool dirtyAfterTheEmailChange = member.IsDirty();

        member.EmailConfirmedDate = _storedDate.AddDays(1);
        await SaveAsync(member);
        DateTime? confirmedAgain = member.EmailConfirmedDate;

        member.Username = "changed";
        await SaveAsync(member);
        DateTime? afterTheUsernameChange = member.EmailConfirmedDate;
        bool dirtyAfterTheUsernameChange = member.IsDirty();

        MemberDto row = await ReadMemberRowAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(afterTheEmailChange, Is.Null);
            Assert.That(dirtyAfterTheEmailChange, Is.False);
            Assert.That(confirmedAgain, Is.EqualTo(_storedDate.AddDays(1)), "precondition: the email address was confirmed again");
            Assert.That(afterTheUsernameChange, Is.Null);
            Assert.That(dirtyAfterTheUsernameChange, Is.False);
            Assert.That(row.EmailConfirmedDate, Is.Null, "the entity carries what the row holds");
        });
    }

    [Test]
    public async Task UpdateLoginPropertiesAsync_Writes_The_Last_Login_Date_And_The_Security_Stamp_And_Nothing_Else()
    {
        var loginDate = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await StoreOtherValuesInEveryMemberColumnAsync(member.Id);
        await ExecuteAsync(db => db.ContentVersions
            .Where(contentVersion => contentVersion.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(contentVersion => contentVersion.VersionDate, _storedDate)));
        DateTime updateDateBefore = member.UpdateDate;

        member.LastLoginDate = loginDate;
        member.SecurityStamp = "login-stamp";
        member.Name = "Not saved by a login";
        member.Email = "not-saved@example.com";
        member.FailedPasswordAttempts = 3;
        await WithRepositoryAsync(async repository =>
        {
            await repository.UpdateLoginPropertiesAsync(member, CancellationToken.None);
            return true;
        });

        MemberDto row = await ReadMemberRowAsync(member.Id);
        string? nodeName = await ExecuteAsync(db => db.Nodes.Where(node => node.NodeId == member.Id).Select(node => node.Text).SingleAsync());
        DateTime versionDate = await ExecuteAsync(db => db.ContentVersions.Where(contentVersion => contentVersion.NodeId == member.Id).Select(contentVersion => contentVersion.VersionDate).SingleAsync());

        Assert.Multiple(() =>
        {
            Assert.That(row.LastLoginDate, Is.EqualTo(loginDate));
            Assert.That(row.SecurityStampToken, Is.EqualTo("login-stamp"));
            Assert.That(row.Email, Is.EqualTo("stored@example.com"));
            Assert.That(row.LoginName, Is.EqualTo("stored"));
            Assert.That(row.Password, Is.EqualTo("stored-password"));
            Assert.That(row.PasswordConfig, Is.EqualTo("{\"hashAlgorithm\":\"stored\"}"));
            Assert.That(row.EmailConfirmedDate, Is.EqualTo(_storedDate));
            Assert.That(row.FailedPasswordAttempts, Is.EqualTo(7));
            Assert.That(row.IsLockedOut, Is.True);
            Assert.That(row.IsApproved, Is.False);
            Assert.That(row.LastLockoutDate, Is.EqualTo(_storedDate));
            Assert.That(row.LastPasswordChangeDate, Is.EqualTo(_storedDate));
            Assert.That(nodeName, Is.EqualTo("Johnny Hefty"));
            Assert.That(versionDate, Is.EqualTo(_storedDate), "a login is not an edit: the version date is left as it is");
            Assert.That(member.UpdateDate, Is.EqualTo(updateDateBefore));
            Assert.That(member.IsDirty(), Is.False, "the pending changes of the entity are reset");
        });
    }

    [Test]
    public async Task UpdateLoginPropertiesAsync_Writes_Each_Value_Only_When_It_Changed()
    {
        var loginDate = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await StoreOtherValuesInEveryMemberColumnAsync(member.Id);

        member.LastLoginDate = loginDate;
        await WithRepositoryAsync(async repository =>
        {
            await repository.UpdateLoginPropertiesAsync(member, CancellationToken.None);
            return true;
        });
        MemberDto afterTheLoginDate = await ReadMemberRowAsync(member.Id);

        await StoreOtherValuesInEveryMemberColumnAsync(member.Id);
        member.SecurityStamp = "login-stamp";
        await WithRepositoryAsync(async repository =>
        {
            await repository.UpdateLoginPropertiesAsync(member, CancellationToken.None);
            return true;
        });
        MemberDto afterTheSecurityStamp = await ReadMemberRowAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(afterTheLoginDate.LastLoginDate, Is.EqualTo(loginDate));
            Assert.That(afterTheLoginDate.SecurityStampToken, Is.EqualTo("stored-stamp"), "a security stamp that did not change is not written");
            Assert.That(afterTheSecurityStamp.SecurityStampToken, Is.EqualTo("login-stamp"));
            Assert.That(afterTheSecurityStamp.LastLoginDate, Is.EqualTo(_storedDate), "a login date that did not change is not written");
        });
    }

    [Test]
    public async Task UpdateLoginPropertiesAsync_Does_Nothing_When_Neither_Value_Changed()
    {
        var eventAggregator = new Mock<IEventAggregator>();
        AsyncMemberRepository repository = CreateRepository(eventAggregator.Object);
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await StoreOtherValuesInEveryMemberColumnAsync(member.Id);

        member.Email = "not-saved@example.com";
        using (IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope())
        {
            await repository.UpdateLoginPropertiesAsync(member, CancellationToken.None);
            scope.Complete();
        }

        MemberDto row = await ReadMemberRowAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(row.LastLoginDate, Is.EqualTo(_storedDate));
            Assert.That(row.SecurityStampToken, Is.EqualTo("stored-stamp"));
            Assert.That(row.Email, Is.EqualTo("stored@example.com"));
            VerifyRefreshNotifications(eventAggregator, Times.Never(), "a login that changed nothing");
            Assert.That(member.IsPropertyDirty(nameof(member.Email)), Is.True, "the pending changes of the entity are left alone");
        });
    }

    [Test]
    public async Task A_New_Member_Takes_The_Next_Sort_Order_And_The_Id_Reserved_For_Its_Key()
    {
        Member first = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        Member second = await SaveNewMemberAsync("Jane Doe", "jane");

        var reservedKey = Guid.NewGuid();
        int reservedId = GetRequiredService<IEntityService>().ReserveId(reservedKey);
        Member reserved = MemberBuilder.CreateSimpleMember(_memberType, "Reserved", "reserved@example.com", "secret", "reserved", reservedKey);
        await SaveAsync(reserved);

        NodeDto reservedNode = await ExecuteAsync(db => db.Nodes.SingleAsync(node => node.UniqueId == reservedKey));

        Assert.Multiple(() =>
        {
            Assert.That(first.SortOrder, Is.Zero);
            Assert.That(second.SortOrder, Is.EqualTo(1));
            Assert.That(reserved.SortOrder, Is.EqualTo(2));
            Assert.That(reserved.Id, Is.EqualTo(reservedId));
            Assert.That(reservedNode.NodeId, Is.EqualTo(reservedId));
            Assert.That(reservedNode.NodeObjectType, Is.EqualTo(Constants.ObjectTypes.Member));
            Assert.That(reservedNode.Path, Is.EqualTo($"{Constants.System.RootString},{reservedId}"));
            Assert.That(reservedNode.SortOrder, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Tags_Are_Set_On_Every_Save()
    {
        IMemberType taggedType = await CreateTaggedMemberTypeAsync();
        Member member = BuildTaggedMember(taggedType, "Johnny Hefty", "hefty", "[\"red\",\"blue\"]");

        await SaveAsync(member);
        List<string> afterTheInsert = await ReadTagsAsync(member.Id);

        member.SetValue("tags", "[\"green\"]");
        await SaveAsync(member);
        List<string> afterTheUpdate = await ReadTagsAsync(member.Id);

        Assert.Multiple(() =>
        {
            Assert.That(afterTheInsert, Is.EquivalentTo(new[] { "red", "blue" }));
            Assert.That(afterTheUpdate, Is.EquivalentTo(new[] { "green" }));
        });
    }

    [Test]
    public async Task Saving_An_Unchanged_Member_Runs_The_Full_Update()
    {
        var eventAggregator = new Mock<IEventAggregator>();
        AsyncMemberRepository repository = CreateRepository(eventAggregator.Object);
        Member saved = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await ExecuteAsync(db => db.ContentVersions
            .Where(contentVersion => contentVersion.NodeId == saved.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(contentVersion => contentVersion.VersionDate, _storedDate)));

        using (IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope())
        {
            IMember member = (await repository.GetAsync(saved.Key, CancellationToken.None))!;
            Assert.That(member.IsDirty(), Is.False, "precondition: nothing is dirty on a member that was just read");

            await repository.SaveAsync(member, CancellationToken.None);
            scope.Complete();
        }

        DateTime versionDate = await ExecuteAsync(db => db.ContentVersions.Where(contentVersion => contentVersion.NodeId == saved.Id).Select(contentVersion => contentVersion.VersionDate).SingleAsync());

        Assert.Multiple(() =>
        {
            Assert.That(versionDate, Is.GreaterThan(_storedDate), "a save of an unchanged member still stamps the version");
            VerifyRefreshNotifications(eventAggregator, Times.Once(), "a save of an unchanged member");
        });
    }

    [Test]
    public async Task DeleteAsync_Removes_Every_Row_Of_The_Member_And_Leaves_Other_Members_Intact()
    {
        IMemberType taggedType = await CreateTaggedMemberTypeAsync();
        Member deleted = BuildTaggedMember(taggedType, "Johnny Hefty", "hefty", "[\"red\"]");
        Member other = BuildTaggedMember(taggedType, "Jane Doe", "jane", "[\"blue\"]");
        Member third = BuildTaggedMember(taggedType, "Third Wheel", "third", "[\"green\"]");
        await SaveAsync(deleted);
        await SaveAsync(other);
        await SaveAsync(third);

        await MemberService.AddRoleAsync("Editors", CancellationToken.None);
        (int deletedLoginId, int otherLoginId) = await ExecuteAsync(async db =>
        {
            int groupId = await db.Nodes
                .Where(node => node.NodeObjectType == Constants.ObjectTypes.MemberGroup && node.Text == "Editors")
                .Select(node => node.NodeId)
                .SingleAsync();
            int relationTypeId = await db.RelationTypes.Select(relationType => relationType.Id).FirstAsync();
            int userId = await db.Users.Where(user => user.Key == Constants.Security.SuperUserKey).Select(user => user.Id).SingleAsync();

            var deletedLogin = new ExternalLoginDto { UserOrMemberKey = deleted.Key, LoginProvider = "provider", ProviderKey = "deleted", CreateDate = _storedDate };
            var otherLogin = new ExternalLoginDto { UserOrMemberKey = other.Key, LoginProvider = "provider", ProviderKey = "other", CreateDate = _storedDate };
            db.ExternalLogins.AddRange(deletedLogin, otherLogin);
            await db.SaveChangesAsync();

            db.ExternalLoginTokens.AddRange(
                new ExternalLoginTokenDto { ExternalLoginId = deletedLogin.Id, Name = "token", Value = "value", CreateDate = _storedDate },
                new ExternalLoginTokenDto { ExternalLoginId = otherLogin.Id, Name = "token", Value = "value", CreateDate = _storedDate });
            db.Member2MemberGroups.AddRange(
                new Member2MemberGroupDto { Member = deleted.Id, MemberGroup = groupId },
                new Member2MemberGroupDto { Member = other.Id, MemberGroup = groupId });
            db.User2NodeNotifies.AddRange(
                new User2NodeNotifyDto { UserId = userId, NodeId = deleted.Id, Action = "A" },
                new User2NodeNotifyDto { UserId = userId, NodeId = other.Id, Action = "A" });
            db.Relations.AddRange(
                new RelationDto { ParentId = deleted.Id, ChildId = other.Id, RelationType = relationTypeId, Datetime = _storedDate, Comment = string.Empty },
                new RelationDto { ParentId = other.Id, ChildId = deleted.Id, RelationType = relationTypeId, Datetime = _storedDate, Comment = string.Empty },
                new RelationDto { ParentId = other.Id, ChildId = third.Id, RelationType = relationTypeId, Datetime = _storedDate, Comment = string.Empty },
                new RelationDto { ParentId = third.Id, ChildId = other.Id, RelationType = relationTypeId, Datetime = _storedDate, Comment = string.Empty });
            await db.SaveChangesAsync();

            return (deletedLogin.Id, otherLogin.Id);
        });

        MemberRowCounts deletedBefore = await CountMemberRowsAsync(deleted, deletedLoginId);
        MemberRowCounts otherBefore = await CountMemberRowsAsync(other, otherLoginId);
        Assert.Multiple(() =>
        {
            Assert.That(
                deletedBefore,
                Is.EqualTo(new MemberRowCounts(Notifications: 1, RelationsAsParent: 1, RelationsAsChild: 1, TagRelationships: 1, PropertyData: deletedBefore.PropertyData, ExternalLoginTokens: 1, ExternalLogins: 1, GroupLinks: 1, MemberRows: 1, ContentVersions: 1, ContentRows: 1, Nodes: 1)),
                "precondition: the member has a row of every kind a delete removes");
            Assert.That(deletedBefore.PropertyData, Is.GreaterThan(0), "precondition: the member has property data");
        });

        await WithRepositoryAsync(async repository =>
        {
            await repository.DeleteAsync(deleted, CancellationToken.None);
            return true;
        });

        MemberRowCounts deletedAfter = await CountMemberRowsAsync(deleted, deletedLoginId);
        MemberRowCounts otherAfter = await CountMemberRowsAsync(other, otherLoginId);

        Assert.Multiple(() =>
        {
            Assert.That(deletedAfter, Is.EqualTo(new MemberRowCounts(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)));
            Assert.That(
                otherAfter,
                Is.EqualTo(otherBefore with { RelationsAsParent = 1, RelationsAsChild = 1 }),
                "another member keeps its rows, but for the relations it had with the deleted member");
            Assert.That(otherBefore.RelationsAsParent, Is.EqualTo(2), "precondition: the other member had a relation with the deleted member and one with a third");
        });
    }

    [Test]
    public async Task A_Member_Saved_Is_Read_Back_With_Every_Field_It_Carried()
    {
        var emailConfirmedDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var lastLockoutDate = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        var lastLoginDate = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
        var lastPasswordChangeDate = new DateTime(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);

        Member member = BuildMember("Johnny Hefty", "hefty");
        member.SecurityStamp = "stamp";
        member.PasswordConfiguration = CustomPasswordConfiguration;
        member.EmailConfirmedDate = emailConfirmedDate;
        member.FailedPasswordAttempts = 3;
        member.IsApproved = false;
        member.IsLockedOut = true;
        member.LastLockoutDate = lastLockoutDate;
        member.LastLoginDate = lastLoginDate;
        member.LastPasswordChangeDate = lastPasswordChangeDate;
        await SaveAsync(member);

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;
        IMember? readThroughTheService = await MemberService.GetByIdAsync(member.Key, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(member.HasIdentity, Is.True);
            Assert.That(member.VersionId, Is.GreaterThan(0));
            Assert.That(member.Path, Is.EqualTo($"{Constants.System.RootString},{member.Id}"));
            Assert.That(member.Level, Is.EqualTo(1));
            Assert.That(member.ParentKey, Is.Null);
            Assert.That(member.IsDirty(), Is.False, "a member that was just saved has no pending changes");

            Assert.That(fetched.Id, Is.EqualTo(member.Id));
            Assert.That(fetched.VersionId, Is.EqualTo(member.VersionId));
            Assert.That(fetched.Name, Is.EqualTo("Johnny Hefty"));
            Assert.That(fetched.ContentTypeId, Is.EqualTo(_memberType.Id));
            Assert.That(fetched.Path, Is.EqualTo(member.Path));
            Assert.That(fetched.Level, Is.EqualTo(member.Level));
            Assert.That(fetched.SortOrder, Is.EqualTo(member.SortOrder));
            Assert.That(fetched.CreateDate, Is.EqualTo(member.CreateDate).Within(TimeSpan.FromSeconds(1)), "the column keeps less precision than the entity");
            Assert.That(fetched.UpdateDate, Is.EqualTo(member.UpdateDate).Within(TimeSpan.FromSeconds(1)), "the column keeps less precision than the entity");
            Assert.That(fetched.Email, Is.EqualTo("hefty@example.com"));
            Assert.That(fetched.Username, Is.EqualTo("hefty"));
            Assert.That(fetched.RawPasswordValue, Is.EqualTo("secret"));
            Assert.That(fetched.PasswordConfiguration, Is.EqualTo(CustomPasswordConfiguration));
            Assert.That(fetched.SecurityStamp, Is.EqualTo("stamp"));
            Assert.That(fetched.EmailConfirmedDate, Is.EqualTo(emailConfirmedDate));
            Assert.That(fetched.FailedPasswordAttempts, Is.EqualTo(3));
            Assert.That(fetched.IsApproved, Is.False);
            Assert.That(fetched.IsLockedOut, Is.True);
            Assert.That(fetched.LastLockoutDate, Is.EqualTo(lastLockoutDate));
            Assert.That(fetched.LastLoginDate, Is.EqualTo(lastLoginDate));
            Assert.That(fetched.LastPasswordChangeDate, Is.EqualTo(lastPasswordChangeDate));
            Assert.That(fetched.GetValue<string>("title"), Is.EqualTo("Johnny Hefty member"));
            Assert.That(fetched.GetValue<string>("bodyText"), Is.EqualTo("Member profile"));
            Assert.That(fetched.GetValue<string>("author"), Is.EqualTo("John Doe"));

            Assert.That(readThroughTheService, Is.Not.Null, "the rows are the ones the member service reads");
            Assert.That(readThroughTheService!.Username, Is.EqualTo("hefty"));
            Assert.That(readThroughTheService.IsApproved, Is.False);
            Assert.That(readThroughTheService.GetValue<string>("title"), Is.EqualTo("Johnny Hefty member"));
        });
    }

    [Test]
    public async Task An_Update_Stores_The_Changed_Name_And_Property_Values()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");

        member.Name = "Renamed";
        member.SetValue("title", "A new title");
        await SaveAsync(member);

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;
        string? versionName = await ExecuteAsync(db => db.ContentVersions
            .Where(contentVersion => contentVersion.NodeId == member.Id)
            .Select(contentVersion => contentVersion.Text)
            .SingleAsync());

        Assert.Multiple(() =>
        {
            Assert.That(fetched.Name, Is.EqualTo("Renamed"));
            Assert.That(versionName, Is.EqualTo("Renamed"));
            Assert.That(fetched.GetValue<string>("title"), Is.EqualTo("A new title"));
            Assert.That(fetched.GetValue<string>("bodyText"), Is.EqualTo("Member profile"));
            Assert.That(fetched.VersionId, Is.EqualTo(member.VersionId), "a member keeps its single version");
        });
    }

    [Test]
    public async Task A_Member_Deleted_And_Saved_Again_With_Its_Key_In_One_Scope_Is_Stored()
    {
        var key = Guid.NewGuid();
        Member first = MemberBuilder.CreateSimpleMember(_memberType, "Johnny Hefty", "hefty@example.com", "secret", "hefty", key);
        Member second = MemberBuilder.CreateSimpleMember(_memberType, "Johnny Again", "again@example.com", "secret", "again", key);

        IMember? fetched = await WithRepositoryAsync(async repository =>
        {
            await repository.SaveAsync(first, CancellationToken.None);
            await repository.DeleteAsync(first, CancellationToken.None);
            await repository.SaveAsync(second, CancellationToken.None);
            return await repository.GetAsync(key, CancellationToken.None);
        });

        Assert.Multiple(() =>
        {
            Assert.That(fetched, Is.Not.Null);
            Assert.That(fetched!.Username, Is.EqualTo("again"));
            Assert.That(fetched.Id, Is.EqualTo(second.Id));
        });
    }

    [Test]
    public async Task GetByUsernameAsync_Finds_The_Member_With_That_Username()
    {
        Member johnny = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await SaveNewMemberAsync("Jane Doe", "jane");

        (IMember? found, IMember? unknown) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("hefty", CancellationToken.None),
            await repository.GetByUsernameAsync("nobody", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.Not.Null);
            Assert.That(found!.Key, Is.EqualTo(johnny.Key));
            Assert.That(found.GetValue<string>("title"), Is.EqualTo("Johnny Hefty member"));
            Assert.That(unknown, Is.Null);
        });
    }

    [Test]
    public async Task An_Update_With_A_Null_Password_Keeps_The_Stored_Password()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");

        member.RawPasswordValue = null;
        await SaveAsync(member);

        IMember fetched = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        Assert.That(fetched.RawPasswordValue, Is.EqualTo("secret"));
    }

    [Test]
    public async Task ExistsByUsernameAsync_Is_True_Only_For_The_Username_Of_A_Member()
    {
        await SaveNewMemberAsync("Johnny Hefty", "hefty");

        (bool known, bool partOfOne, bool unknown) = await WithRepositoryAsync(async repository =>
        (
            await repository.ExistsByUsernameAsync("hefty", CancellationToken.None),
            await repository.ExistsByUsernameAsync("heft", CancellationToken.None),
            await repository.ExistsByUsernameAsync("nobody", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(known, Is.True);
            Assert.That(partOfOne, Is.False, "a username is matched whole");
            Assert.That(unknown, Is.False);
        });
    }

    [Test]
    public async Task Lookups_By_Username_And_By_Email_Ignore_Case()
    {
        Member johnny = await SaveNewMemberAsync("Johnny Hefty", "Hefty@Example.com", "Hefty");

        (bool exists, IMember? byUsername, IEnumerable<IMember> byEmail, IEnumerable<Guid> keys) = await WithRepositoryAsync(async repository =>
        (
            await repository.ExistsByUsernameAsync("hEFTY", CancellationToken.None),
            await repository.GetByUsernameAsync("hEFTY", CancellationToken.None),
            await repository.GetByEmailAsync("hefty@EXAMPLE.com", CancellationToken.None),
            await repository.GetKeysByUsernamesAsync(["hEFTY"], CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(exists, Is.True);
            Assert.That(byUsername?.Key, Is.EqualTo(johnny.Key));
            Assert.That(byUsername?.Username, Is.EqualTo("Hefty"), "the member carries the username as it is stored");
            Assert.That(byEmail.Select(member => member.Key), Is.EqualTo(new[] { johnny.Key }));
            Assert.That(keys, Is.EqualTo(new[] { johnny.Key }));
        });
    }

    [Test]
    public async Task A_Whole_Username_Or_Email_Matches_Whatever_Its_Case_Where_The_Columns_Are_Case_Sensitive()
    {
        if (BaseTestDatabase.IsSqlite())
        {
            Assert.Ignore("SQLite cannot change the collation of a column, and its text columns are created case-insensitive.");
        }

        Member johnny = await SaveNewMemberAsync("Johnny Hefty", "Hefty@Example.com", "Hefty");
        await ExecuteAsync(db => db.Database.ExecuteSqlRawAsync(
            $"""
            DROP INDEX [IX_{MemberDto.TableName}_{MemberDto.LoginNameColumnName}] ON [{MemberDto.TableName}];
            ALTER TABLE [{MemberDto.TableName}] ALTER COLUMN [{MemberDto.LoginNameColumnName}] nvarchar(1000) COLLATE Latin1_General_100_CS_AS NOT NULL;
            ALTER TABLE [{MemberDto.TableName}] ALTER COLUMN [{MemberDto.EmailColumnName}] nvarchar(1000) COLLATE Latin1_General_100_CS_AS NOT NULL;
            """));

        (IMember? byUsername, IEnumerable<IMember> byEmail, bool exists, IEnumerable<Guid> keys) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("hEFTY", CancellationToken.None),
            await repository.GetByEmailAsync("hefty@EXAMPLE.com", CancellationToken.None),
            await repository.ExistsByUsernameAsync("hEFTY", CancellationToken.None),
            await repository.GetKeysByUsernamesAsync(["hEFTY", "nobody"], CancellationToken.None)));
        (PagedModel<IMember> foundByUsername, PagedModel<IMember> foundByEmail, PagedModel<IMember> startingWith) = await WithRepositoryAsync(async repository =>
        (
            await repository.FindByUsernameAsync("hEFTY", StringPropertyMatchType.Exact, 0, 100, CancellationToken.None),
            await repository.FindByEmailAsync("hefty@EXAMPLE.com", StringPropertyMatchType.Exact, 0, 100, CancellationToken.None),
            await repository.FindByUsernameAsync("hEF", StringPropertyMatchType.StartsWith, 0, 100, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byUsername?.Key, Is.EqualTo(johnny.Key));
            Assert.That(byEmail.Select(member => member.Key), Is.EqualTo(new[] { johnny.Key }));
            Assert.That(exists, Is.True);
            Assert.That(keys, Is.EqualTo(new[] { johnny.Key }));
            Assert.That(foundByUsername.Items.Select(member => member.Key), Is.EqualTo(new[] { johnny.Key }));
            Assert.That(foundByEmail.Items.Select(member => member.Key), Is.EqualTo(new[] { johnny.Key }));
            Assert.That(startingWith.Total, Is.Zero, "a pattern is matched as the column's collation has it");
        });
    }

    [Test]
    public async Task GetByEmailAsync_Returns_Every_Member_With_The_Address_In_Sort_Order_Then_By_Id()
    {
        Member first = await SaveNewMemberAsync("First", "shared@example.com", "first");
        Member second = await SaveNewMemberAsync("Second", "Shared@Example.com", "second");
        Member third = await SaveNewMemberAsync("Third", "shared@example.com", "third");
        await SaveNewMemberAsync("Other", "other@example.com", "other");
        await SetSortOrderAsync(first, 7);
        await SetSortOrderAsync(second, 3);
        await SetSortOrderAsync(third, 3);

        (IEnumerable<IMember> found, IEnumerable<IMember> unknown) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByEmailAsync("shared@example.com", CancellationToken.None),
            await repository.GetByEmailAsync("nobody@example.com", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(
                found.Select(member => member.Username),
                Is.EqualTo(new[] { "second", "third", "first" }),
                "the lower sort order comes first, and of two members with the same sort order the one created first");
            Assert.That(found.First().GetValue<string>("title"), Is.EqualTo("Second member"));
            Assert.That(unknown, Is.Empty);
        });
    }

    [Test]
    public async Task CountAsync_Counts_Every_Member_The_Locked_Out_Ones_Or_The_Approved_Ones()
    {
        await SaveNewMemberAsync("Approved", "approved");
        await SaveNewMemberAsync("Approved too", "approved-too");
        await SaveNewMemberAsync("Approved and locked out", "approved-and-locked-out", member => member.IsLockedOut = true);
        await SaveNewMemberAsync("Locked out", "locked-out", member =>
        {
            member.IsApproved = false;
            member.IsLockedOut = true;
        });
        await SaveNewMemberAsync("Neither", "neither", member => member.IsApproved = false);
        Member withoutLockoutState = await SaveNewMemberAsync("Without a lockout state", "without-lockout-state", member => member.IsApproved = false);
        await ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == withoutLockoutState.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.IsLockedOut, (bool?)null)));
        await MemberService.AddRoleAsync("Editors", CancellationToken.None);

        (int all, int lockedOut, int approved) = await WithRepositoryAsync(async repository =>
        (
            await repository.CountAsync(MemberCountType.All, CancellationToken.None),
            await repository.CountAsync(MemberCountType.LockedOut, CancellationToken.None),
            await repository.CountAsync(MemberCountType.Approved, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(all, Is.EqualTo(6));
            Assert.That(lockedOut, Is.EqualTo(2), "a member without a lockout state is not locked out");
            Assert.That(approved, Is.EqualTo(3));
            Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                WithRepositoryAsync(repository => repository.CountAsync((MemberCountType)99, CancellationToken.None)));
        });
    }

    [Test]
    public async Task CountAsync_By_Member_Type_Alias_Counts_The_Members_Of_That_Type()
    {
        IMemberType otherType = await CreateMemberTypeAsync("otherMember", "Other Member");
        await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await SaveNewMemberAsync("Jane Doe", "jane");
        await SaveNewMemberAsync("Other", "other@example.com", "other", otherType);

        (int ofTheType, int ofTheOtherType, int ofAnUnknownType) = await WithRepositoryAsync(async repository =>
        (
            await repository.CountAsync(_memberType.Alias, CancellationToken.None),
            await repository.CountAsync(otherType.Alias, CancellationToken.None),
            await repository.CountAsync("unknownMember", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(ofTheType, Is.EqualTo(2));
            Assert.That(ofTheOtherType, Is.EqualTo(1));
            Assert.That(ofAnUnknownType, Is.Zero);
        });
    }

    [Test]
    public async Task GetKeysByUsernamesAsync_Returns_The_Keys_Of_The_Members_Found()
    {
        Member johnny = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        Member jane = await SaveNewMemberAsync("Jane Doe", "jane");
        await SaveNewMemberAsync("Left Out", "leftout");

        (IEnumerable<Guid> keys, IEnumerable<Guid> none) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetKeysByUsernamesAsync(["jane", "nobody", "hefty"], CancellationToken.None),
            await repository.GetKeysByUsernamesAsync([], CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.EquivalentTo(new[] { johnny.Key, jane.Key }));
            Assert.That(none, Is.Empty);
        });
    }

    [Test]
    public async Task GetKeysByUsernamesAsync_Looks_Up_More_Usernames_Than_One_Statement_Takes()
    {
        Member first = await SaveNewMemberAsync("First", "first");
        Member last = await SaveNewMemberAsync("Last", "last");
        List<string> usernames =
        [
            "first",
            .. Enumerable.Range(0, Constants.Sql.MaxParameterCount).Select(index => $"nobody{index}"),
            "FIRST",
            "last",
        ];

        IEnumerable<Guid> keys = await WithRepositoryAsync(repository =>
            repository.GetKeysByUsernamesAsync(usernames, CancellationToken.None));

        Assert.That(
            keys,
            Is.EquivalentTo(new[] { first.Key, last.Key }),
            "a member is found wherever its username is in the list, and once although two spellings of it are far apart");
    }

    [Test]
    public async Task GetByMemberGroupAsync_Returns_The_Members_Of_The_Group_Most_Recently_Updated_First_Then_By_Sort_Order_Then_By_Id()
    {
        var oldDate = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var sharedDate = new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc);
        var recentDate = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        Member oldest = await SaveNewMemberAsync("Oldest", "oldest");
        Member newest = await SaveNewMemberAsync("Newest", "newest");
        Member sortedLast = await SaveNewMemberAsync("Sorted last", "sorted-last");
        Member firstTwin = await SaveNewMemberAsync("First twin", "first-twin");
        Member secondTwin = await SaveNewMemberAsync("Second twin", "second-twin");
        Member ofAnotherGroup = await SaveNewMemberAsync("Of another group", "of-another-group");
        foreach (Member member in new[] { secondTwin, oldest, sortedLast, newest, firstTwin })
        {
            await MemberService.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None);
        }

        await MemberService.AssignRolesAsync([ofAnotherGroup.Key], ["Authors"], CancellationToken.None);
        await SetVersionDateAndSortOrderAsync(oldest, oldDate, 1);
        await SetVersionDateAndSortOrderAsync(newest, recentDate, 20);
        await SetVersionDateAndSortOrderAsync(sortedLast, sharedDate, 9);
        await SetVersionDateAndSortOrderAsync(firstTwin, sharedDate, 5);
        await SetVersionDateAndSortOrderAsync(secondTwin, sharedDate, 5);
        await SetVersionDateAndSortOrderAsync(ofAnotherGroup, recentDate.AddDays(1), 0);

        (IEnumerable<IMember> members, IEnumerable<IMember> byAnotherSpelling) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByMemberGroupAsync("Editors", CancellationToken.None),
            await repository.GetByMemberGroupAsync("eDITORS", CancellationToken.None)));

        string[] expected = ["newest", "first-twin", "second-twin", "sorted-last", "oldest"];
        Assert.Multiple(() =>
        {
            Assert.That(
                members.Select(member => member.Username),
                Is.EqualTo(expected),
                "the latest version date comes first; members updated at the same time follow their sort order, and those that share it too the order they were created in");
            Assert.That(members.First().GetValue<string>("title"), Is.EqualTo("Newest member"));
            Assert.That(byAnotherSpelling.Select(member => member.Username), Is.EqualTo(expected), "the group's name is matched as the column's collation does");
        });
    }

    [Test]
    public async Task GetByMemberGroupAsync_Returns_Nothing_When_No_Group_Has_The_Name_Or_The_Group_Has_No_Members()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await MemberService.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None);
        await MemberService.AddRoleAsync("Authors", CancellationToken.None);

        (IEnumerable<IMember> ofNoGroup, IEnumerable<IMember> ofAnEmptyGroup) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByMemberGroupAsync("Publishers", CancellationToken.None),
            await repository.GetByMemberGroupAsync("Authors", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(ofNoGroup, Is.Empty);
            Assert.That(ofAnEmptyGroup, Is.Empty);
        });
    }

    [TestCase(StringPropertyMatchType.Exact, "ANA", "ana")]
    [TestCase(StringPropertyMatchType.Contains, "ANA", "Banana,ana,canal,ANALOG")]
    [TestCase(StringPropertyMatchType.StartsWith, "ANA", "ana,ANALOG")]
    [TestCase(StringPropertyMatchType.EndsWith, "ANA", "Banana,ana")]
    [TestCase(StringPropertyMatchType.Wildcard, "_ANA%", "Banana,canal")]
    public async Task FindMembersInRoleAsync_Matches_The_Usernames_Of_The_Members_In_The_Role_By_Match_Type(
        StringPropertyMatchType matchType,
        string usernameToMatch,
        string expectedUsernames)
    {
        Member canal = await SaveNewMemberAsync("One", "canal");
        Member banana = await SaveNewMemberAsync("Two", "Banana");
        Member delta = await SaveNewMemberAsync("Three", "delta");
        Member analog = await SaveNewMemberAsync("Four", "ANALOG");
        Member ana = await SaveNewMemberAsync("Five", "ana");
        Member outsider = await SaveNewMemberAsync("Six", "anaconda");
        await MemberService.AssignRolesAsync([canal.Key, banana.Key, delta.Key, analog.Key, ana.Key], ["Editors"], CancellationToken.None);
        await MemberService.AssignRolesAsync([outsider.Key], ["Authors"], CancellationToken.None);
        await SetSortOrderAsync(banana, 1);
        await SetSortOrderAsync(ana, 2);
        await SetSortOrderAsync(delta, 3);
        await SetSortOrderAsync(canal, 4);
        await SetSortOrderAsync(analog, 4);
        await SetSortOrderAsync(outsider, 0);

        IEnumerable<IMember> found = await WithRepositoryAsync(repository =>
            repository.FindMembersInRoleAsync("editors", usernameToMatch, matchType, CancellationToken.None));

        Assert.That(
            found.Select(member => member.Username),
            Is.EqualTo(expectedUsernames.Split(',')),
            "only members of the role, in sort order and then in the order they were created");
    }

    [Test]
    public async Task FindMembersInRoleAsync_Returns_Nothing_When_No_Group_Has_The_Name()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await MemberService.AssignRolesAsync([member.Key], ["Editors"], CancellationToken.None);

        IEnumerable<IMember> found = await WithRepositoryAsync(repository =>
            repository.FindMembersInRoleAsync("Publishers", "hefty", StringPropertyMatchType.Exact, CancellationToken.None));

        Assert.That(found, Is.Empty);
    }

    [Test]
    public void A_Match_Type_That_Does_Not_Exist_Is_Rejected() =>
        Assert.Multiple(() =>
        {
            Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => WithRepositoryAsync(repository =>
                repository.FindMembersInRoleAsync("Editors", "hefty", (StringPropertyMatchType)99, CancellationToken.None)));
            Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => WithRepositoryAsync(repository =>
                repository.FindByUsernameAsync("hefty", (StringPropertyMatchType)99, 0, 10, CancellationToken.None)));
        });

    [TestCase(StringPropertyMatchType.Exact, "a%b", "a%b")]
    [TestCase(StringPropertyMatchType.Exact, "a_b", "a_b")]
    [TestCase(StringPropertyMatchType.Contains, "%", "a%b")]
    [TestCase(StringPropertyMatchType.Contains, "_", "a_b")]
    [TestCase(StringPropertyMatchType.Contains, @"\", @"a\b")]
    [TestCase(StringPropertyMatchType.Contains, "[x]", "a[x]b")]
    [TestCase(StringPropertyMatchType.StartsWith, "a%", "a%b")]
    [TestCase(StringPropertyMatchType.StartsWith, "a_", "a_b")]
    [TestCase(StringPropertyMatchType.EndsWith, "%b", "a%b")]
    [TestCase(StringPropertyMatchType.EndsWith, "_b", "a_b")]
    [TestCase(StringPropertyMatchType.Wildcard, "a%b", @"a%b,a_b,a\b,a[x]b,axb")]
    [TestCase(StringPropertyMatchType.Wildcard, "a_b", @"a%b,a_b,a\b,axb")]
    public async Task Only_A_Wildcard_Match_Reads_The_Value_As_A_Pattern(
        StringPropertyMatchType matchType,
        string value,
        string expectedUsernames)
    {
        Member[] members = await SaveMembersWithWildcardCharactersInTheirUsernamesAsync();
        await MemberService.AssignRolesAsync([.. members.Select(member => member.Key)], ["Editors"], CancellationToken.None);

        (IEnumerable<IMember> inRole, PagedModel<IMember> byUsername) = await WithRepositoryAsync(async repository =>
        (
            await repository.FindMembersInRoleAsync("Editors", value, matchType, CancellationToken.None),
            await repository.FindByUsernameAsync(value, matchType, 0, 100, CancellationToken.None)));

        string[] expected = expectedUsernames.Split(',');
        Assert.Multiple(() =>
        {
            Assert.That(inRole.Select(member => member.Username), Is.EquivalentTo(expected));
            Assert.That(byUsername.Items.Select(member => member.Username), Is.EquivalentTo(expected));
            Assert.That(byUsername.Total, Is.EqualTo(expected.Length));
        });
    }

    [TestCase(StringPropertyMatchType.Exact, "ANA", "m3")]
    [TestCase(StringPropertyMatchType.Contains, "ANA", "m3,m5,m2,m4")]
    [TestCase(StringPropertyMatchType.StartsWith, "ANA", "m3,m5")]
    [TestCase(StringPropertyMatchType.EndsWith, "ANA", "m3,m2")]
    [TestCase(StringPropertyMatchType.Wildcard, "_ANA%", "m2,m4")]
    public async Task FindByDisplayNameAsync_Matches_Names_By_Match_Type_In_Name_Order(StringPropertyMatchType matchType, string value, string expected)
    {
        Member[] members = await SaveMembersToFindAsync();

        PagedModel<IMember> found = await WithRepositoryAsync(repository =>
            repository.FindByDisplayNameAsync(value, matchType, 0, 100, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(found.Items, members), Is.EqualTo(expected));
            Assert.That(found.Total, Is.EqualTo(expected.Split(',').Length));
        });
    }

    [TestCase(StringPropertyMatchType.Exact, "ana@EXAMPLE.com", "m2")]
    [TestCase(StringPropertyMatchType.Contains, "ANA", "m2,m4,m5,m1")]
    [TestCase(StringPropertyMatchType.StartsWith, "ANA", "m2,m4")]
    [TestCase(StringPropertyMatchType.EndsWith, "ANA@example.com", "m2,m5")]
    [TestCase(StringPropertyMatchType.Wildcard, "_ANA%", "m5,m1")]
    public async Task FindByEmailAsync_Matches_Email_Addresses_By_Match_Type_In_Email_Order(StringPropertyMatchType matchType, string value, string expected)
    {
        Member[] members = await SaveMembersToFindAsync();

        PagedModel<IMember> found = await WithRepositoryAsync(repository =>
            repository.FindByEmailAsync(value, matchType, 0, 100, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(found.Items, members), Is.EqualTo(expected));
            Assert.That(found.Total, Is.EqualTo(expected.Split(',').Length));
        });
    }

    [TestCase(StringPropertyMatchType.Exact, "ANA", "m5")]
    [TestCase(StringPropertyMatchType.Contains, "ANA", "m5,m3,m1,m2")]
    [TestCase(StringPropertyMatchType.StartsWith, "ANA", "m5,m3")]
    [TestCase(StringPropertyMatchType.EndsWith, "ANA", "m5,m1")]
    [TestCase(StringPropertyMatchType.Wildcard, "_ANA%", "m1,m2")]
    public async Task FindByUsernameAsync_Matches_Usernames_By_Match_Type_In_Username_Order(StringPropertyMatchType matchType, string value, string expected)
    {
        Member[] members = await SaveMembersToFindAsync();

        PagedModel<IMember> found = await WithRepositoryAsync(repository =>
            repository.FindByUsernameAsync(value, matchType, 0, 100, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(found.Items, members), Is.EqualTo(expected));
            Assert.That(found.Total, Is.EqualTo(expected.Split(',').Length));
        });
    }

    [Test]
    public async Task The_Find_Members_Return_The_Requested_Page_Of_The_Matches_And_Their_Total()
    {
        Member[] members = await SaveMembersToFindAsync();

        (PagedModel<IMember> byName, PagedModel<IMember> byEmail, PagedModel<IMember> byUsername, PagedModel<IMember> lastPage, PagedModel<IMember> pastTheEnd, PagedModel<IMember> noMatch) =
            await WithRepositoryAsync(async repository =>
            (
                await repository.FindByDisplayNameAsync("ana", StringPropertyMatchType.Contains, 1, 2, CancellationToken.None),
                await repository.FindByEmailAsync("ana", StringPropertyMatchType.Contains, 1, 2, CancellationToken.None),
                await repository.FindByUsernameAsync("ana", StringPropertyMatchType.Contains, 1, 2, CancellationToken.None),
                await repository.FindByUsernameAsync("ana", StringPropertyMatchType.Contains, 3, 2, CancellationToken.None),
                await repository.FindByUsernameAsync("ana", StringPropertyMatchType.Contains, 4, 2, CancellationToken.None),
                await repository.FindByUsernameAsync("zulu", StringPropertyMatchType.Contains, 0, 2, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(byName.Items, members), Is.EqualTo("m5,m2"));
            Assert.That(Labels(byEmail.Items, members), Is.EqualTo("m4,m5"));
            Assert.That(Labels(byUsername.Items, members), Is.EqualTo("m3,m1"));
            Assert.That(Labels(lastPage.Items, members), Is.EqualTo("m2"));
            Assert.That(pastTheEnd.Items, Is.Empty);
            Assert.That(
                new[] { byName.Total, byEmail.Total, byUsername.Total, lastPage.Total, pastTheEnd.Total },
                Is.All.EqualTo(4),
                "the total is the number of matches, whatever the page");
            Assert.That(noMatch.Items, Is.Empty);
            Assert.That(noMatch.Total, Is.Zero);
        });
    }

    [Test]
    public async Task Members_With_The_Same_Name_Are_Found_Page_By_Page_In_The_Order_They_Were_Created()
    {
        Member[] members = await SaveMembersWithTheSameNameAsync();

        List<IMember> paged = await WithRepositoryAsync(async repository =>
        {
            var pages = new List<IMember>();
            for (var skip = 0; skip < members.Length + 2; skip += 2)
            {
                pages.AddRange((await repository.FindByDisplayNameAsync("Same", StringPropertyMatchType.Exact, skip, 2, CancellationToken.None)).Items);
            }

            return pages;
        });

        Assert.That(paged.Select(member => member.Username), Is.EqualTo(members.Select(member => member.Username)), "no member is repeated and none is left out");
    }

    [Test]
    public async Task GetPagedByFilterAsync_Filters_By_Member_Type_Member_Group_Approval_And_Lockout()
    {
        IMemberType otherType = await CreateMemberTypeAsync("otherMember", "Other Member");
        Member plain = await SaveNewMemberAsync("Plain", "plain");
        Member editor = await SaveNewMemberAsync("Editor", "editor");
        Member lockedOutEditor = await SaveNewMemberAsync("Locked out editor", "locked-out-editor", member => member.IsLockedOut = true);
        Member unapprovedAuthor = await SaveNewMemberAsync("Unapproved author", "unapproved-author", member => member.IsApproved = false);
        Member editorOfTheOtherType = await SaveNewMemberAsync("Editor of the other type", "other@example.com", "other", otherType);
        Member[] members = [plain, editor, lockedOutEditor, unapprovedAuthor, editorOfTheOtherType];
        await MemberService.AssignRolesAsync([editor.Key, lockedOutEditor.Key, editorOfTheOtherType.Key], ["Editors"], CancellationToken.None);
        await MemberService.AssignRolesAsync([unapprovedAuthor.Key], ["Authors"], CancellationToken.None);

        async Task<string> FilterAsync(MemberFilter filter)
        {
            PagedModel<IMember> page = await GetPageByFilterAsync(filter);
            return $"{page.Total}: {Labels(page.Items, members)}";
        }

        Assert.Multiple(async () =>
        {
            Assert.That(await FilterAsync(new MemberFilter()), Is.EqualTo("5: m1,m2,m3,m4,m5"));
            Assert.That(await FilterAsync(new MemberFilter { MemberTypeId = otherType.Key }), Is.EqualTo("1: m5"));
            Assert.That(await FilterAsync(new MemberFilter { MemberTypeId = Guid.NewGuid() }), Is.EqualTo("0: "));
            Assert.That(await FilterAsync(new MemberFilter { MemberGroupName = "eDITORS" }), Is.EqualTo("3: m2,m3,m5"));
            Assert.That(await FilterAsync(new MemberFilter { MemberGroupName = "Publishers" }), Is.EqualTo("0: "));
            Assert.That(await FilterAsync(new MemberFilter { MemberGroupName = " " }), Is.EqualTo("5: m1,m2,m3,m4,m5"), "a blank group name is no criterion");
            Assert.That(await FilterAsync(new MemberFilter { IsApproved = true }), Is.EqualTo("4: m1,m2,m3,m5"));
            Assert.That(await FilterAsync(new MemberFilter { IsApproved = false }), Is.EqualTo("1: m4"));
            Assert.That(await FilterAsync(new MemberFilter { IsLockedOut = true }), Is.EqualTo("1: m3"));
            Assert.That(await FilterAsync(new MemberFilter { IsLockedOut = false }), Is.EqualTo("4: m1,m2,m4,m5"));
            Assert.That(
                await FilterAsync(new MemberFilter { MemberTypeId = _memberType.Key, MemberGroupName = "Editors", IsApproved = true, IsLockedOut = false }),
                Is.EqualTo("1: m2"),
                "a member must meet every criterion given");
        });
    }

    [Test]
    public async Task GetPagedByFilterAsync_Treats_A_Member_Without_A_Lockout_State_As_Not_Locked_Out()
    {
        Member lockedOut = await SaveNewMemberAsync("Locked out", "locked-out", member => member.IsLockedOut = true);
        Member notLockedOut = await SaveNewMemberAsync("Not locked out", "not-locked-out");
        Member withoutLockoutState = await SaveNewMemberAsync("Without a lockout state", "without-lockout-state");
        Member[] members = [lockedOut, notLockedOut, withoutLockoutState];
        await ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == withoutLockoutState.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.IsLockedOut, (bool?)null)));

        PagedModel<IMember> lockedOutPage = await GetPageByFilterAsync(new MemberFilter { IsLockedOut = true });
        PagedModel<IMember> notLockedOutPage = await GetPageByFilterAsync(new MemberFilter { IsLockedOut = false });

        Assert.Multiple(() =>
        {
            Assert.That($"{lockedOutPage.Total}: {Labels(lockedOutPage.Items, members)}", Is.EqualTo("1: m1"));
            Assert.That($"{notLockedOutPage.Total}: {Labels(notLockedOutPage.Items, members)}", Is.EqualTo("2: m2,m3"));
        });
    }

    [Test]
    public async Task GetPagedByFilterAsync_Matches_The_Text_Against_Name_Email_And_Username_And_Against_The_Id_And_The_Key()
    {
        Member byName = await SaveNewMemberAsync("Hanako Sato", "first@example.com", "first");
        Member byEmail = await SaveNewMemberAsync("Second", "bANAna@example.com", "second");
        Member byUsername = await SaveNewMemberAsync("Third", "third@example.com", "Montana");
        Member byIdentity = await SaveNewMemberAsync("Fourth", "fourth@example.com", "fourth");
        Member[] members = [byName, byEmail, byUsername, byIdentity];

        async Task<string> FilterAsync(string text)
        {
            PagedModel<IMember> page = await GetPageByFilterAsync(new MemberFilter { Filter = text });
            return $"{page.Total}: {Labels(page.Items, members)}";
        }

        Assert.Multiple(async () =>
        {
            Assert.That(await FilterAsync("ANA"), Is.EqualTo("3: m1,m2,m3"), "the text is found anywhere in the name, the email address or the username, whatever its case");
            Assert.That(await FilterAsync(byIdentity.Id.ToString()), Is.EqualTo("1: m4"));
            Assert.That(await FilterAsync(byIdentity.Key.ToString()), Is.EqualTo("1: m4"));
            Assert.That(await FilterAsync(byIdentity.Key.ToString("N").ToUpperInvariant()), Is.EqualTo("1: m4"), "a key is recognized in any of its spellings");
            Assert.That(await FilterAsync(Guid.NewGuid().ToString()), Is.EqualTo("0: "));
            Assert.That(await FilterAsync("zulu"), Is.EqualTo("0: "));
            Assert.That(await FilterAsync(string.Empty), Is.EqualTo("4: m1,m2,m3,m4"), "every member contains the empty text");
        });
    }

    [TestCase("%", "a%b")]
    [TestCase("_", "a_b")]
    [TestCase(@"\", @"a\b")]
    [TestCase("[x]", "a[x]b")]
    [TestCase("a%b", "a%b")]
    public async Task GetPagedByFilterAsync_Matches_The_Text_Literally(string text, string expectedUsername)
    {
        await SaveMembersWithWildcardCharactersInTheirUsernamesAsync();

        PagedModel<IMember> page = await GetPageByFilterAsync(new MemberFilter { Filter = text });

        Assert.Multiple(() =>
        {
            Assert.That(page.Items.Select(member => member.Username), Is.EqualTo(new[] { expectedUsername }));
            Assert.That(page.Total, Is.EqualTo(1));
        });
    }

    [TestCase("userName", "m4,m1,m3,m2,m5", "m5,m2,m3,m1,m4")]
    [TestCase("name", "m3,m1,m4,m5,m2", "m2,m4,m5,m1,m3")]
    [TestCase("Email", "m3,m2,m4,m1,m5", "m5,m1,m4,m2,m3")]
    [TestCase("memberType", "m4,m5,m2,m3,m1", "m1,m3,m2,m4,m5")]
    public async Task GetPagedByFilterAsync_Orders_By_Username_Name_Email_Or_Member_Type_Then_Name(string orderBy, string expectedAscending, string expectedDescending)
    {
        IMemberType zuluType = await CreateMemberTypeAsync("zuluMember", "Zulu Members");
        IMemberType alphaType = await CreateMemberTypeAsync("alphaMember", "Alpha Members");
        Member[] members =
        [
            await SaveNewMemberAsync("Bravo", "d@example.com", "b", zuluType),
            await SaveNewMemberAsync("Delta", "b@example.com", "d", alphaType),
            await SaveNewMemberAsync("Alpha", "a@example.com", "c", zuluType),
            await SaveNewMemberAsync("Charlie", "c@example.com", "a", alphaType),
            await SaveNewMemberAsync("Charlie", "e@example.com", "e", alphaType),
        ];

        PagedModel<IMember> ascending = await GetPageByFilterAsync(new MemberFilter(), Ordering.By(orderBy));
        PagedModel<IMember> descending = await GetPageByFilterAsync(new MemberFilter(), Ordering.By(orderBy, Direction.Descending));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(ascending.Items, members), Is.EqualTo(expectedAscending));
            Assert.That(
                Labels(descending.Items, members),
                Is.EqualTo(expectedDescending),
                "members with equal values stay in the order they were created in, whatever the direction");
        });
    }

    [Test]
    public async Task GetPagedByFilterAsync_Without_An_Ordering_Returns_The_Members_In_The_Order_They_Were_Created()
    {
        Member[] members =
        [
            await SaveNewMemberAsync("Charlie", "c"),
            await SaveNewMemberAsync("Alpha", "b"),
            await SaveNewMemberAsync("Bravo", "a"),
        ];
        await SetSortOrderAsync(members[0], 2);
        await SetSortOrderAsync(members[1], 3);
        await SetSortOrderAsync(members[2], 1);

        PagedModel<IMember> withoutOrdering = await GetPageByFilterAsync(new MemberFilter(), ordering: null);
        PagedModel<IMember> withABlankField = await GetPageByFilterAsync(new MemberFilter(), new Ordering(" ", Direction.Descending));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(withoutOrdering.Items, members), Is.EqualTo("m1,m2,m3"));
            Assert.That(Labels(withABlankField.Items, members), Is.EqualTo("m1,m2,m3"));
        });
    }

    [TestCase("lastLoginDate")]
    [TestCase("isApproved")]
    [TestCase("sortOrder")]
    public async Task GetPagedByFilterAsync_Rejects_A_Field_It_Cannot_Order_By(string orderBy)
    {
        await SaveNewMemberAsync("Johnny Hefty", "hefty");

        Assert.ThrowsAsync<NotSupportedException>(() => GetPageByFilterAsync(new MemberFilter(), Ordering.By(orderBy)));
    }

    [Test]
    public async Task GetPagedByFilterAsync_Skips_And_Takes_Exactly_The_Numbers_Asked_For()
    {
        var members = new List<Member>();
        foreach (string username in new[] { "g", "f", "e", "d", "c", "b", "a" })
        {
            members.Add(await SaveNewMemberAsync($"Member {username}", username));
        }

        async Task<string> PageAsync(int skip, int take)
        {
            PagedModel<IMember> page = await GetPageByFilterAsync(new MemberFilter(), Ordering.By("username"), skip, take);
            return $"{page.Total}: {string.Join(",", page.Items.Select(member => member.Username))}";
        }

        Assert.Multiple(async () =>
        {
            Assert.That(await PageAsync(0, 3), Is.EqualTo("7: a,b,c"));
            Assert.That(await PageAsync(3, 2), Is.EqualTo("7: d,e"), "a skip that is not a multiple of the page size is not rounded down to one");
            Assert.That(await PageAsync(5, 4), Is.EqualTo("7: f,g"));
            Assert.That(await PageAsync(7, 2), Is.EqualTo("7: "));
        });
    }

    [TestCase(null, Direction.Ascending)]
    [TestCase("name", Direction.Ascending)]
    [TestCase("name", Direction.Descending)]
    [TestCase("memberType", Direction.Ascending)]
    [TestCase("memberType", Direction.Descending)]
    public async Task GetPagedByFilterAsync_Pages_Through_Members_With_Equal_Values_In_The_Order_They_Were_Created(string? orderBy, Direction direction)
    {
        Member[] members = await SaveMembersWithTheSameNameAsync();
        Ordering? ordering = orderBy is null ? null : Ordering.By(orderBy, direction);

        var paged = new List<IMember>();
        for (var skip = 0; skip < members.Length + 2; skip += 2)
        {
            paged.AddRange((await GetPageByFilterAsync(new MemberFilter(), ordering, skip, 2)).Items);
        }

        Assert.That(paged.Select(member => member.Username), Is.EqualTo(members.Select(member => member.Username)), "no member is repeated and none is left out");
    }

    [Test]
    public async Task A_Role_Is_Held_Through_Any_Group_With_Its_Name_And_A_Member_Of_Several_Is_Found_Once()
    {
        Member ofBoth = await SaveNewMemberAsync("Of both", "of-both");
        Member ofTheSecond = await SaveNewMemberAsync("Of the second", "of-the-second");
        await SaveNewMemberAsync("Of neither", "of-neither");
        var firstGroup = new MemberGroup { Name = "Editors" };
        var secondGroup = new MemberGroup { Name = "editors" };
        using (ICoreScope scope = ScopeProvider.CreateScope())
        {
            IAsyncMemberGroupRepository memberGroupRepository = GetRequiredService<IAsyncMemberGroupRepository>();
            await memberGroupRepository.SaveAsync(firstGroup, CancellationToken.None);
            await memberGroupRepository.SaveAsync(secondGroup, CancellationToken.None);
            scope.Complete();
        }

        await ExecuteAsync(db =>
        {
            db.Member2MemberGroups.AddRange(
                new Member2MemberGroupDto { Member = ofBoth.Id, MemberGroup = firstGroup.Id },
                new Member2MemberGroupDto { Member = ofBoth.Id, MemberGroup = secondGroup.Id },
                new Member2MemberGroupDto { Member = ofTheSecond.Id, MemberGroup = secondGroup.Id });
            return db.SaveChangesAsync();
        });

        (IEnumerable<IMember> ofTheGroup, IEnumerable<IMember> inRole, PagedModel<IMember> filtered) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByMemberGroupAsync("Editors", CancellationToken.None),
            await repository.FindMembersInRoleAsync("Editors", "of-", StringPropertyMatchType.StartsWith, CancellationToken.None),
            await repository.GetPagedByFilterAsync(new MemberFilter { MemberGroupName = "Editors" }, 0, 100, null, CancellationToken.None)));

        string[] expected = ["of-both", "of-the-second"];
        Assert.Multiple(() =>
        {
            Assert.That(ofTheGroup.Select(member => member.Username), Is.EquivalentTo(expected));
            Assert.That(inRole.Select(member => member.Username), Is.EqualTo(expected));
            Assert.That(filtered.Items.Select(member => member.Username), Is.EqualTo(expected));
            Assert.That(filtered.Total, Is.EqualTo(2));
        });
    }

    [TestCase("email", "m3,m2,m4,m1", "m1,m4,m2,m3")]
    [TestCase("loginName", "m4,m1,m3,m2", "m2,m3,m1,m4")]
    [TestCase("userName", "m4,m1,m3,m2", "m2,m3,m1,m4")]
    [TestCase("failedPasswordAttempts", "m2,m4,m1,m3", "m3,m1,m4,m2")]
    [TestCase("approved", "m3,m1,m2,m4", "m1,m2,m4,m3")]
    [TestCase("lockedOut", "m1,m3,m4,m2", "m2,m1,m3,m4")]
    [TestCase("lastLockoutDate", "m3,m1,m4,m2", "m2,m4,m1,m3")]
    [TestCase("lastLoginDate", "m4,m2,m3,m1", "m1,m3,m2,m4")]
    [TestCase("lastPasswordChangeDate", "m1,m4,m3,m2", "m2,m3,m4,m1")]
    public async Task Paged_Reads_Order_By_The_Fields_Only_Members_Have(string orderBy, string expectedAscending, string expectedDescending)
    {
        static DateTime Day(int day) => new(2026, 1, day, 12, 0, 0, DateTimeKind.Utc);

        static Action<Member> Account(int failedPasswordAttempts, bool approved, bool lockedOut, int lastLockoutDay, int lastLoginDay, int lastPasswordChangeDay) =>
            member =>
            {
                member.FailedPasswordAttempts = failedPasswordAttempts;
                member.IsApproved = approved;
                member.IsLockedOut = lockedOut;
                member.LastLockoutDate = Day(lastLockoutDay);
                member.LastLoginDate = Day(lastLoginDay);
                member.LastPasswordChangeDate = Day(lastPasswordChangeDay);
            };

        Member[] members =
        [
            await SaveNewMemberAsync("One", "d@example.com", "b", configure: Account(3, approved: true, lockedOut: false, lastLockoutDay: 2, lastLoginDay: 4, lastPasswordChangeDay: 1)),
            await SaveNewMemberAsync("Two", "b@example.com", "d", configure: Account(1, approved: true, lockedOut: true, lastLockoutDay: 4, lastLoginDay: 2, lastPasswordChangeDay: 4)),
            await SaveNewMemberAsync("Three", "a@example.com", "c", configure: Account(4, approved: false, lockedOut: false, lastLockoutDay: 1, lastLoginDay: 3, lastPasswordChangeDay: 3)),
            await SaveNewMemberAsync("Four", "c@example.com", "a", configure: Account(2, approved: true, lockedOut: false, lastLockoutDay: 3, lastLoginDay: 1, lastPasswordChangeDay: 2)),
        ];

        (PagedModel<IMember> ascending, PagedModel<IMember> descending, PagedModel<IMember> ofTheType) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetChildrenAsync(null, 0, 100, null, Ordering.By(orderBy), CancellationToken.None),
            await repository.GetChildrenAsync(null, 0, 100, null, Ordering.By(orderBy, Direction.Descending), CancellationToken.None),
            await repository.GetPagedOfContentTypesAsync([_memberType.Key], 0, 100, Ordering.By(orderBy), CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(Labels(ascending.Items, members), Is.EqualTo(expectedAscending));
            Assert.That(Labels(descending.Items, members), Is.EqualTo(expectedDescending));
            Assert.That(Labels(ofTheType.Items, members), Is.EqualTo(expectedAscending));
        });
    }

    [Test]
    public async Task Paged_Reads_Still_Order_By_The_Fields_Every_Kind_Has_And_By_Property_Values()
    {
        Member[] members =
        [
            await SaveNewMemberAsync("Bravo", "bravo", member => member.SetValue("title", "yankee")),
            await SaveNewMemberAsync("Charlie", "charlie", member => member.SetValue("title", "xray")),
            await SaveNewMemberAsync("Alpha", "alpha", member => member.SetValue("title", "zulu")),
        ];

        async Task<string> PageAsync(Ordering ordering) =>
            Labels((await WithRepositoryAsync(repository => repository.GetChildrenAsync(null, 0, 100, null, ordering, CancellationToken.None))).Items, members);

        Assert.Multiple(async () =>
        {
            Assert.That(await PageAsync(Ordering.By("name")), Is.EqualTo("m3,m1,m2"));
            Assert.That(await PageAsync(Ordering.By("name", Direction.Descending)), Is.EqualTo("m2,m1,m3"));
            Assert.That(await PageAsync(Ordering.By("title", isCustomField: true)), Is.EqualTo("m2,m1,m3"));
            Assert.That(await PageAsync(Ordering.By("title", Direction.Descending, isCustomField: true)), Is.EqualTo("m3,m1,m2"));
            Assert.ThrowsAsync<NotSupportedException>(() => PageAsync(Ordering.By("noSuchField")), "a field neither members nor the shared list know is still rejected");
        });
    }

    private static void VerifyRefreshNotifications(Mock<IEventAggregator> eventAggregator, Times times, string after) =>
#pragma warning disable CS0618 // Type or member is obsolete
        eventAggregator.Verify(x => x.Publish(It.IsAny<MemberRefreshNotification>()), times, $"after {after}");
#pragma warning restore CS0618

    private AsyncMemberRepository CreateRepository(IEventAggregator eventAggregator) => new(
        GetRequiredService<IEFCoreScopeAccessor<UmbracoDbContext>>(),
        AppCaches.Disabled,
        LoggerFactory,
        GetRequiredService<ILanguageRepository>(),
        GetRequiredService<IRelationRepository>(),
        GetRequiredService<IRelationTypeRepository>(),
        GetRequiredService<PropertyEditorCollection>(),
        GetRequiredService<DataValueReferenceFactoryCollection>(),
        GetRequiredService<IDataTypeService>(),
        eventAggregator,
        Mock.Of<IRepositoryCacheVersionService>(),
        Mock.Of<ICacheSyncService>(),
        GetRequiredService<IMemberTypeRepository>(),
        GetRequiredService<IIdKeyMap>(),
        GetRequiredService<ITagRepository>(),
        GetRequiredService<IJsonSerializer>(),
        GetRequiredService<IPasswordHasher>(),
        GetRequiredService<IOptions<SecuritySettings>>());

    private string DefaultPasswordConfiguration() =>
        GetRequiredService<IJsonSerializer>().Serialize(new PersistedPasswordSettings
        {
            HashAlgorithm = GetRequiredService<IOptions<SecuritySettings>>().Value.MemberPassword.HashAlgorithmType,
        });

    private async Task<IMember> CreateMemberAsync(string name, string username)
    {
        Member member = MemberBuilder.CreateSimpleMember(_memberType, name, $"{username}@example.com", "secret", username);
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);
        return member;
    }

    private Member BuildMember(string name, string username, string password = "secret") =>
        MemberBuilder.CreateSimpleMember(_memberType, name, $"{username}@example.com", password, username);

    private async Task<Member> SaveNewMemberAsync(string name, string username)
    {
        Member member = BuildMember(name, username);
        await SaveAsync(member);
        return member;
    }

    private async Task<Member> SaveNewMemberAsync(string name, string username, Action<Member> configure)
    {
        Member member = BuildMember(name, username);
        configure(member);
        await SaveAsync(member);
        return member;
    }

    private async Task<Member> SaveNewMemberAsync(string name, string email, string username, IMemberType? memberType = null, Action<Member>? configure = null)
    {
        Member member = MemberBuilder.CreateSimpleMember(memberType ?? _memberType, name, email, "secret", username);
        configure?.Invoke(member);
        await SaveAsync(member);
        return member;
    }

    // Each of the three texts puts the members in another order, and none of them in the order they are created in.
    private async Task<Member[]> SaveMembersToFindAsync() =>
    [
        await SaveNewMemberAsync("Delta", "canal@example.com", "banana"),
        await SaveNewMemberAsync("banana", "ANA@example.com", "Canal"),
        await SaveNewMemberAsync("Ana", "delta@example.com", "ANALOG"),
        await SaveNewMemberAsync("Canal", "Analog@example.com", "delta"),
        await SaveNewMemberAsync("ANALOG", "banana@example.com", "ana"),
    ];

    private async Task<Member[]> SaveMembersWithWildcardCharactersInTheirUsernamesAsync() =>
    [
        await SaveNewMemberAsync("One", "one@example.com", "a%b"),
        await SaveNewMemberAsync("Two", "two@example.com", "a_b"),
        await SaveNewMemberAsync("Three", "three@example.com", @"a\b"),
        await SaveNewMemberAsync("Four", "four@example.com", "a[x]b"),
        await SaveNewMemberAsync("Five", "five@example.com", "axb"),
    ];

    // The sort orders run against the order of creation, so that an order by id is not the one the rows happen
    // to be stored in.
    private async Task<Member[]> SaveMembersWithTheSameNameAsync()
    {
        var members = new Member[5];
        for (var index = 0; index < members.Length; index++)
        {
            members[index] = await SaveNewMemberAsync("Same", $"same-{index}");
            await SetSortOrderAsync(members[index], members.Length - index);
        }

        return members;
    }

    private async Task<IMemberType> CreateMemberTypeAsync(string alias, string name)
    {
        IMemberType memberType = MemberTypeBuilder.CreateSimpleMemberType(alias, name);
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        return memberType;
    }

    private Task SetSortOrderAsync(IMember member, int sortOrder) =>
        ExecuteAsync(db => db.Nodes
            .Where(node => node.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(node => node.SortOrder, sortOrder)));

    private async Task SetVersionDateAndSortOrderAsync(IMember member, DateTime versionDate, int sortOrder)
    {
        await SetSortOrderAsync(member, sortOrder);
        await ExecuteAsync(db => db.ContentVersions
            .Where(contentVersion => contentVersion.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(contentVersion => contentVersion.VersionDate, versionDate)));
    }

    private Task<PagedModel<IMember>> GetPageByFilterAsync(MemberFilter filter, Ordering? ordering = null, int skip = 0, int take = 100) =>
        WithRepositoryAsync(repository => repository.GetPagedByFilterAsync(filter, skip, take, ordering, CancellationToken.None));

    // Names the members found after their place in the order they were created in: "m1" for the first.
    private static string Labels(IEnumerable<IMember> found, IReadOnlyList<IMember> membersInCreationOrder) =>
        string.Join(",", found.Select(member => $"m{membersInCreationOrder.Select(created => created.Key).ToList().IndexOf(member.Key) + 1}"));

    private Task SaveAsync(IMember member) =>
        WithRepositoryAsync(async repository =>
        {
            await repository.SaveAsync(member, CancellationToken.None);
            return true;
        });

    private Task<MemberDto> ReadMemberRowAsync(int nodeId) =>
        ExecuteAsync(db => db.Members.SingleAsync(row => row.NodeId == nodeId));

    // Gives every column of the row a value the entity does not carry, so that a column a write leaves alone is
    // told apart from one it writes.
    private Task StoreOtherValuesInEveryMemberColumnAsync(int nodeId) =>
        ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == nodeId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(row => row.Email, "stored@example.com")
                .SetProperty(row => row.LoginName, "stored")
                .SetProperty(row => row.Password, "stored-password")
                .SetProperty(row => row.PasswordConfig, "{\"hashAlgorithm\":\"stored\"}")
                .SetProperty(row => row.SecurityStampToken, "stored-stamp")
                .SetProperty(row => row.EmailConfirmedDate, _storedDate)
                .SetProperty(row => row.FailedPasswordAttempts, 7)
                .SetProperty(row => row.IsLockedOut, true)
                .SetProperty(row => row.IsApproved, false)
                .SetProperty(row => row.LastLoginDate, _storedDate)
                .SetProperty(row => row.LastLockoutDate, _storedDate)
                .SetProperty(row => row.LastPasswordChangeDate, _storedDate)));

    private async Task<IMemberType> CreateTaggedMemberTypeAsync()
    {
        IMemberType taggedType = new MemberTypeBuilder()
            .WithAlias("taggedMember")
            .WithName("Tagged Member")
            .AddPropertyGroup()
            .WithAlias("content")
            .WithName("Content")
            .AddPropertyType()
            .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.Tags)
            .WithValueStorageType(ValueStorageType.Nvarchar)
            .WithAlias("tags")
            .WithName("Tags")
            .WithDataTypeId(Constants.DataTypes.Tags)
            .Done()
            .Done()
            .Build();
        await MemberTypeService.CreateAsync(taggedType, Constants.Security.SuperUserKey);
        return taggedType;
    }

    private static Member BuildTaggedMember(IMemberType taggedType, string name, string username, string tags) =>
        new MemberBuilder()
            .WithMemberType(taggedType)
            .WithName(name)
            .WithEmail($"{username}@example.com")
            .WithLogin(username, "secret")
            .AddPropertyData()
            .WithKeyValue("tags", tags)
            .Done()
            .Build();

    private Task<List<string>> ReadTagsAsync(int nodeId) =>
        ExecuteAsync(db => db.TagRelationships
            .Where(tagRelationship => tagRelationship.NodeId == nodeId)
            .Join(db.Tags, tagRelationship => tagRelationship.TagId, tag => tag.Id, (tagRelationship, tag) => tag.Text)
            .ToListAsync());

    private Task<MemberRowCounts> CountMemberRowsAsync(IMember member, int externalLoginId)
    {
        int nodeId = member.Id;
        Guid key = member.Key;
        int versionId = member.VersionId;

        return ExecuteAsync(async db => new MemberRowCounts(
            Notifications: await db.User2NodeNotifies.CountAsync(notification => notification.NodeId == nodeId),
            RelationsAsParent: await db.Relations.CountAsync(relation => relation.ParentId == nodeId),
            RelationsAsChild: await db.Relations.CountAsync(relation => relation.ChildId == nodeId),
            TagRelationships: await db.TagRelationships.CountAsync(tagRelationship => tagRelationship.NodeId == nodeId),
            PropertyData: await db.PropertyData.CountAsync(propertyData => propertyData.VersionId == versionId),
            ExternalLoginTokens: await db.ExternalLoginTokens.CountAsync(token => token.ExternalLoginId == externalLoginId),
            ExternalLogins: await db.ExternalLogins.CountAsync(externalLogin => externalLogin.UserOrMemberKey == key),
            GroupLinks: await db.Member2MemberGroups.CountAsync(link => link.Member == nodeId),
            MemberRows: await db.Members.CountAsync(row => row.NodeId == nodeId),
            ContentVersions: await db.ContentVersions.CountAsync(contentVersion => contentVersion.NodeId == nodeId),
            ContentRows: await db.Content.CountAsync(content => content.NodeId == nodeId),
            Nodes: await db.Nodes.CountAsync(node => node.NodeId == nodeId)));
    }

    private async Task<T> WithRepositoryAsync<T>(Func<IAsyncMemberRepository, Task<T>> action)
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

    private sealed record MemberRowCounts(
        int Notifications,
        int RelationsAsParent,
        int RelationsAsChild,
        int TagRelationships,
        int PropertyData,
        int ExternalLoginTokens,
        int ExternalLogins,
        int GroupLinks,
        int MemberRows,
        int ContentVersions,
        int ContentRows,
        int Nodes);
}
