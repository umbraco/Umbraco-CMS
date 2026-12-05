using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Defines the MemberService, which is an easy access to operations involving (umbraco) members.
/// </summary>
public interface IMemberService : IMembershipMemberService, IContentServiceBase<IMember>
{
    /// <summary>
    ///     Gets a list of paged <see cref="IMember" /> objects
    /// </summary>
    /// <remarks>An <see cref="IMember" /> can be of type <see cref="IMember" /> </remarks>
    /// <param name="skip">Amount to skip.</param>
    /// <param name="take">Amount to take.</param>
    /// <param name="totalRecords">Total number of records found (out)</param>
    /// <param name="orderBy">Field to order by</param>
    /// <param name="orderDirection">Direction to order by</param>
    /// <param name="memberTypeAlias">Optional alias of the MemberType to filter by.</param>
    /// <param name="filter">Search text filter</param>
    /// <returns>
    ///     <see cref="IEnumerable{T}" />
    /// </returns>
    IEnumerable<IMember> GetAll(
        int skip,
        int take,
        out long totalRecords,
        string orderBy,
        Direction orderDirection,
        string? memberTypeAlias = null,
        string filter = "");

    /// <summary>
    ///     Gets a list of paged <see cref="IMember" /> objects
    /// </summary>
    /// <remarks>An <see cref="IMember" /> can be of type <see cref="IMember" /> </remarks>
    /// <param name="pageIndex">Current page index</param>
    /// <param name="pageSize">Size of the page</param>
    /// <param name="totalRecords">Total number of records found (out)</param>
    /// <param name="orderBy">Field to order by</param>
    /// <param name="orderDirection">Direction to order by</param>
    /// <param name="orderBySystemField">Flag to indicate when ordering by system field</param>
    /// <param name="memberTypeAlias">Optional alias of the MemberType to filter by.</param>
    /// <param name="filter">Search text filter</param>
    /// <returns>
    ///     <see cref="IEnumerable{T}" />
    /// </returns>
    IEnumerable<IMember> GetAll(
        long pageIndex,
        int pageSize,
        out long totalRecords,
        string orderBy,
        Direction orderDirection,
        bool orderBySystemField,
        string? memberTypeAlias,
        string filter);

    /// <summary>
    ///     Filters members based on the specified criteria.
    /// </summary>
    /// <param name="memberFilter">The filter criteria to apply.</param>
    /// <param name="orderBy">The field to order results by. Default is "username".</param>
    /// <param name="orderDirection">The direction to order results. Default is <see cref="Direction.Ascending"/>.</param>
    /// <param name="skip">The number of records to skip. Default is 0.</param>
    /// <param name="take">The number of records to take. Default is 100.</param>
    /// <returns>A <see cref="PagedModel{IMember}"/> containing the filtered members.</returns>
    public Task<PagedModel<IMember>> FilterAsync(
        MemberFilter memberFilter,
        string orderBy = "username",
        Direction orderDirection = Direction.Ascending,
        int skip = 0,
        int take = 100);

    /// <summary>
    ///     Creates an <see cref="IMember" /> object without persisting it
    /// </summary>
    /// <remarks>
    ///     This method is convenient for when you need to add properties to a new Member
    ///     before persisting it in order to limit the amount of times its saved.
    ///     Also note that the returned <see cref="IMember" /> will not have an Id until its saved.
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="name">Name of the Member to create</param>
    /// <param name="memberTypeAlias">Alias of the MemberType the Member should be based on</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMember(string username, string email, string name, string memberTypeAlias);

    /// <summary>
    ///     Creates an <see cref="IMember" /> object without persisting it
    /// </summary>
    /// <remarks>
    ///     This method is convenient for when you need to add properties to a new Member
    ///     before persisting it in order to limit the amount of times its saved.
    ///     Also note that the returned <see cref="IMember" /> will not have an Id until its saved.
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="name">Name of the Member to create</param>
    /// <param name="memberType">MemberType the Member should be based on</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMember(string username, string email, string name, IMemberType memberType);

    /// <summary>
    ///     Creates and persists a Member
    /// </summary>
    /// <remarks>
    ///     Using this method will persist the Member object before its returned
    ///     meaning that it will have an Id available (unlike the CreateMember method)
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="memberTypeAlias">Alias of the MemberType the Member should be based on</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMemberWithIdentity(string username, string email, string memberTypeAlias) =>
        throw new NotImplementedException();

