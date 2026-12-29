using System.Data.Common;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Cms.Infrastructure.Persistence.Mappers;
using Umbraco.Cms.Infrastructure.Persistence.Querying;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;
using IMapperCollection = Umbraco.Cms.Infrastructure.Persistence.Mappers.IMapperCollection;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
/// Represents the UserRepository for doing CRUD operations for <see cref="IUser"/>
/// </summary>
internal sealed class UserRepository : EntityRepositoryBase<Guid, IUser>, IUserRepository
{
    private readonly IMapperCollection _mapperCollection;
    private readonly GlobalSettings _globalSettings;
    private readonly SecuritySettings _securitySettings;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly IRuntimeState _runtimeState;
    private string? _passwordConfigJson;
    private bool _passwordConfigInitialized;
    private readonly Lock _sqliteValidateSessionLock = new();
    private readonly IDictionary<string, IPermissionMapper> _permissionMappers;

    /// <summary>
    ///     Initializes a new instance of the <see cref="UserRepository" /> class.
    /// </summary>
    /// <param name="scopeAccessor">The scope accessor.</param>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="mapperCollection">The mapper collection.</param>
    /// <param name="globalSettings">The global settings.</param>
    /// <param name="securitySettings">The password configuration.</param>
    /// <param name="jsonSerializer">The JSON serializer.</param>
    /// <param name="runtimeState">State of the runtime.</param>
    /// <param name="repositoryCacheVersionService">The repository cache version service.</param>
    /// <param name="permissionMappers">The permission mappers.</param>
    /// <param name="cacheSyncService">The cache synchronization service.</param>
    /// <exception cref="System.ArgumentNullException">
    ///     mapperCollection
    ///     or
    ///     globalSettings
    ///     or
    ///     passwordConfiguration
    /// </exception>
    public UserRepository(
        IScopeAccessor scopeAccessor,
        AppCaches appCaches,
        ILogger<UserRepository> logger,
        IMapperCollection mapperCollection,
        IOptions<GlobalSettings> globalSettings,
        IOptions<SecuritySettings> securitySettings,
        IJsonSerializer jsonSerializer,
        IRuntimeState runtimeState,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        IEnumerable<IPermissionMapper> permissionMappers,
        ICacheSyncService cacheSyncService)
        : base(
            scopeAccessor,
            appCaches,
            logger,
            repositoryCacheVersionService,
            cacheSyncService)
    {
        _mapperCollection = mapperCollection ?? throw new ArgumentNullException(nameof(mapperCollection));
        _globalSettings = globalSettings.Value ?? throw new ArgumentNullException(nameof(globalSettings));
        _securitySettings =
            securitySettings.Value ?? throw new ArgumentNullException(nameof(securitySettings));
        _jsonSerializer = jsonSerializer;
        _runtimeState = runtimeState;
        _permissionMappers = permissionMappers.ToDictionary(x => x.Context);
    }

    /// <summary>
    ///     Returns a serialized dictionary of the password configuration that is stored against the user in the database
    /// </summary>
    private string? DefaultPasswordConfigJson
    {
        get
        {
            if (_passwordConfigInitialized)
            {
                return _passwordConfigJson;
            }

            var passwordConfig = new PersistedPasswordSettings
            {
                HashAlgorithm = _securitySettings.UserPassword.HashAlgorithmType
            };

            _passwordConfigJson = passwordConfig == null ? null : _jsonSerializer.Serialize(passwordConfig);
            _passwordConfigInitialized = true;
            return _passwordConfigJson;
        }
    }

    private IEnumerable<IUser> ConvertFromDtos(IEnumerable<UserDto> dtos) =>
        dtos.Select(x => UserFactory.BuildEntity(_globalSettings, x, _permissionMappers));

    #region Overrides of RepositoryBase<Guid,IUser>

    protected override IUser? PerformGet(Guid key)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<UserDto>()
            .From<UserDto>()
            .Where<UserDto>(x => x.Key == key);

        List<UserDto>? dtos = Database.Fetch<UserDto>(sql);
        if (dtos.Count == 0)
        {
            return null;
        }

