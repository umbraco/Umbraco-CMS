// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     Implements persistence operations for external-only members that are not backed by the content system.
/// </summary>
internal sealed class ExternalMemberRepository : IExternalMemberRepository
{
    private readonly IEFCoreScopeAccessor<UmbracoDbContext> _scopeAccessor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExternalMemberRepository" /> class.
    /// </summary>
    /// <param name="scopeAccessor">The EF Core scope accessor.</param>
    public ExternalMemberRepository(IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor)
        => _scopeAccessor = scopeAccessor;

    private IEFCoreScope<UmbracoDbContext> AmbientScope
        => _scopeAccessor.AmbientScope
           ?? throw new InvalidOperationException("A scope is required to query the database");

    /// <inheritdoc />
    public Task<ExternalMemberIdentity?> GetByKeyAsync(Guid key, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            ExternalMemberDto? row = await db.ExternalMembers
                .Where(member => member.Key == key)
                .FirstOrDefaultAsync(cancellationToken);

            return row is null ? null : MapToIdentity(row);
        });

    /// <inheritdoc />
    public Task<IEnumerable<ExternalMemberIdentity>> GetByKeysAsync(IEnumerable<Guid> keys, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<IEnumerable<ExternalMemberIdentity>>(async db =>
        {
            List<ExternalMemberIdentity> members = [];
            foreach (IEnumerable<Guid> keyBatch in keys.Distinct().InGroupsOf(Constants.Sql.MaxParameterCount))
            {
                List<Guid> keyBatchList = [.. keyBatch];
                List<ExternalMemberDto> rows = await db.ExternalMembers
                    .Where(member => keyBatchList.Contains(member.Key))
                    .OrderBy(member => member.Id)
                    .ToListAsync(cancellationToken);

                members.AddRange(rows.Select(MapToIdentity));
            }

            return members;
        });

    /// <inheritdoc />
    public Task<ExternalMemberIdentity?> GetByEmailAsync(string email, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            ExternalMemberDto? row = await FirstMatchAsync(
                db,
                member => member.Email == email,
                member => member.Email.ToUpper() == EF.Parameter(email).ToUpper(),
                cancellationToken);

            return row is null ? null : MapToIdentity(row);
        });

    /// <inheritdoc />
    public Task<ExternalMemberIdentity?> GetByUsernameAsync(string username, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            ExternalMemberDto? row = await FirstMatchAsync(
                db,
                member => member.UserName == username,
                member => member.UserName.ToUpper() == EF.Parameter(username).ToUpper(),
                cancellationToken);

            return row is null ? null : MapToIdentity(row);
        });

    /// <inheritdoc />
    public Task<PagedModel<ExternalMemberIdentity>> GetPagedAsync(int skip, int take, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            var total = await db.ExternalMembers.LongCountAsync(cancellationToken);

            // Usernames are not unique in the table, so the id settles the order of equal ones and a page
            // boundary cannot repeat or skip a member.
            List<ExternalMemberDto> rows = await db.ExternalMembers
                .OrderBy(member => member.UserName)
                .ThenBy(member => member.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);

            return new PagedModel<ExternalMemberIdentity>(total, rows.Select(MapToIdentity).ToList());
        });

    /// <inheritdoc />
    public Task CreateAsync(ExternalMemberIdentity member, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<object>(async db =>
        {
            ExternalMemberDto row = MapToNewRow(member);
            db.ExternalMembers.Add(row);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                // Nothing reads the row from the context again, and a scope that creates many members would
                // otherwise carry every one of them in the change tracker.
                db.Entry(row).State = EntityState.Detached;
            }

            member.Id = row.Id;
            member.CreateDate = row.CreateDate.EnsureUtc();
            member.UpdateDate = row.UpdateDate.EnsureUtc();
        });

    /// <inheritdoc />
    public Task UpdateAsync(ExternalMemberIdentity member, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<object>(async db =>
        {
            await db.ExternalMembers
                .Where(row => row.Key == member.Key)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(row => row.Email, member.Email)
                        .SetProperty(row => row.UserName, member.UserName)
                        .SetProperty(row => row.Name, member.Name)
                        .SetProperty(row => row.IsApproved, member.IsApproved)
                        .SetProperty(row => row.IsLockedOut, member.IsLockedOut)
                        .SetProperty(row => row.LastLoginDate, member.LastLoginDate)
                        .SetProperty(row => row.LastLockoutDate, member.LastLockoutDate)
                        .SetProperty(row => row.CreateDate, member.CreateDate)
                        .SetProperty(row => row.UpdateDate, member.UpdateDate)
                        .SetProperty(row => row.SecurityStamp, member.SecurityStamp)
                        .SetProperty(row => row.ProfileData, member.ProfileData),
                    cancellationToken);
        });

    /// <inheritdoc />
    public Task UpdateLoginPropertiesAsync(ExternalMemberIdentity member, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<object>(async db =>
        {
            // A login is not a member update, so the update date is left alone.
            await db.ExternalMembers
                .Where(row => row.Key == member.Key)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(row => row.LastLoginDate, member.LastLoginDate)
                        .SetProperty(row => row.SecurityStamp, member.SecurityStamp),
                    cancellationToken);
        });

    /// <inheritdoc />
    public Task DeleteAsync(Guid key, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<object>(async db =>
        {
            // The links go first: they reference the member's row.
            await LinksOf(db, key).ExecuteDeleteAsync(cancellationToken);
            await db.ExternalMembers.Where(member => member.Key == key).ExecuteDeleteAsync(cancellationToken);
        });

    /// <inheritdoc />
    public Task<IEnumerable<string>> GetRolesAsync(Guid memberKey, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<IEnumerable<string>>(async db =>
            await LinksOf(db, memberKey)
                .Join(MemberGroupNodes(db), link => link.MemberGroupId, group => group.NodeId, (link, group) => group)
                .Where(group => group.Text != null)
                .OrderBy(group => group.NodeId)
                .Select(group => group.Text!)
                .ToListAsync(cancellationToken));

    /// <inheritdoc />
    public Task AssignRolesAsync(Guid memberKey, IReadOnlyCollection<Guid> memberGroupKeys, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<object>(async db =>
        {
            int? memberId = await db.ExternalMembers
                .Where(member => member.Key == memberKey)
                .Select(member => (int?)member.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (memberId is null)
            {
                return;
            }

            List<int> groupIds = [];
            foreach (IEnumerable<Guid> keyBatch in memberGroupKeys.Distinct().InGroupsOf(Constants.Sql.MaxParameterCount))
            {
                List<Guid> keyBatchList = [.. keyBatch];
                groupIds.AddRange(await MemberGroupNodes(db)
                    .Where(group => keyBatchList.Contains(group.UniqueId))
                    .Select(group => group.NodeId)
                    .ToListAsync(cancellationToken));
            }

            List<int> assignedGroupIds = await db.ExternalMember2MemberGroups
                .Where(link => link.ExternalMemberId == memberId)
                .Select(link => link.MemberGroupId)
                .ToListAsync(cancellationToken);

            List<ExternalMember2MemberGroupDto> missingLinks = [.. groupIds
                .Except(assignedGroupIds)
                .Select(groupId => new ExternalMember2MemberGroupDto { ExternalMemberId = memberId.Value, MemberGroupId = groupId })];

            db.ExternalMember2MemberGroups.AddRange(missingLinks);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                // Links are removed with set-based statements, so a link the context still tracked would collide
                // with the same link assigned again later in the scope.
                foreach (ExternalMember2MemberGroupDto link in missingLinks)
                {
                    db.Entry(link).State = EntityState.Detached;
                }
            }
        });

    /// <inheritdoc />
    public Task RemoveRolesAsync(Guid memberKey, IReadOnlyCollection<Guid> memberGroupKeys, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<object>(async db =>
        {
            foreach (IEnumerable<Guid> keyBatch in memberGroupKeys.Distinct().InGroupsOf(Constants.Sql.MaxParameterCount))
            {
                List<Guid> keyBatchList = [.. keyBatch];
                await LinksOf(db, memberKey)
                    .Where(link => MemberGroupNodes(db).Any(group => group.NodeId == link.MemberGroupId && keyBatchList.Contains(group.UniqueId)))
                    .ExecuteDeleteAsync(cancellationToken);
            }
        });

    // A value is looked up as the database compares it first: that can use the column's index, and it finds the
    // member on a case-insensitive database and an exact spelling on any. Only when that finds nothing are both
    // sides upper-cased by the database, so a value in another case is found whatever the column's collation.
    // The second query cannot use an index, so a value no member has costs a scan of the table, also where the
    // collation makes it redundant. That is the accepted price of one rule for every collation: the repository
    // has no way to ask the database whether it tells two cases apart.
    private static async Task<ExternalMemberDto?> FirstMatchAsync(
        UmbracoDbContext db,
        Expression<Func<ExternalMemberDto, bool>> matchesAsStored,
        Expression<Func<ExternalMemberDto, bool>> matchesWhateverItsCase,
        CancellationToken cancellationToken) =>
        await db.ExternalMembers.Where(matchesAsStored).OrderBy(member => member.Id).FirstOrDefaultAsync(cancellationToken)
        ?? await db.ExternalMembers.Where(matchesWhateverItsCase).OrderBy(member => member.Id).FirstOrDefaultAsync(cancellationToken);

    private static IQueryable<NodeDto> MemberGroupNodes(UmbracoDbContext db) =>
        db.Nodes.Where(node => node.NodeObjectType == Constants.ObjectTypes.MemberGroup);

    private static IQueryable<ExternalMember2MemberGroupDto> LinksOf(UmbracoDbContext db, Guid memberKey) =>
        db.ExternalMember2MemberGroups.Where(link =>
            db.ExternalMembers.Any(member => member.Key == memberKey && member.Id == link.ExternalMemberId));

    private static ExternalMemberIdentity MapToIdentity(ExternalMemberDto row) =>
        new()
        {
            Id = row.Id,
            Key = row.Key,
            Email = row.Email,
            UserName = row.UserName,
            Name = row.Name,
            IsApproved = row.IsApproved,
            IsLockedOut = row.IsLockedOut,
            LastLoginDate = row.LastLoginDate?.EnsureUtc(),
            LastLockoutDate = row.LastLockoutDate?.EnsureUtc(),
            CreateDate = row.CreateDate.EnsureUtc(),
            UpdateDate = row.UpdateDate.EnsureUtc(),
            SecurityStamp = row.SecurityStamp,
            ProfileData = row.ProfileData,
        };

    // The id is left for the database to assign.
    private static ExternalMemberDto MapToNewRow(ExternalMemberIdentity identity) =>
        new()
        {
            Key = identity.Key,
            Email = identity.Email,
            UserName = identity.UserName,
            Name = identity.Name,
            IsApproved = identity.IsApproved,
            IsLockedOut = identity.IsLockedOut,
            LastLoginDate = identity.LastLoginDate,
            LastLockoutDate = identity.LastLockoutDate,
            CreateDate = identity.CreateDate,
            UpdateDate = identity.UpdateDate,
            SecurityStamp = identity.SecurityStamp,
            ProfileData = identity.ProfileData,
        };
}
