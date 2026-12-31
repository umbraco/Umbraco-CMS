using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Security;

/// <summary>
///     The sign in manager for back office users
/// </summary>
public class BackOfficeSignInManager : UmbracoSignInManager<BackOfficeIdentityUser>, IBackOfficeSignInManager
{
    private readonly IEventAggregator _eventAggregator;
    private readonly IOptions<BackOfficeAuthenticationTypeSettings> _backOfficeAuthenticationTypeSettings;
    private readonly IBackOfficeExternalLoginProviders _externalLogins;
    private readonly GlobalSettings _globalSettings;
    private readonly BackOfficeUserManager _userManager;
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Api.Management.Security.BackOfficeSignInManager"/> class.
    /// </summary>
    /// <param name="userManager">The <see cref="BackOfficeUserManager"/> responsible for managing back office users.</param>
    /// <param name="contextAccessor">The <see cref="IHttpContextAccessor"/> used to access the current HTTP context.</param>
    /// <param name="externalLogins">The <see cref="IBackOfficeExternalLoginProviders"/> for handling external login providers.</param>
    /// <param name="claimsFactory">The <see cref="IUserClaimsPrincipalFactory{BackOfficeIdentityUser}"/> for creating claims principals.</param>
    /// <param name="optionsAccessor">The <see cref="IOptions{IdentityOptions}"/> accessor for identity options.</param>
    /// <param name="globalSettings">The <see cref="IOptions{GlobalSettings}"/> accessor for global settings.</param>
    /// <param name="logger">The <see cref="ILogger{TCategoryName}"/> instance for logging, with <see cref="SignInManager{TUser}"/> of <see cref="BackOfficeIdentityUser"/> as its category.</param>
    /// <param name="schemes">The <see cref="IAuthenticationSchemeProvider"/> for authentication schemes.</param>
    /// <param name="confirmation">The <see cref="IUserConfirmation{BackOfficeIdentityUser}"/> service for user confirmation.</param>
    /// <param name="eventAggregator">The <see cref="IEventAggregator"/> for publishing and subscribing to events.</param>
    /// <param name="securitySettings">The <see cref="IOptions{SecuritySettings}"/> accessor for security settings.</param>
    /// <param name="backOfficeAuthenticationTypeSettings">The <see cref="IOptions{BackOfficeAuthenticationTypeSettings}"/> accessor for back office authentication type settings.</param>
    /// <param name="requestCache">The <see cref="IRequestCache"/> for caching request data.</param>
    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 20.")]
    public BackOfficeSignInManager(
        BackOfficeUserManager userManager,
        IHttpContextAccessor contextAccessor,
        IBackOfficeExternalLoginProviders externalLogins,
        IUserClaimsPrincipalFactory<BackOfficeIdentityUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        IOptions<GlobalSettings> globalSettings,
        ILogger<SignInManager<BackOfficeIdentityUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<BackOfficeIdentityUser> confirmation,
        IEventAggregator eventAggregator,
        IOptions<SecuritySettings> securitySettings,
        IOptions<BackOfficeAuthenticationTypeSettings> backOfficeAuthenticationTypeSettings,
        IRequestCache requestCache)
        : this(
            userManager,
            contextAccessor,
            externalLogins,
            claimsFactory,
            optionsAccessor,
            globalSettings,
            logger,
            schemes,
            confirmation,
            eventAggregator,
            securitySettings,
            backOfficeAuthenticationTypeSettings,
            requestCache,
            StaticServiceProvider.Instance.GetRequiredService<IUserService>())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Api.Management.Security.BackOfficeSignInManager"/> class.
    /// </summary>
    /// <param name="userManager">The <see cref="BackOfficeUserManager"/> responsible for managing back office users.</param>
    /// <param name="contextAccessor">The <see cref="IHttpContextAccessor"/> used to access the current HTTP context.</param>
    /// <param name="externalLogins">The <see cref="IBackOfficeExternalLoginProviders"/> for handling external login providers.</param>
    /// <param name="claimsFactory">The <see cref="IUserClaimsPrincipalFactory{BackOfficeIdentityUser}"/> for creating claims principals.</param>
    /// <param name="optionsAccessor">The <see cref="IOptions{IdentityOptions}"/> accessor for identity options.</param>
    /// <param name="globalSettings">The <see cref="IOptions{GlobalSettings}"/> accessor for global settings.</param>
    /// <param name="logger">The <see cref="ILogger{TCategoryName}"/> instance for logging.</param>
    /// <param name="schemes">The <see cref="IAuthenticationSchemeProvider"/> for authentication schemes.</param>
    /// <param name="confirmation">The <see cref="IUserConfirmation{BackOfficeIdentityUser}"/> service for user confirmation.</param>
    /// <param name="eventAggregator">The <see cref="IEventAggregator"/> for publishing and subscribing to events.</param>
    /// <param name="securitySettings">The <see cref="IOptions{SecuritySettings}"/> accessor for security settings.</param>
    /// <param name="backOfficeAuthenticationTypeSettings">The <see cref="IOptions{BackOfficeAuthenticationTypeSettings}"/> accessor for back office authentication type settings.</param>
    /// <param name="requestCache">The <see cref="IRequestCache"/> for caching request data.</param>
    /// <param name="userService">The <see cref="IUserService"/> used to remove a user created for a refused external login.</param>
    public BackOfficeSignInManager(
        BackOfficeUserManager userManager,
        IHttpContextAccessor contextAccessor,
        IBackOfficeExternalLoginProviders externalLogins,
        IUserClaimsPrincipalFactory<BackOfficeIdentityUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        IOptions<GlobalSettings> globalSettings,
        ILogger<SignInManager<BackOfficeIdentityUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<BackOfficeIdentityUser> confirmation,
        IEventAggregator eventAggregator,
        IOptions<SecuritySettings> securitySettings,
        IOptions<BackOfficeAuthenticationTypeSettings> backOfficeAuthenticationTypeSettings,
        IRequestCache requestCache,
        IUserService userService)
        : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation, securitySettings, requestCache)
    {
        _userManager = userManager;
        _externalLogins = externalLogins;
        _eventAggregator = eventAggregator;
        _backOfficeAuthenticationTypeSettings = backOfficeAuthenticationTypeSettings;
        _globalSettings = globalSettings.Value;
        _userService = userService;
    }

    protected override bool AllowConcurrentLoginsEnabled => SecuritySettings.GetUserAllowConcurrentLogins();

    protected override string AuthenticationType => _backOfficeAuthenticationTypeSettings.Value.AuthenticationType;

    protected override string ExternalAuthenticationType => _backOfficeAuthenticationTypeSettings.Value.ExternalAuthenticationType;

    protected override string TwoFactorAuthenticationType => _backOfficeAuthenticationTypeSettings.Value.TwoFactorAuthenticationType;

    protected override string TwoFactorRememberMeAuthenticationType =>_backOfficeAuthenticationTypeSettings.Value.TwoFactorRememberMeAuthenticationType;

    /// <summary>
    ///     Custom ExternalLoginSignInAsync overload for handling external sign in with auto-linking
    /// </summary>
    /// <param name="loginInfo">The external login information.</param>
    /// <param name="isPersistent">Whether the sign-in should be persistent.</param>
    /// <param name="bypassTwoFactor">Whether to bypass two-factor authentication.</param>
    /// <returns>The sign-in result.</returns>
    public async Task<SignInResult> ExternalLoginSignInAsync(ExternalLoginInfo loginInfo, bool isPersistent, bool bypassTwoFactor = false)
    {
        // borrowed from https://github.com/dotnet/aspnetcore/blob/master/src/Identity/Core/src/SignInManager.cs
        // to be able to deal with auto-linking and reduce duplicate lookups

        ExternalSignInAutoLinkOptions? autoLinkOptions = (await _externalLogins.GetAsync(loginInfo.LoginProvider))
            ?.ExternalLoginProvider?.Options?.AutoLinkOptions;
        BackOfficeIdentityUser? user =
            await UserManager.FindByLoginAsync(loginInfo.LoginProvider, loginInfo.ProviderKey);
        if (user == null)
        {
            // user doesn't exist so see if we can auto link
            return await AutoLinkAndSignInExternalAccount(loginInfo, autoLinkOptions);
        }

        if (autoLinkOptions != null && autoLinkOptions.OnExternalLogin != null)
        {
            var shouldSignIn = autoLinkOptions.OnExternalLogin(user, loginInfo);
            if (shouldSignIn == false)
            {
                LogFailedExternalLogin(loginInfo, user);
                return ExternalLoginSignInResult.NotAllowed;
            }
        }

        SignInResult? error = await PreSignInCheck(user);
        if (error != null)
        {
            return error;
        }

        return await SignInOrTwoFactorAsync(user, isPersistent, loginInfo.LoginProvider, bypassTwoFactor);
    }

    /// <summary>
    ///     Overridden to ensure that only users of <see cref="UserKind.Default" /> can obtain a back office session.
    /// </summary>
    /// <param name="user">The user attempting to sign in.</param>
    /// <returns><c>true</c> if the user can sign in; otherwise, <c>false</c>.</returns>
    /// <remarks>
    ///     Users of other kinds are not interactive: they authenticate against the token endpoint using their own
    ///     credentials and never hold a back office session.
    /// </remarks>
    public override async Task<bool> CanSignInAsync(BackOfficeIdentityUser user)
    {
        if (user.Kind != UserKind.Default)
        {
            Logger.LogWarning(
                "Sign in refused for a user of kind '{UserKind}', which cannot sign in to the back office. Affected user id: '{UserId}', key: '{UserKey}'",
                user.Kind,
                user.Id,
                user.Key);
            return false;
        }

        return await base.CanSignInAsync(user);
    }

    /// <summary>
    ///     Configures the redirect URL and user identifier for the specified external login <paramref name="provider" />.
    /// </summary>
    /// <param name="provider">The provider to configure.</param>
    /// <param name="redirectUrl">The external login URL users should be redirected to during the login flow.</param>
    /// <param name="userId">The current user's identifier, which will be used to provide CSRF protection.</param>
    /// <returns>A configured <see cref="AuthenticationProperties" />.</returns>
    public override AuthenticationProperties ConfigureExternalAuthenticationProperties(string? provider, string? redirectUrl, string? userId = null)
    {
        // borrowed from https://github.com/dotnet/aspnetcore/blob/master/src/Identity/Core/src/SignInManager.cs
        // to be able to use our own XsrfKey/LoginProviderKey because the default is private :/

        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        properties.Items[UmbracoSignInMgrLoginProviderKey] = provider;
        if (userId != null)
        {
            properties.Items[UmbracoSignInMgrXsrfKey] = userId;
        }

        return properties;
    }

    /// <summary>
    /// Gets the external authentication schemes available for back office sign-in.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation. The task result contains a collection of external authentication schemes.</returns>
    public override Task<IEnumerable<AuthenticationScheme>> GetExternalAuthenticationSchemesAsync() =>
        // TODO: We can filter these so that they only include the back office ones.
        // That can be done by either checking the scheme (maybe) or comparing it to what we have registered in the collection of BackOfficeExternalLoginProvider
        base.GetExternalAuthenticationSchemesAsync();

    /// <summary>
    ///     Overridden to deal with events/notificiations
    /// </summary>
    /// <param name="user">The user being signed in.</param>
    /// <param name="username">The username.</param>
    /// <param name="result">The sign-in result from the base implementation.</param>
    /// <returns>The sign-in result after handling notifications.</returns>
    protected override async Task<SignInResult> HandleSignIn(BackOfficeIdentityUser? user, string? username, SignInResult result)
    {
        result = await base.HandleSignIn(user, username, result);

        if (result.Succeeded)
        {
            if (user != null)
            {
                await _userManager.NotifyLoginSuccessAsync(Context.User, user.Id);
            }
        }
        else if (result.IsLockedOut)
        {
            await _userManager.NotifyAccountLockedAsync(Context.User, user?.Id);
        }
        else if (result.RequiresTwoFactor)
        {
            await _userManager.NotifyLoginRequiresVerificationAsync(Context.User, user?.Id);
        }
        else if (!result.Succeeded || result.IsNotAllowed)
        {
        }
        else
        {
            throw new ArgumentOutOfRangeException();
        }

        return result;
    }

    /// <summary>
    ///     Used for auto linking/creating user accounts for external logins
    /// </summary>
    /// <param name="loginInfo">The external login information.</param>
    /// <param name="autoLinkOptions">The auto-link options for external accounts.</param>
    /// <returns>The sign-in result.</returns>
    private async Task<SignInResult> AutoLinkAndSignInExternalAccount(ExternalLoginInfo loginInfo, ExternalSignInAutoLinkOptions? autoLinkOptions)
    {
        // If there are no autolink options then the attempt is failed (user does not exist)
        if (autoLinkOptions == null || !autoLinkOptions.AutoLinkExternalAccount)
        {
            Logger.LogInformation(
                "External login auto-link skipped for provider '{LoginProvider}': auto-linking is not enabled for this provider.",
                loginInfo.LoginProvider);
            return SignInResult.Failed;
        }

        var email = loginInfo.Principal.FindFirstValue(ClaimTypes.Email);

        // We are allowing auto-linking/creating of local accounts
        if (email.IsNullOrWhiteSpace())
        {
            // Only claim *types* are logged here, never claim values, to avoid leaking personal
            // information such as email addresses or names into the logs.
            Logger.LogWarning(
                "External login auto-link failed for provider '{LoginProvider}': no claim resolving to ClaimTypes.Email was present. Available claim types: {ClaimTypes}",
                loginInfo.LoginProvider,
                string.Join(", ", loginInfo.Principal.Claims.Select(c => c.Type).Distinct()));
            return AutoLinkSignInResult.FailedNoEmail;
        }

        // Now we need to perform the auto-link, so first we need to lookup/create a user with the email address
        BackOfficeIdentityUser? autoLinkUser = await UserManager.FindByEmailAsync(email!);
        if (autoLinkUser != null)
        {
            // Email addresses are unique across all users regardless of their kind, so the match found here could be a
            // user that is not permitted to sign in interactively. Auto-linking to such a user would grant an external
            // identity a back office session under an account that was never intended to have one.
            if (autoLinkUser.Kind != UserKind.Default)
            {
                Logger.LogWarning(
                    "External login auto-link failed for provider '{LoginProvider}': the user matched on email address is of kind '{UserKind}', which cannot sign in to the back office. Affected user id: '{UserId}', key: '{UserKey}'",
                    loginInfo.LoginProvider,
                    autoLinkUser.Kind,
                    autoLinkUser.Id,
                    autoLinkUser.Key);
                return AutoLinkSignInResult.FailedUnsupportedUserKind;
            }

            try
            {
                // Call the callback if one is assigned
                autoLinkOptions.OnAutoLinking?.Invoke(autoLinkUser, loginInfo);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Could not link login provider {LoginProvider}.", loginInfo.LoginProvider);
                return AutoLinkSignInResult.FailedException(ex.Message);
            }

            var shouldLinkUser = autoLinkOptions.OnExternalLogin == null ||
                                 autoLinkOptions.OnExternalLogin(autoLinkUser, loginInfo);
            if (shouldLinkUser)
            {
                return await LinkUser(autoLinkUser, loginInfo);
            }

            LogFailedExternalLogin(loginInfo, autoLinkUser);
            return ExternalLoginSignInResult.NotAllowed;
        }

        var name = loginInfo.Principal?.Identity?.Name;
        if (name.IsNullOrWhiteSpace())
        {
            Logger.LogWarning(
                "External login auto-link failed for provider '{LoginProvider}': a Name value could not be resolved for the new user, and creating a user without a name is not supported.",
                loginInfo.LoginProvider);
            return AutoLinkSignInResult.FailedNoName;
        }

        autoLinkUser = BackOfficeIdentityUser.CreateNew(_globalSettings, email, email!, autoLinkOptions.GetUserAutoLinkCulture(_globalSettings), name);

        foreach (var userGroup in autoLinkOptions.DefaultUserGroups)
        {
            autoLinkUser.AddRole(userGroup);
        }

        // Call the callback if one is assigned
        try
        {
            autoLinkOptions.OnAutoLinking?.Invoke(autoLinkUser, loginInfo);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not link login provider {LoginProvider}.", loginInfo.LoginProvider);
            return AutoLinkSignInResult.FailedException(ex.Message);
        }

        IdentityResult? userCreationResult = await _userManager.CreateAsync(autoLinkUser);

        if (!userCreationResult.Succeeded)
        {
            return AutoLinkSignInResult.FailedCreatingUser(
                userCreationResult.Errors.Select(x => x.Description).ToList());
        }

        {
            var shouldLinkUser = autoLinkOptions.OnExternalLogin == null ||
                                 autoLinkOptions.OnExternalLogin(autoLinkUser, loginInfo);
            if (shouldLinkUser)
            {
                return await LinkUser(autoLinkUser, loginInfo);
            }

            LogFailedExternalLogin(loginInfo, autoLinkUser);

            // The user was created above for this login only, so a refusal must not leave it behind.
            await DeleteUserCreatedForRefusedLoginAsync(autoLinkUser, loginInfo);
            return ExternalLoginSignInResult.NotAllowed;
        }
    }

    private async Task DeleteUserCreatedForRefusedLoginAsync(BackOfficeIdentityUser createdUser, ExternalLoginInfo loginInfo)
    {
        try
        {
            IUser? user = await _userService.GetAsync(createdUser.Key);
            if (user is null)
            {
                Logger.LogError(
                    "Could not find the user created for a login refused by external authentication provider '{LoginProvider}'. User key: '{UserKey}'",
                    loginInfo.LoginProvider,
                    createdUser.Key);
                return;
            }

            _userService.Delete(user, true);
            Logger.LogInformation(
                "Removed the user created for a login refused by external authentication provider '{LoginProvider}'. User id: '{UserId}', key: '{UserKey}'",
                loginInfo.LoginProvider,
                user.Id,
                user.Key);
        }
        catch (Exception ex)
        {
            Logger.LogError(
                ex,
                "Could not remove the user created for a login refused by external authentication provider '{LoginProvider}'. User key: '{UserKey}'",
                loginInfo.LoginProvider,
                createdUser.Key);
        }
    }

    private async Task<SignInResult> LinkUser(BackOfficeIdentityUser autoLinkUser, ExternalLoginInfo loginInfo)
    {
        IList<UserLoginInfo>? existingLogins = await _userManager.GetLoginsAsync(autoLinkUser);
        UserLoginInfo? exists = existingLogins.FirstOrDefault(x =>
            x.LoginProvider == loginInfo.LoginProvider && x.ProviderKey == loginInfo.ProviderKey);

        // if it already exists (perhaps it was added in the AutoLink callbak) then we just continue
        if (exists != null)
        {
            //sign in
            return await SignInOrTwoFactorAsync(autoLinkUser, false, loginInfo.LoginProvider);
        }

        IdentityResult? linkResult = await _userManager.AddLoginAsync(autoLinkUser, loginInfo);
        if (linkResult.Succeeded)
        {
            //we're good! sign in
            return await SignInOrTwoFactorAsync(autoLinkUser, false, loginInfo.LoginProvider);
        }

        //If this fails, we should really delete the user since it will be in an inconsistent state!
        IdentityResult? deleteResult = await _userManager.DeleteAsync(autoLinkUser);
        if (deleteResult.Succeeded)
        {
            var errors = linkResult.Errors.Select(x => x.Description).ToList();
            return AutoLinkSignInResult.FailedLinkingUser(errors);
        }
        else
        {
            //DOH! ... this isn't good, combine all errors to be shown
            var errors = linkResult.Errors.Concat(deleteResult.Errors).Select(x => x.Description).ToList();
            return AutoLinkSignInResult.FailedLinkingUser(errors);
        }
    }

    protected override async Task<SignInResult> SignInOrTwoFactorAsync(BackOfficeIdentityUser user, bool isPersistent, string? loginProvider = null, bool bypassTwoFactor = false)
    {
        SignInResult result = await base.SignInOrTwoFactorAsync(user, isPersistent, loginProvider, bypassTwoFactor);

        if (result.RequiresTwoFactor)
        {
            await NotifyRequiresTwoFactorAsync(user);
        }

        return result;
    }

    [Obsolete("Use NotifyRequiresTwoFactorAsync instead. Scheduled for removal in Umbraco 21.")]
    protected void NotifyRequiresTwoFactor(BackOfficeIdentityUser user) => Notify(user, currentUser => new UserTwoFactorRequestedNotification(currentUser.Key));

    /// <summary>
    ///     Publishes a <see cref="UserTwoFactorRequestedNotification" /> for the specified user.
    /// </summary>
    /// <param name="user">The user that is required to complete two-factor authentication.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected Task NotifyRequiresTwoFactorAsync(BackOfficeIdentityUser user) => NotifyAsync(user, currentUser => new UserTwoFactorRequestedNotification(currentUser.Key));

    private T Notify<T>(BackOfficeIdentityUser currentUser, Func<BackOfficeIdentityUser, T> createNotification)
        where T : INotification
    {
        T notification = createNotification(currentUser);
#pragma warning disable CS0618 // Type or member is obsolete
        _eventAggregator.Publish(notification);
#pragma warning restore CS0618 // Type or member is obsolete
        return notification;
    }

    private async Task<T> NotifyAsync<T>(BackOfficeIdentityUser currentUser, Func<BackOfficeIdentityUser, T> createNotification)
        where T : INotification
    {
        T notification = createNotification(currentUser);
        await _eventAggregator.PublishAsync(notification);
        return notification;
    }

    private void LogFailedExternalLogin(ExternalLoginInfo loginInfo, BackOfficeIdentityUser user) =>
        Logger.LogWarning(
            "The AutoLinkOptions of the external authentication provider '{LoginProvider}' have refused the login based on the OnExternalLogin method. Affected user id: '{UserId}', key: '{UserKey}'",
            loginInfo.LoginProvider,
            user.Id,
            user.Key);
}
