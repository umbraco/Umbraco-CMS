using System.Collections.Concurrent;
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
/// Grants the preview user the unpublished version of a document or element only when they have access to the
/// section it is managed in, it is within their start nodes for that tree, and they hold the browse permission for it.
/// </summary>
internal sealed class PreviewAccessEvaluator : IPreviewAccessEvaluator
{
    private const string PreviewUserCacheKey = "PreviewAccessEvaluator:PreviewUser";

    private static readonly PreviewTree _documents = new(
        Constants.Applications.Content,
        Constants.System.RecycleBinContent,
        ActionBrowse.ActionLetter,
        (user, entityService, appCaches) => user.CalculateContentStartNodeIds(entityService, appCaches));

    private static readonly PreviewTree _elements = new(
        Constants.Applications.Library,
        Constants.System.RecycleBinElement,
        ActionElementBrowse.ActionLetter,
        (user, entityService, appCaches) => user.CalculateElementStartNodeIds(entityService, appCaches));

    private readonly IPreviewSessionService _previewSessionService;
    private readonly IBackOfficeSecurityAccessor _backOfficeSecurityAccessor;
    private readonly IUserService _userService;
    private readonly IEntityService _entityService;
    private readonly AppCaches _appCaches;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreviewAccessEvaluator"/> class.
    /// </summary>
    /// <param name="previewSessionService">The service that reports whether the current request is in a preview session.</param>
    /// <param name="backOfficeSecurityAccessor">The accessor for the back-office user the preview session belongs to.</param>
    /// <param name="userService">The service used to load the preview user's permissions.</param>
    /// <param name="entityService">The service used to calculate the preview user's start nodes and to resolve element paths.</param>
    /// <param name="appCaches">The caches holding the per-request preview user and the user's start nodes.</param>
    public PreviewAccessEvaluator(
        IPreviewSessionService previewSessionService,
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IUserService userService,
        IEntityService entityService,
        AppCaches appCaches)
    {
        _previewSessionService = previewSessionService;
        _backOfficeSecurityAccessor = backOfficeSecurityAccessor;
        _userService = userService;
        _entityService = entityService;
        _appCaches = appCaches;
    }

    /// <inheritdoc />
    public bool CanPreviewDocument(IPublishedContent content)
    {
        PreviewUser previewUser = GetPreviewUser();
        if (previewUser.IsInSession is false)
        {
            return true;
        }

        return previewUser.User is not null && CanPreview(previewUser, _documents, content.Path);
    }

    /// <inheritdoc />
    public bool CanPreviewElement(IPublishedElement element)
    {
        PreviewUser previewUser = GetPreviewUser();
        if (previewUser.IsInSession is false)
        {
            return true;
        }

        if (previewUser.User is null)
        {
            return false;
        }

        // Published elements don't carry their tree path, so it is looked up (once per element per request).
        string? path = previewUser.ElementPaths.GetOrAdd(
            element.Key,
            key => _entityService.GetAllPaths(UmbracoObjectTypes.Element, key).FirstOrDefault()?.Path);

        return CanPreview(previewUser, _elements, path);
    }

    private bool CanPreview(PreviewUser previewUser, PreviewTree tree, string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || previewUser.User!.HasSectionAccess(tree.Section) is false)
        {
            return false;
        }

        return previewUser.PathAccess.GetOrAdd((tree, path), entry => HasBrowseAccess(previewUser, entry.Tree, entry.Path));
    }

    private bool HasBrowseAccess(PreviewUser previewUser, PreviewTree tree, string path)
        => ContentPermissions.HasPathAccess(path, tree.GetStartNodeIds(previewUser.User!, _entityService, _appCaches), tree.RecycleBinId)
           && GetPermissionsForPath(previewUser, path).GetAllPermissions().Contains(tree.BrowsePermission);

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
        if (_previewSessionService.IsActive() is false)
        {
            return PreviewUser.NoSession;
        }

        // The session rides on the back-office authentication cookie, which disabling or locking out a user does not
        // invalidate, so the user's state is checked here.
        IUser? user = _backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser;
        if (user is not { IsApproved: true, IsLockedOut: false })
        {
            return new PreviewUser(true, null, PreviewUser.NoPermissions);
        }

        // Without access to the content or library section every draft is refused, so the permissions are never read.
        ILookup<int, EntityPermission> permissions =
            user.HasSectionAccess(Constants.Applications.Content) || user.HasSectionAccess(Constants.Applications.Library)
                ? _userService.GetPermissions(user)
                    .Where(x => x.IsDefaultPermissions is false)
                    .ToLookup(x => x.EntityId)
                : PreviewUser.NoPermissions;

        return new PreviewUser(true, user, permissions);
    }

    private sealed record PreviewTree(
        string Section,
        int RecycleBinId,
        string BrowsePermission,
        Func<IUser, IEntityService, AppCaches, int[]?> GetStartNodeIds);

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

        // Outside a preview session a draft was requested explicitly by server-side code (for example a webhook or
        // Delivery API preview) rather than by a previewing user, so it is allowed.
        public static readonly PreviewUser NoSession = new(false, null, NoPermissions);

        /// <summary>
        /// Initializes a new instance of the <see cref="PreviewUser"/> class.
        /// </summary>
        /// <param name="isInSession">Whether the current request is in a preview session.</param>
        /// <param name="user">The user the preview session belongs to, or <c>null</c> when there is none.</param>
        /// <param name="permissions">The permissions set on nodes for the user's groups, by node ID.</param>
        public PreviewUser(bool isInSession, IUser? user, ILookup<int, EntityPermission> permissions)
        {
            IsInSession = isInSession;
            User = user;
            Permissions = permissions;
        }

        public bool IsInSession { get; }

        // Null in a session whose user can't be resolved, or is disabled or locked out, which is refused every draft.
        public IUser? User { get; }

        /// <summary>
        /// Gets the permissions set on nodes for the user's groups, by node ID.
        /// </summary>
        /// <remarks>
        /// Group default permissions are not included; they are applied when a path is evaluated.
        /// </remarks>
        public ILookup<int, EntityPermission> Permissions { get; }

        /// <summary>
        /// Gets the outcome of the access check for each tree and path evaluated in this request.
        /// </summary>
        public ConcurrentDictionary<(PreviewTree Tree, string Path), bool> PathAccess { get; } = new();

        public ConcurrentDictionary<Guid, string?> ElementPaths { get; } = new();
    }
}
