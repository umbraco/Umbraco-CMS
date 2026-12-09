using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     The EF Core repository for <see cref="IMember" /> entities. Everything generic to content lives on
///     <see cref="AsyncContentRepositoryBase{TEntity,TRepository,TContentType,TJoinRow,TRow}" />; this class supplies
///     the member table, keys, rows and the lookups only members have.
/// </summary>
/// <remarks>
///     A member keeps its own columns in one row per node and has a single version, so the repository sits on the
///     wide base directly and persists nothing per version.
/// </remarks>
internal sealed class AsyncMemberRepository
    : AsyncContentRepositoryBase<
        IMember,
        AsyncMemberRepository,
        IMemberType,
        MemberJoinRow,
        MemberRow>,
      IAsyncMemberRepository
{
    private const string LikeEscapeCharacter = @"\";

    private readonly IJsonSerializer _jsonSerializer;
    private readonly IPasswordHasher _passwordHasher;
    private readonly SecuritySettings _securitySettings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AsyncMemberRepository" /> class.
    /// </summary>
    /// <param name="scopeAccessor">The EF Core scope accessor.</param>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="languageRepository">The language repository.</param>
    /// <param name="relationRepository">The relation repository.</param>
    /// <param name="relationTypeRepository">The relation type repository.</param>
    /// <param name="propertyEditors">The property editor collection.</param>
    /// <param name="dataValueReferenceFactories">The data value reference factory collection.</param>
    /// <param name="dataTypeService">The data type service.</param>
    /// <param name="eventAggregator">The event aggregator for unit-of-work notifications.</param>
    /// <param name="repositoryCacheVersionService">The repository cache version service.</param>
    /// <param name="cacheSyncService">The cache synchronization service.</param>
    /// <param name="memberTypeRepository">The member type repository.</param>
    /// <param name="idKeyMap">The id/key map, used to resolve data types for tag and sortable-value handling.</param>
    /// <param name="tagRepository">The tag repository, used to persist tag values for tag-enabled properties on save.</param>
    /// <param name="jsonSerializer">
    ///     The JSON serializer, used to parse legacy JSON-stored tag values and to write the default password
    ///     configuration.
    /// </param>
    /// <param name="passwordHasher">The password hasher, used to store an unusable password for a member created without one.</param>
    /// <param name="securitySettings">The security settings, which name the algorithm member passwords are hashed with by default.</param>
    public AsyncMemberRepository(
        IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor,
        AppCaches appCaches,
        ILoggerFactory loggerFactory,
        ILanguageRepository languageRepository,
        IRelationRepository relationRepository,
        IRelationTypeRepository relationTypeRepository,
        PropertyEditorCollection propertyEditors,
        DataValueReferenceFactoryCollection dataValueReferenceFactories,
        IDataTypeService dataTypeService,
        IEventAggregator eventAggregator,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        ICacheSyncService cacheSyncService,
        IMemberTypeRepository memberTypeRepository,
        IIdKeyMap idKeyMap,
        ITagRepository tagRepository,
        IJsonSerializer jsonSerializer,
        IPasswordHasher passwordHasher,
        IOptions<SecuritySettings> securitySettings)
        : base(
            scopeAccessor,
            appCaches,
            loggerFactory,
            languageRepository,
            relationRepository,
            relationTypeRepository,
            propertyEditors,
            dataValueReferenceFactories,
            dataTypeService,
            eventAggregator,
            repositoryCacheVersionService,
            cacheSyncService,
            memberTypeRepository,
            idKeyMap,
            tagRepository,
            jsonSerializer)
    {
        _jsonSerializer = jsonSerializer;
        _passwordHasher = passwordHasher;
        _securitySettings = securitySettings.Value;
    }

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">Always: members have no recycle bin.</exception>
    public override Guid RecycleBinKey => throw new NotSupportedException("Members have no recycle bin.");

    /// <inheritdoc />
    protected override Guid NodeObjectTypeKey => Constants.ObjectTypes.Member;

    /// <inheritdoc />
    protected override AsyncMemberRepository This => this;

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">Always: members have no recycle bin.</exception>
    protected override string RecycleBinCacheKey => throw new NotSupportedException("Members have no recycle bin.");

    private AsyncMemberRepositoryUsernameCachePolicy UsernameCachePolicy =>
        field ??= new AsyncMemberRepositoryUsernameCachePolicy(
            GlobalIsolatedCache,
            ScopeAccessor,
            DefaultOptions,
            RepositoryCacheVersionService,
            CacheSyncService);

    private string DefaultPasswordConfiguration =>
        field ??= _jsonSerializer.Serialize(new PersistedPasswordSettings
        {
            HashAlgorithm = _securitySettings.MemberPassword.HashAlgorithmType,
        });

    /// <inheritdoc />
    protected override Expression<Func<MemberJoinRow, MemberRow>> ToContentRow { get; } =
        joined => new MemberRow(
            joined.Node,
            joined.Content,
            joined.ContentVersion,
            joined.Member,
            joined.ParentNode == null ? (Guid?)null : joined.ParentNode.UniqueId);

    /// <inheritdoc />
    public Task<IMember?> GetByUsernameAsync(string username, CancellationToken cancellationToken) =>
        UsernameCachePolicy.GetByUsernameAsync(username, uncached => PerformGetByUsernameAsync(uncached, cancellationToken));

    /// <inheritdoc />
    public Task<IEnumerable<IMember>> GetByEmailAsync(string email, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
            ReadAsync(db, OrderBySortOrder(WhereTextMatches(BuildMemberQuery(db), joined => joined.Member.Email, email, StringPropertyMatchType.Exact)), cancellationToken));

    /// <inheritdoc />
    public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
            WhereTextMatches(db.Members, member => member.LoginName, username, StringPropertyMatchType.Exact).AnyAsync(cancellationToken));

    /// <inheritdoc />
    public Task<int> CountAsync(MemberCountType countType, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
        {
            IQueryable<MemberDto> members = countType switch
            {
                MemberCountType.All => db.Members,
                MemberCountType.LockedOut => db.Members.Where(member => member.IsLockedOut == true),
                MemberCountType.Approved => db.Members.Where(member => member.IsApproved),
                _ => throw new ArgumentOutOfRangeException(nameof(countType), countType, null),
            };

            return members.CountAsync(cancellationToken);
        });

    /// <inheritdoc />
    public Task<IEnumerable<Guid>> GetKeysByUsernamesAsync(IReadOnlyCollection<string> usernames, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync<IEnumerable<Guid>>(async db =>
        {
            var keys = new List<Guid>();
            foreach (IEnumerable<string> batch in usernames.InGroupsOf(Constants.Sql.MaxParameterCount))
            {
                List<string> batchUsernames = [.. batch];
                // Whatever their case, as a single username is matched: the database upper-cases both sides.
                keys.AddRange(await db.Members
                    .Where(member => batchUsernames.Any(username => username.ToUpper() == member.LoginName.ToUpper()))
                    .Join(db.Nodes, member => member.NodeId, node => node.NodeId, (member, node) => node.UniqueId)
                    .ToListAsync(cancellationToken));
            }

            // Usernames in different batches can match the same member: they match whatever their case.
            return [.. keys.Distinct()];
        });

    /// <inheritdoc />
    public Task<IEnumerable<IMember>> GetByMemberGroupAsync(string groupName, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
            ReadAsync(db, OrderGroupMembers(WhereInGroup(db, BuildMemberQuery(db), groupName)), cancellationToken));

    /// <inheritdoc />
    public Task<IEnumerable<IMember>> FindMembersInRoleAsync(string roleName, string usernameToMatch, StringPropertyMatchType matchType, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
        {
            IQueryable<MemberJoinRow> inRole = WhereInGroup(db, BuildMemberQuery(db), roleName);
            IQueryable<MemberJoinRow> matching = WhereTextMatches(inRole, joined => joined.Member.LoginName, usernameToMatch, matchType);

            return ReadAsync(db, OrderBySortOrder(matching), cancellationToken);
        });

    /// <inheritdoc />
    public Task<PagedModel<IMember>> FindByDisplayNameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken) =>
        FindPagedAsync(joined => joined.Node.Text, value, matchType, skip, take, cancellationToken);

    /// <inheritdoc />
    public Task<PagedModel<IMember>> FindByEmailAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken) =>
        FindPagedAsync(joined => joined.Member.Email, value, matchType, skip, take, cancellationToken);

    /// <inheritdoc />
    public Task<PagedModel<IMember>> FindByUsernameAsync(string value, StringPropertyMatchType matchType, int skip, int take, CancellationToken cancellationToken) =>
        FindPagedAsync(joined => joined.Member.LoginName, value, matchType, skip, take, cancellationToken);

    /// <inheritdoc />
    public Task<PagedModel<IMember>> GetPagedByFilterAsync(MemberFilter filter, int skip, int take, Ordering? ordering, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
        {
            IQueryable<MemberJoinRow> matching = WhereMatchesFilter(db, BuildMemberQuery(db), filter);

            return ReadPageAsync(db, matching, OrderFilterPage(matching, db.Nodes, ordering), skip, take, cancellationToken);
        });

    /// <inheritdoc />
    public Task UpdateLoginPropertiesAsync(IMember member, CancellationToken cancellationToken)
    {
        var lastLoginDateChanged = member.IsPropertyDirty(nameof(member.LastLoginDate));
        var securityStampChanged = member.IsPropertyDirty(nameof(member.SecurityStamp));
        if (!lastLoginDateChanged && !securityStampChanged)
        {
            return Task.CompletedTask;
        }

        return AmbientScope.ExecuteWithContextAsync(async db =>
        {
            await db.Members.Where(row => row.NodeId == member.Id).ExecuteUpdateAsync(
                setters =>
                {
                    if (lastLoginDateChanged)
                    {
                        setters.SetProperty(row => row.LastLoginDate, member.LastLoginDate);
                    }

                    if (securityStampChanged)
                    {
                        setters.SetProperty(row => row.SecurityStampToken, member.SecurityStamp);
                    }
                },
                cancellationToken);

            await OnUowRefreshedEntityAsync(member, cancellationToken);
            await ClearCachedMemberAsync(member);

            member.ResetDirtyProperties();

            return true;
        });
    }

    /// <inheritdoc />
    protected override IOrderedQueryable<MemberJoinRow>? OrderByKindField(IQueryable<MemberJoinRow> source, string field, bool descending) =>
        OrderByMemberField(source, field, descending);

    /// <summary>
    ///     Orders the rows by one of the fields only members have, or declines the field.
    /// </summary>
    /// <remarks>
    ///     Internal (not private), like the orderings that follow, so the ordering unit tests can exercise them
    ///     without a database: a database returns rows that tie in the order it stored them, which hides a missing
    ///     tiebreak.
    /// </remarks>
    /// <param name="source">The rows to order.</param>
    /// <param name="field">The requested field, lower-cased.</param>
    /// <param name="descending">Whether to order descending.</param>
    /// <returns>The ordered rows, or <see langword="null" /> when the field is not one of the member fields.</returns>
    internal static IOrderedQueryable<MemberJoinRow>? OrderByMemberField(IQueryable<MemberJoinRow> source, string field, bool descending) =>
        field switch
        {
            "email" => OrderByField(source, joined => joined.Member.Email, descending),
            "loginname" or "username" => OrderByField(source, joined => joined.Member.LoginName, descending),
            "failedpasswordattempts" => OrderByField(source, joined => joined.Member.FailedPasswordAttempts, descending),
            "approved" => OrderByField(source, joined => joined.Member.IsApproved, descending),
            "lockedout" => OrderByField(source, joined => joined.Member.IsLockedOut, descending),
            "lastlockoutdate" => OrderByField(source, joined => joined.Member.LastLockoutDate, descending),
            "lastlogindate" => OrderByField(source, joined => joined.Member.LastLoginDate, descending),
            "lastpasswordchangedate" => OrderByField(source, joined => joined.Member.LastPasswordChangeDate, descending),
            _ => null,
        };

    /// <summary>
    ///     Orders the rows the way a lookup without paging returns them: by sort order, then by node id.
    /// </summary>
    /// <param name="members">The rows to order.</param>
    /// <returns>The ordered rows.</returns>
    internal static IOrderedQueryable<MemberJoinRow> OrderBySortOrder(IQueryable<MemberJoinRow> members) =>
        members
            .OrderBy(joined => joined.Node.SortOrder)
            .ThenBy(joined => joined.Node.NodeId);

    /// <summary>
    ///     Orders the rows the way the members of a group are returned: most recently updated first, then by sort
    ///     order, then by node id.
    /// </summary>
    /// <param name="members">The rows to order.</param>
    /// <returns>The ordered rows.</returns>
    internal static IOrderedQueryable<MemberJoinRow> OrderGroupMembers(IQueryable<MemberJoinRow> members) =>
        members
            .OrderByDescending(joined => joined.ContentVersion.VersionDate)
            .ThenBy(joined => joined.Node.SortOrder)
            .ThenBy(joined => joined.Node.NodeId);

    /// <summary>
    ///     Orders the rows by a text, breaking ties on node id so that pages neither repeat nor leave out a member.
    /// </summary>
    /// <param name="members">The rows to order.</param>
    /// <param name="text">The text to order by.</param>
    /// <returns>The ordered rows.</returns>
    internal static IOrderedQueryable<MemberJoinRow> OrderByText(IQueryable<MemberJoinRow> members, Expression<Func<MemberJoinRow, string?>> text) =>
        members
            .OrderBy(text)
            .ThenBy(joined => joined.Node.NodeId);

    /// <summary>
    ///     Orders the rows of a filtered page: by username, name, email address or member type name and then name,
    ///     or by node id alone when no field is asked for. Ties break on node id.
    /// </summary>
    /// <param name="members">The rows to order.</param>
    /// <param name="nodes">The nodes, for the name of a member's type.</param>
    /// <param name="ordering">The ordering to apply; <see langword="null" /> or without a field for node id order.</param>
    /// <returns>The ordered rows.</returns>
    /// <exception cref="NotSupportedException">The ordering names another field.</exception>
    internal static IOrderedQueryable<MemberJoinRow> OrderFilterPage(IQueryable<MemberJoinRow> members, IQueryable<NodeDto> nodes, Ordering? ordering)
    {
        if (ordering?.OrderBy is not { Length: > 0 } field)
        {
            return members.OrderBy(joined => joined.Node.NodeId);
        }

        bool descending = ordering.Direction == Direction.Descending;
        IOrderedQueryable<MemberJoinRow> ordered = field.ToLowerInvariant() switch
        {
            "username" => OrderByField(members, joined => joined.Member.LoginName, descending),
            "name" => OrderByField(members, joined => joined.Node.Text, descending),
            "email" => OrderByField(members, joined => joined.Member.Email, descending),
            "membertype" => ThenByName(
                OrderByField(
                    members,
                    joined => nodes.Where(typeNode => typeNode.NodeId == joined.Content.ContentTypeId).Select(typeNode => typeNode.Text).FirstOrDefault(),
                    descending)),
            _ => throw new NotSupportedException($"Ordering by {ordering.OrderBy} not supported."),
        };

        return ordered.ThenBy(joined => joined.Node.NodeId);

        // Members of one type come in name order, in the direction the types are in.
        IOrderedQueryable<MemberJoinRow> ThenByName(IOrderedQueryable<MemberJoinRow> byMemberType) =>
            descending
                ? byMemberType.ThenByDescending(joined => joined.Node.Text)
                : byMemberType.ThenBy(joined => joined.Node.Text);
    }

    /// <inheritdoc />
    protected override async Task PersistNewItemAsync(IMember item) =>
        await AmbientScope.ExecuteWithContextAsync(async db =>
        {
            item.AddingEntity();

            EnsureSecurityStamp(item);
            item.SanitizeEntityPropertiesForXmlStorage();

            (NodeDto nodeDto, ContentDto contentDto, ContentVersionDto contentVersionDto) = BuildWriteRow(item, publishing: false);

            await PersistNewNodeAsync(db, item, nodeDto);

            // A delete is set-based and leaves the tracker alone, so a node still tracked here would refuse a
            // member saved later in the scope under the key of one deleted in between: the key is an alternate
            // key of the node.
            db.Entry(nodeDto).State = EntityState.Detached;

            await PersistNewContentAsync(db, item, contentDto);
            await PersistNewVersionAsync(db, item, contentVersionDto, publishing: false);
            await PersistNewMemberRowAsync(db, item);
            await PersistNewPropertyDataAsync(db, item, publishedVersionId: 0);

            await SetEntityTagsAsync(item);
            await OnUowRefreshedEntityAsync(item, CancellationToken.None);

            item.ResetDirtyProperties();

            return true;
        });

    /// <inheritdoc />
    protected override Task PersistUpdatedItemAsync(IMember item) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            ContentVersionDto version = await GetCurrentVersionRowAsync(db, item);

            item.UpdatingEntity();

            EnsureSecurityStamp(item);
            item.SanitizeEntityPropertiesForXmlStorage();
            await ApplyParentChangeAsync(db, item);

            (NodeDto nodeDto, ContentDto contentDto, ContentVersionDto contentVersionDto) = BuildWriteRow(item, publishing: false);

            await UpdateNodeRowAsync(db, item, nodeDto);
            await UpdateContentRowAsync(db, item, contentDto);
            await UpdateVersionRowsAsync(db, item, contentVersionDto, version.PreventCleanup, publishing: false);

            string? previousUsername = item.IsPropertyDirty(nameof(item.Username))
                ? await db.Members.Where(row => row.NodeId == item.Id).Select(row => row.LoginName).SingleOrDefaultAsync()
                : null;

            await UpdateMemberRowAsync(db, item);
            await PersistUpdatedPropertyDataAsync(db, item, item.VersionId, publishedVersionId: 0);

            await SetEntityTagsAsync(item);
            await OnUowRefreshedEntityAsync(item, CancellationToken.None);
            await ClearCachedMemberAsync(item);

            // The member is no longer the one with its previous username, so a lookup by it must not be served
            // the member cached there.
            if (previousUsername is not null && previousUsername != item.Username)
            {
                await UsernameCachePolicy.DeleteByUsernameAsync(previousUsername);
            }

            item.ResetDirtyProperties();

            return true;
        });

    /// <inheritdoc />
    protected override async Task PersistDeletedItemAsync(IMember entity)
    {
        await UsernameCachePolicy.DeleteByUsernameAsync(entity.Username);
        await base.PersistDeletedItemAsync(entity);
    }

    /// <inheritdoc />
    protected override async Task PersistEntitySpecificDeleteClausesAsync(UmbracoDbContext db, int nodeId)
    {
        IQueryable<Guid> memberKeys = db.Nodes.Where(node => node.NodeId == nodeId).Select(node => node.UniqueId);
        IQueryable<int> externalLoginIds = db.ExternalLogins
            .Where(externalLogin => memberKeys.Contains(externalLogin.UserOrMemberKey))
            .Select(externalLogin => externalLogin.Id);

        await db.ExternalLoginTokens.Where(token => externalLoginIds.Contains(token.ExternalLoginId)).ExecuteDeleteAsync();
        await db.ExternalLogins.Where(externalLogin => memberKeys.Contains(externalLogin.UserOrMemberKey)).ExecuteDeleteAsync();
        await db.Member2MemberGroups.Where(link => link.Member == nodeId).ExecuteDeleteAsync();
        await db.Members.Where(member => member.NodeId == nodeId).ExecuteDeleteAsync();
    }

    /// <inheritdoc />
    // A member has exactly one version, which is its current one, so an existing version can only ever be
    // refused; the guard is here so a caller gets the same answer as from the other content kinds.
    protected override Task PerformDeleteVersionAsync(int versionId, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            bool? current = await db.ContentVersions
                .Where(contentVersion => contentVersion.Id == versionId)
                .Select(contentVersion => (bool?)contentVersion.Current)
                .SingleOrDefaultAsync(cancellationToken);

            if (current is true)
            {
                throw new InvalidOperationException("Cannot delete the current version.");
            }

            return true;
        });

    /// <inheritdoc />
    protected override Task OnUowRefreshedEntityAsync(IMember entity, CancellationToken cancellationToken)
    {
#pragma warning disable CS0618 // Type or member is obsolete
        EventAggregator.Publish(new MemberRefreshNotification(entity, new EventMessages()));
#pragma warning restore CS0618
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override IMember BuildEntity(MemberRow row, IMemberType contentType) =>
        ContentBaseFactory.BuildEntity(row.Member, row.Node, row.ContentVersion, contentType);

    private static void EnsureSecurityStamp(IMember member)
    {
        if (member.SecurityStamp.IsNullOrWhiteSpace())
        {
            member.SecurityStamp = Guid.NewGuid().ToString();
        }
    }

    private Task<IMember?> PerformGetByUsernameAsync(string username, CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(async db =>
        {
            MemberRow? row = await OrderBySortOrder(WhereTextMatches(BuildMemberQuery(db), joined => joined.Member.LoginName, username, StringPropertyMatchType.Exact))
                .Select(ToContentRow)
                .FirstOrDefaultAsync(cancellationToken);

            if (row is null)
            {
                return null;
            }

            List<IMember> entities = await AssembleEntitiesAsync(db, [row], propertyAliases: null, loadTemplates: false, cancellationToken);
            return entities.FirstOrDefault();
        });

    private IQueryable<MemberJoinRow> BuildMemberQuery(UmbracoDbContext db) =>
        BuildBaseQuery(db, db.Nodes.Where(node => node.NodeObjectType == NodeObjectTypeKey));

    private async Task<IEnumerable<IMember>> ReadAsync(UmbracoDbContext db, IOrderedQueryable<MemberJoinRow> members, CancellationToken cancellationToken)
    {
        List<MemberRow> rows = await members.Select(ToContentRow).ToListAsync(cancellationToken);

        return rows.Count == 0
            ? []
            : await AssembleEntitiesAsync(db, rows, propertyAliases: null, loadTemplates: false, cancellationToken);
    }

    private async Task<PagedModel<IMember>> ReadPageAsync(
        UmbracoDbContext db,
        IQueryable<MemberJoinRow> matching,
        IOrderedQueryable<MemberJoinRow> ordered,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        int total = await matching.CountAsync(cancellationToken);
        if (total == 0)
        {
            return new PagedModel<IMember> { Total = 0, Items = [] };
        }

        List<MemberRow> rows = await ordered
            .Skip(skip)
            .Take(take)
            .Select(ToContentRow)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return new PagedModel<IMember> { Total = total, Items = [] };
        }

        List<IMember> items = await AssembleEntitiesAsync(db, rows, propertyAliases: null, loadTemplates: false, cancellationToken);
        return new PagedModel<IMember> { Total = total, Items = items };
    }

    private Task<PagedModel<IMember>> FindPagedAsync(
        Expression<Func<MemberJoinRow, string?>> text,
        string value,
        StringPropertyMatchType matchType,
        int skip,
        int take,
        CancellationToken cancellationToken) =>
        AmbientScope.ExecuteWithContextAsync(db =>
        {
            IQueryable<MemberJoinRow> matching = WhereTextMatches(BuildMemberQuery(db), text, value, matchType);

            return ReadPageAsync(db, matching, OrderByText(matching, text), skip, take, cancellationToken);
        });

    // A role is the name of a member group, so a member holds it through any group with that name; the
    // semi-join keeps a member of several such groups to one row.
    private static IQueryable<MemberJoinRow> WhereInGroup(UmbracoDbContext db, IQueryable<MemberJoinRow> members, string groupName)
    {
        IQueryable<int> memberIds = db.Member2MemberGroups
            .Join(
                db.Nodes.Where(groupNode => groupNode.NodeObjectType == Constants.ObjectTypes.MemberGroup && groupNode.Text == groupName),
                link => link.MemberGroup,
                groupNode => groupNode.NodeId,
                (link, groupNode) => link.Member);

        return members.Where(joined => memberIds.Contains(joined.Node.NodeId));
    }

    private static IQueryable<TSource> WhereTextMatches<TSource>(
        IQueryable<TSource> members,
        Expression<Func<TSource, string?>> text,
        string value,
        StringPropertyMatchType matchType)
    {
        Expression<Func<string?, bool>> matches = matchType switch
        {
            // A value given whole, a username or an email address above all, matches whatever its case. The
            // database upper-cases both sides, so the match depends neither on the column's collation nor on
            // .NET agreeing with the database about a letter's upper case.
            StringPropertyMatchType.Exact => candidate => candidate!.ToUpper() == EF.Parameter(value).ToUpper(),
            StringPropertyMatchType.Contains => LikeLiteral($"%{EscapeLikeValue(value)}%"),
            StringPropertyMatchType.StartsWith => LikeLiteral($"{EscapeLikeValue(value)}%"),
            StringPropertyMatchType.EndsWith => LikeLiteral($"%{EscapeLikeValue(value)}"),
            StringPropertyMatchType.Wildcard => candidate => EF.Functions.Like(candidate, value),
            _ => throw new ArgumentOutOfRangeException(nameof(matchType), matchType, null),
        };

        // The match is written once against a text and applied to the column the caller names.
        Expression matchesText = ReplacingExpressionVisitor.Replace(matches.Parameters[0], text.Body, matches.Body);
        return members.Where(Expression.Lambda<Func<TSource, bool>>(matchesText, text.Parameters));

        static Expression<Func<string?, bool>> LikeLiteral(string pattern) =>
            candidate => EF.Functions.Like(candidate, pattern, LikeEscapeCharacter);
    }

    // The character set opener is a wildcard on SQL Server only; escaped, it matches itself on both providers.
    private static string EscapeLikeValue(string value) =>
        value
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_")
            .Replace("[", @"\[");

    private static IQueryable<MemberJoinRow> WhereMatchesFilter(UmbracoDbContext db, IQueryable<MemberJoinRow> members, MemberFilter filter)
    {
        if (filter.MemberTypeId is Guid memberTypeKey)
        {
            IQueryable<NodeDto> nodes = db.Nodes;
            members = members.Where(joined => nodes.Any(typeNode => typeNode.NodeId == joined.Content.ContentTypeId && typeNode.UniqueId == memberTypeKey));
        }

        if (!filter.MemberGroupName.IsNullOrWhiteSpace())
        {
            members = WhereInGroup(db, members, filter.MemberGroupName);
        }

        if (filter.IsApproved is bool isApproved)
        {
            members = members.Where(joined => joined.Member.IsApproved == isApproved);
        }

        if (filter.IsLockedOut is bool isLockedOut)
        {
            // A row that holds no lockout value is not locked out.
            members = isLockedOut
                ? members.Where(joined => joined.Member.IsLockedOut == true)
                : members.Where(joined => joined.Member.IsLockedOut != true);
        }

        if (filter.Filter is not null)
        {
            string pattern = $"%{EscapeLikeValue(filter.Filter)}%";
            int? id = int.TryParse(filter.Filter, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedId) ? parsedId : null;
            Guid? key = Guid.TryParse(filter.Filter, out Guid parsedKey) ? parsedKey : null;

            // A text that is not an id or a key leaves that comparison against null, which no member matches.
            members = members.Where(joined =>
                EF.Functions.Like(joined.Node.Text, pattern, LikeEscapeCharacter)
                || EF.Functions.Like(joined.Member.Email, pattern, LikeEscapeCharacter)
                || EF.Functions.Like(joined.Member.LoginName, pattern, LikeEscapeCharacter)
                || joined.Node.NodeId == id
                || joined.Node.UniqueId == key);
        }

        return members;
    }

    private async Task PersistNewMemberRowAsync(UmbracoDbContext db, IMember member)
    {
        // A member created without a password gets one nobody knows, marked as such, and the entity carries
        // what was stored.
        if (member.RawPasswordValue.IsNullOrWhiteSpace())
        {
            member.RawPasswordValue = Constants.Security.EmptyPasswordPrefix + _passwordHasher.HashPassword(Guid.NewGuid().ToString("N"));
        }

        MemberDto memberDto = ContentBaseFactory.BuildEFCoreMemberDto(member, PasswordConfigurationToStore(member));
        db.Members.Add(memberDto);
        await db.SaveChangesAsync();

        // Every later write to the row is a set-based statement, which the context would not see on a row it
        // still tracked.
        db.Entry(memberDto).State = EntityState.Detached;
    }

    private async Task UpdateMemberRowAsync(UmbracoDbContext db, IMember member)
    {
        // A blank password is never written: it means the password is not being changed.
        var passwordChanged = member.IsPropertyDirty(nameof(member.RawPasswordValue)) && !string.IsNullOrWhiteSpace(member.RawPasswordValue);
        var loginChanged = member.IsPropertyDirty(nameof(member.Email)) || member.IsPropertyDirty(nameof(member.Username));

        // New credentials invalidate whatever was issued for the old ones, unless the caller already replaced
        // the stamp.
        if ((passwordChanged || loginChanged) && !member.IsPropertyDirty(nameof(member.SecurityStamp)))
        {
            member.SecurityStamp = Guid.NewGuid().ToString();
        }

        var changes = new List<Action<UpdateSettersBuilder<MemberDto>>>();

        void Change<TProperty>(bool changed, Expression<Func<MemberDto, TProperty>> column, TProperty value)
        {
            if (changed)
            {
                changes.Add(setters => setters.SetProperty(column, value));
            }
        }

        Change(member.IsPropertyDirty(nameof(member.SecurityStamp)), row => row.SecurityStampToken, member.SecurityStamp);
        Change(member.IsPropertyDirty(nameof(member.Email)), row => row.Email, member.Email);
        Change(member.IsPropertyDirty(nameof(member.Username)), row => row.LoginName, member.Username);
        Change(member.IsPropertyDirty(nameof(member.FailedPasswordAttempts)), row => row.FailedPasswordAttempts, member.FailedPasswordAttempts);
        Change(member.IsPropertyDirty(nameof(member.IsApproved)), row => row.IsApproved, member.IsApproved);
        Change(member.IsPropertyDirty(nameof(member.IsLockedOut)), row => row.IsLockedOut, member.IsLockedOut);
        Change(member.IsPropertyDirty(nameof(member.LastLockoutDate)), row => row.LastLockoutDate, member.LastLockoutDate);
        Change(member.IsPropertyDirty(nameof(member.LastLoginDate)), row => row.LastLoginDate, member.LastLoginDate);
        Change(member.IsPropertyDirty(nameof(member.LastPasswordChangeDate)), row => row.LastPasswordChangeDate, member.LastPasswordChangeDate);
        Change(passwordChanged, row => row.Password, member.RawPasswordValue!);

        // An address or username that changed has not been confirmed yet, and the entity says so as the row does.
        if (loginChanged)
        {
            member.EmailConfirmedDate = null;
        }

        Change(
            loginChanged || member.IsPropertyDirty(nameof(member.EmailConfirmedDate)),
            row => row.EmailConfirmedDate,
            loginChanged ? null : member.EmailConfirmedDate);

        // The configuration follows the password: it is written with a new password, and otherwise only to
        // replace a blank one with the default or to keep the marker of an unknown one.
        string? passwordConfiguration = PasswordConfigurationToStore(member);
        Change(
            passwordChanged || member.PasswordConfiguration.IsNullOrWhiteSpace() || passwordConfiguration == Constants.Security.UnknownPasswordConfigJson,
            row => row.PasswordConfig,
            passwordConfiguration);

        if (changes.Count == 0)
        {
            return;
        }

        await db.Members.Where(row => row.NodeId == member.Id).ExecuteUpdateAsync(setters =>
        {
            foreach (Action<UpdateSettersBuilder<MemberDto>> change in changes)
            {
                change(setters);
            }
        });
    }

    // A blank configuration is never stored: the default takes its place.
    private string? PasswordConfigurationToStore(IMember member) =>
        member.PasswordConfiguration.IsNullOrWhiteSpace() ? DefaultPasswordConfiguration : member.PasswordConfiguration;

    // Both entries a member is cached under. The one by key is flushed here rather than left to the cache
    // refresher: by the time that runs, notification handlers might already have consumed the cached version.
    private async Task ClearCachedMemberAsync(IMember member)
    {
        await UsernameCachePolicy.DeleteByUsernameAsync(member.Username);
        IsolatedCache.Clear(EntityTypeCacheKeyPrefix + member.Key);
    }

    /// <inheritdoc />
    protected override IQueryable<MemberJoinRow> BuildBaseQuery(
        UmbracoDbContext db,
        IQueryable<NodeDto> nodes,
        IQueryable<ContentVersionDto> contentVersions) =>
        nodes
            .Join(contentVersions, node => node.NodeId, contentVersion => contentVersion.NodeId, (node, contentVersion) => new { node, contentVersion })
            .Join(db.Content, joined => joined.node.NodeId, content => content.NodeId, (joined, content) => new { joined.node, joined.contentVersion, content })
            .Join(db.Members, joined => joined.node.NodeId, member => member.NodeId, (joined, member) => new { joined.node, joined.contentVersion, joined.content, member })
            .GroupJoin(db.ContentTypes, joined => joined.content.ContentTypeId, contentType => contentType.NodeId, (joined, contentTypeGroup) => new { joined.node, joined.contentVersion, joined.content, joined.member, contentTypeGroup })
            .SelectMany(joined => joined.contentTypeGroup.DefaultIfEmpty(), (joined, contentType) => new { joined.node, joined.contentVersion, joined.content, joined.member, contentType })
            .GroupJoin(db.Nodes, joined => joined.node.ParentId, parentNode => parentNode.NodeId, (joined, parentNodeGroup) => new { joined.node, joined.contentVersion, joined.content, joined.member, joined.contentType, parentNodeGroup })
            .SelectMany(joined => joined.parentNodeGroup.DefaultIfEmpty(), (joined, parentNode) => new { joined.node, joined.contentVersion, joined.content, joined.member, joined.contentType, parentNode })
            .Select(joined => new MemberJoinRow
            {
                Node = joined.node,
                Content = joined.content,
                ContentVersion = joined.contentVersion,
                Member = joined.member,
                ContentType = joined.contentType,
                ParentNode = joined.parentNode,
            });
}