    /// <summary>
    ///     Creates and persists a Member
    /// </summary>
    /// <remarks>
    ///     Using this method will persist the Member object before its returned
    ///     meaning that it will have an Id available (unlike the CreateMember method)
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="memberTypeAlias">Alias of the MemberType the Member should be based on</param>
    /// <param name="isApproved">Whether the member is approved or not</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMemberWithIdentity(string username, string email, string memberTypeAlias, bool isApproved) =>
        throw new NotImplementedException();

    /// <summary>
    ///     Creates and persists a Member
    /// </summary>
    /// <remarks>
    ///     Using this method will persist the Member object before its returned
    ///     meaning that it will have an Id available (unlike the CreateMember method)
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="name">Name of the Member to create</param>
    /// <param name="memberTypeAlias">Alias of the MemberType the Member should be based on</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMemberWithIdentity(string username, string email, string name, string memberTypeAlias);

    /// <summary>
    ///     Creates and persists a Member
    /// </summary>
    /// <remarks>
    ///     Using this method will persist the Member object before its returned
    ///     meaning that it will have an Id available (unlike the CreateMember method)
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="name">Name of the Member to create</param>
    /// <param name="memberTypeAlias">Alias of the MemberType the Member should be based on</param>
    /// <param name="isApproved">Whether the member is approved or not</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMemberWithIdentity(string username, string email, string name, string memberTypeAlias, bool isApproved)
        => throw new NotImplementedException();

    /// <summary>
    ///     Creates and persists a Member
    /// </summary>
    /// <remarks>
    ///     Using this method will persist the Member object before its returned
    ///     meaning that it will have an Id available (unlike the CreateMember method)
    /// </remarks>
    /// <param name="username">Username of the Member to create</param>
    /// <param name="email">Email of the Member to create</param>
    /// <param name="name">Name of the Member to create</param>
    /// <param name="memberType">MemberType the Member should be based on</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember CreateMemberWithIdentity(string username, string email, string name, IMemberType memberType);

    /// <summary>
    ///     Saves an <see cref="IMembershipUser" />
    /// </summary>
    /// <remarks>An <see cref="IMembershipUser" /> can be of type <see cref="IMember" /> or <see cref="IUser" /></remarks>
    /// <param name="member"><see cref="IMember" /> or <see cref="IUser" /> to Save</param>
    /// <param name="publishNotificationSaveOptions"> Enum for deciding which notifications to publish.</param>
    /// <param name="userId">Id of the User saving the Member</param>
    /// <returns>An <see cref="Attempt{OperationResult}"/> indicating the result of the save operation.</returns>
    Attempt<OperationResult?> Save(IMember member, PublishNotificationSaveOptions publishNotificationSaveOptions, int userId = Constants.Security.SuperUserId) => Save(member, userId);

    /// <summary>
    ///     Saves a single <see cref="IMember" /> object
    /// </summary>
    /// <param name="media">The <see cref="IMember" /> to save</param>
    /// <param name="userId">Id of the User saving the Member</param>
    /// <returns>An <see cref="Attempt{OperationResult}"/> indicating the result of the save operation.</returns>
    Attempt<OperationResult?> Save(IMember media, int userId = Constants.Security.SuperUserId); // TODO (V18): Rename parameter 'media' to 'member'.

    /// <summary>
    ///     Saves a list of <see cref="IMember" /> objects
    /// </summary>
    /// <param name="members">Collection of <see cref="IMember" /> to save</param>
    /// <param name="userId">Id of the User saving the Members</param>
    /// <returns>An <see cref="Attempt{OperationResult}"/> indicating the result of the save operation.</returns>
    // TODO (V18): This is already declared on the base type, so for the next major, when we can allow a binary breaking change, we should remove it from here.
#pragma warning disable CS0108 // Member hides inherited member; missing new keyword
    Attempt<OperationResult?> Save(IEnumerable<IMember> members, int userId = Constants.Security.SuperUserId);
#pragma warning restore CS0108 // Member hides inherited member; missing new keyword

    /// <summary>
    ///     Gets the count of Members by an optional MemberType alias
    /// </summary>
    /// <remarks>If no alias is supplied then the count for all Member will be returned</remarks>
    /// <param name="memberTypeAlias">Optional alias for the MemberType when counting number of Members</param>
    /// <returns><see cref="int" /> with number of Members</returns>
    int Count(string? memberTypeAlias = null);

    /// <summary>
    ///     Checks if a Member with the id exists
    /// </summary>
    /// <param name="id">Id of the Member</param>
    /// <returns><c>True</c> if the Member exists otherwise <c>False</c></returns>
    bool Exists(int id);

