// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     Provides combined, paginated member queries across both the content member store
///     and the external member store.
/// </summary>
/// <remarks>
///     The two stores are filtered separately and then ordered and paged as one list by the database. That one
///     list carries only each member's key and the value it is ordered by; the members of the page are read
///     afterwards, each from its own store.
/// </remarks>
internal sealed class MemberFilterRepository : IMemberFilterRepository
{
    private const string LikeEscapeCharacter = @"\";

    private readonly IEFCoreScopeAccessor<UmbracoDbContext> _scopeAccessor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberFilterRepository" /> class.
    /// </summary>
    /// <param name="scopeAccessor">The EF Core scope accessor.</param>
    public MemberFilterRepository(IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor)
        => _scopeAccessor = scopeAccessor;

    private IEFCoreScope<UmbracoDbContext> AmbientScope
        => _scopeAccessor.AmbientScope
           ?? throw new InvalidOperationException("A scope is required to query the database");

    /// <inheritdoc />
    public Task<PagedModel<MemberFilterItem>> GetPagedByFilterAsync(MemberFilter filter, int skip, int take, Ordering ordering, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            IQueryable<ContentMember> content = WhereMatchesFilter(db, ContentMembers(db), filter);

            // An external member has no member type, so a filter on one leaves the external store out.
            IQueryable<ExternalMemberDto>? external = filter.MemberTypeId.HasValue ? null : WhereMatchesFilter(db, db.ExternalMembers, filter);

            Task<Page> page = ordering.OrderBy?.ToLowerInvariant() switch
            {
                "email" => GetPageAsync(
                    content.Select(member => new SortRow<string?> { Key = member.Node.UniqueId, IsExternalOnly = false, Value = member.Member.Email }),
                    external?.Select(member => new SortRow<string?> { Key = member.Key, IsExternalOnly = true, Value = member.Email }),
                    ordering.Direction,
                    skip,
                    take,
                    cancellationToken),
                "name" => GetPageAsync(
                    content.Select(member => new SortRow<string?> { Key = member.Node.UniqueId, IsExternalOnly = false, Value = member.Node.Text }),
                    external?.Select(member => new SortRow<string?> { Key = member.Key, IsExternalOnly = true, Value = member.Name }),
                    ordering.Direction,
                    skip,
                    take,
                    cancellationToken),
                "isapproved" => GetPageAsync(
                    content.Select(member => new SortRow<bool> { Key = member.Node.UniqueId, IsExternalOnly = false, Value = member.Member.IsApproved }),
                    external?.Select(member => new SortRow<bool> { Key = member.Key, IsExternalOnly = true, Value = member.IsApproved }),
                    ordering.Direction,
                    skip,
                    take,
                    cancellationToken),
                // A row that holds no lockout value is ordered as it is filtered and shown: as not locked out.
                "islockedout" => GetPageAsync(
                    content.Select(member => new SortRow<bool> { Key = member.Node.UniqueId, IsExternalOnly = false, Value = member.Member.IsLockedOut == true }),
                    external?.Select(member => new SortRow<bool> { Key = member.Key, IsExternalOnly = true, Value = member.IsLockedOut }),
                    ordering.Direction,
                    skip,
                    take,
                    cancellationToken),
                "lastlogindate" => GetPageAsync(
                    content.Select(member => new SortRow<DateTime?> { Key = member.Node.UniqueId, IsExternalOnly = false, Value = member.Member.LastLoginDate }),
                    external?.Select(member => new SortRow<DateTime?> { Key = member.Key, IsExternalOnly = true, Value = member.LastLoginDate }),
                    ordering.Direction,
                    skip,
                    take,
                    cancellationToken),
                _ => GetPageAsync(
                    content.Select(member => new SortRow<string?> { Key = member.Node.UniqueId, IsExternalOnly = false, Value = member.Member.LoginName }),
                    external?.Select(member => new SortRow<string?> { Key = member.Key, IsExternalOnly = true, Value = member.UserName }),
                    ordering.Direction,
                    skip,
                    take,
                    cancellationToken),
            };

            (long total, IReadOnlyList<PageEntry> entries) = await page;

            Dictionary<Guid, MemberFilterItem> contentItems = await GetContentItemsAsync(
                db,
                [.. entries.Where(entry => !entry.IsExternalOnly).Select(entry => entry.Key)],
                cancellationToken);
            Dictionary<Guid, MemberFilterItem> externalItems = await GetExternalItemsAsync(
                db,
                [.. entries.Where(entry => entry.IsExternalOnly).Select(entry => entry.Key)],
                cancellationToken);

            List<MemberFilterItem> items = [];
            foreach (PageEntry entry in entries)
            {
                // A member deleted between the two reads is left out of the page.
                if ((entry.IsExternalOnly ? externalItems : contentItems).TryGetValue(entry.Key, out MemberFilterItem? item))
                {
                    items.Add(item);
                }
            }

            return new PagedModel<MemberFilterItem>(total, items);
        });

    private static IQueryable<ContentMember> ContentMembers(UmbracoDbContext db) =>
        db.Members.Join(db.Nodes, member => member.NodeId, node => node.NodeId, (member, node) => new ContentMember { Member = member, Node = node });

    private static async Task<Page> GetPageAsync<TValue>(
        IQueryable<SortRow<TValue>> content,
        IQueryable<SortRow<TValue>>? external,
        Direction direction,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        IQueryable<SortRow<TValue>> members = external is null ? content : content.Concat(external);

        var total = await members.LongCountAsync(cancellationToken);
        if (total == 0)
        {
            return new Page(0, []);
        }

        // Members with equal values are ordered by key, in both directions, so a page boundary neither repeats
        // nor skips one of them.
        IOrderedQueryable<SortRow<TValue>> ordered = direction == Direction.Ascending
            ? members.OrderBy(member => member.Value)
            : members.OrderByDescending(member => member.Value);

        List<PageEntry> entries = await ordered
            .ThenBy(member => member.Key)
            .Skip(skip)
            .Take(take)
            .Select(member => new PageEntry(member.Key, member.IsExternalOnly))
            .ToListAsync(cancellationToken);

        return new Page(total, entries);
    }

    private static IQueryable<ContentMember> WhereMatchesFilter(UmbracoDbContext db, IQueryable<ContentMember> members, MemberFilter filter)
    {
        if (filter.MemberTypeId is Guid memberTypeKey)
        {
            IQueryable<int> memberIdsOfType = db.Content
                .Join(db.Nodes.Where(typeNode => typeNode.UniqueId == memberTypeKey), content => content.ContentTypeId, typeNode => typeNode.NodeId, (content, typeNode) => content.NodeId);

            members = members.Where(member => memberIdsOfType.Contains(member.Node.NodeId));
        }

        if (!filter.MemberGroupName.IsNullOrWhiteSpace())
        {
            // A member of several groups with the name is still one member: the semi-join keeps it to one row.
            IQueryable<int> memberIdsInGroup = db.Member2MemberGroups
                .Join(MemberGroupNodes(db, filter.MemberGroupName), link => link.MemberGroup, groupNode => groupNode.NodeId, (link, groupNode) => link.Member);

            members = members.Where(member => memberIdsInGroup.Contains(member.Node.NodeId));
        }

        if (filter.IsApproved is bool isApproved)
        {
            members = members.Where(member => member.Member.IsApproved == isApproved);
        }

        if (filter.IsLockedOut is bool isLockedOut)
        {
            // A row that holds no lockout value is not locked out.
            members = isLockedOut
                ? members.Where(member => member.Member.IsLockedOut == true)
                : members.Where(member => member.Member.IsLockedOut != true);
        }

        if (!filter.Filter.IsNullOrWhiteSpace())
        {
            string pattern = $"%{EscapeLikeValue(filter.Filter)}%";
            members = members.Where(member =>
                EF.Functions.Like(member.Member.Email, pattern, LikeEscapeCharacter)
                || EF.Functions.Like(member.Member.LoginName, pattern, LikeEscapeCharacter)
                || EF.Functions.Like(member.Node.Text, pattern, LikeEscapeCharacter));
        }

        return members;
    }

    private static IQueryable<ExternalMemberDto> WhereMatchesFilter(UmbracoDbContext db, IQueryable<ExternalMemberDto> members, MemberFilter filter)
    {
        if (!filter.MemberGroupName.IsNullOrWhiteSpace())
        {
            IQueryable<int> memberIdsInGroup = db.ExternalMember2MemberGroups
                .Join(MemberGroupNodes(db, filter.MemberGroupName), link => link.MemberGroupId, groupNode => groupNode.NodeId, (link, groupNode) => link.ExternalMemberId);

            members = members.Where(member => memberIdsInGroup.Contains(member.Id));
        }

        if (filter.IsApproved is bool isApproved)
        {
            members = members.Where(member => member.IsApproved == isApproved);
        }

        if (filter.IsLockedOut is bool isLockedOut)
        {
            members = members.Where(member => member.IsLockedOut == isLockedOut);
        }

        if (!filter.Filter.IsNullOrWhiteSpace())
        {
            string pattern = $"%{EscapeLikeValue(filter.Filter)}%";
            members = members.Where(member =>
                EF.Functions.Like(member.Email, pattern, LikeEscapeCharacter)
                || EF.Functions.Like(member.UserName, pattern, LikeEscapeCharacter)
                || EF.Functions.Like(member.Name, pattern, LikeEscapeCharacter));
        }

        return members;
    }

    private static IQueryable<NodeDto> MemberGroupNodes(UmbracoDbContext db, string groupName) =>
        db.Nodes.Where(groupNode => groupNode.NodeObjectType == Constants.ObjectTypes.MemberGroup && groupNode.Text == groupName);

    // The character set opener is a wildcard on SQL Server only; escaped, it matches itself on both providers.
    private static string EscapeLikeValue(string value) =>
        value
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_")
            .Replace("[", @"\[");

    private static async Task<Dictionary<Guid, MemberFilterItem>> GetContentItemsAsync(UmbracoDbContext db, IReadOnlyCollection<Guid> keys, CancellationToken cancellationToken)
    {
        Dictionary<Guid, MemberFilterItem> items = [];
        foreach (IEnumerable<Guid> keyBatch in keys.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            List<Guid> keyBatchList = [.. keyBatch];

            var rows = await ContentMembers(db)
                .Where(member => keyBatchList.Contains(member.Node.UniqueId))
                .Join(db.Content, member => member.Node.NodeId, content => content.NodeId, (member, content) => new { member.Member, member.Node, content.ContentTypeId })
                .Join(db.Nodes, joined => joined.ContentTypeId, typeNode => typeNode.NodeId, (joined, typeNode) => new { joined.Member, joined.Node, TypeNode = typeNode })
                .Join(db.ContentTypes, joined => joined.TypeNode.NodeId, contentType => contentType.NodeId, (joined, contentType) => new
                {
                    Key = joined.Node.UniqueId,
                    joined.Member.Email,
                    joined.Member.LoginName,
                    Name = joined.Node.Text,
                    joined.Member.IsApproved,
                    joined.Member.IsLockedOut,
                    joined.Member.LastLoginDate,
                    joined.Member.LastLockoutDate,
                    joined.Member.LastPasswordChangeDate,
                    MemberTypeKey = joined.TypeNode.UniqueId,
                    MemberTypeName = joined.TypeNode.Text,
                    MemberTypeIcon = contentType.Icon,
                })
                .ToListAsync(cancellationToken);

            var groupKeys = (await db.Member2MemberGroups
                    .Join(db.Nodes.Where(memberNode => keyBatchList.Contains(memberNode.UniqueId)), link => link.Member, memberNode => memberNode.NodeId, (link, memberNode) => new { MemberKey = memberNode.UniqueId, link.MemberGroup })
                    .Join(db.Nodes, joined => joined.MemberGroup, groupNode => groupNode.NodeId, (joined, groupNode) => new { joined.MemberKey, GroupId = groupNode.NodeId, GroupKey = groupNode.UniqueId })
                    .OrderBy(joined => joined.GroupId)
                    .ToListAsync(cancellationToken))
                .ToLookup(joined => joined.MemberKey, joined => joined.GroupKey);

            foreach (var row in rows)
            {
                items[row.Key] = new MemberFilterItem
                {
                    Key = row.Key,
                    Email = row.Email,
                    UserName = row.LoginName,
                    Name = row.Name,
                    IsApproved = row.IsApproved,
                    IsLockedOut = row.IsLockedOut ?? false,
                    LastLoginDate = row.LastLoginDate?.EnsureUtc(),
                    LastLockoutDate = row.LastLockoutDate?.EnsureUtc(),
                    LastPasswordChangeDate = row.LastPasswordChangeDate?.EnsureUtc(),
                    IsExternalOnly = false,
                    Kind = MemberKind.Default,
                    MemberTypeKey = row.MemberTypeKey,
                    MemberTypeName = row.MemberTypeName,
                    MemberTypeIcon = row.MemberTypeIcon,
                    Groups = groupKeys[row.Key].ToList(),
                };
            }
        }

        return items;
    }

    private static async Task<Dictionary<Guid, MemberFilterItem>> GetExternalItemsAsync(UmbracoDbContext db, IReadOnlyCollection<Guid> keys, CancellationToken cancellationToken)
    {
        Dictionary<Guid, MemberFilterItem> items = [];
        foreach (IEnumerable<Guid> keyBatch in keys.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            List<Guid> keyBatchList = [.. keyBatch];

            var rows = await db.ExternalMembers
                .Where(member => keyBatchList.Contains(member.Key))
                .Select(member => new
                {
                    member.Key,
                    member.Email,
                    member.UserName,
                    member.Name,
                    member.IsApproved,
                    member.IsLockedOut,
                    member.LastLoginDate,
                    member.LastLockoutDate,
                })
                .ToListAsync(cancellationToken);

            var groupKeys = (await db.ExternalMember2MemberGroups
                    .Join(db.ExternalMembers.Where(member => keyBatchList.Contains(member.Key)), link => link.ExternalMemberId, member => member.Id, (link, member) => new { MemberKey = member.Key, link.MemberGroupId })
                    .Join(db.Nodes, joined => joined.MemberGroupId, groupNode => groupNode.NodeId, (joined, groupNode) => new { joined.MemberKey, GroupId = groupNode.NodeId, GroupKey = groupNode.UniqueId })
                    .OrderBy(joined => joined.GroupId)
                    .ToListAsync(cancellationToken))
                .ToLookup(joined => joined.MemberKey, joined => joined.GroupKey);

            foreach (var row in rows)
            {
                items[row.Key] = new MemberFilterItem
                {
                    Key = row.Key,
                    Email = row.Email,
                    UserName = row.UserName,
                    Name = row.Name,
                    IsApproved = row.IsApproved,
                    IsLockedOut = row.IsLockedOut,
                    LastLoginDate = row.LastLoginDate?.EnsureUtc(),
                    LastLockoutDate = row.LastLockoutDate?.EnsureUtc(),
                    IsExternalOnly = true,
                    Kind = MemberKind.ExternalOnly,
                    Groups = groupKeys[row.Key].ToList(),
                };
            }
        }

        return items;
    }

    private sealed class ContentMember
    {
        public required MemberDto Member { get; init; }

        public required NodeDto Node { get; init; }
    }

    private sealed class SortRow<TValue>
    {
        public Guid Key { get; init; }

        public bool IsExternalOnly { get; init; }

        public TValue Value { get; init; } = default!;
    }

    private sealed record PageEntry(Guid Key, bool IsExternalOnly);

    private sealed record Page(long Total, IReadOnlyList<PageEntry> Entries);
}
