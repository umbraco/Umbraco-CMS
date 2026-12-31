using System.Runtime.Serialization;
using Microsoft.AspNetCore.Identity;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Security;

namespace Umbraco.Cms.Web.Common.Security;

/// <summary>
///     Options used to configure auto-linking external OAuth providers
/// </summary>
public class MemberExternalSignInAutoLinkOptions
{
    private readonly string? _defaultCulture;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberExternalSignInAutoLinkOptions" /> class.
    /// </summary>
    public MemberExternalSignInAutoLinkOptions(
        bool autoLinkExternalAccount = false,
        bool defaultIsApproved = true,
        string defaultMemberTypeAlias = Core.Constants.Conventions.MemberTypes.DefaultAlias,
        string? defaultCulture = null,
        IEnumerable<string>? defaultMemberGroups = null)
    {
        AutoLinkExternalAccount = autoLinkExternalAccount;
        DefaultIsApproved = defaultIsApproved;
        DefaultMemberTypeAlias = defaultMemberTypeAlias;
        _defaultCulture = defaultCulture;
        DefaultMemberGroups = defaultMemberGroups ?? Array.Empty<string>();
    }

    /// <summary>
    ///     A callback executed during account auto-linking and before the user is persisted
    /// </summary>
    /// <remarks>
    ///     This runs both for a new member created for the external login and for an existing member the external login
    ///     is linked to by email address. For an existing member, it runs before the checks that refuse a locked-out
    ///     or unapproved member, so changing <c>IsApproved</c> or the lockout state here overrides what an
    ///     administrator has set. To apply a change only to a new member, check <c>HasIdentity</c>, which is
    ///     <c>false</c> until the member has been saved.
    /// </remarks>
    [IgnoreDataMember]
    public Action<MemberIdentityUser, ExternalLoginInfo>? OnAutoLinking { get; set; }

    /// <summary>
    ///     A callback executed during every time a user authenticates using an external login.
    ///     returns a boolean indicating if sign in should continue or not.
    /// </summary>
    /// <remarks>
    ///     This runs before the checks that refuse a locked-out or unapproved member, both for an external login that is
    ///     already linked and when auto-linking to an existing member. Changing <c>IsApproved</c> or the lockout state
    ///     here therefore applies to this sign-in and overrides what an administrator has set.
    /// </remarks>
    [IgnoreDataMember]
    public Func<MemberIdentityUser, ExternalLoginInfo, bool>? OnExternalLogin { get; set; }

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
    ///     Gets the member type alias that auto linked members are created as
    /// </summary>
    public string DefaultMemberTypeAlias { get; }

    /// <summary>
    ///     Gets the IsApproved value for auto linked members.
    /// </summary>
    public bool DefaultIsApproved { get; }

    /// <summary>
    ///     Gets the default member groups to add the user in.
    /// </summary>
    public IEnumerable<string> DefaultMemberGroups { get; }

    /// <summary>
    ///     Gets or sets a value indicating whether auto-linked members should be created as external-only
    ///     (lightweight identity record, not a full content entity). When <c>true</c>, the external provider
    ///     is the source of truth for profile data and the member is stored in the umbracoExternalMember table.
    /// </summary>
    public bool ExternalOnly { get; set; }

    /// <summary>
    ///     The default Culture to use for auto-linking users
    /// </summary>
    // TODO: Should we use IDefaultCultureAccessor here instead?
    public string GetUserAutoLinkCulture(GlobalSettings globalSettings) =>
        _defaultCulture ?? globalSettings.DefaultUILanguage;
}
