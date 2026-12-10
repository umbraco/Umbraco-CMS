using System.Collections.Concurrent;
using System.Security.Claims;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Preview;

/// <summary>
/// Grants the preview user the unpublished version of a document only when they have access to the content section,
/// the document is within their content start nodes, and they hold the browse permission for it.
/// </summary>
internal sealed class PreviewAccessEvaluator : IPreviewAccessEvaluator
{
    private const string PreviewUserCacheKey = "PreviewAccessEvaluator:PreviewUser";

    private readonly IPreviewService _previewService;
    private readonly IUserService _userService;
    private readonly IEntityService _entityService;
    private readonly AppCaches _appCaches;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreviewAccessEvaluator"/> class.
    /// </summary>
    /// <param name="previewService">The service that resolves the user the current preview session belongs to.</param>
    /// <param name="userService">The service used to load the preview user and their permissions.</param>
    /// <param name="entityService">The service used to calculate the preview user's start nodes.</param>
    /// <param name="appCaches">The caches holding the per-request preview user and the user's start nodes.</param>
    public PreviewAccessEvaluator(
        IPreviewService previewService,
        IUserService userService,
        IEntityService entityService,
        AppCaches appCaches)
    {
        _previewService = previewService;
        _userService = userService;
        _entityService = entityService;
        _appCaches = appCaches;
    }

    /// <inheritdoc />
    public bool CanPreviewDocument(IPublishedContent content)
    {
        PreviewUser previewUser = GetPreviewUser();

        // No preview user means no verified website preview session (no or invalid cookie, a Delivery API request,
        // or no HTTP request at all), so the draft was requested explicitly by server-side code rather than by a
        // previewing user.
        if (previewUser.User is null)
        {
            return true;
        }

        if (previewUser.HasContentSectionAccess is false || string.IsNullOrWhiteSpace(content.Path))
        {
            return false;
        }

        return previewUser.PathAccess.GetOrAdd(content.Path, path => HasBrowseAccess(previewUser, path));
    }

    private static bool HasBrowseAccess(PreviewUser previewUser, string path)
        => ContentPermissions.HasPathAccess(path, previewUser.StartNodeIds, Constants.System.RecycleBinContent)
           && GetPermissionsForPath(previewUser, path).GetAllPermissions().Contains(ActionBrowse.ActionLetter);

    /// <summary>
    /// Calculates the preview user's permissions for a path from the permissions loaded for the request.
    /// </summary>
    /// <param name="previewUser">The preview user, with the permissions set on nodes for their groups.</param>
    /// <param name="path">The path of the node to calculate permissions for.</param>
    /// <returns>The permissions each of the user's groups has on the node.</returns>
    /// <remarks>
    /// Gives the same result as <see cref="IUserService.GetPermissionsForPath(IUser?, string?)"/> without a query per
    /// path, as a request can check every document in the tree.
    /// </remarks>
    private static EntityPermissionSet GetPermissionsForPath(PreviewUser previewUser, string path)
    {
        var pathIds = path.GetIdsFromPathReversed();
        if (pathIds.Length == 0)
        {
            return EntityPermissionSet.Empty();
        }

        var permissions = new EntityPermissionCollection(pathIds.SelectMany(id => previewUser.Permissions[id]));

        // The collection is a set keyed on group and node, so a default does not replace a permission set on the node.
        foreach (IReadOnlyUserGroup group in previewUser.User!.Groups)
        {
            permissions.Add(new EntityPermission(group.Id, pathIds[0], group.Permissions ?? new HashSet<string>(), true));
        }

        return UserService.CalculatePermissionsForPathForUser([.. permissions], pathIds);
    }

    private PreviewUser GetPreviewUser()
        => (PreviewUser)_appCaches.RequestCache.Get(PreviewUserCacheKey, ResolvePreviewUser)!;

    private PreviewUser ResolvePreviewUser()
    {
        Attempt<ClaimsIdentity> identityAttempt = _previewService.TryGetPreviewClaimsIdentityAsync().GetAwaiter().GetResult();
        Guid? userKey = identityAttempt.Success ? identityAttempt.Result?.GetUserKey() : null;
        IUser? user = userKey.HasValue ? _userService.GetAsync(userKey.Value).GetAwaiter().GetResult() : null;

        if (user is null)
        {
            return PreviewUser.None;
        }

        var hasContentSectionAccess = user.HasSectionAccess(Constants.Applications.Content);

        // Without content section access every draft is refused, so the permissions are never read.
        ILookup<int, EntityPermission> permissions = hasContentSectionAccess
            ? _userService.GetPermissions(user)
                .Where(x => x.IsDefaultPermissions is false)
                .ToLookup(x => x.EntityId)
            : PreviewUser.NoPermissions;

        return new PreviewUser(
            user,
            hasContentSectionAccess,
            user.CalculateContentStartNodeIds(_entityService, _appCaches),
            permissions);
    }

    /// <summary>
    /// The user the current preview session belongs to, with what is needed to decide their access to drafts,
    /// resolved once per request.
    /// </summary>
    private sealed class PreviewUser
    {
        /// <summary>
        /// An empty set of permissions, for a user whose permissions are never read.
        /// </summary>
        public static readonly ILookup<int, EntityPermission> NoPermissions =
            Array.Empty<EntityPermission>().ToLookup(x => x.EntityId);

        /// <summary>
        /// The preview user when the request has no verified website preview session.
        /// </summary>
        public static readonly PreviewUser None = new(null, false, null, NoPermissions);

        /// <summary>
        /// Initializes a new instance of the <see cref="PreviewUser"/> class.
        /// </summary>
        /// <param name="user">The user the preview session belongs to, or <c>null</c> when there is none.</param>
        /// <param name="hasContentSectionAccess">Whether the user has access to the content section.</param>
        /// <param name="startNodeIds">The user's calculated content start node IDs.</param>
        /// <param name="permissions">The permissions set on nodes for the user's groups, by node ID.</param>
        public PreviewUser(
            IUser? user,
            bool hasContentSectionAccess,
            int[]? startNodeIds,
            ILookup<int, EntityPermission> permissions)
        {
            User = user;
            HasContentSectionAccess = hasContentSectionAccess;
            StartNodeIds = startNodeIds;
            Permissions = permissions;
        }

        /// <summary>
        /// Gets the user the preview session belongs to, or <c>null</c> when there is none.
        /// </summary>
        public IUser? User { get; }

        /// <summary>
        /// Gets a value indicating whether the user has access to the content section.
        /// </summary>
        public bool HasContentSectionAccess { get; }

        /// <summary>
        /// Gets the user's calculated content start node IDs.
        /// </summary>
        public int[]? StartNodeIds { get; }

        /// <summary>
        /// Gets the permissions set on nodes for the user's groups, by node ID.
        /// </summary>
        /// <remarks>
        /// Group default permissions are not included; they are applied when a path is evaluated.
        /// </remarks>
        public ILookup<int, EntityPermission> Permissions { get; }

        /// <summary>
        /// Gets the outcome of the access check for each path evaluated in this request.
        /// </summary>
        public ConcurrentDictionary<string, bool> PathAccess { get; } = new();
    }
}
