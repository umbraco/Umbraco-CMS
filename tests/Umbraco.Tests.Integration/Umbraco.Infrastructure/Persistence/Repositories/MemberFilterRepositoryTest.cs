using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MemberFilterRepositoryTest : UmbracoIntegrationTest
{
    private const int CreatorUserId = -1;

    private static readonly DateTime _loggedIn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
    private static readonly DateTime _lockedOut = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
    private static readonly DateTime _passwordChanged = new(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);

    private IMemberType _memberType = null!;

    private IMemberFilterRepository Repository => GetRequiredService<IMemberFilterRepository>();

    private IAsyncMemberRepository MemberRepository => GetRequiredService<IAsyncMemberRepository>();

    private IExternalMemberRepository ExternalMemberRepository => GetRequiredService<IExternalMemberRepository>();

    private IAsyncMemberGroupRepository MemberGroupRepository => GetRequiredService<IAsyncMemberGroupRepository>();

    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    [SetUp]
    public async Task CreateMemberType()
    {
        _memberType = MemberTypeBuilder.CreateSimpleMemberType("filterMember", "Filter Member");
        await MemberTypeService.CreateAsync(_memberType, Constants.Security.SuperUserKey);
    }

    [TestCase(Direction.Ascending)]
    [TestCase(Direction.Descending)]
    public async Task Members_With_Equal_Values_Are_Paged_By_Key_Across_Both_Stores_Without_A_Repeat_Or_A_Gap(Direction direction)
    {
        // The keys sort the same way as text, as a .NET Guid and as a SQL Server uniqueidentifier, and the
        // two stores take turns, so no order a store returns its rows in by itself gives the expected one.
        Guid[] keys = [.. Enumerable.Range(1, 6).Select(number => new Guid($"00000000-0000-0000-0000-00000000000{number}"))];
        await CreateContentMemberAsync("c5", key: keys[4], name: "Same Name");
        await CreateExternalMemberAsync("e2", key: keys[1], name: "Same Name");
        await CreateContentMemberAsync("c1", key: keys[0], name: "Same Name");
        await CreateExternalMemberAsync("e6", key: keys[5], name: "Same Name");
        await CreateContentMemberAsync("c3", key: keys[2], name: "Same Name");
        await CreateExternalMemberAsync("e4", key: keys[3], name: "Same Name");

        List<Guid> paged = [];
        for (var skip = 0; skip < keys.Length; skip += 2)
        {
            PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter(), Ordering.By("name", direction), skip, 2);
            Assert.That(page.Total, Is.EqualTo(keys.Length));
            paged.AddRange(page.Items.Select(item => item.Key));
        }

        Assert.That(paged, Is.EqualTo(keys));
    }

    [TestCase("email", "c-two,e-one,c-three,e-four")]
    [TestCase("EMAIL", "c-two,e-one,c-three,e-four")]
    [TestCase("name", "e-four,c-three,c-two,e-one")]
    [TestCase("isApproved", "c-three,e-four,c-two,e-one")]
    [TestCase("isLockedOut", "c-three,e-one,e-four,c-two")]
    [TestCase("lastLoginDate", "e-one,c-three,e-four,c-two")]
    [TestCase("username", "c-three,c-two,e-four,e-one")]
    [TestCase("anything else", "c-three,c-two,e-four,e-one")]
    public async Task The_Page_Is_Ordered_By_The_Given_Field_Across_Both_Stores_And_By_Username_For_Any_Other(string orderBy, string expectedUsernames)
    {
        // Each field puts the four members in an order of its own; where two of them share a value, the
        // keys decide.
        Guid[] keys = [.. Enumerable.Range(1, 4).Select(number => new Guid($"00000000-0000-0000-0000-00000000000{number}"))];
        IMember two = await CreateContentMemberAsync("c-two", key: keys[2], name: "Charlie", email: "a@example.com");
        IMember three = await CreateContentMemberAsync("c-three", key: keys[0], name: "Bravo", email: "c@example.com");
        await CreateExternalMemberAsync("e-one", key: keys[3], name: "Delta", email: "b@example.com", isApproved: true, isLockedOut: false, lastLoginDate: _loggedIn);
        await CreateExternalMemberAsync("e-four", key: keys[1], name: "Alpha", email: "d@example.com", isApproved: false, isLockedOut: true, lastLoginDate: _loggedIn.AddDays(2));
        await SetMemberStateAsync(two, isApproved: true, isLockedOut: true, lastLoginDate: _loggedIn.AddDays(3));
        await SetMemberStateAsync(three, isApproved: false, isLockedOut: false, lastLoginDate: _loggedIn.AddDays(1));

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter(), Ordering.By(orderBy));

        Assert.That(string.Join(",", page.Items.Select(item => item.UserName)), Is.EqualTo(expectedUsernames));
    }

    [Test]
    public async Task Descending_Reverses_The_Values_And_Keeps_Equal_Values_In_Key_Order()
    {
        Guid[] keys = [.. Enumerable.Range(1, 4).Select(number => new Guid($"00000000-0000-0000-0000-00000000000{number}"))];
        await CreateExternalMemberAsync("approved-2", key: keys[1], isApproved: true);
        await CreateExternalMemberAsync("unapproved-3", key: keys[2], isApproved: false);
        IMember approved = await CreateContentMemberAsync("approved-4", key: keys[3]);
        IMember unapproved = await CreateContentMemberAsync("unapproved-1", key: keys[0]);
        await SetMemberStateAsync(approved, isApproved: true, isLockedOut: false, lastLoginDate: null);
        await SetMemberStateAsync(unapproved, isApproved: false, isLockedOut: false, lastLoginDate: null);

        PagedModel<MemberFilterItem> descending = await GetPageAsync(new MemberFilter(), Ordering.By("isApproved", Direction.Descending));

        Assert.That(
            descending.Items.Select(item => item.UserName),
            Is.EqualTo(new[] { "approved-2", "approved-4", "unapproved-1", "unapproved-3" }));
    }

    [Test]
    public async Task Each_Item_Carries_The_Values_Of_Its_Store_With_Dates_In_Utc_And_Its_Group_Keys()
    {
        IMemberGroup editors = await CreateGroupAsync("Editors");
        IMemberGroup writers = await CreateGroupAsync("Writers");
        IMember content = await CreateContentMemberAsync("content", name: "Content Member");
        await SetMemberStateAsync(content, isApproved: false, isLockedOut: true, lastLoginDate: _loggedIn, lastLockoutDate: _lockedOut, lastPasswordChangeDate: _passwordChanged);
        ExternalMemberIdentity external = await CreateExternalMemberAsync("external", name: "External Member", isApproved: false, isLockedOut: true, lastLoginDate: _loggedIn, lastLockoutDate: _lockedOut);
        await WithScopeAsync(async () =>
        {
            await MemberGroupRepository.AssignRolesAsync([content.Key], ["Editors", "Writers"], CancellationToken.None);
            await ExternalMemberRepository.AssignRolesAsync(external.Key, [writers.Key], CancellationToken.None);
        });

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter(), Ordering.By("username"));

        MemberFilterItem contentItem = page.Items.Single(item => item.Key == content.Key);
        MemberFilterItem externalItem = page.Items.Single(item => item.Key == external.Key);
        Assert.Multiple(() =>
        {
            Assert.That(contentItem.Email, Is.EqualTo("content@example.com"));
            Assert.That(contentItem.UserName, Is.EqualTo("content"));
            Assert.That(contentItem.Name, Is.EqualTo("Content Member"));
            Assert.That(contentItem.IsApproved, Is.False);
            Assert.That(contentItem.IsLockedOut, Is.True);
            Assert.That(contentItem.LastLoginDate, Is.EqualTo(_loggedIn));
            Assert.That(contentItem.LastLoginDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(contentItem.LastLockoutDate, Is.EqualTo(_lockedOut));
            Assert.That(contentItem.LastLockoutDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(contentItem.LastPasswordChangeDate, Is.EqualTo(_passwordChanged));
            Assert.That(contentItem.LastPasswordChangeDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(contentItem.IsExternalOnly, Is.False);
            Assert.That(contentItem.Kind, Is.EqualTo(MemberKind.Default));
            Assert.That(contentItem.MemberTypeKey, Is.EqualTo(_memberType.Key));
            Assert.That(contentItem.MemberTypeName, Is.EqualTo("Filter Member"));
            Assert.That(contentItem.MemberTypeIcon, Is.EqualTo(_memberType.Icon));
            Assert.That(contentItem.Groups, Is.EqualTo(new[] { editors.Key, writers.Key }));

            Assert.That(externalItem.Email, Is.EqualTo("external@example.com"));
            Assert.That(externalItem.UserName, Is.EqualTo("external"));
            Assert.That(externalItem.Name, Is.EqualTo("External Member"));
            Assert.That(externalItem.IsApproved, Is.False);
            Assert.That(externalItem.IsLockedOut, Is.True);
            Assert.That(externalItem.LastLoginDate, Is.EqualTo(_loggedIn));
            Assert.That(externalItem.LastLoginDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(externalItem.LastLockoutDate, Is.EqualTo(_lockedOut));
            Assert.That(externalItem.LastLockoutDate!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(externalItem.LastPasswordChangeDate, Is.Null);
            Assert.That(externalItem.IsExternalOnly, Is.True);
            Assert.That(externalItem.Kind, Is.EqualTo(MemberKind.ExternalOnly));
            Assert.That(externalItem.MemberTypeKey, Is.Null);
            Assert.That(externalItem.MemberTypeName, Is.Null);
            Assert.That(externalItem.MemberTypeIcon, Is.Null);
            Assert.That(externalItem.Groups, Is.EqualTo(new[] { writers.Key }));
        });
    }

    [Test]
    public async Task A_Content_Member_Without_A_Lockout_Value_Is_Filtered_Shown_And_Ordered_As_Not_Locked_Out()
    {
        Guid[] keys = [.. Enumerable.Range(1, 3).Select(number => new Guid($"00000000-0000-0000-0000-00000000000{number}"))];
        IMember unset = await CreateContentMemberAsync("unset", key: keys[1]);
        IMember locked = await CreateContentMemberAsync("locked", key: keys[2]);
        await CreateExternalMemberAsync("open", key: keys[0], isLockedOut: false);
        await ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == unset.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.IsLockedOut, (bool?)null)));
        await SetMemberStateAsync(locked, isApproved: true, isLockedOut: true, lastLoginDate: null);

        PagedModel<MemberFilterItem> notLockedOut = await GetPageAsync(new MemberFilter { IsLockedOut = false }, Ordering.By("username"));
        PagedModel<MemberFilterItem> lockedOut = await GetPageAsync(new MemberFilter { IsLockedOut = true }, Ordering.By("username"));
        PagedModel<MemberFilterItem> byLockout = await GetPageAsync(new MemberFilter(), Ordering.By("isLockedOut"));

        Assert.Multiple(() =>
        {
            Assert.That(notLockedOut.Items.Select(item => item.UserName), Is.EqualTo(new[] { "open", "unset" }));
            Assert.That(notLockedOut.Items.Select(item => item.IsLockedOut), Is.All.False);
            Assert.That(notLockedOut.Total, Is.EqualTo(2));
            Assert.That(lockedOut.Items.Select(item => item.UserName), Is.EqualTo(new[] { "locked" }));
            Assert.That(byLockout.Items.Select(item => item.UserName), Is.EqualTo(new[] { "open", "unset", "locked" }), "equal values are ordered by key");
        });
    }

    [Test]
    public async Task A_Member_In_Several_Groups_Of_One_Name_Is_Listed_Once()
    {
        IMemberGroup first = await CreateGroupAsync("Twins");
        IMemberGroup second = await CreateGroupAsync("Twins");
        IMember content = await CreateContentMemberAsync("content");
        ExternalMemberIdentity external = await CreateExternalMemberAsync("external");
        await ExecuteAsync(async db =>
        {
            db.Member2MemberGroups.Add(new Member2MemberGroupDto { Member = content.Id, MemberGroup = first.Id });
            db.Member2MemberGroups.Add(new Member2MemberGroupDto { Member = content.Id, MemberGroup = second.Id });
            return await db.SaveChangesAsync();
        });
        await WithScopeAsync(() => ExternalMemberRepository.AssignRolesAsync(external.Key, [first.Key, second.Key], CancellationToken.None));

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter { MemberGroupName = "Twins" }, Ordering.By("username"));

        Assert.Multiple(() =>
        {
            Assert.That(page.Items.Select(item => item.UserName), Is.EqualTo(new[] { "content", "external" }));
            Assert.That(page.Total, Is.EqualTo(2));
            Assert.That(page.Items.Select(item => item.Groups), Is.All.EqualTo(new[] { first.Key, second.Key }));
        });
    }

    [Test]
    public async Task Any_Skip_And_Take_Give_That_Slice_Of_The_Members()
    {
        foreach (var username in new[] { "a", "c", "e" })
        {
            await CreateContentMemberAsync(username);
        }

        foreach (var username in new[] { "b", "d" })
        {
            await CreateExternalMemberAsync(username);
        }

        PagedModel<MemberFilterItem> slice = await GetPageAsync(new MemberFilter(), Ordering.By("username"), skip: 1, take: 3);
        PagedModel<MemberFilterItem> beyondTheEnd = await GetPageAsync(new MemberFilter(), Ordering.By("username"), skip: 10, take: 3);

        Assert.Multiple(() =>
        {
            Assert.That(slice.Items.Select(item => item.UserName), Is.EqualTo(new[] { "b", "c", "d" }));
            Assert.That(slice.Total, Is.EqualTo(5));
            Assert.That(beyondTheEnd.Items, Is.Empty);
            Assert.That(beyondTheEnd.Total, Is.EqualTo(5));
        });
    }

    [Test]
    public async Task A_Take_Of_Zero_Gives_The_Total_And_No_Members()
    {
        await CreateContentMemberAsync("content");
        await CreateExternalMemberAsync("external");

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter(), Ordering.By("username"), skip: 0, take: 0);

        Assert.Multiple(() =>
        {
            Assert.That(page.Items, Is.Empty);
            Assert.That(page.Total, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task The_Filters_Narrow_Both_Stores_And_The_Total()
    {
        await CreateGroupAsync("Editors");
        IMemberGroup writers = await CreateGroupAsync("Writers");
        IMember contentEditor = await CreateContentMemberAsync("content-editor", name: "Hefty Editor");
        IMember contentWriter = await CreateContentMemberAsync("content-writer", name: "Plain Writer");
        ExternalMemberIdentity externalWriter = await CreateExternalMemberAsync("external-writer", name: "Hefty Writer", isApproved: false);
        IMember contentScribe = await CreateContentMemberAsync("content-scribe", name: "Plain Scribe");
        ExternalMemberIdentity externalApproved = await CreateExternalMemberAsync("external-approved-writer", name: "Approved Writer");
        await CreateExternalMemberAsync("external-loner", name: "Plain Loner", isLockedOut: true);
        await SetMemberStateAsync(contentWriter, isApproved: false, isLockedOut: false, lastLoginDate: null);
        await SetMemberStateAsync(contentScribe, isApproved: false, isLockedOut: false, lastLoginDate: null);
        await WithScopeAsync(async () =>
        {
            await MemberGroupRepository.AssignRolesAsync([contentEditor.Key], ["Editors"], CancellationToken.None);
            await MemberGroupRepository.AssignRolesAsync([contentWriter.Key, contentScribe.Key], ["Writers"], CancellationToken.None);
            await ExternalMemberRepository.AssignRolesAsync(externalWriter.Key, [writers.Key], CancellationToken.None);
            await ExternalMemberRepository.AssignRolesAsync(externalApproved.Key, [writers.Key], CancellationToken.None);
        });

        PagedModel<MemberFilterItem> inGroup = await GetPageAsync(new MemberFilter { MemberGroupName = "Writers" }, Ordering.By("username"));
        PagedModel<MemberFilterItem> byText = await GetPageAsync(new MemberFilter { Filter = "hefty" }, Ordering.By("username"));
        PagedModel<MemberFilterItem> byBlankText = await GetPageAsync(new MemberFilter { Filter = "  " }, Ordering.By("username"));
        PagedModel<MemberFilterItem> unapprovedInGroup = await GetPageAsync(new MemberFilter { MemberGroupName = "Writers", IsApproved = false, Filter = "writer" }, Ordering.By("username"));
        PagedModel<MemberFilterItem> ofType = await GetPageAsync(new MemberFilter { MemberTypeId = _memberType.Key, Filter = "writer" }, Ordering.By("username"));
        PagedModel<MemberFilterItem> ofAnUnknownType = await GetPageAsync(new MemberFilter { MemberTypeId = Guid.NewGuid() }, Ordering.By("username"));
        PagedModel<MemberFilterItem> lockedOut = await GetPageAsync(new MemberFilter { IsLockedOut = true }, Ordering.By("username"));
        PagedModel<MemberFilterItem> notLockedOut = await GetPageAsync(new MemberFilter { IsLockedOut = false }, Ordering.By("username"));

        Assert.Multiple(() =>
        {
            Assert.That(inGroup.Items.Select(item => item.UserName), Is.EqualTo(new[] { "content-scribe", "content-writer", "external-approved-writer", "external-writer" }));
            Assert.That(inGroup.Total, Is.EqualTo(4));
            Assert.That(byText.Items.Select(item => item.UserName), Is.EqualTo(new[] { "content-editor", "external-writer" }));
            Assert.That(byText.Total, Is.EqualTo(2));
            Assert.That(byBlankText.Total, Is.EqualTo(6), "a blank text is no filter");
            Assert.That(lockedOut.Items.Select(item => item.UserName), Is.EqualTo(new[] { "external-loner" }));
            Assert.That(notLockedOut.Total, Is.EqualTo(5));
            Assert.That(unapprovedInGroup.Items.Select(item => item.UserName), Is.EqualTo(new[] { "content-writer", "external-writer" }));
            Assert.That(ofType.Items.Select(item => item.UserName), Is.EqualTo(new[] { "content-writer" }), "an external member has no member type");
            Assert.That(ofType.Total, Is.EqualTo(1));
            Assert.That(ofAnUnknownType.Items, Is.Empty);
            Assert.That(ofAnUnknownType.Total, Is.Zero);
        });
    }

    [Test]
    public async Task The_Text_Filter_Matches_The_Email_The_Username_Or_The_Name_In_Both_Stores()
    {
        await CreateContentMemberAsync("c-by-name", name: "A Needle", email: "c1@example.com");
        await CreateContentMemberAsync("c-by-email", name: "Plain", email: "needle-c@example.com");
        await CreateContentMemberAsync("c-needle-by-username", name: "Plain", email: "c3@example.com");
        await CreateContentMemberAsync("c-none", name: "Plain", email: "c4@example.com");
        await CreateExternalMemberAsync("e-by-name", name: "A Needle", email: "e1@example.com");
        await CreateExternalMemberAsync("e-by-email", name: "Plain", email: "needle-e@example.com");
        await CreateExternalMemberAsync("e-needle-by-username", name: "Plain", email: "e3@example.com");
        await CreateExternalMemberAsync("e-none", name: "Plain", email: "e4@example.com");

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter { Filter = "needle" }, Ordering.By("username"));

        Assert.Multiple(() =>
        {
            Assert.That(
                page.Items.Select(item => item.UserName),
                Is.EqualTo(new[] { "c-by-email", "c-by-name", "c-needle-by-username", "e-by-email", "e-by-name", "e-needle-by-username" }));
            Assert.That(page.Total, Is.EqualTo(6));
        });
    }

    [TestCase("0%", "50% off")]
    [TestCase("a_b", "a_b")]
    [TestCase("c[", "c[d]")]
    [TestCase(@"e\", @"e\f")]
    public async Task The_Text_Filter_Matches_Wildcard_Characters_Literally_In_Both_Stores(string filter, string expectedName)
    {
        var index = 0;
        foreach (var name in new[] { "50% off", "500 off", "a_b", "axb", "c[d]", "cd", @"e\f", "ef" })
        {
            index++;
            await CreateContentMemberAsync($"c{index}", name: name);
            await CreateExternalMemberAsync($"x{index}", name: name);
        }

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter { Filter = filter }, Ordering.By("username"));

        Assert.Multiple(() =>
        {
            Assert.That(page.Items.Select(item => item.Name), Is.EqualTo(new[] { expectedName, expectedName }));
            Assert.That(page.Items.Select(item => item.IsExternalOnly), Is.EqualTo(new[] { false, true }));
        });
    }

    [Test]
    public async Task A_Member_Type_Filter_Leaves_Out_Members_Of_Other_Types_And_External_Members()
    {
        IMemberType otherType = MemberTypeBuilder.CreateSimpleMemberType("otherMember", "Other Member");
        await MemberTypeService.CreateAsync(otherType, Constants.Security.SuperUserKey);
        await CreateContentMemberAsync("of-the-type");
        await CreateContentMemberAsync("of-the-other-type", memberType: otherType);
        await CreateExternalMemberAsync("external");

        PagedModel<MemberFilterItem> page = await GetPageAsync(new MemberFilter { MemberTypeId = otherType.Key }, Ordering.By("username"));

        Assert.Multiple(() =>
        {
            Assert.That(page.Items.Select(item => item.UserName), Is.EqualTo(new[] { "of-the-other-type" }));
            Assert.That(page.Items.Select(item => item.MemberTypeKey), Is.EqualTo(new Guid?[] { otherType.Key }));
            Assert.That(page.Total, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_Cancelled_Token_Stops_The_Query()
    {
        await CreateContentMemberAsync("content");
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        Assert.That(
            async () => await WithScopeAsync(() => Repository.GetPagedByFilterAsync(new MemberFilter(), 0, 10, Ordering.By("username"), cancellation.Token)),
            Throws.InstanceOf<OperationCanceledException>());
    }

    private Task<PagedModel<MemberFilterItem>> GetPageAsync(MemberFilter filter, Ordering ordering, int skip = 0, int take = 100) =>
        WithScopeAsync(() => Repository.GetPagedByFilterAsync(filter, skip, take, ordering, CancellationToken.None));

    private async Task<IMember> CreateContentMemberAsync(string username, Guid? key = null, string? name = null, string? email = null, IMemberType? memberType = null)
    {
        Member member = MemberBuilder.CreateSimpleMember(memberType ?? _memberType, name ?? username, email ?? $"{username}@example.com", "secret", username);
        if (key is Guid memberKey)
        {
            member.Key = memberKey;
        }

        await WithScopeAsync(() => MemberRepository.SaveAsync(member, CancellationToken.None));
        return member;
    }

    private async Task<ExternalMemberIdentity> CreateExternalMemberAsync(
        string username,
        Guid? key = null,
        string? name = null,
        string? email = null,
        bool isApproved = true,
        bool isLockedOut = false,
        DateTime? lastLoginDate = null,
        DateTime? lastLockoutDate = null)
    {
        var member = new ExternalMemberIdentity
        {
            Email = email ?? $"{username}@example.com",
            UserName = username,
            Name = name ?? username,
            IsApproved = isApproved,
            IsLockedOut = isLockedOut,
            LastLoginDate = lastLoginDate,
            LastLockoutDate = lastLockoutDate,
        };
        if (key is Guid memberKey)
        {
            member.Key = memberKey;
        }

        await WithScopeAsync(() => ExternalMemberRepository.CreateAsync(member, CancellationToken.None));
        return member;
    }

    private Task SetMemberStateAsync(
        IMember member,
        bool isApproved,
        bool isLockedOut,
        DateTime? lastLoginDate,
        DateTime? lastLockoutDate = null,
        DateTime? lastPasswordChangeDate = null) =>
        ExecuteAsync(db => db.Members
            .Where(row => row.NodeId == member.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(row => row.IsApproved, isApproved)
                .SetProperty(row => row.IsLockedOut, isLockedOut)
                .SetProperty(row => row.LastLoginDate, lastLoginDate)
                .SetProperty(row => row.LastLockoutDate, lastLockoutDate)
                .SetProperty(row => row.LastPasswordChangeDate, lastPasswordChangeDate)));

    private async Task<IMemberGroup> CreateGroupAsync(string name)
    {
        var group = new MemberGroup { Name = name, CreatorId = CreatorUserId };
        await WithScopeAsync(() => MemberGroupRepository.SaveAsync(group, CancellationToken.None));
        return group;
    }

    private Task WithScopeAsync(Func<Task> action) =>
        WithScopeAsync(async () =>
        {
            await action();
            return true;
        });

    private async Task<T> WithScopeAsync<T>(Func<Task<T>> action)
    {
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await action();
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
