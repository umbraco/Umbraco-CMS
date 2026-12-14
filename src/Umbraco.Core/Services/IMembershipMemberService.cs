using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Defines the part of the user service that the membership provider uses.
/// </summary>
/// <remarks>
///     It is an isolated interface so that it can be easily replaced in the membership provider implementation.
///     <see cref="IMembershipUserService" /> implements it for <see cref="IUser" />.
/// </remarks>
/// <typeparam name="T">The type of the user.</typeparam>
public interface IMembershipMemberService<T> : IService
    where T : class, IMembershipUser
{
    /// <summary>
    ///     Gets the number of users in a given account state.
    /// </summary>
    /// <param name="countType">Which users to count, as a <see cref="MemberCountType" />.</param>
    /// <returns>The number of users.</returns>
    int GetCount(MemberCountType countType);

    /// <summary>
    ///     Checks if a user with the username exists.
    /// </summary>
    /// <param name="username">Username to check.</param>
    /// <returns><c>True</c> if the user exists; otherwise <c>False</c>.</returns>
    bool Exists(string username);

    /// <summary>
    ///     Creates and persists a new <see cref="IMembershipUser" />
    /// </summary>
    /// <param name="username">Username of the <see cref="IMembershipUser" /> to create</param>
    /// <param name="email">Email of the <see cref="IMembershipUser" /> to create</param>
    /// <param name="passwordValue">
    ///     This value should be the encoded/encrypted/hashed value for the password that will be
    ///     stored in the database
    /// </param>
    /// <param name="memberTypeAlias">A type alias; users have no type, so the user service ignores it.</param>
    /// <returns>
    ///     <see cref="IMembershipUser" />
    /// </returns>
    T CreateWithIdentity(string username, string email, string passwordValue, string memberTypeAlias);

    /// <summary>
    ///     Creates and persists a new <see cref="IMembershipUser" />
    /// </summary>
    /// <param name="username">Username of the <see cref="IMembershipUser" /> to create</param>
    /// <param name="email">Email of the <see cref="IMembershipUser" /> to create</param>
    /// <param name="passwordValue">
    ///     This value should be the encoded/encrypted/hashed value for the password that will be
    ///     stored in the database
    /// </param>
    /// <param name="memberTypeAlias">A type alias; users have no type, so the user service ignores it.</param>
    /// <param name="isApproved">IsApproved of the <see cref="IMembershipUser" /> to create</param>
    /// <returns>
    ///     <see cref="IMembershipUser" />
    /// </returns>
    T CreateWithIdentity(string username, string email, string passwordValue, string memberTypeAlias, bool isApproved);

    /// <summary>
    ///     Gets an <see cref="IMembershipUser" /> by its provider key
    /// </summary>
    /// <param name="id">Id to use for retrieval</param>
    /// <returns>
    ///     <see cref="IMembershipUser" />
    /// </returns>
    T? GetByProviderKey(object id);

    /// <summary>
    ///     Get an <see cref="IMembershipUser" /> by email
    /// </summary>
    /// <param name="email">Email to use for retrieval</param>
    /// <returns>
    ///     <see cref="IMembershipUser" />
    /// </returns>
    T? GetByEmail(string email);

    /// <summary>
    ///     Get an <see cref="IMembershipUser" /> by username
    /// </summary>
    /// <param name="username">Username to use for retrieval</param>
    /// <returns>
    ///     <see cref="IMembershipUser" />
    /// </returns>
    T? GetByUsername(string? username);

    /// <summary>
    ///     Deletes an <see cref="IMembershipUser" />
    /// </summary>
    /// <param name="membershipUser">The user to delete.</param>
    void Delete(T membershipUser);

    /// <summary>
    ///     Saves an <see cref="IMembershipUser" />
    /// </summary>
    /// <param name="entity">The user to save.</param>
    void Save(T entity);

    /// <summary>
    ///     Saves a list of <see cref="IMembershipUser" /> objects
    /// </summary>
    /// <param name="entities"><see cref="IEnumerable{T}" /> to save</param>
    void Save(IEnumerable<T> entities);

    /// <summary>
    ///     Finds a list of <see cref="IMembershipUser" /> objects by a partial email string
    /// </summary>
    /// <param name="emailStringToMatch">Partial email string to match</param>
    /// <param name="pageIndex">Current page index</param>
    /// <param name="pageSize">Size of the page</param>
    /// <param name="totalRecords">Total number of records found (out)</param>
    /// <param name="matchType">
    ///     The type of match to make as <see cref="StringPropertyMatchType" />. Default is
    ///     <see cref="StringPropertyMatchType.StartsWith" />
    /// </param>
    /// <returns>
    ///     <see cref="IEnumerable{T}" />
    /// </returns>
    IEnumerable<T> FindByEmail(string emailStringToMatch, long pageIndex, int pageSize, out long totalRecords, StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith);

    /// <summary>
    ///     Finds a list of <see cref="IMembershipUser" /> objects by a partial username
    /// </summary>
    /// <param name="login">Partial username to match</param>
    /// <param name="pageIndex">Current page index</param>
    /// <param name="pageSize">Size of the page</param>
    /// <param name="totalRecords">Total number of records found (out)</param>
    /// <param name="matchType">
    ///     The type of match to make as <see cref="StringPropertyMatchType" />. Default is
    ///     <see cref="StringPropertyMatchType.StartsWith" />
    /// </param>
    /// <returns>
    ///     <see cref="IEnumerable{T}" />
    /// </returns>
    IEnumerable<T> FindByUsername(string login, long pageIndex, int pageSize, out long totalRecords, StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith);

    /// <summary>
    ///     Gets a list of paged <see cref="IMembershipUser" /> objects
    /// </summary>
    /// <param name="pageIndex">Current page index</param>
    /// <param name="pageSize">Size of the page</param>
    /// <param name="totalRecords">Total number of records found (out)</param>
    /// <returns>
    ///     <see cref="IEnumerable{T}" />
    /// </returns>
    IEnumerable<T> GetAll(long pageIndex, int pageSize, out long totalRecords);
}