    /// <summary>
    ///     Gets a Member by the unique key
    /// </summary>
    /// <remarks>
    ///     The guid key corresponds to the unique id in the database
    ///     and the user id in the membership provider.
    /// </remarks>
    /// <param name="id"><see cref="Guid" /> Id</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    [Obsolete($"Use {nameof(GetById)}. Scheduled for removal in Umbraco 18.")]
    IMember? GetByKey(Guid id) => GetById(id);

    /// <summary>
    ///     Gets a Member by its integer id
    /// </summary>
    /// <param name="id"><see cref="int" /> Id</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    IMember? GetById(int id);

    /// <summary>
    ///     Get an list of <see cref="IMember"/> for all members with the specified email.
    /// </summary>
    /// <param name="email">Email to use for retrieval</param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    IEnumerable<IMember> GetMembersByEmail(string email)
        =>
        // TODO (V16): Remove this default implementation.
        // The following is very inefficient, but will return the correct data, so probably better than throwing a NotImplementedException
        // in the default implentation here, for, presumably rare, cases where a custom IMemberService implementation has been registered and
        // does not override this method.
        GetAllMembers().Where(x => x.Email.Equals(email));

    /// <summary>
    ///     Gets all Members for the specified MemberType alias
    /// </summary>
    /// <param name="memberTypeAlias">Alias of the MemberType</param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    IEnumerable<IMember> GetMembersByMemberType(string memberTypeAlias);

    /// <summary>
    ///     Gets all Members for the MemberType id
    /// </summary>
    /// <param name="memberTypeId">Id of the MemberType</param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    IEnumerable<IMember> GetMembersByMemberType(int memberTypeId);

    /// <summary>
    ///     Gets all Members within the specified MemberGroup name
    /// </summary>
    /// <param name="memberGroupName">Name of the MemberGroup</param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    IEnumerable<IMember> GetMembersByGroup(string memberGroupName);

    /// <summary>
    ///     Gets all Members with the ids specified
    /// </summary>
    /// <remarks>If no Ids are specified all Members will be retrieved</remarks>
    /// <param name="ids">Optional list of Member Ids</param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    IEnumerable<IMember> GetAllMembers(params int[] ids);

    /// <summary>
    ///     Gets a batch of members with an identifier greater than <paramref name="afterId" />, ordered by identifier.
    /// </summary>
    /// <param name="afterId">
    ///     The identifier to continue after: the highest identifier of the previous batch, or <see cref="int.MinValue" />
    ///     for the first batch.
    /// </param>
    /// <param name="batchSize">The maximum number of members to return.</param>
    /// <returns>The members in the batch, ordered by identifier.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="batchSize" /> is zero or negative.</exception>
    /// <remarks>
    ///     Intended for enumerating all members, for example to populate a search index. Each batch is found by seeking
    ///     on the identifier rather than by skipping the preceding rows, so the cost of a batch doesn't grow with its
    ///     position in the set, as it does with page-index based paging.
    /// </remarks>
    // TODO (V18): Remove the default implementation.
    // It is inefficient, but returns the correct data for custom implementations that don't provide this method.
    IEnumerable<IMember> GetBatchAfterId(int afterId, int batchSize)
        => GetAllMembers().Where(x => x.Id > afterId).OrderBy(x => x.Id).Take(batchSize);

    /// <summary>
    ///     Gets <see cref="IMember" /> objects by Ids
    /// </summary>
    /// <param name="ids">Ids of the Member to retrieve</param>
    /// <returns>
    ///     <see cref="IMember" />
    /// </returns>
    Task<IEnumerable<IMember>> GetByKeysAsync(params Guid[] ids);

    /// <summary>
    ///     Permanently deletes an <see cref="IMember" /> object
    /// </summary>
    /// <param name="member">The <see cref="IMember" /> to delete</param>
    /// <param name="userId">Id of the User deleting the Member</param>
    /// <returns>An <see cref="Attempt{OperationResult}"/> indicating the result of the delete operation.</returns>
    Attempt<OperationResult?> Delete(IMember member, int userId = Constants.Security.SuperUserId);

    /// <summary>
    ///     Delete Members of the specified MemberType id
    /// </summary>
    /// <param name="memberTypeId">Id of the MemberType</param>
    void DeleteMembersOfType(int memberTypeId);