        PerformGetReferencedDtos(dtos);
        return UserFactory.BuildEntity(_globalSettings, dtos[0], _permissionMappers);
    }

    protected override Guid GetEntityId(IUser entity) => entity.Key;

    /// <summary>
    ///     Returns a user by username
    /// </summary>
    /// <param name="username">The username of the user to retrieve.</param>
    /// <param name="includeSecurityData">
    ///     Can be used for slightly faster user lookups if the result doesn't require security data (i.e. groups, apps &amp; start nodes).
    /// </param>
    /// <returns>
    ///     A non cached <see cref="IUser" /> instance
    /// </returns>
    public IUser? GetByUsername(string username, bool includeSecurityData) =>
        GetWith(sql => sql.Where<UserDto>(x => x.Login == username), includeSecurityData);

    /// <summary>
    /// Retrieves a user entity by username specifically for upgrade operations.
    /// </summary>
    /// <param name="username">The username of the user to retrieve for upgrade.</param>
    /// <returns>The <see cref="IUser"/> instance matching the specified username, or <c>null</c> if no user is found.</returns>
    public IUser? GetForUpgradeByUsername(string username) => GetUpgradeUserWith(sql => sql.Where<UserDto>(x => x.Login == username));

    /// <summary>
    /// Retrieves a user entity for upgrade operations by matching the specified email address.
    /// </summary>
    /// <param name="email">The email address of the user to look up.</param>
    /// <returns>The <see cref="IUser"/> instance matching the email, or <c>null</c> if no user is found.</returns>
    public IUser? GetForUpgradeByEmail(string email) => GetUpgradeUserWith(sql => sql.Where<UserDto>(x => x.Email == email));

    /// <summary>
    /// Retrieves the user with the specified identifier for upgrade operations.
    /// </summary>
    /// <param name="id">The unique identifier of the user to retrieve.</param>
    /// <returns>The <see cref="IUser"/> instance if found; otherwise, <c>null</c>.</returns>
    public IUser? GetForUpgrade(int id) => GetUpgradeUserWith(sql => sql.Where<UserDto>(x => x.Id == id));

    private IUser? GetUpgradeUserWith(Action<Sql<ISqlContext>> with)
    {
        if (_runtimeState.Level is not RuntimeLevel.Upgrade and not RuntimeLevel.Upgrading)
        {
            return null;
        }

        // We'll only return a user if we're in upgrade mode.
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<UserDto>(
                dto => dto.Id,
                dto => dto.UserName,
                dto => dto.Email,
                dto => dto.Login,
                dto => dto.Password,
                dto => dto.PasswordConfig,
                dto => dto.SecurityStampToken,
                dto => dto.UserLanguage,
                dto => dto.LastLockoutDate,
                dto => dto.Disabled,
                dto => dto.NoConsole)
            .From<UserDto>();

        with(sql);

        UserDto? userDto = Database.Fetch<UserDto>(sql).FirstOrDefault();

        if (userDto is null)
        {
            return null;
        }

        PerformGetReferencedDtos(new List<UserDto> { userDto });

        return UserFactory.BuildEntity(_globalSettings, userDto, _permissionMappers);
    }

    /// <summary>
    ///     Returns a user by id
    /// </summary>
    /// <param name="id">The user ID to retrieve.</param>
    /// <param name="includeSecurityData">
    ///     This is really only used for a shim in order to upgrade to 7.6 but could be used
    ///     for slightly faster user lookups if the result doesn't require security data (i.e. groups, apps &amp; start nodes)
    /// </param>
    /// <returns>
    ///     A non cached <see cref="IUser"/> instance
    /// </returns>
    public IUser? Get(int? id, bool includeSecurityData) =>
        GetWith(sql => sql.Where<UserDto>(x => x.Id == id), includeSecurityData);

    /// <summary>
    /// Retrieves the user profile associated with the specified username.
    /// </summary>
    /// <param name="username">The username whose profile is to be retrieved.</param>
    /// <returns>The <see cref="IProfile"/> for the given username, or <c>null</c> if no user is found.</returns>
    public IProfile? GetProfile(string username)
    {
        UserDto? dto = GetDtoWith(sql => sql.Where<UserDto>(x => x.Login == username), false);
        return dto == null ? null : new UserProfile(dto.Id, dto.UserName);
    }

    /// <summary>
    /// Retrieves the user profile associated with the specified user ID.
    /// </summary>
    /// <param name="id">The ID of the user whose profile is to be retrieved.</param>
    /// <returns>The <see cref="IProfile"/> for the given user ID, or <c>null</c> if no user is found.</returns>
    public IProfile? GetProfile(int id)
    {
        UserDto? dto = GetDtoWith(sql => sql.Where<UserDto>(x => x.Id == id), false);
        return dto == null ? null : new UserProfile(dto.Id, dto.UserName);
    }

    /// <summary>
    /// Retrieves a dictionary containing the number of users for each <see cref="UserState"/>.
    /// </summary>
    /// <returns>
    /// A dictionary where each key is a <see cref="UserState"/> value representing a user state, and the corresponding value is the count of users in that state.
    /// </returns>
    public IDictionary<UserState, int> GetUserStates()
    {
        // These keys in this query map to the `Umbraco.Core.Models.Membership.UserState` enum
        var keyAlias = SqlSyntax.GetQuotedName("Key");
        var valueAlias = SqlSyntax.GetQuotedName("Value");
        var userTableName = QuoteTableName("umbracoUser");
        var sql = @$"SELECT -1 AS {keyAlias}, COUNT(id) AS {valueAlias} FROM {userTableName}
UNION
SELECT 0 AS {keyAlias}, COUNT(id) AS {valueAlias} FROM {userTableName}
    WHERE {QuoteColumnName("userDisabled")} = 0 AND {QuoteColumnName("userNoConsole")} = 0 AND {QuoteColumnName("lastLoginDate")} IS NOT NULL
UNION
SELECT 1 AS {keyAlias}, COUNT(id) AS {valueAlias} FROM {userTableName} WHERE {QuoteColumnName("userDisabled")} = 1
UNION
SELECT 2 AS {keyAlias}, COUNT(id) AS {valueAlias} FROM {userTableName} WHERE {QuoteColumnName("userNoConsole")} = 1
UNION
SELECT 3 AS {keyAlias}, COUNT(id) AS {valueAlias} FROM {userTableName}
    WHERE {QuoteColumnName("lastLoginDate")} IS NULL AND {QuoteColumnName("userDisabled")} = 1 AND {QuoteColumnName("invitedDate")} IS NOT NULL
UNION
SELECT 4 AS {keyAlias}, COUNT(id) AS {valueAlias} FROM {userTableName}
    WHERE {QuoteColumnName("userDisabled")} = 0 AND {QuoteColumnName("userNoConsole")} = 0 AND {QuoteColumnName("lastLoginDate")} IS NULL";

        Dictionary<int, int>? result = Database.Dictionary<int, int>(sql);

        return result.ToDictionary(x => (UserState)x.Key, x => x.Value);
    }

    /// <summary>
    /// Creates a new login session for a user and optionally clears stale sessions.
    /// </summary>
    /// <param name="userId">The ID of the user for whom to create the login session.</param>
    /// <param name="requestingIpAddress">The IP address from which the login request originated.</param>
    /// <param name="cleanStaleSessions">If true, removes login sessions older than 15 days.</param>
    /// <returns>The GUID of the newly created login session.</returns>
    public Guid CreateLoginSession(int? userId, string requestingIpAddress, bool cleanStaleSessions = true)
    {
        DateTime now = DateTime.UtcNow;
        var dto = new UserLoginDto
        {
            UserId = userId,
            IpAddress = requestingIpAddress,
            LoggedIn = now,
            LastValidated = now,
            LoggedOut = null,
            SessionId = Guid.NewGuid()
        };
        Database.Insert(dto);

        if (cleanStaleSessions)
        {
            ClearLoginSessions(TimeSpan.FromDays(15));
        }

        return dto.SessionId;
    }

    /// <summary>
    /// Validates whether the specified session ID is valid for the given user.
    /// </summary>
    /// <param name="userId">The unique identifier of the user whose session is being validated.</param>
    /// <param name="sessionId">The unique identifier of the login session to validate.</param>
    /// <returns><c>true</c> if the session is valid for the user; otherwise, <c>false</c>.</returns>
    public bool ValidateLoginSession(int userId, Guid sessionId)
    {
        // HACK: Avoid a deadlock - BackOfficeCookieOptions OnValidatePrincipal
        // After existing session times out and user logs in again ~ 4 requests come in at once that hit the
        // "update the validate date" code path, check up the call stack there are a few variables that can make this not occur.
        // TODO: more generic fix, do something with ForUpdate? wait on a mutex? add a distributed lock? etc.
        if (Database.DatabaseType.IsSqlite())
        {
            lock (_sqliteValidateSessionLock)
            {
                return ValidateLoginSessionInternal(userId, sessionId);
            }
        }

        return ValidateLoginSessionInternal(userId, sessionId);
    }

    private bool ValidateLoginSessionInternal(int userId, Guid sessionId)
    {
        // with RepeatableRead transaction mode, read-then-update operations can
        // cause deadlocks, and the ForUpdate() hint is required to tell the database
        // to acquire an exclusive lock when reading

        // that query is going to run a *lot*, make it a template
        SqlTemplate t = SqlContext.Templates.Get("Umbraco.Core.UserRepository.ValidateLoginSession", s => s
            .Select<UserLoginDto>()
            .From<UserLoginDto>()
            .Where<UserLoginDto>(x => x.SessionId == SqlTemplate.Arg<Guid>("sessionId"))
            .ForUpdate()
            .SelectTop(1)); // Stick at end, SQL server syntax provider will insert at start of query after "select ", but sqlite will append limit to end.

        Sql<ISqlContext> sql = t.Sql(sessionId);

        UserLoginDto? found = Database.FirstOrDefault<UserLoginDto>(sql);
        if (found == null || found.UserId != userId || found.LoggedOut.HasValue)
        {
            return false;
        }

        //now detect if there's been a timeout
        if (DateTime.UtcNow - found.LastValidated > _globalSettings.TimeOut)
        {
            //timeout detected, update the record
            if (Logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
            {
                Logger.LogDebug("ClearLoginSession for sessionId {sessionId}", sessionId);
            }
            ClearLoginSession(sessionId);
            return false;
        }

        //update the validate date
        if (Logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            Logger.LogDebug("Updating LastValidatedUtc for sessionId {sessionId}", sessionId);
        }
        found.LastValidated = DateTime.UtcNow;
        Database.Update(found);
        return true;
    }

    /// <summary>
    /// Clears all login sessions for the specified user.
    /// </summary>
    /// <param name="userId">The ID of the user whose login sessions will be cleared.</param>
    /// <returns>The number of login sessions deleted.</returns>
    public int ClearLoginSessions(int userId) =>
        Database.Delete<UserLoginDto>(Sql().Where<UserLoginDto>(x => x.UserId == userId));

    public int ClearLoginSessions(TimeSpan timespan)
    {
        DateTime fromDate = DateTime.UtcNow - timespan;
        return Database.Delete<UserLoginDto>(Sql().Where<UserLoginDto>(x => x.LastValidated < fromDate));
    }

    /// <summary>
    /// Marks the specified login session as logged out by setting its logout time to the current UTC time.
    /// </summary>
    /// <param name="sessionId">The unique identifier of the login session to mark as logged out.</param>
    public void ClearLoginSession(Guid sessionId) =>
        // TODO: why is that one updating and not deleting?
        Database.Execute(Sql()
            .Update<UserLoginDto>(u => u.Set(x => x.LoggedOut, DateTime.UtcNow))
            .Where<UserLoginDto>(x => x.SessionId == sessionId));


    protected override IEnumerable<IUser> PerformGetAll(params Guid[]? ids)
    {
        List<UserDto> dtos = ids?.Length == 0
            ? GetDtosWith(null, true)
            : GetDtosWith(sql => sql.WhereIn<UserDto>(x => x.Key, ids), true);
        var users = new IUser[dtos.Count];
        var i = 0;
        foreach (UserDto dto in dtos)
        {
            users[i++] = UserFactory.BuildEntity(_globalSettings, dto, _permissionMappers);
        }

        return users;
    }

    protected override IEnumerable<IUser> PerformGetByQuery(IQuery<IUser> query)
    {
        var dtos = GetDtosWith(sql => new SqlTranslator<IUser>(sql, query).Translate(), true)
            .DistinctBy(x => x.Id)
            .ToList();

        var users = new IUser[dtos.Count];
        var i = 0;
        foreach (UserDto dto in dtos)
        {
            users[i++] = UserFactory.BuildEntity(_globalSettings, dto, _permissionMappers);
        }

        return users;
    }

    private IUser? GetWith(Action<Sql<ISqlContext>> with, bool includeReferences)
    {
        UserDto? dto = GetDtoWith(with, includeReferences);
        return dto == null ? null : UserFactory.BuildEntity(_globalSettings, dto, _permissionMappers);
    }

    private UserDto? GetDtoWith(Action<Sql<ISqlContext>> with, bool includeReferences)
    {
        List<UserDto> dtos = GetDtosWith(with, includeReferences);
        return dtos.FirstOrDefault();
    }

    private List<UserDto> GetDtosWith(Action<Sql<ISqlContext>>? with, bool includeReferences)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<UserDto>()
            .From<UserDto>();

        with?.Invoke(sql);

        List<UserDto>? dtos = Database.Fetch<UserDto>(sql);

        if (includeReferences)
        {
            PerformGetReferencedDtos(dtos);
        }

        return dtos;
    }

    // NPoco cannot fetch 2+ references at a time
    // plus it creates a combinatorial explosion
    // better use extra queries
    // unfortunately, SqlCe doesn't support multiple result sets
    private void PerformGetReferencedDtos(List<UserDto> dtos)
    {
        if (dtos.Count == 0)
        {
            return;
        }

        List<int> userIds = dtos.Count == 1 ? new List<int> { dtos[0].Id } : dtos.Select(x => x.Id).ToList();
        Dictionary<int, UserDto>? xUsers = dtos.Count == 1 ? null : dtos.ToDictionary(x => x.Id, x => x);

        var groupIds = new List<int>();
        var groupKeys = new List<Guid>();
        Sql<ISqlContext> sql;
        try
        {
            groupKeys = Database.ExecuteInSavepoint(() => Database.FetchByGroups<UserGroupDto, int>(userIds, Constants.Sql.MaxParameterCount, ints =>
            {
                return SqlContext.Sql()
                    .Select<UserGroupDto>(x => x.Id, x => x.Key)
                    .From<UserGroupDto>()
                    .InnerJoin<User2UserGroupDto>().On<UserGroupDto, User2UserGroupDto>((left, right) => left.Id == right.UserGroupId)
                    .WhereIn<User2UserGroupDto>(x => x.UserId, ints);
            }).Select(x => x.Key).ToList());
        }
        catch (DbException)
        {
            // ignore doing upgrade, as we know the Key potentially do not exists
            if (_runtimeState.Level is not RuntimeLevel.Upgrade and not RuntimeLevel.Upgrading)
            {
                throw;
            }

        }


        // get users2groups
        List<User2UserGroupDto>? user2Groups = Database.FetchByGroups<User2UserGroupDto, int>(userIds, Constants.Sql.MaxParameterCount, ints =>
        {
            return SqlContext.Sql()
                .Select<User2UserGroupDto>()
                .From<User2UserGroupDto>()
                .WhereIn<User2UserGroupDto>(x => x.UserId, ints);
        }).ToList();

        if (groupIds.Any() is false)
        {
            //this can happen if we are upgrading, so we try do read from this table, as we counn't because of the key earlier
            groupIds = user2Groups.Select(x => x.UserGroupId).Distinct().ToList();
        }

        // get groups
        // We wrap this in a try-catch, as this might throw errors when you try to login before having migrated your database
        Dictionary<int, UserGroupDto> groups;
        try
        {
            sql = SqlContext.Sql()
                .Select<UserGroupDto>()
                .From<UserGroupDto>()
                .WhereIn<UserGroupDto>(x => x.Id, groupIds);

            groups = Database.ExecuteInSavepoint(() => Database.Fetch<UserGroupDto>(sql))
                .ToDictionary(x => x.Id, x => x);
        }
        catch (Exception e)
        {
            Logger.LogDebug(e, "Couldn't get user groups. This should only happens doing the migration that add new columns to user groups");

            sql = SqlContext.Sql()
                .Select<UserGroupDto>(x => x.Id, x => x.Alias, x => x.StartContentId, x => x.StartMediaId)
                .From<UserGroupDto>()
                .WhereIn<UserGroupDto>(x => x.Id, groupIds);

            groups = Database.Fetch<UserGroupDto>(sql)
                .ToDictionary(x => x.Id, x => x);
        }

        // get groups2apps

        sql = SqlContext.Sql()
            .Select<UserGroup2AppDto>()
            .From<UserGroup2AppDto>()
            .WhereIn<UserGroup2AppDto>(x => x.UserGroupId, groupIds);

        var groups2Apps = Database.Fetch<UserGroup2AppDto>(sql)
            .GroupBy(x => x.UserGroupId)
            .ToDictionary(x => x.Key, x => x);

        // get start nodes
        List<UserStartNodeDto>? startNodes = Database.FetchByGroups<UserStartNodeDto, int>(userIds, Constants.Sql.MaxParameterCount, ints =>
        {
            return SqlContext.Sql()
                .Select<UserStartNodeDto>()
                .From<UserStartNodeDto>()
                .WhereIn<UserStartNodeDto>(x => x.UserId, ints);
        }).ToList();

        // get groups2languages

        sql = SqlContext.Sql()
            .Select<UserGroup2LanguageDto>()
            .From<UserGroup2LanguageDto>()
            .WhereIn<UserGroup2LanguageDto>(x => x.UserGroupId, groupIds);

        Dictionary<int, IGrouping<int, UserGroup2LanguageDto>> groups2languages;
        try
        {
            groups2languages = Database.Fetch<UserGroup2LanguageDto>(sql)
                .GroupBy(x => x.UserGroupId)
                .ToDictionary(x => x.Key, x => x);
        }
        catch
        {
            // If we get an error, the table has not been made in the database yet, set the list to an empty one
            groups2languages = new Dictionary<int, IGrouping<int, UserGroup2LanguageDto>>();
        }

        // get groups2permissions
        sql = SqlContext.Sql()
            .Select<UserGroup2PermissionDto>()
            .From<UserGroup2PermissionDto>()
            .WhereIn<UserGroup2PermissionDto>(x => x.UserGroupKey, groupKeys);

        Dictionary<Guid, IGrouping<Guid, UserGroup2PermissionDto>> groups2permissions;
        try
        {
            groups2permissions = Database.Fetch<UserGroup2PermissionDto>(sql)
                .GroupBy(x => x.UserGroupKey)
                .ToDictionary(x => x.Key, x => x);
        }
        catch
        {
            // If we get an error, the table has not been made in the database yet, set the list to an empty one
            groups2permissions = new Dictionary<Guid, IGrouping<Guid, UserGroup2PermissionDto>>();
        }

        // get groups2granularPermissions

        sql = SqlContext.Sql()
            .Select<UserGroup2GranularPermissionDto>()
            .From<UserGroup2GranularPermissionDto>()
            .WhereIn<UserGroup2GranularPermissionDto>(x => x.UserGroupKey, groupKeys);


        Dictionary<Guid, IGrouping<Guid, UserGroup2GranularPermissionDto>> groups2GranularPermissions;
        try
        {
            groups2GranularPermissions = Database.Fetch<UserGroup2GranularPermissionDto>(sql)
               .GroupBy(x => x.UserGroupKey)
               .ToDictionary(x => x.Key, x => x);
        }
        catch
        {
            // If we get an error, the table has not been made in the database yet, set the list to an empty one
            groups2GranularPermissions = new Dictionary<Guid, IGrouping<Guid, UserGroup2GranularPermissionDto>>();
        }


        // map groups

        foreach (User2UserGroupDto? user2Group in user2Groups)
        {
            if (groups.TryGetValue(user2Group.UserGroupId, out UserGroupDto? group))
            {
                UserDto dto = xUsers == null ? dtos[0] : xUsers[user2Group.UserId];
                dto.UserGroupDtos.Add(group); // user2group is distinct
            }
        }

        // map start nodes

        foreach (UserStartNodeDto? startNode in startNodes)
        {
            UserDto dto = xUsers == null ? dtos[0] : xUsers[startNode.UserId];
            dto.UserStartNodeDtos.Add(startNode); // hashset = distinct
        }

        // map apps

        foreach (UserGroupDto? group in groups.Values)
        {
            if (groups2Apps.TryGetValue(group.Id, out IGrouping<int, UserGroup2AppDto>? list))
            {
                group.UserGroup2AppDtos = list.ToList(); // groups2apps is distinct
            }

        }



        // map languages

        foreach (UserGroupDto group in groups.Values)
        {
            if (groups2languages.TryGetValue(group.Id, out IGrouping<int, UserGroup2LanguageDto>? list))
            {
                group.UserGroup2LanguageDtos = list.ToList(); // groups2apps is distinct
            }
        }

        // map group permissions
        foreach (UserGroupDto? group in groups.Values)
        {
            if (groups2permissions.TryGetValue(group.Key, out IGrouping<Guid, UserGroup2PermissionDto>? list))
            {
                group.UserGroup2PermissionDtos = list.ToList(); // groups2apps is distinct
            }
        }

        // map granular permissions

        foreach (UserGroupDto? group in groups.Values)
        {
            if (groups2GranularPermissions.TryGetValue(group.Key, out IGrouping<Guid, UserGroup2GranularPermissionDto>? list))
            {
                group.UserGroup2GranularPermissionDtos = list.ToList(); // groups2apps is distinct
            }
        }

    }

    #endregion

    #region Overrides of EntityRepositoryBase<int,IUser>

    protected override Sql<ISqlContext> GetBaseQuery(bool isCount)
    {
        if (isCount)
        {
            return SqlContext.Sql()
                .SelectCount()
                .From<UserDto>();
        }

        return SqlContext.Sql()
            .Select<UserDto>()
            .From<UserDto>();
    }

    private static void AddGroupLeftJoin(Sql<ISqlContext> sql) =>
        sql
            .LeftJoin<User2UserGroupDto>()
            .On<User2UserGroupDto, UserDto>(left => left.UserId, right => right.Id)
            .LeftJoin<UserGroupDto>()
            .On<UserGroupDto, User2UserGroupDto>(left => left.Id, right => right.UserGroupId)
            .LeftJoin<UserGroup2AppDto>()
            .On<UserGroup2AppDto, UserGroupDto>(left => left.UserGroupId, right => right.Id)
            .LeftJoin<UserStartNodeDto>()
            .On<UserStartNodeDto, UserDto>(left => left.UserId, right => right.Id);

    private Sql<ISqlContext> GetBaseQuery(string columns) =>
        SqlContext.Sql()
            .Select(columns)
            .From<UserDto>();

    protected override string GetBaseWhereClause() => $"{QuoteTableName(UserDto.TableName)}.id = @id";

    protected override IEnumerable<string> GetDeleteClauses()
    {
        var userColName = QuoteColumnName("userId");
        var list = new List<string>
        {
            $"DELETE FROM {QuoteTableName(UserLoginDto.TableName)} WHERE {userColName} = @id",
            $"DELETE FROM {QuoteTableName(User2UserGroupDto.TableName)} WHERE {userColName} = @id",
            $"DELETE FROM {QuoteTableName(User2NodeNotifyDto.TableName)} WHERE {userColName} = @id",
            $"DELETE FROM {QuoteTableName(User2ClientIdDto.TableName)} WHERE {userColName} = @id",
            $"DELETE FROM {QuoteTableName(Constants.DatabaseSchema.Tables.UserStartNode)} WHERE {userColName} = @id",
            @$"DELETE FROM {QuoteTableName(ExternalLoginTokenDto.TableName)} WHERE {QuoteColumnName("externalLoginId")} =
                (SELECT id FROM {QuoteTableName(ExternalLoginDto.TableName)} WHERE {QuoteColumnName("userOrMemberKey")} = @key)",
            $"DELETE FROM {QuoteTableName(ExternalLoginDto.TableName)} WHERE {QuoteColumnName("userOrMemberKey")} = @key",

            // Content and audit entries outlive the user who made them, so only the reference is removed.
            $"UPDATE {QuoteTableName(NodeDto.TableName)} SET {QuoteColumnName(NodeDto.UserIdColumnName)} = NULL WHERE {QuoteColumnName(NodeDto.UserIdColumnName)} = @id",
            $"UPDATE {QuoteTableName(ContentVersionDto.TableName)} SET {userColName} = NULL WHERE {userColName} = @id",
            $"UPDATE {QuoteTableName(ContentVersionCultureVariationDto.TableName)} SET {QuoteColumnName(ContentVersionCultureVariationDto.UpdateUserIdColumnName)} = NULL WHERE {QuoteColumnName(ContentVersionCultureVariationDto.UpdateUserIdColumnName)} = @id",
            $"UPDATE {QuoteTableName(LogDto.TableName)} SET {userColName} = NULL WHERE {userColName} = @id",
            $"DELETE FROM {QuoteTableName(Constants.DatabaseSchema.Tables.User)} WHERE id = @id",
        };
        return list;
    }

    protected override void PersistDeletedItem(IUser entity)
    {
        // Clear user group caches for any user groups associated with the deleted user.
        // We need to do this because the count of the number of users in the user group is cached
        // along with the user group, and if we've made changes to the user groups assigned to the user,
        // the count for the groups need to be refreshed.
        foreach (IReadOnlyUserGroup group in entity.Groups)
        {
            ClearRepositoryCacheForUserGroup(group.Id);
        }

        IEnumerable<string> deletes = GetDeleteClauses();
        foreach (var delete in deletes)
        {
            Database.Execute(delete, new { id = entity.Id, key = GetEntityId(entity) });
        }

        entity.DeleteDate = DateTime.UtcNow;
    }

    protected override void PersistNewItem(IUser entity)
    {
        entity.AddingEntity();

        // ensure security stamp if missing
        if (entity.SecurityStamp.IsNullOrWhiteSpace())
        {
            entity.SecurityStamp = Guid.NewGuid().ToString();
        }

        UserDto userDto = UserFactory.BuildDto(entity);

        // check if we have a user config else use the default
        userDto.PasswordConfig = entity.PasswordConfiguration ?? DefaultPasswordConfigJson;

        var id = Convert.ToInt32(Database.Insert(userDto));
        entity.Id = id;

        if (entity.IsPropertyDirty("StartContentIds"))
        {
            AddingOrUpdateStartNodes(
                entity,
                Enumerable.Empty<UserStartNodeDto>(),
                UserStartNodeDto.StartNodeTypeValue.Content,
                entity.StartContentIds);
        }

        if (entity.IsPropertyDirty("StartMediaIds"))
        {
            AddingOrUpdateStartNodes(
                entity,
                Enumerable.Empty<UserStartNodeDto>(),
                UserStartNodeDto.StartNodeTypeValue.Media,
                entity.StartMediaIds);
        }

        if (entity.IsPropertyDirty("StartElementIds"))
        {
            AddingOrUpdateStartNodes(
                entity,
                Enumerable.Empty<UserStartNodeDto>(),
                UserStartNodeDto.StartNodeTypeValue.Element,
                entity.StartElementIds);
        }

        if (entity.IsPropertyDirty("StartDocumentBlueprintIds"))
        {
            AddingOrUpdateStartNodes(
                entity,
                Enumerable.Empty<UserStartNodeDto>(),
                UserStartNodeDto.StartNodeTypeValue.DocumentBlueprint,
                entity.StartDocumentBlueprintIds);
        }

        if (entity.IsPropertyDirty("Groups"))
        {
            // Lookup all assigned groups.
            List<UserGroupDto> assigned = [];
            if (entity.Groups.Any())
            {
                Sql<ISqlContext> sql = SqlContext.Sql()
                    .SelectAll()
                    .From<UserGroupDto>()
                    .WhereIn<UserGroupDto>(x => x.Alias, entity.Groups.Select(x => x.Alias).ToArray());
                assigned = Database.Fetch<UserGroupDto>(sql);
            }

            foreach (UserGroupDto? groupDto in assigned)
            {
                var dto = new User2UserGroupDto { UserGroupId = groupDto.Id, UserId = entity.Id };
                Database.Insert(dto);
            }

            // Clear user group caches for the user groups associated with the new user.
            // We need to do this because the count of the number of users in the user group is cached
            // along with the user group, and if we've made changes to the user groups assigned to the user,
            // the count for the groups need to be refreshed.
            foreach (IReadOnlyUserGroup group in entity.Groups)
            {
                ClearRepositoryCacheForUserGroup(group.Id);
            }
        }

        entity.ResetDirtyProperties();
    }

    protected override void PersistUpdatedItem(IUser entity)
    {
        // updates Modified date
        entity.UpdatingEntity();

        // ensure security stamp if missing
        if (entity.SecurityStamp.IsNullOrWhiteSpace())
        {
            entity.SecurityStamp = Guid.NewGuid().ToString();
        }

        UserDto userDto = UserFactory.BuildDto(entity);

        // build list of columns to check for saving - we don't want to save the password if it hasn't changed!
        // list the columns to save, NOTE: would be nice to not have hard coded strings here but no real good way around that
        var colsToSave = new Dictionary<string, string>
        {
            //TODO: Change these to constants + nameof
            {"userDisabled", "IsApproved"},
            {"userNoConsole", "IsLockedOut"},
            {"startStructureID", "StartContentId"},
            {"startMediaID", "StartMediaId"},
            {"userName", "Name"},
            {"userLogin", "Username"},
            {"userEmail", "Email"},
            {"userLanguage", "Language"},
            {"securityStampToken", "SecurityStamp"},
            {"lastLockoutDate", "LastLockoutDate"},
            {"lastPasswordChangeDate", "LastPasswordChangeDate"},
            {"lastLoginDate", "LastLoginDate"},
            {"failedLoginAttempts", "FailedPasswordAttempts"},
            {"createDate", "CreateDate"},
            {"updateDate", "UpdateDate"},
            {"avatar", "Avatar"},
            {"emailConfirmedDate", "EmailConfirmedDate"},
            {"invitedDate", "InvitedDate"}
        };

        // create list of properties that have changed
        var changedCols = colsToSave
            .Where(col => entity.IsPropertyDirty(col.Value))
            .Select(col => col.Key)
            .ToList();

        if (entity.IsPropertyDirty("SecurityStamp"))
        {
            changedCols.Add("securityStampToken");
        }

        // DO NOT update the password if it has not changed or if it is null or empty
        if (entity.IsPropertyDirty("RawPasswordValue") && entity.RawPasswordValue.IsNullOrWhiteSpace() == false)
        {
            changedCols.Add("userPassword");

            // If the security stamp hasn't already updated we need to force it
            if (entity.IsPropertyDirty("SecurityStamp") == false)
            {
                userDto.SecurityStampToken = entity.SecurityStamp = Guid.NewGuid().ToString();
                changedCols.Add("securityStampToken");
            }

            // check if we have a user config else use the default
            userDto.PasswordConfig = entity.PasswordConfiguration ?? DefaultPasswordConfigJson;
            changedCols.Add("passwordConfig");
        }

        // If userlogin or the email has changed then need to reset security stamp
        if (changedCols.Contains("userLogin") || changedCols.Contains("userEmail"))
        {
            userDto.EmailConfirmedDate = null;
            changedCols.Add("emailConfirmedDate");

            // If the security stamp hasn't already updated we need to force it
            if (entity.IsPropertyDirty("SecurityStamp") == false)
            {
                userDto.SecurityStampToken = entity.SecurityStamp = Guid.NewGuid().ToString();
                changedCols.Add("securityStampToken");
            }
        }

        //only update the changed cols
        if (changedCols.Count > 0)
        {
            Database.Update(userDto, changedCols);
        }

        if (entity.IsPropertyDirty("StartContentIds")
            || entity.IsPropertyDirty("StartMediaIds")
            || entity.IsPropertyDirty("StartElementIds")
            || entity.IsPropertyDirty("StartDocumentBlueprintIds"))
        {
            Sql<ISqlContext> sql = SqlContext.Sql()
                .SelectAll()
                .From<UserStartNodeDto>()
                .Where<UserStartNodeDto>(x => x.UserId == entity.Id);
            List<UserStartNodeDto>? assignedStartNodes =
                Database.Fetch<UserStartNodeDto>(sql);

            if (entity.IsPropertyDirty("StartContentIds"))
            {
                AddingOrUpdateStartNodes(entity, assignedStartNodes, UserStartNodeDto.StartNodeTypeValue.Content, entity.StartContentIds);
            }

            if (entity.IsPropertyDirty("StartMediaIds"))
            {
                AddingOrUpdateStartNodes(entity, assignedStartNodes, UserStartNodeDto.StartNodeTypeValue.Media, entity.StartMediaIds);
            }

            if (entity.IsPropertyDirty("StartElementIds"))
            {
                AddingOrUpdateStartNodes(entity, assignedStartNodes, UserStartNodeDto.StartNodeTypeValue.Element, entity.StartElementIds);
            }

            if (entity.IsPropertyDirty("StartDocumentBlueprintIds"))
            {
                AddingOrUpdateStartNodes(entity, assignedStartNodes, UserStartNodeDto.StartNodeTypeValue.DocumentBlueprint, entity.StartDocumentBlueprintIds);
            }
        }

        if (entity.IsPropertyDirty("Groups"))
        {
            // Get all user groups Ids currently assigned to the user.
            Sql<ISqlContext> sql = SqlContext.Sql()
                .Select<User2UserGroupDto>(x => x.UserGroupId)
                .From<User2UserGroupDto>()
                .Where<User2UserGroupDto>(c => c.UserId == entity.Id);

            List<int> existingUserGroupIds = Database.Fetch<int>(sql);

            // Get the user groups Ids that need to be removed and added.
            var userGroupsIdsToRemove = existingUserGroupIds
                .Except(entity.Groups.Select(x => x.Id))
                .ToList();
            var userGroupIdsToAdd = entity.Groups
                .Select(x => x.Id)
                .Except(existingUserGroupIds)
                .ToList();

            // Remove user groups that are no longer assigned to the user.
            if (userGroupsIdsToRemove.Count > 0)
            {
                Database.Delete<User2UserGroupDto>(
                    Sql()
                        .Where<User2UserGroupDto>(x => x.UserId == entity.Id)
                        .WhereIn<User2UserGroupDto>(x => x.UserGroupId, userGroupsIdsToRemove));
            }

            // Add user groups that are newly assigned to the user.
            if (userGroupIdsToAdd.Count > 0)
            {
                IEnumerable<User2UserGroupDto> user2UserGroupDtos = userGroupIdsToAdd
                    .Select(userGroupId => new User2UserGroupDto
                    {
                        UserGroupId = userGroupId,
                        UserId = entity.Id,
                    });
                Database.InsertBulk(user2UserGroupDtos);
            }

            // Clear user group caches for any user group that have been removed or added.
            // We need to do this because the count of the number of users in the user group is cached
            // along with the user group, and if we've made changes to the user groups assigned to the user,
            // the count for the groups need to be refreshed.
            var userGroupIdsToRefresh = userGroupsIdsToRemove
                .Union(userGroupIdsToAdd)
                .ToList();
            foreach (int userGroupIdToRefresh in userGroupIdsToRefresh)
            {
                ClearRepositoryCacheForUserGroup(userGroupIdToRefresh);
            }
        }

        entity.ResetDirtyProperties();
    }

    private void ClearRepositoryCacheForUserGroup(int id)
    {
        // In a default mode scope, the global cache is only cleared once the scope completes
        MarkCacheWritten<IUserGroup>();
        IAppPolicyCache userGroupCache = AppCaches.IsolatedCaches.GetOrCreate<IUserGroup>();
        if (AmbientScope is Scope scope)
        {
            userGroupCache = scope.GetRepositoryCache<IUserGroup>(userGroupCache);
        }

        string cacheKey = RepositoryCacheKeys.GetKey<IUserGroup, int>(id);
        userGroupCache.Clear(cacheKey);
    }

    private void AddingOrUpdateStartNodes(
        IEntity entity,
        IEnumerable<UserStartNodeDto> current,
        UserStartNodeDto.StartNodeTypeValue startNodeType,
        int[]? entityStartIds)
    {
        if (entityStartIds is null)
        {
            return;
        }

        var assignedIds = current.Where(x => x.StartNodeType == (int)startNodeType).Select(x => x.StartNode).ToArray();

        // remove the ones not assigned to the entity
        var toDelete = assignedIds.Except(entityStartIds).ToArray();
        if (toDelete.Length > 0)
        {
            Sql<ISqlContext> sql = SqlContext.Sql()
                .Delete<UserStartNodeDto>()
                .Where<UserStartNodeDto>(x => x.UserId == entity.Id)
                .WhereIn<UserStartNodeDto>(x => x.StartNode, toDelete);
            Database.Execute(sql);
        }

        // add the ones not currently in the db
        var toAdd = entityStartIds.Except(assignedIds).ToArray();
        foreach (var i in toAdd)
        {
            var dto = new UserStartNodeDto { StartNode = i, StartNodeType = (int)startNodeType, UserId = entity.Id };
            Database.Insert(dto);
        }
    }

    #endregion

    #region Implementation of IUserRepository

    /// <summary>
    /// Returns the number of users that satisfy the specified query criteria.
    /// </summary>
    /// <param name="query">An <see cref="IQuery{IUser}"/> instance used to filter users; may be <c>null</c> to count all users.</param>
    /// <returns>The total number of users matching the query.</returns>
    public int GetCountByQuery(IQuery<IUser>? query)
    {
        var userIdQuoted = SqlSyntax.GetQuotedColumn(UserDto.TableName, "id");
        Sql<ISqlContext> sqlClause = GetBaseQuery(userIdQuoted);
        var translator = new SqlTranslator<IUser>(sqlClause, query);
        Sql<ISqlContext> subquery = translator.Translate();
        //get the COUNT base query
        Sql<ISqlContext>? sql = GetBaseQuery(true)
            .Append(new Sql($"WHERE {userIdQuoted} IN ({subquery.SQL})", subquery.Arguments));

        return Database.ExecuteScalar<int>(sql);
    }

    protected override bool PerformExists(Guid key)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .SelectCount()
            .From<UserDto>()
            .Where<UserDto>(x => x.Key == key);

        return Database.ExecuteScalar<int>(sql) > 0;
    }

    /// <summary>
    /// Determines whether a user with the specified username exists.
    /// </summary>
    /// <param name="username">The username to check for existence.</param>
    /// <returns>True if the user exists; otherwise, false.</returns>
    public bool Exists(string username) => ExistsByUserName(username);

    /// <summary>
    /// Determines whether a user with the specified username exists.
    /// </summary>
    /// <param name="username">The username to check for existence.</param>
    /// <returns>True if a user with the specified username exists; otherwise, false.</returns>
    public bool ExistsByUserName(string username)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .SelectCount()
            .From<UserDto>()
            .Where<UserDto>(x => x.UserName == username);

        return Database.ExecuteScalar<int>(sql) > 0;
    }

    /// <summary>
    /// Retrieves a non-cached <see cref="IUser"/> instance for the specified user ID, or <c>null</c> if no user is found.
    /// </summary>
    /// <remarks>
    /// This is a bit hacky, as we're stealing some of the cache implementation, so we also can cache user by id
    /// We do however need this, as all content have creatorId (as int) and thus when we index content
    /// this gets called for each content item, and we need to cache the user to avoid a lot of db calls
    /// TODO: Remove this once CreatorId gets migrated to a key.
    /// </remarks>
    /// <param name="id">The ID of the user to retrieve.</param>
    /// <returns>
    /// A non-cached <see cref="IUser"/> instance if a user with the specified ID exists; otherwise, <c>null</c>.
    /// </returns>
    public IUser? Get(int id)
    {
        EnsureIsolatedCacheIsSynced();

        string cacheKey = RepositoryCacheKeys.GetKey<IUser, int>(id);
        IUser? cachedUser = IsolatedCache.GetCacheItem<IUser>(cacheKey);
        if (cachedUser is not null)
        {
            return cachedUser;
        }

        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<UserDto>()
            .From<UserDto>()
            .Where<UserDto>(x => x.Id == id);

        List<UserDto>? dtos = Database.Fetch<UserDto>(sql);

        if (dtos.Count == 0)
        {
            return null;
        }

        PerformGetReferencedDtos(dtos);

        IUser user = UserFactory.BuildEntity(_globalSettings, dtos[0], _permissionMappers);
        IsolatedCache.Insert(cacheKey, () => user, RepositoryCacheConstants.DefaultCacheDuration, true);

        return user;
    }

    /// <summary>
    /// Determines whether a user with the specified login exists.
    /// </summary>
    /// <param name="login">The login identifier to check for existence.</param>
    /// <returns>True if a user with the specified login exists; otherwise, false.</returns>
    public bool ExistsByLogin(string login)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .SelectCount()
            .From<UserDto>()
            .Where<UserDto>(x => x.Login == login);

        return Database.ExecuteScalar<int>(sql) > 0;
    }

    /// <summary>
    ///     Gets a list of <see cref="IUser" /> objects associated with a given group
    /// </summary>
    /// <param name="groupId">Id of group</param>
    /// <returns>An enumerable collection of <see cref="IUser" /> objects in the specified group.</returns>
    public IEnumerable<IUser> GetAllInGroup(int groupId) => GetAllInOrNotInGroup(groupId, true);

    /// <summary>
    ///     Gets a list of <see cref="IUser" /> objects not associated with a given group
    /// </summary>
    /// <param name="groupId">Id of group</param>
    /// <returns>An enumerable collection of <see cref="IUser" /> objects not in the specified group.</returns>
    public IEnumerable<IUser> GetAllNotInGroup(int groupId) => GetAllInOrNotInGroup(groupId, false);

    private IEnumerable<IUser> GetAllInOrNotInGroup(int groupId, bool include)
    {
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<UserDto>()
            .From<UserDto>();

        Sql<ISqlContext> inSql = SqlContext.Sql()
            .Select<User2UserGroupDto>(x => x.UserId)
            .From<User2UserGroupDto>()
            .Where<User2UserGroupDto>(x => x.UserGroupId == groupId);

        if (include)
        {
            sql.WhereIn<UserDto>(x => x.Id, inSql);
        }
        else
        {
            sql.WhereNotIn<UserDto>(x => x.Id, inSql);
        }


        List<UserDto>? dtos = Database.Fetch<UserDto>(sql);

        //adds missing bits like content and media start nodes
        PerformGetReferencedDtos(dtos);

        return ConvertFromDtos(dtos);
    }

    /// <summary>
    ///     Gets paged user results
    /// </summary>
    /// <param name="query">The query to filter users.</param>
    /// <param name="pageIndex">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="totalRecords">The total number of records matching the query.</param>
    /// <param name="orderBy">The expression to order results by.</param>
    /// <param name="orderDirection">The sort direction.</param>
    /// <param name="includeUserGroups">
    ///     A filter to only include user that belong to these user groups
    /// </param>
    /// <param name="excludeUserGroups">
    ///     A filter to only include users that do not belong to these user groups
    /// </param>
    /// <param name="userState">Optional parameter to filter by specified user state</param>
    /// <param name="filter">Optional filter to apply to results.</param>
    /// <returns>A paged enumerable of users.</returns>
    /// <remarks>
    ///     The query supplied will ONLY work with data specifically on the umbracoUser table because we are using NPoco paging
    ///     (SQL paging)
    /// </remarks>
    public IEnumerable<IUser> GetPagedResultsByQuery(
        IQuery<IUser>? query,
        long pageIndex,
        int pageSize,
        out long totalRecords,
        Expression<Func<IUser, object?>> orderBy,
        Direction orderDirection = Direction.Ascending,
        string[]? includeUserGroups = null,
        string[]? excludeUserGroups = null,
        UserState[]? userState = null,
        IQuery<IUser>? filter = null)
        => GetPagedResultsByQuery(
            query,
            pageIndex,
            pageSize,
            out totalRecords,
            orderBy,
            orderDirection,
            includeUserGroups,
            excludeUserGroups,
            userState,
            userKinds: null,
            filter);

    /// <inheritdoc />
    public IEnumerable<IUser> GetPagedResultsByQuery(
        IQuery<IUser>? query,
        long pageIndex,
        int pageSize,
        out long totalRecords,
        Expression<Func<IUser, object?>> orderBy,
        Direction orderDirection,
        string[]? includeUserGroups,
        string[]? excludeUserGroups,
        UserState[]? userState,
        UserKind[]? userKinds,
        IQuery<IUser>? filter = null)
    {
        ArgumentNullException.ThrowIfNull(orderBy);

        // create base query
        Sql<ISqlContext> sql = SqlContext.Sql()
            .Select<UserDto>()
            .From<UserDto>();

        // apply query
        if (query != null)
        {
            sql = new SqlTranslator<IUser>(sql, query).Translate();
        }

        // get filtered sql
        Sql<ISqlContext> filteredSql = ApplyFilter(sql, query, includeUserGroups, excludeUserGroups, userState, userKinds, filter);

        // get sorted sql
        Sql<ISqlContext> sqlNodeIdsWithSort =
            ApplySort(filteredSql, orderBy, orderDirection);

        // get a page of results and total count
        Page<UserDto>? pagedResult = Database.Page<UserDto>(pageIndex + 1, pageSize, sqlNodeIdsWithSort);
        totalRecords = Convert.ToInt32(pagedResult.TotalItems);

        // map references
        PerformGetReferencedDtos(pagedResult.Items);
        return pagedResult.Items.Select(x => UserFactory.BuildEntity(_globalSettings, x, _permissionMappers));
    }

    private string GetSuQueryInExclude(string inOrNotIn)
    {
        var userIdQuoted = SqlSyntax.GetQuotedColumn("umbracoUser", "id");
        // this is used to get the correct query for the in or not in clause
        return @$"AND ({userIdQuoted} {inOrNotIn} (SELECT DISTINCT {userIdQuoted}
            FROM {QuoteTableName("umbracoUser")}
            INNER JOIN {QuoteTableName("umbracoUser2UserGroup")}
            ON {QuoteColumnName("umbracoUser2UserGroup", "userId")} = {userIdQuoted}
            INNER JOIN {QuoteTableName("umbracoUserGroup")}
            ON {QuoteColumnName("umbracoUserGroup", "id")} = {QuoteColumnName("umbracoUser2UserGroup", "userGroupId")}
            WHERE {QuoteColumnName("umbracoUserGroup", "userGroupAlias")} IN (@userGroups)))";
    }

    /// <summary>
    /// Retrieves all unique client IDs that are associated with users in the system.
    /// </summary>
    /// <returns>An <see cref="IEnumerable{String}"/> containing all client ID strings.</returns>
    public IEnumerable<string> GetAllClientIds()
        => Database.Fetch<string>(SqlContext.Sql()
            .Select<User2ClientIdDto>(d => d.ClientId)
            .From<User2ClientIdDto>());

    /// <summary>
    /// Gets the client IDs associated with the specified user ID.
    /// </summary>
    /// <param name="id">The user ID to retrieve client IDs for.</param>
    /// <returns>An enumerable collection of client IDs.</returns>
    public IEnumerable<string> GetClientIds(int id)
        => Database.Fetch<string>(SqlContext.Sql()
            .Select<User2ClientIdDto>(d => d.ClientId)
            .From<User2ClientIdDto>()
            .Where<User2ClientIdDto>(d => d.UserId == id));

    /// <summary>
    /// Adds a client identifier associated with the specified user ID.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="clientId">The client identifier to add.</param>
    public void AddClientId(int id, string clientId)
        => Database.Insert(new User2ClientIdDto { UserId = id, ClientId = clientId });

    /// <summary>
    /// Removes the association between the specified user and client ID.
    /// </summary>
    /// <param name="id">The unique identifier of the user.</param>
    /// <param name="clientId">The client ID to remove from the user.</param>
    /// <returns><c>true</c> if the client ID was successfully removed; otherwise, <c>false</c>.</returns>
    public bool RemoveClientId(int id, string clientId)
        => Database.Delete<User2ClientIdDto>(SqlContext.Sql()
            .Where<User2ClientIdDto>(d => d.UserId == id && d.ClientId == clientId)) > 0;

    /// <summary>
    /// Retrieves a user associated with the specified client ID.
    /// </summary>
    /// <param name="clientId">The client ID to look up.</param>
    /// <returns>
    /// The <see cref="IUser"/> associated with the given client ID, or <c>null</c> if no such user exists.
    /// </returns>
    public IUser? GetByClientId(string clientId)
    {
        var userId = Database.ExecuteScalar<int>(
            SqlContext.Sql()
                .Select<User2ClientIdDto>(d => d.UserId)
                .From<User2ClientIdDto>()
                .Where<User2ClientIdDto>(d => d.ClientId == clientId));
        if (userId == 0)
        {
            return null;
        }

        return Get(userId);
    }

    private Sql<ISqlContext> ApplyFilter(Sql<ISqlContext> sql, IQuery<IUser>? query, string[]? includeUserGroups, string[]? excludeUserGroups, UserState[]? userState, UserKind[]? userKinds, IQuery<IUser>? filter)
    {
        Sql<ISqlContext>? filterSql = PrepareFilterSql(includeUserGroups, excludeUserGroups, userState, userKinds, filter);
        if (filterSql == null)
        {
            return sql;
        }

        // ensure we don't append a WHERE if there is already one
        var args = filterSql.Arguments;
        var sqlFilter = query != null
            ? filterSql.SQL
            : " WHERE " + filterSql.SQL.TrimStart("AND ");

        sql.Append(SqlContext.Sql(sqlFilter, args));

        return sql;
    }

    private Sql<ISqlContext> ApplySort(
        Sql<ISqlContext> sql,
        Expression<Func<IUser, object?>>? orderBy,
        Direction orderDirection)
    {
        if (orderBy == null)
        {
            return sql;
        }

        MemberInfo? expressionMember = ExpressionHelper.GetMemberInfo(orderBy);
        BaseMapper mapper = _mapperCollection[typeof(IUser)];
        var mappedField = mapper.Map(expressionMember?.Name);

        if (mappedField.IsNullOrWhiteSpace())
        {
            throw new ArgumentException("Could not find a mapping for the column specified in the orderBy clause");
        }

        // beware! NPoco paging code parses the query to isolate the ORDER BY fragment,
        // using a regex that wants "([\w\.\[\]\(\)\s""`,]+)" - meaning that anything
        // else in orderBy is going to break NPoco / not be detected

        // beware! NPoco paging code (in PagingHelper) collapses everything [foo].[bar]
        // to [bar] only, so we MUST use aliases, cannot use [table].[field]

        // beware! pre-2012 SqlServer is using a convoluted syntax for paging, which
        // includes "SELECT ROW_NUMBER() OVER (ORDER BY ...) poco_rn FROM SELECT (...",
        // so anything added here MUST also be part of the inner SELECT statement, ie
        // the original statement, AND must be using the proper alias, as the inner SELECT
        // will hide the original table.field names entirely

        var orderByField = sql.GetAliasedField(mappedField);

        if (orderDirection == Direction.Ascending)
        {
            sql.OrderBy(orderByField);
        }
        else
        {
            sql.OrderByDescending(orderByField);
        }

        return sql;
    }

    /// <inheritdoc />
    public void InvalidateSessionsForRemovedProviders(IEnumerable<string> currentLoginProviders)
    {
        // Get all the user keys associated with the removed providers.
        Sql<ISqlContext> idsQuery = SqlContext.Sql()
            .Select<ExternalLoginDto>(x => x.UserOrMemberKey)
            .From<ExternalLoginDto>()
            .Where<ExternalLoginDto>(x => !x.LoginProvider.StartsWith(Constants.Security.MemberExternalAuthenticationTypePrefix)) // Only invalidate sessions relating to backoffice users, not members.
            .WhereNotIn<ExternalLoginDto>(x => x.LoginProvider, currentLoginProviders);
        List<Guid> userKeysAssociatedWithRemovedProviders = Database.Fetch<Guid>(idsQuery);
        if (userKeysAssociatedWithRemovedProviders.Count == 0)
        {
            return;
        }

        // Invalidate the security stamps on the users associated with the removed providers.
        Sql<ISqlContext> updateSecurityStampsQuery = Sql()
            .Update<UserDto>(u => u.Set(x => x.SecurityStampToken, "0".PadLeft(32, '0')))
            .WhereIn<UserDto>(x => x.Key, userKeysAssociatedWithRemovedProviders);
        Database.Execute(updateSecurityStampsQuery);

        // Delete the OpenIddict tokens for the users associated with the removed providers.
        // The following is safe from SQL injection as we are dealing with GUIDs, not strings.
        var userKeysForInClause = string.Join("','", userKeysAssociatedWithRemovedProviders.Select(x => x.ToString()));
        Database.Execute($"DELETE FROM {QuoteTableName("umbracoOpenIddictTokens")} WHERE {QuoteColumnName("Subject")} IN ('{userKeysForInClause}')");
    }

    private Sql<ISqlContext>? PrepareFilterSql(string[]? includeUserGroups, string[]? excludeUserGroups, UserState[]? userState, UserKind[]? userKinds, IQuery<IUser>? filter)
    {
        Sql<ISqlContext>? filterSql = null;

        Tuple<string, object[]>[]? customFilterWheres = filter?.GetWhereClauses().ToArray();
        var hasCustomFilter = customFilterWheres != null && customFilterWheres.Length > 0;
        if (hasCustomFilter
            || (includeUserGroups != null && includeUserGroups.Length > 0)
            || (excludeUserGroups != null && excludeUserGroups.Length > 0)
            || (userState != null && userState.Length > 0 && userState.Contains(UserState.All) == false)
            || (userKinds != null && userKinds.Length > 0))
        {
            filterSql = SqlContext.Sql();

            if (hasCustomFilter)
            {
                foreach (Tuple<string, object[]> clause in customFilterWheres!)
                {
                    filterSql.Append($"AND ({clause.Item1})", clause.Item2);
                }
            }

            FilterByIncludedUserGroups(includeUserGroups, filterSql);

            FilterByExcludedUserGroups(excludeUserGroups, filterSql);

            FilterByUserState(userState, filterSql);

            FilterByUserKind(userKinds, filterSql);
        }

        return filterSql;
    }

    private void FilterByIncludedUserGroups(string[]? includeUserGroups, Sql<ISqlContext> filterSql)
    {
        if (includeUserGroups != null && includeUserGroups.Length > 0)
        {
            string subQuery = GetSuQueryInExclude("IN");
            filterSql.Append(subQuery, new { userGroups = includeUserGroups });
        }
    }

    private void FilterByExcludedUserGroups(string[]? excludeUserGroups, Sql<ISqlContext> filterSql)
    {
        if (excludeUserGroups != null && excludeUserGroups.Length > 0)
        {
            string subQuery = GetSuQueryInExclude("NOT IN");
            filterSql.Append(subQuery, new { userGroups = excludeUserGroups });
        }
    }

    /// <summary>
    /// Appends user state filtering conditions to the specified SQL filter based on the provided user states.
    /// </summary>
    /// <remarks>If multiple user states are specified, the resulting filter will match users in any of the
    /// given states. The method does not modify the filter if no applicable user states are provided.</remarks>
    /// <param name="userState">An array of user states to filter by. If null, empty, or contains the 'All' state, no filtering is applied.</param>
    /// <param name="filterSql">The SQL filter to which the user state conditions are appended. If null, no conditions are added.</param>
    private void FilterByUserState(UserState[]? userState, Sql<ISqlContext> filterSql)
    {
        // the "ALL" state doesn't require any filtering so we ignore that, if it exists in the list we don't do any filtering
        if (userState != null && userState.Length > 0)
        {
            if (userState.Contains(UserState.All) == false)
            {
                var sb = new StringBuilder("(");
                var appended = false;
                var userDisabled = QuoteColumnName("userDisabled");
                var userNoConsole = QuoteColumnName("userNoConsole");
                var lastLoginDate = QuoteColumnName("lastLoginDate");
                var invitedDate = QuoteColumnName("invitedDate");

                var falseValue = SqlSyntax.ConvertIntegerToBoolean(0);
                var trueValue = SqlSyntax.ConvertIntegerToBoolean(1);
                if (userState.Contains(UserState.Active))
                {
                    sb.Append($"({userDisabled} = {falseValue} AND {userNoConsole} = {falseValue} AND {lastLoginDate} IS NOT NULL)");
                    appended = true;
                }

                if (userState.Contains(UserState.Inactive))
                {
                    if (appended)
                    {
                        sb.Append(" OR ");
                    }

                    sb.Append($"({userDisabled} = {falseValue} AND {userNoConsole} = {falseValue} AND {lastLoginDate} IS NULL)");
                    appended = true;
                }

                if (userState.Contains(UserState.Disabled))
                {
                    if (appended)
                    {
                        sb.Append(" OR ");
                    }

                    sb.Append($"({userDisabled} = {trueValue})");
                    appended = true;
                }

                if (userState.Contains(UserState.LockedOut))
                {
                    if (appended)
                    {
                        sb.Append(" OR ");
                    }

                    sb.Append($"({userNoConsole} = {trueValue})");
                    appended = true;
                }

                if (userState.Contains(UserState.Invited))
                {
                    if (appended)
                    {
                        sb.Append(" OR ");
                    }

                    sb.Append($"({lastLoginDate} IS NULL AND {userDisabled} = {trueValue} AND {invitedDate} IS NOT NULL)");
                    appended = true;
                }

                sb.Append(")");

                filterSql.Append("AND " + sb);
            }
        }
    }

    /// <summary>
    /// Appends user kind filtering conditions to the specified SQL filter based on the provided user kinds.
    /// </summary>
    /// <param name="userKinds">An array of user kinds to filter by. If null or empty, no conditions are added.</param>
    /// <param name="filterSql">The SQL filter to which the user kind condition is appended.</param>
    private void FilterByUserKind(UserKind[]? userKinds, Sql<ISqlContext> filterSql)
    {
        if (userKinds != null && userKinds.Length > 0)
        {
            var kindColumn = QuoteColumnName("kind");
            var kindValues = userKinds.Select(x => (short)x).ToArray();
            filterSql.Append($"AND ({kindColumn} IN (@kinds))", new { kinds = kindValues });
        }
    }

    #endregion
}
