using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using OpenIddict.Validation.AspNetCore;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Delivery.Caching;

internal sealed class DeliveryApiOutputCachePolicy : IOutputCachePolicy
{
    private readonly TimeSpan _duration;
    private readonly StringValues _varyByHeaderNames;
    private readonly Func<IApiAccessService, bool> _hasAccess;

    public DeliveryApiOutputCachePolicy(TimeSpan duration, StringValues varyByHeaderNames, Func<IApiAccessService, bool> hasAccess)
    {
        _duration = duration;
        _varyByHeaderNames = varyByHeaderNames;
        _hasAccess = hasAccess;
    }

    async ValueTask IOutputCachePolicy.CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        context.EnableOutputCaching = await IsCacheableAsync(context.HttpContext);
        context.ResponseExpirationTimeSpan = _duration;
        context.CacheVaryByRules.HeaderNames = _varyByHeaderNames;
    }

    ValueTask IOutputCachePolicy.ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken)
        => ValueTask.CompletedTask;

    ValueTask IOutputCachePolicy.ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
        => ValueTask.CompletedTask;

    // The Delivery API decides access after the output cache has answered, and the cache key doesn't reflect that
    // decision. Only requests whose access doesn't depend on who is calling may use the cache.
    private async Task<bool> IsCacheableAsync(HttpContext httpContext)
    {
        IServiceProvider services = httpContext.RequestServices;

        if (services.GetRequiredService<IRequestPreviewService>().IsPreview()
            || _hasAccess(services.GetRequiredService<IApiAccessService>()) is false
            || services.GetRequiredService<IBasicAuthService>().IsBasicAuthEnabled())
        {
            return false;
        }

        // Member access tokens may arrive in other places than the Authorization header, so authenticate the
        // request the same way member access is resolved for Delivery API responses.
        if (services.GetRequiredService<IOptions<DeliveryApiSettings>>().Value.MemberAuthorizationIsEnabled() is false)
        {
            return true;
        }

        AuthenticateResult result = await httpContext.AuthenticateAsync(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        return result.Succeeded is false;
    }
}
