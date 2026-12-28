// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services.Changes;

namespace Umbraco.Extensions;

/// <summary>
/// Extension methods for <see cref="DistributedCache" />.
/// </summary>
public static class DistributedCacheExtensions
{
    #region PublicAccessCacheRefresher

    /// <summary>
    ///     Refreshes all public access entries in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshPublicAccess(this DistributedCache dc)
        => dc.RefreshAll(PublicAccessCacheRefresher.UniqueId);

    /// <summary>
    ///     Refreshes all public access entries in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshPublicAccessAsync(this DistributedCache dc)
        => dc.RefreshAllAsync(PublicAccessCacheRefresher.UniqueId);

    #endregion

    #region UserCacheRefresher

    /// <summary>
    ///     Removes the specified users from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="users">The users to remove from cache.</param>
    public static void RemoveUserCache(this DistributedCache dc, IEnumerable<IUser> users)
        => dc.RefreshByPayload(UserCacheRefresher.UniqueId, GetUserPayloads(users));

    /// <summary>
    ///     Removes the specified users from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="users">The users to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveUserCacheAsync(this DistributedCache dc, IEnumerable<IUser> users)
        => dc.RefreshByPayloadAsync(UserCacheRefresher.UniqueId, GetUserPayloads(users));

    /// <summary>
    ///     Refreshes the specified users in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="users">The users to refresh in cache.</param>
    public static void RefreshUserCache(this DistributedCache dc, IEnumerable<IUser> users)
        => dc.RefreshByPayload(UserCacheRefresher.UniqueId, GetUserPayloads(users));

    /// <summary>
    ///     Refreshes the specified users in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="users">The users to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshUserCacheAsync(this DistributedCache dc, IEnumerable<IUser> users)
        => dc.RefreshByPayloadAsync(UserCacheRefresher.UniqueId, GetUserPayloads(users));

    /// <summary>
    ///     Refreshes all users in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshAllUserCache(this DistributedCache dc)
        => dc.RefreshAll(UserCacheRefresher.UniqueId);

    private static IEnumerable<UserCacheRefresher.JsonPayload> GetUserPayloads(IEnumerable<IUser> users)
        => users.Select(x => new UserCacheRefresher.JsonPayload()
        {
            Id = x.Id,
            Key = x.Key,
        });

    #endregion

    #region UserGroupCacheRefresher

    /// <summary>
    ///     Removes a user group from the distributed cache by user identifier.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="userId">The user identifier.</param>
    public static void RemoveUserGroupCache(this DistributedCache dc, int userId)
        => dc.Remove(UserGroupCacheRefresher.UniqueId, userId);

