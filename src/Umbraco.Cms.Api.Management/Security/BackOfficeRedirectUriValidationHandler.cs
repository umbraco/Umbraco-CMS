using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using Umbraco.Cms.Api.Common.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Security;

/// <summary>
///     Restricts the redirect URIs accepted for the back-office OpenIddict clients to the host serving the request,
///     or to a host that has been explicitly configured.
/// </summary>
/// <remarks>
///     The redirect URIs registered for these clients are derived from the hosts the back-office has been requested on,
///     so the registration alone cannot be trusted to identify a legitimate redirect target. A browser always sends the
///     host it is actually talking to, so binding the redirect URI to that host (or to configuration) ensures that
///     authorization codes and post-logout redirects can only be delivered to the site itself.
/// </remarks>
internal sealed class BackOfficeRedirectUriValidationHandler
    : IOpenIddictServerHandler<OpenIddictServerEvents.ValidateAuthorizationRequestContext>,
        IOpenIddictServerHandler<OpenIddictServerEvents.ValidateEndSessionRequestContext>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IOptionsMonitor<SecuritySettings> _securitySettings;
    private readonly IOptionsMonitor<WebRoutingSettings> _webRoutingSettings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="BackOfficeRedirectUriValidationHandler"/> class.
    /// </summary>
    public BackOfficeRedirectUriValidationHandler(
        IHttpContextAccessor httpContextAccessor,
        IOptionsMonitor<SecuritySettings> securitySettings,
        IOptionsMonitor<WebRoutingSettings> webRoutingSettings)
    {
        _httpContextAccessor = httpContextAccessor;
        _securitySettings = securitySettings;
        _webRoutingSettings = webRoutingSettings;
    }

    /// <inheritdoc/>
    /// <remarks>
    ///     Validates an authorization request, which starts a sign-in and names the <c>redirect_uri</c> that the
    ///     authorization code is sent to. For the back-office and OpenAPI UI clients, the request is rejected when the
    ///     <c>redirect_uri</c> isn't on an allowed authority: the host serving the request,
    ///     <see cref="SecuritySettings.BackOfficeHost"/> or <see cref="WebRoutingSettings.UmbracoApplicationUrl"/>. The
    ///     back-office client is also limited to the <c>query</c> response mode. Requests from other clients are left to
    ///     OpenIddict, which accepts only redirect URIs registered for the client. This handler adds to OpenIddict's
    ///     validation rather than replacing it, so a URI it allows must still be registered for the client.
    /// </remarks>
    public ValueTask HandleAsync(OpenIddictServerEvents.ValidateAuthorizationRequestContext context)
    {
        // Other clients' redirect URIs are registered explicitly, so OpenIddict's own check against them is enough.
        var clientId = context.ClientId ?? context.Request.ClientId;
        if (IsRestrictedClient(clientId) is false)
        {
            return ValueTask.CompletedTask;
        }

        // The back-office client hides the authorization code from the response; it only does so for the query response mode.
        if (clientId is Constants.OAuthClientIds.BackOffice
            && context.Request.ResponseMode.IsNullOrWhiteSpace() is false
            && context.Request.ResponseMode is not OpenIddictConstants.ResponseModes.Query)
        {
            context.Reject(
                error: OpenIddictConstants.Errors.InvalidRequest,
                description: "The specified 'response_mode' is not supported.");
            return ValueTask.CompletedTask;
        }

        if (IsAllowedRedirectUri(context.Request.RedirectUri) is false)
        {
            context.Reject(
                error: OpenIddictConstants.Errors.InvalidRequest,
                description: "The specified 'redirect_uri' is not valid for this host.");
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    /// <remarks>
    ///     Validates an end-session (sign-out) request to the back-office sign-out endpoint, which names the
    ///     <c>post_logout_redirect_uri</c> the browser is sent to after signing out. The URI must be on an allowed
    ///     authority (see <see cref="GetAllowedAuthorities"/>) when the request names the back-office or OpenAPI UI client,
    ///     or names no client. A request that names another client is left to OpenIddict, which accepts only post-logout
    ///     URIs registered for that client. This is the case for an external application that signs users in to the
    ///     back office and is registered with a post-logout URI on its own host. Requests to other end-session endpoints,
    ///     such as member sign-out, are not checked here.
    /// </remarks>
    public ValueTask HandleAsync(OpenIddictServerEvents.ValidateEndSessionRequestContext context)
    {
        // The member sign-out endpoint raises this event too; only the back-office endpoint is restricted here.
        if (context.Request.PostLogoutRedirectUri.IsNullOrWhiteSpace() || IsBackOfficeEndSessionRequest() is false)
        {
            return ValueTask.CompletedTask;
        }

        // client_id is optional on end-session requests. When it is sent, OpenIddict only accepts a URI registered for
        // that client, so a client other than the restricted ones is left to its own registration. Without it, OpenIddict
        // accepts a URI registered for any client, including a restricted one, so the request is treated as restricted.
        var clientId = context.Request.ClientId;
        if (clientId.IsNullOrWhiteSpace() is false && IsRestrictedClient(clientId) is false)
        {
            return ValueTask.CompletedTask;
        }

        if (IsAllowedRedirectUri(context.Request.PostLogoutRedirectUri) is false)
        {
            context.Reject(
                error: OpenIddictConstants.Errors.InvalidRequest,
                description: "The specified 'post_logout_redirect_uri' is not valid for this host.");
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    ///     Determines whether the client's redirect URIs must be restricted to an allowed authority.
    /// </summary>
    /// <param name="clientId">The client ID to check.</param>
    /// <returns><see langword="true"/> for the back-office and OpenAPI UI clients; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    ///     The redirect URIs of these clients are registered from the hosts the back-office is requested on, so their
    ///     registration can't be trusted on its own. Other clients' redirect URIs are registered explicitly.
    /// </remarks>
    private static bool IsRestrictedClient(string? clientId)
        => clientId is Constants.OAuthClientIds.BackOffice or Constants.OAuthClientIds.OpenApiUi;

    /// <summary>
    ///     Determines whether the current request is for the back-office sign-out endpoint, as opposed to another
    ///     end-session endpoint such as member sign-out.
    /// </summary>
    /// <returns><see langword="true"/> for the back-office sign-out endpoint; otherwise, <see langword="false"/>.</returns>
    private bool IsBackOfficeEndSessionRequest()
        => _httpContextAccessor.HttpContext?.Request.Path.Equals(Paths.BackOfficeApi.LogoutEndpoint, StringComparison.OrdinalIgnoreCase) is true;

    /// <summary>
    ///     Determines whether a redirect URI is on one of the allowed authorities.
    /// </summary>
    /// <param name="redirectUri">The redirect URI to validate.</param>
    /// <returns>
    ///     <see langword="true"/> when the URI is on an allowed authority, or when it isn't a valid absolute URI;
    ///     otherwise, <see langword="false"/>.
    /// </returns>
    private bool IsAllowedRedirectUri(string? redirectUri)
    {
        // A missing or malformed redirect URI is rejected by OpenIddict itself.
        if (TryGetAuthority(redirectUri, out var redirectAuthority) is false)
        {
            return true;
        }

        return GetAllowedAuthorities().Contains(redirectAuthority, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Gets the authorities allowed for redirect URI validation.
    /// </summary>
    /// <returns>
    ///     The authorities of the current request, <see cref="SecuritySettings.BackOfficeHost"/> and
    ///     <see cref="WebRoutingSettings.UmbracoApplicationUrl"/>, for those that are set.
    /// </returns>
    /// <remarks>
    ///     An authority is the scheme, host and non-default port of a URI (see <see cref="TryGetAuthority"/>), so a
    ///     redirect URI is allowed when it points at one of these sites, whatever its path.
    /// </remarks>
    private IEnumerable<string> GetAllowedAuthorities()
    {
        HttpRequest? request = _httpContextAccessor.HttpContext?.Request;
        if (request is not null && TryGetAuthority($"{request.Scheme}://{request.Host}", out var requestAuthority))
        {
            yield return requestAuthority;
        }

        if (TryGetAuthority(_securitySettings.CurrentValue.BackOfficeHost?.ToString(), out var backOfficeHostAuthority))
        {
            yield return backOfficeHostAuthority;
        }

        if (TryGetAuthority(_webRoutingSettings.CurrentValue.UmbracoApplicationUrl, out var applicationUrlAuthority))
        {
            yield return applicationUrlAuthority;
        }
    }

    /// <summary>
    ///     Attempts to extract the authority portion of an absolute URI.
    /// </summary>
    /// <param name="uri">The URI to parse.</param>
    /// <param name="authority">The URI authority when the URI is valid; otherwise, <see cref="string.Empty"/>.</param>
    /// <returns><see langword="true"/> if an authority is extracted; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    ///     The authority is the URI up to the end of the host and port, without the path, query or fragment: for example,
    ///     <c>https://example.com</c> for <c>https://example.com/umbraco/oauth_complete?x=1</c>. It includes the scheme,
    ///     so <c>http://example.com</c> and <c>https://example.com</c> are different authorities. The port is included
    ///     only when it isn't the scheme's default, so <c>https://example.com:443</c> and <c>https://example.com</c> are
    ///     the same authority.
    /// </remarks>
    private static bool TryGetAuthority(string? uri, out string authority)
    {
        if (Uri.TryCreate(uri, UriKind.Absolute, out Uri? parsed) && parsed.IsAbsoluteUri)
        {
            authority = parsed.GetLeftPart(UriPartial.Authority);
            return true;
        }

        authority = string.Empty;
        return false;
    }
}