    /// <summary>
    ///     Finds Members based on their display name
    /// </summary>
    /// <param name="displayNameToMatch">Display name to match</param>
    /// <param name="pageIndex">Current page index</param>
    /// <param name="pageSize">Size of the page</param>
    /// <param name="totalRecords">Total number of records found (out)</param>
    /// <param name="matchType">
    ///     The type of match to make as <see cref="StringPropertyMatchType" />. Default is
    ///     <see cref="StringPropertyMatchType.StartsWith" />
    /// </param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    IEnumerable<IMember> FindMembersByDisplayName(
        string displayNameToMatch,
        long pageIndex,
        int pageSize,
        out long totalRecords,
        StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith);

    /// <summary>
    ///     Gets a list of Members based on a property search
    /// </summary>
    /// <param name="propertyTypeAlias">Alias of the PropertyType to search for</param>
    /// <param name="value"><see cref="string" /> Value to match</param>
    /// <param name="matchType">
    ///     The type of match to make as <see cref="StringPropertyMatchType" />. Default is
    ///     <see cref="StringPropertyMatchType.Exact" />
    /// </param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    /// <remarks>
    /// Instead of using this method, which queries the database directly, we advise using search (Examine).
    /// You can configure an `IValueSetValidator` to ensure all the properties you need are indexed.
    /// <see href="https://docs.umbraco.com/umbraco-cms/reference/searching/examine/indexing#changing-ivaluesetvalidator" />
    /// </remarks>
    [Obsolete("Please use Search (Examine) instead, scheduled for removal in Umbraco 18.")]
    IEnumerable<IMember> GetMembersByPropertyValue(
        string propertyTypeAlias,
        string value,
        StringPropertyMatchType matchType = StringPropertyMatchType.Exact);

    /// <summary>
    ///     Gets a list of Members based on a property search
    /// </summary>
    /// <param name="propertyTypeAlias">Alias of the PropertyType to search for</param>
    /// <param name="value"><see cref="int" /> Value to match</param>
    /// <param name="matchType">
    ///     The type of match to make as <see cref="StringPropertyMatchType" />. Default is
    ///     <see cref="StringPropertyMatchType.Exact" />
    /// </param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    /// <remarks>
    /// Instead of using this method, which queries the database directly, we advise using search (Examine).
    /// You can configure an `IValueSetValidator` to ensure all the properties you need are indexed.
    /// <see href="https://docs.umbraco.com/umbraco-cms/reference/searching/examine/indexing#changing-ivaluesetvalidator" />
    /// </remarks>
    [Obsolete("Please use Search (Examine) instead, scheduled for removal in Umbraco 18.")]
    IEnumerable<IMember> GetMembersByPropertyValue(string propertyTypeAlias, int value, ValuePropertyMatchType matchType = ValuePropertyMatchType.Exact);

    /// <summary>
    ///     Gets a list of Members based on a property search
    /// </summary>
    /// <param name="propertyTypeAlias">Alias of the PropertyType to search for</param>
    /// <param name="value"><see cref="bool" /> Value to match</param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    /// <remarks>
    /// Instead of using this method, which queries the database directly, we advise using search (Examine).
    /// You can configure an `IValueSetValidator` to ensure all the properties you need are indexed.
    /// <see href="https://docs.umbraco.com/umbraco-cms/reference/searching/examine/indexing#changing-ivaluesetvalidator" />
    /// </remarks>
    [Obsolete("Please use Search (Examine) instead, scheduled for removal in Umbraco 18.")]
    IEnumerable<IMember> GetMembersByPropertyValue(string propertyTypeAlias, bool value);

    /// <summary>
    ///     Gets a list of Members based on a property search
    /// </summary>
    /// <param name="propertyTypeAlias">Alias of the PropertyType to search for</param>
    /// <param name="value"><see cref="System.DateTime" /> Value to match</param>
    /// <param name="matchType">
    ///     The type of match to make as <see cref="StringPropertyMatchType" />. Default is
    ///     <see cref="StringPropertyMatchType.Exact" />
    /// </param>
    /// <returns>
    ///     <see cref="IEnumerable{IMember}" />
    /// </returns>
    /// <remarks>
    /// Instead of using this method, which queries the database directly, we advise using search (Examine).
    /// You can configure an `IValueSetValidator` to ensure all the properties you need are indexed.
    /// <see href="https://docs.umbraco.com/umbraco-cms/reference/searching/examine/indexing#changing-ivaluesetvalidator" />
    /// </remarks>
    [Obsolete("Please use Search (Examine) instead, scheduled for removal in Umbraco 18.")]
    IEnumerable<IMember> GetMembersByPropertyValue(string propertyTypeAlias, DateTime value, ValuePropertyMatchType matchType = ValuePropertyMatchType.Exact);

    /// <summary>
    /// Saves only the properties related to login for the member, using an optimized, non-locking update.
    /// </summary>
    /// <param name="member">The member to update.</param>
    /// <returns>Used to avoid the full save of the member object after a login operation.</returns>
    Task UpdateLoginPropertiesAsync(IMember member) => Task.CompletedTask;
}