    /// <summary>
    ///     Removes the specified user groups from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="userGroups">The user groups to remove from cache.</param>
    public static void RemoveUserGroupCache(this DistributedCache dc, IEnumerable<IUserGroup> userGroups)
        => dc.Remove(UserGroupCacheRefresher.UniqueId, userGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes the specified user groups from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="userGroups">The user groups to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveUserGroupCacheAsync(this DistributedCache dc, IEnumerable<IUserGroup> userGroups)
        => dc.RemoveAsync(UserGroupCacheRefresher.UniqueId, userGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes a user group in the distributed cache by user identifier.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="userId">The user identifier.</param>
    public static void RefreshUserGroupCache(this DistributedCache dc, int userId)
        => dc.Refresh(UserGroupCacheRefresher.UniqueId, userId);

    /// <summary>
    ///     Refreshes the specified user groups in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="userGroups">The user groups to refresh in cache.</param>
    public static void RefreshUserGroupCache(this DistributedCache dc, IEnumerable<IUserGroup> userGroups)
        => dc.Refresh(UserGroupCacheRefresher.UniqueId, userGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes the specified user groups in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="userGroups">The user groups to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshUserGroupCacheAsync(this DistributedCache dc, IEnumerable<IUserGroup> userGroups)
        => dc.RefreshAsync(UserGroupCacheRefresher.UniqueId, userGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes all user groups in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshAllUserGroupCache(this DistributedCache dc)
        => dc.RefreshAll(UserGroupCacheRefresher.UniqueId);

    /// <summary>
    ///     Refreshes all user groups in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshAllUserGroupCacheAsync(this DistributedCache dc)
        => dc.RefreshAllAsync(UserGroupCacheRefresher.UniqueId);

    #endregion

    #region TemplateCacheRefresher

    /// <summary>
    ///     Refreshes a template in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="templateId">The template identifier.</param>
    public static void RefreshTemplateCache(this DistributedCache dc, int templateId)
        => dc.Refresh(TemplateCacheRefresher.UniqueId, templateId);

    /// <summary>
    ///     Refreshes the specified templates in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="templates">The templates to refresh in cache.</param>
    public static void RefreshTemplateCache(this DistributedCache dc, IEnumerable<ITemplate> templates)
        => dc.Refresh(TemplateCacheRefresher.UniqueId, templates.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes the specified templates in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="templates">The templates to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshTemplateCacheAsync(this DistributedCache dc, IEnumerable<ITemplate> templates)
        => dc.RefreshAsync(TemplateCacheRefresher.UniqueId, templates.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes a template from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="templateId">The template identifier.</param>
    public static void RemoveTemplateCache(this DistributedCache dc, int templateId)
        => dc.Remove(TemplateCacheRefresher.UniqueId, templateId);

    /// <summary>
    ///     Removes the specified templates from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="templates">The templates to remove from cache.</param>
    public static void RemoveTemplateCache(this DistributedCache dc, IEnumerable<ITemplate> templates)
        => dc.Remove(TemplateCacheRefresher.UniqueId, templates.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes the specified templates from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="templates">The templates to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveTemplateCacheAsync(this DistributedCache dc, IEnumerable<ITemplate> templates)
        => dc.RemoveAsync(TemplateCacheRefresher.UniqueId, templates.Select(x => x.Id).Distinct().ToArray());

    #endregion

    #region DictionaryCacheRefresher

    /// <summary>
    ///     Refreshes a dictionary item in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dictionaryItemId">The dictionary item identifier.</param>
    public static void RefreshDictionaryCache(this DistributedCache dc, int dictionaryItemId)
        => dc.Refresh(DictionaryCacheRefresher.UniqueId, dictionaryItemId);

    /// <summary>
    ///     Refreshes the specified dictionary items in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dictionaryItems">The dictionary items to refresh in cache.</param>
    public static void RefreshDictionaryCache(this DistributedCache dc, IEnumerable<IDictionaryItem> dictionaryItems)
        => dc.Refresh(DictionaryCacheRefresher.UniqueId, dictionaryItems.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes the specified dictionary items in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dictionaryItems">The dictionary items to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshDictionaryCacheAsync(this DistributedCache dc, IEnumerable<IDictionaryItem> dictionaryItems)
        => dc.RefreshAsync(DictionaryCacheRefresher.UniqueId, dictionaryItems.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes a dictionary item from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dictionaryItemId">The dictionary item identifier.</param>
    public static void RemoveDictionaryCache(this DistributedCache dc, int dictionaryItemId)
        => dc.Remove(DictionaryCacheRefresher.UniqueId, dictionaryItemId);

    /// <summary>
    ///     Removes the specified dictionary items from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dictionaryItems">The dictionary items to remove from cache.</param>
    public static void RemoveDictionaryCache(this DistributedCache dc, IEnumerable<IDictionaryItem> dictionaryItems)
        => dc.Remove(DictionaryCacheRefresher.UniqueId, dictionaryItems.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes the specified dictionary items from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dictionaryItems">The dictionary items to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveDictionaryCacheAsync(this DistributedCache dc, IEnumerable<IDictionaryItem> dictionaryItems)
        => dc.RemoveAsync(DictionaryCacheRefresher.UniqueId, dictionaryItems.Select(x => x.Id).Distinct().ToArray());

    #endregion

    #region DataTypeCacheRefresher

    /// <summary>
    ///     Refreshes the specified data types in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dataTypes">The data types to refresh in cache.</param>
    public static void RefreshDataTypeCache(this DistributedCache dc, IEnumerable<IDataType> dataTypes)
        => dc.RefreshByPayload(DataTypeCacheRefresher.UniqueId, GetDataTypePayloads(dataTypes, removed: false));

    /// <summary>
    ///     Refreshes the specified data types in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dataTypes">The data types to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshDataTypeCacheAsync(this DistributedCache dc, IEnumerable<IDataType> dataTypes)
        => dc.RefreshByPayloadAsync(DataTypeCacheRefresher.UniqueId, GetDataTypePayloads(dataTypes, removed: false));

    /// <summary>
    ///     Removes the specified data types from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dataTypes">The data types to remove from cache.</param>
    public static void RemoveDataTypeCache(this DistributedCache dc, IEnumerable<IDataType> dataTypes)
        => dc.RefreshByPayload(DataTypeCacheRefresher.UniqueId, GetDataTypePayloads(dataTypes, removed: true));

    /// <summary>
    ///     Removes the specified data types from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dataTypes">The data types to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveDataTypeCacheAsync(this DistributedCache dc, IEnumerable<IDataType> dataTypes)
        => dc.RefreshByPayloadAsync(DataTypeCacheRefresher.UniqueId, GetDataTypePayloads(dataTypes, removed: true));

    private static IEnumerable<DataTypeCacheRefresher.JsonPayload> GetDataTypePayloads(IEnumerable<IDataType> dataTypes, bool removed)
        => dataTypes.DistinctBy(x => (x.Id, x.Key)).Select(x => new DataTypeCacheRefresher.JsonPayload(x.Id, x.Key, removed));

    #endregion

    #region ValueEditorCacheRefresher

    /// <summary>
    ///     Refreshes the value editor cache for the specified data types.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dataTypes">The data types whose value editors should be refreshed.</param>
    public static void RefreshValueEditorCache(this DistributedCache dc, IEnumerable<IDataType> dataTypes)
        => dc.RefreshByPayload(ValueEditorCacheRefresher.UniqueId, GetDataTypePayloads(dataTypes, removed: false));

    /// <summary>
    ///     Refreshes the value editor cache for the specified data types.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="dataTypes">The data types whose value editors should be refreshed.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshValueEditorCacheAsync(this DistributedCache dc, IEnumerable<IDataType> dataTypes)
        => dc.RefreshByPayloadAsync(ValueEditorCacheRefresher.UniqueId, GetDataTypePayloads(dataTypes, removed: false));

    #endregion

    #region ContentCacheRefresher

    /// <summary>
    ///     Refreshes all content in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshAllContentCache(this DistributedCache dc)
        // note: refresh all content cache does refresh content types too
        => dc.RefreshByPayload(ContentCacheRefresher.UniqueId, GetAllContentPayloads());

    /// <summary>
    ///     Refreshes all content in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshAllContentCacheAsync(this DistributedCache dc)
        // note: refresh all content cache does refresh content types too
        => dc.RefreshByPayloadAsync(ContentCacheRefresher.UniqueId, GetAllContentPayloads());

    /// <summary>
    ///     Refreshes the content cache for the specified content changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The content changes to refresh.</param>
    public static void RefreshContentCache(this DistributedCache dc, IEnumerable<TreeChange<IContent>> changes)
        => dc.RefreshByPayload(ContentCacheRefresher.UniqueId, GetContentPayloads(changes));

    /// <summary>
    ///     Refreshes the content cache for the specified content changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The content changes to refresh.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshContentCacheAsync(this DistributedCache dc, IEnumerable<TreeChange<IContent>> changes)
        => dc.RefreshByPayloadAsync(ContentCacheRefresher.UniqueId, GetContentPayloads(changes));

    private static ContentCacheRefresher.JsonPayload[] GetAllContentPayloads()
        => [new ContentCacheRefresher.JsonPayload { ChangeTypes = TreeChangeTypes.RefreshAll }];

    private static IEnumerable<ContentCacheRefresher.JsonPayload> GetContentPayloads(IEnumerable<TreeChange<IContent>> changes)
        => changes.Select(x => new ContentCacheRefresher.JsonPayload()
        {
            Id = x.Item.Id,
            Key = x.Item.Key,
            ChangeTypes = x.ChangeTypes,
            Blueprint = x.Item.Blueprint,
            PublishedCultures = x.PublishedCultures?.ToArray(),
            UnpublishedCultures = x.UnpublishedCultures?.ToArray()
        });

    #endregion

    #region MemberCacheRefresher

    /// <summary>
    ///     Refreshes the specified members in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="members">The members to refresh in cache.</param>
    [Obsolete("Please use the overload taking all parameters. Scheduled for removal in Umbraco 18.")]
    public static void RefreshMemberCache(this DistributedCache dc, IEnumerable<IMember> members)
        => dc.RefreshMemberCache(members, new Dictionary<string, object?>());

    /// <summary>
    ///     Refreshes the specified members in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="members">The members to refresh in cache.</param>
    /// <param name="state">The notification state.</param>
    public static void RefreshMemberCache(this DistributedCache dc, IEnumerable<IMember> members, IDictionary<string, object?> state)
        => dc.RefreshByPayload(
            MemberCacheRefresher.UniqueId,
            GetPayloads(members, state, false));

    /// <summary>
    ///     Refreshes the specified members in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="members">The members to refresh in cache.</param>
    /// <param name="state">The notification state.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshMemberCacheAsync(this DistributedCache dc, IEnumerable<IMember> members, IDictionary<string, object?> state)
        => dc.RefreshByPayloadAsync(
            MemberCacheRefresher.UniqueId,
            GetPayloads(members, state, false));

    /// <summary>
    ///     Removes the specified members from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="members">The members to remove from cache.</param>
    [Obsolete("Please use the overload taking all parameters. Scheduled for removal in Umbraco 18.")]
    public static void RemoveMemberCache(this DistributedCache dc, IEnumerable<IMember> members)
        => dc.RemoveMemberCache(members, new Dictionary<string, object?>());

    /// <summary>
    ///     Removes the specified members from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="members">The members to remove from cache.</param>
    /// <param name="state">The notification state.</param>
    public static void RemoveMemberCache(this DistributedCache dc, IEnumerable<IMember> members, IDictionary<string, object?> state)
        => dc.RefreshByPayload(
            MemberCacheRefresher.UniqueId,
            GetPayloads(members, state, true));

    /// <summary>
    ///     Removes the specified members from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="members">The members to remove from cache.</param>
    /// <param name="state">The notification state.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveMemberCacheAsync(this DistributedCache dc, IEnumerable<IMember> members, IDictionary<string, object?> state)
        => dc.RefreshByPayloadAsync(
            MemberCacheRefresher.UniqueId,
            GetPayloads(members, state, true));

    /// <summary>
    ///     Gets the JSON payloads for member cache refresh operations.
    /// </summary>
    /// <param name="members">The members to create payloads for.</param>
    /// <param name="state">The notification state dictionary.</param>
    /// <param name="removed">Whether the members were removed.</param>
    /// <returns>An enumerable of JSON payloads for the member cache refresher.</returns>
    /// <remarks>Internal for unit test.</remarks>
    internal static IEnumerable<MemberCacheRefresher.JsonPayload> GetPayloads(IEnumerable<IMember> members, IDictionary<string, object?> state, bool removed)
    {
        bool indexableFieldsChanged = GetMemberIndexableFieldsChanged(state);
        return members
            .DistinctBy(x => (x.Id, x.Username))
            .Select(x => new MemberCacheRefresher.JsonPayload(x.Id, x.Username, removed, indexableFieldsChanged)
            {
                PreviousUsername = GetPreviousUsername(x, state)
            });
    }

    private static bool GetMemberIndexableFieldsChanged(IDictionary<string, object?> state)
    {
        // Default to true for backward compatibility — any save that doesn't explicitly signal
        // "nothing indexable changed" is treated as potentially indexable.
        if (state.TryGetValue(Constants.Conventions.Member.IndexableFieldsChangedStateKey, out object? value)
            && value is bool flag)
        {
            return flag;
        }

        return true;
    }

    private static string? GetPreviousUsername(IMember x, IDictionary<string, object?> state)
    {
        if (state.TryGetValue(MemberSavedNotification.PreviousUsernameStateKey, out object? previousUserNames) is false)
        {
            return null;
        }

        if (previousUserNames is not IDictionary<Guid, string> previousUserNamesDictionary)
        {
            return null;
        }

        return previousUserNamesDictionary.TryGetValue(x.Key, out string? previousUsername)
            ? previousUsername
            : null;
    }

    #endregion

    #region ExternalMemberCacheRefresher

    /// <summary>
    ///     Refreshes the specified external members in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="externalMembers">The external members to refresh in cache.</param>
    [Obsolete("Use the overload taking notification state instead. Scheduled for removal in Umbraco 19.")]
    public static void RefreshExternalMemberCache(this DistributedCache dc, IEnumerable<ExternalMemberIdentity> externalMembers)
        => dc.RefreshExternalMemberCache(externalMembers, new Dictionary<string, object?>());

    /// <summary>
    ///     Refreshes the specified external members in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="externalMembers">The external members to refresh in cache.</param>
    /// <param name="state">The notification state dictionary.</param>
    public static void RefreshExternalMemberCache(this DistributedCache dc, IEnumerable<ExternalMemberIdentity> externalMembers, IDictionary<string, object?> state)
        => dc.RefreshByPayload(
            ExternalMemberCacheRefresher.UniqueId,
            GetPayloads(externalMembers, state, removed: false));

    /// <summary>
    ///     Refreshes the specified external members in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="externalMembers">The external members to refresh in cache.</param>
    /// <param name="state">The notification state dictionary.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshExternalMemberCacheAsync(this DistributedCache dc, IEnumerable<ExternalMemberIdentity> externalMembers, IDictionary<string, object?> state)
        => dc.RefreshByPayloadAsync(
            ExternalMemberCacheRefresher.UniqueId,
            GetPayloads(externalMembers, state, removed: false));

    /// <summary>
    ///     Removes the specified external members from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="externalMembers">The external members to remove from cache.</param>
    public static void RemoveExternalMemberCache(this DistributedCache dc, IEnumerable<ExternalMemberIdentity> externalMembers)
        => dc.RefreshByPayload(
            ExternalMemberCacheRefresher.UniqueId,
            GetPayloads(externalMembers, new Dictionary<string, object?>(), removed: true));

    /// <summary>
    ///     Removes the specified external members from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="externalMembers">The external members to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveExternalMemberCacheAsync(this DistributedCache dc, IEnumerable<ExternalMemberIdentity> externalMembers)
        => dc.RefreshByPayloadAsync(
            ExternalMemberCacheRefresher.UniqueId,
            GetPayloads(externalMembers, new Dictionary<string, object?>(), removed: true));

    /// <summary>
    ///     Gets the JSON payloads for external member cache refresh operations.
    /// </summary>
    /// <param name="externalMembers">The external members to create payloads for.</param>
    /// <param name="state">The notification state dictionary.</param>
    /// <param name="removed">Whether the external members were removed.</param>
    /// <returns>An enumerable of JSON payloads for the external member cache refresher.</returns>
    /// <remarks>Internal for unit test.</remarks>
    internal static IEnumerable<ExternalMemberCacheRefresher.JsonPayload> GetPayloads(
        IEnumerable<ExternalMemberIdentity> externalMembers,
        IDictionary<string, object?> state,
        bool removed)
    {
        bool indexableFieldsChanged = GetMemberIndexableFieldsChanged(state);
        return externalMembers
            .DistinctBy(x => x.Key)
            .Select(x => new ExternalMemberCacheRefresher.JsonPayload(x.Id, x.Key, removed, indexableFieldsChanged));
    }

    #endregion

    #region MemberGroupCacheRefresher

    /// <summary>
    ///     Refreshes a member group in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="memberGroupId">The member group identifier.</param>
    public static void RefreshMemberGroupCache(this DistributedCache dc, int memberGroupId)
        => dc.Refresh(MemberGroupCacheRefresher.UniqueId, memberGroupId);

    /// <summary>
    ///     Refreshes the specified member groups in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="memberGroups">The member groups to refresh in cache.</param>
    public static void RefreshMemberGroupCache(this DistributedCache dc, IEnumerable<IMemberGroup> memberGroups)
        => dc.Refresh(MemberGroupCacheRefresher.UniqueId, memberGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes the specified member groups in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="memberGroups">The member groups to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshMemberGroupCacheAsync(this DistributedCache dc, IEnumerable<IMemberGroup> memberGroups)
        => dc.RefreshAsync(MemberGroupCacheRefresher.UniqueId, memberGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes a member group from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="memberGroupId">The member group identifier.</param>
    public static void RemoveMemberGroupCache(this DistributedCache dc, int memberGroupId)
        => dc.Remove(MemberGroupCacheRefresher.UniqueId, memberGroupId);

    /// <summary>
    ///     Removes the specified member groups from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="memberGroups">The member groups to remove from cache.</param>
    public static void RemoveMemberGroupCache(this DistributedCache dc, IEnumerable<IMemberGroup> memberGroups)
        => dc.Remove(MemberGroupCacheRefresher.UniqueId, memberGroups.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes the specified member groups from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="memberGroups">The member groups to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveMemberGroupCacheAsync(this DistributedCache dc, IEnumerable<IMemberGroup> memberGroups)
        => dc.RemoveAsync(MemberGroupCacheRefresher.UniqueId, memberGroups.Select(x => x.Id).Distinct().ToArray());

    #endregion

    #region MediaCacheRefresher

    /// <summary>
    ///     Refreshes all media in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshAllMediaCache(this DistributedCache dc)
        // note: refresh all media cache does refresh content types too
        => dc.RefreshByPayload(MediaCacheRefresher.UniqueId, new MediaCacheRefresher.JsonPayload(0, null, TreeChangeTypes.RefreshAll).Yield());

    /// <summary>
    ///     Refreshes all media in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshAllMediaCacheAsync(this DistributedCache dc)
        // note: refresh all media cache does refresh content types too
        => dc.RefreshByPayloadAsync(MediaCacheRefresher.UniqueId, new MediaCacheRefresher.JsonPayload(0, null, TreeChangeTypes.RefreshAll).Yield());

    /// <summary>
    ///     Refreshes the media cache for the specified media changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The media changes to refresh.</param>
    public static void RefreshMediaCache(this DistributedCache dc, IEnumerable<TreeChange<IMedia>> changes)
        => dc.RefreshByPayload(MediaCacheRefresher.UniqueId, GetMediaPayloads(changes));

    /// <summary>
    ///     Refreshes the media cache for the specified media changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The media changes to refresh.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshMediaCacheAsync(this DistributedCache dc, IEnumerable<TreeChange<IMedia>> changes)
        => dc.RefreshByPayloadAsync(MediaCacheRefresher.UniqueId, GetMediaPayloads(changes));

    private static IEnumerable<MediaCacheRefresher.JsonPayload> GetMediaPayloads(IEnumerable<TreeChange<IMedia>> changes)
        => changes.DistinctBy(x => (x.Item.Id, x.Item.Key, x.ChangeTypes)).Select(x => new MediaCacheRefresher.JsonPayload(x.Item.Id, x.Item.Key, x.ChangeTypes));

    #endregion

    #region Published Snapshot

    /// <summary>
    ///     Refreshes all published snapshots including content, media, and domain caches.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshAllPublishedSnapshot(this DistributedCache dc)
    {
        // note: refresh all content & media caches does refresh content types too
        dc.RefreshAllContentCache();
        dc.RefreshAllMediaCache();
        dc.RefreshAllDomainCache();
    }

    /// <summary>
    ///     Refreshes all published snapshots including content, media, and domain caches.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static async Task RefreshAllPublishedSnapshotAsync(this DistributedCache dc)
    {
        // note: refresh all content & media caches does refresh content types too
        await dc.RefreshAllContentCacheAsync().ConfigureAwait(false);
        await dc.RefreshAllMediaCacheAsync().ConfigureAwait(false);
        await dc.RefreshAllDomainCacheAsync().ConfigureAwait(false);
    }

    #endregion

    #region ContentTypeCacheRefresher

    /// <summary>
    ///     Refreshes the content type cache for the specified content type changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The content type changes to refresh.</param>
    public static void RefreshContentTypeCache(this DistributedCache dc, IEnumerable<ContentTypeChange<IContentType>> changes)
        => dc.RefreshByPayload(ContentTypeCacheRefresher.UniqueId, GetContentTypePayloads(changes));

    /// <summary>
    ///     Refreshes the content type cache for the specified content type changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The content type changes to refresh.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshContentTypeCacheAsync(this DistributedCache dc, IEnumerable<ContentTypeChange<IContentType>> changes)
        => dc.RefreshByPayloadAsync(ContentTypeCacheRefresher.UniqueId, GetContentTypePayloads(changes));

    /// <summary>
    ///     Refreshes the content type cache for the specified media type changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The media type changes to refresh.</param>
    public static void RefreshContentTypeCache(this DistributedCache dc, IEnumerable<ContentTypeChange<IMediaType>> changes)
        => dc.RefreshByPayload(ContentTypeCacheRefresher.UniqueId, GetContentTypePayloads(changes));

    /// <summary>
    ///     Refreshes the content type cache for the specified media type changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The media type changes to refresh.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshContentTypeCacheAsync(this DistributedCache dc, IEnumerable<ContentTypeChange<IMediaType>> changes)
        => dc.RefreshByPayloadAsync(ContentTypeCacheRefresher.UniqueId, GetContentTypePayloads(changes));

    /// <summary>
    ///     Refreshes the content type cache for the specified member type changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The member type changes to refresh.</param>
    public static void RefreshContentTypeCache(this DistributedCache dc, IEnumerable<ContentTypeChange<IMemberType>> changes)
        => dc.RefreshByPayload(ContentTypeCacheRefresher.UniqueId, GetContentTypePayloads(changes));

    /// <summary>
    ///     Refreshes the content type cache for the specified member type changes.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="changes">The member type changes to refresh.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshContentTypeCacheAsync(this DistributedCache dc, IEnumerable<ContentTypeChange<IMemberType>> changes)
        => dc.RefreshByPayloadAsync(ContentTypeCacheRefresher.UniqueId, GetContentTypePayloads(changes));

    private static IEnumerable<ContentTypeCacheRefresher.JsonPayload> GetContentTypePayloads<TContentType>(IEnumerable<ContentTypeChange<TContentType>> changes)
        where TContentType : class, IContentTypeComposition
        => changes.DistinctBy(x => (x.Item.Id, x.ChangeTypes)).Select(x => new ContentTypeCacheRefresher.JsonPayload(typeof(TContentType).Name, x.Item.Id, x.ChangeTypes));

    #endregion

    #region DomainCacheRefresher

    /// <summary>
    ///     Refreshes the specified domains in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="domains">The domains to refresh in cache.</param>
    public static void RefreshDomainCache(this DistributedCache dc, IEnumerable<IDomain> domains)
        => dc.RefreshByPayload(DomainCacheRefresher.UniqueId, GetDomainPayloads(domains, DomainChangeTypes.Refresh));

    /// <summary>
    ///     Refreshes the specified domains in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="domains">The domains to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshDomainCacheAsync(this DistributedCache dc, IEnumerable<IDomain> domains)
        => dc.RefreshByPayloadAsync(DomainCacheRefresher.UniqueId, GetDomainPayloads(domains, DomainChangeTypes.Refresh));

    /// <summary>
    ///     Removes the specified domains from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="domains">The domains to remove from cache.</param>
    public static void RemoveDomainCache(this DistributedCache dc, IEnumerable<IDomain> domains)
        => dc.RefreshByPayload(DomainCacheRefresher.UniqueId, GetDomainPayloads(domains, DomainChangeTypes.Remove));

    /// <summary>
    ///     Removes the specified domains from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="domains">The domains to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveDomainCacheAsync(this DistributedCache dc, IEnumerable<IDomain> domains)
        => dc.RefreshByPayloadAsync(DomainCacheRefresher.UniqueId, GetDomainPayloads(domains, DomainChangeTypes.Remove));

    private static IEnumerable<DomainCacheRefresher.JsonPayload> GetDomainPayloads(IEnumerable<IDomain> domains, DomainChangeTypes changeType)
        => domains.DistinctBy(x => x.Id).Select(x => new DomainCacheRefresher.JsonPayload(x.Id, changeType));

    /// <summary>
    ///     Refreshes all domains in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    public static void RefreshAllDomainCache(this DistributedCache dc)
        => dc.RefreshByPayload(DomainCacheRefresher.UniqueId, new DomainCacheRefresher.JsonPayload(0, DomainChangeTypes.RefreshAll).Yield());

    /// <summary>
    ///     Refreshes all domains in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshAllDomainCacheAsync(this DistributedCache dc)
        => dc.RefreshByPayloadAsync(DomainCacheRefresher.UniqueId, new DomainCacheRefresher.JsonPayload(0, DomainChangeTypes.RefreshAll).Yield());

    #endregion

    #region LanguageCacheRefresher

    /// <summary>
    ///     Refreshes the specified languages in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="languages">The languages to refresh in cache.</param>
    public static void RefreshLanguageCache(this DistributedCache dc, IEnumerable<ILanguage> languages)
        => dc.RefreshByPayload(LanguageCacheRefresher.UniqueId, GetRefreshedLanguagePayloads(languages));

    /// <summary>
    ///     Refreshes the specified languages in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="languages">The languages to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshLanguageCacheAsync(this DistributedCache dc, IEnumerable<ILanguage> languages)
        => dc.RefreshByPayloadAsync(LanguageCacheRefresher.UniqueId, GetRefreshedLanguagePayloads(languages));

    private static IEnumerable<LanguageCacheRefresher.JsonPayload> GetRefreshedLanguagePayloads(IEnumerable<ILanguage> languages)
        => languages.DistinctBy(x => (x.Id, x.IsoCode)).Select(x => new LanguageCacheRefresher.JsonPayload(
            x.Id,
            x.IsoCode,
            x.WasPropertyDirty(nameof(ILanguage.Id))
                ? LanguageCacheRefresher.JsonPayload.LanguageChangeType.Add
                : x.WasPropertyDirty(nameof(ILanguage.IsoCode))
                    ? LanguageCacheRefresher.JsonPayload.LanguageChangeType.ChangeCulture
                    : LanguageCacheRefresher.JsonPayload.LanguageChangeType.Update));

    /// <summary>
    ///     Removes the specified languages from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="languages">The languages to remove from cache.</param>
    public static void RemoveLanguageCache(this DistributedCache dc, IEnumerable<ILanguage> languages)
        => dc.RefreshByPayload(LanguageCacheRefresher.UniqueId, GetRemovedLanguagePayloads(languages));

    /// <summary>
    ///     Removes the specified languages from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="languages">The languages to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveLanguageCacheAsync(this DistributedCache dc, IEnumerable<ILanguage> languages)
        => dc.RefreshByPayloadAsync(LanguageCacheRefresher.UniqueId, GetRemovedLanguagePayloads(languages));

    private static IEnumerable<LanguageCacheRefresher.JsonPayload> GetRemovedLanguagePayloads(IEnumerable<ILanguage> languages)
        => languages.DistinctBy(x => (x.Id, x.IsoCode)).Select(x => new LanguageCacheRefresher.JsonPayload(x.Id, x.IsoCode, LanguageCacheRefresher.JsonPayload.LanguageChangeType.Remove));

    #endregion

    #region RelationTypeCacheRefresher

    /// <summary>
    ///     Refreshes a relation type in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="id">The relation type identifier.</param>
    public static void RefreshRelationTypeCache(this DistributedCache dc, int id)
        => dc.Refresh(RelationTypeCacheRefresher.UniqueId, id);

    /// <summary>
    ///     Refreshes the specified relation types in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="relationTypes">The relation types to refresh in cache.</param>
    public static void RefreshRelationTypeCache(this DistributedCache dc, IEnumerable<IRelationType> relationTypes)
        => dc.Refresh(RelationTypeCacheRefresher.UniqueId, relationTypes.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Refreshes the specified relation types in the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="relationTypes">The relation types to refresh in cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RefreshRelationTypeCacheAsync(this DistributedCache dc, IEnumerable<IRelationType> relationTypes)
        => dc.RefreshAsync(RelationTypeCacheRefresher.UniqueId, relationTypes.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes a relation type from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="id">The relation type identifier.</param>
    public static void RemoveRelationTypeCache(this DistributedCache dc, int id)
        => dc.Remove(RelationTypeCacheRefresher.UniqueId, id);

    /// <summary>
    ///     Removes the specified relation types from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="relationTypes">The relation types to remove from cache.</param>
    public static void RemoveRelationTypeCache(this DistributedCache dc, IEnumerable<IRelationType> relationTypes)
        => dc.Remove(RelationTypeCacheRefresher.UniqueId, relationTypes.Select(x => x.Id).Distinct().ToArray());

    /// <summary>
    ///     Removes the specified relation types from the distributed cache.
    /// </summary>
    /// <param name="dc">The distributed cache.</param>
    /// <param name="relationTypes">The relation types to remove from cache.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task RemoveRelationTypeCacheAsync(this DistributedCache dc, IEnumerable<IRelationType> relationTypes)
        => dc.RemoveAsync(RelationTypeCacheRefresher.UniqueId, relationTypes.Select(x => x.Id).Distinct().ToArray());

    #endregion
}
