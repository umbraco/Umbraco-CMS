using System.Runtime.Serialization;
using Microsoft.AspNetCore.Identity;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Security;

namespace Umbraco.Cms.Api.Management.Security;

/// <summary>
///     Options used to configure auto-linking external OAuth providers
/// </summary>
public class ExternalSignInAutoLinkOptions
{
    private readonly string? _defaultCulture;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExternalSignInAutoLinkOptions" /> class.
    /// </summary>
    /// <param name="autoLinkExternalAccount"></param>
    /// <param name="defaultUserGroups">If null, the default will be no groups.</param>
    /// <param name="defaultCulture"></param>
    /// <param name="allowManualLinking"></param>
    public ExternalSignInAutoLinkOptions(
        bool autoLinkExternalAccount = false,
        string[]? defaultUserGroups = null,
        string? defaultCulture = null,
        bool allowManualLinking = true)
    {
        DefaultUserGroups = defaultUserGroups ?? [];
        AutoLinkExternalAccount = autoLinkExternalAccount;
        AllowManualLinking = allowManualLinking;
        _defaultCulture = defaultCulture;
    }

    /// <summary>
    ///     A callback executed during account auto-linking and before the user is persisted
    /// </summary>
    /// <remarks>
    ///     This runs both for a new user created for the external login and for an existing user the external login
    ///     is linked to by email address. For an existing user, it runs before the checks that refuse a locked-out
    ///     or unapproved user, so changing <c>IsApproved</c> or the lockout state here overrides what an
    ///     administrator has set. To apply a change only to a new user, check <c>HasIdentity</c>, which is
    ///     <c>false</c> until the user has been saved.
    /// </remarks>
    [IgnoreDataMember]
    public Action<BackOfficeIdentityUser, ExternalLoginInfo>? OnAutoLinking { get; set; }

    /// <summary>
    ///     A callback executed during every time a user authenticates using an external login.
    ///     returns a boolean indicating if sign in should continue or not.
    /// </summary>
    /// <remarks>
    ///     This runs before the checks that refuse a locked-out or unapproved user, both for an external login that is
    ///     already linked and when auto-linking to an existing user. Changing <c>IsApproved</c> or the lockout state
    ///     here therefore applies to this sign-in and overrides what an administrator has set.
    /// </remarks>
    [IgnoreDataMember]
    public Func<BackOfficeIdentityUser, ExternalLoginInfo, bool>? OnExternalLogin { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether auto-linking requires the external login provider to have
    ///     confirmed the email address. When <c>true</c>, an external login whose email address isn't confirmed
    ///     is neither linked to an existing account with that email address nor used to create a new one.
    /// </summary>
    /// <remarks>
    ///     By default the email address is treated as confirmed when the external login carries an
    ///     <c>email_verified</c> claim with the value <c>true</c>. OpenID Connect handlers usually pass this claim
    ///     through from the ID token, but OAuth handlers (for example Google, Microsoft Account, Facebook or GitHub)
    ///     don't add it by default. For those, map the provider's equivalent field to an <c>email_verified</c> claim
    ///     with <c>ClaimActions.MapJsonKey</c>, or use <see cref="IsEmailConfirmed" />; otherwise every auto-link is refused.
    ///     Use <see cref="IsEmailConfirmed" /> too for providers that report a confirmed email address differently.
    /// </remarks>
    // TODO (V20): Default to true.
    public bool RequireConfirmedEmail { get; set; }

    /// <summary>
    ///     Gets or sets a callback that determines whether the external login provider has confirmed the email
    ///     address, used when <see cref="RequireConfirmedEmail" /> is <c>true</c>. When not set, the
    ///     <c>email_verified</c> claim is used.
    /// </summary>
    [IgnoreDataMember]
    public Func<ExternalLoginInfo, bool>? IsEmailConfirmed { get; set; }

    /// <summary>
    ///     Gets a value indicating whether flag indicating if logging in with the external provider should auto-link/create a
    ///     local user
    /// </summary>
    public bool AutoLinkExternalAccount { get; }

    /// <summary>
    ///     By default this is true which allows the user to manually link and unlink the external provider, if set to false
    ///     the back office user
    ///     will not see and cannot perform manual linking or unlinking of the external provider.
    /// </summary>
    public bool AllowManualLinking { get; protected set; }

    /// <summary>
    ///     The default user groups to assign to the created local user linked
    /// </summary>
    public string[] DefaultUserGroups { get; }

    /// <summary>
    ///     The default Culture to use for auto-linking users
    /// </summary>
    // TODO: Should we use IDefaultCultureAccessor here instead?
    public string GetUserAutoLinkCulture(GlobalSettings globalSettings) =>
        _defaultCulture ?? globalSettings.DefaultUILanguage;
}
