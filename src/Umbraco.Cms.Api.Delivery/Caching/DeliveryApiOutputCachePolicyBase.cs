using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using OpenIddict.Validation.AspNetCore;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Api.Delivery.Caching;

/// <summary>
///     Base output cache policy for Delivery API endpoints. Handles request filtering, vary-by rules,
///     and tagging. Subclasses specify the resolved-items key, tag prefix, and "all" tag that
///     distinguish content from media.
/// </summary>
internal abstract class DeliveryApiOutputCachePolicyBase : IOutputCachePolicy
{
    private readonly TimeSpan _defaultDuration;
    private readonly StringValues _defaultVaryByHeaders;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DeliveryApiOutputCachePolicyBase"/> class.
    /// </summary>
    /// <param name="defaultDuration">The default cache duration from configuration.</param>
    /// <param name="defaultVaryByHeaders">The default vary-by headers for this endpoint type.</param>
    protected DeliveryApiOutputCachePolicyBase(TimeSpan defaultDuration, StringValues defaultVaryByHeaders)
    {
        _defaultDuration = defaultDuration;
        _defaultVaryByHeaders = defaultVaryByHeaders;
    }

    /// <summary>
    ///     Gets the <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/> key used to retrieve
    ///     resolved <see cref="IPublishedContent"/> items stashed by the controller.
    /// </summary>
    protected abstract string ResolvedItemsKey { get; }

    /// <summary>
    ///     Gets the tag prefix for individual item eviction (e.g. <c>umb-dapi-content-</c>).
    /// </summary>
    protected abstract string ItemTagPrefix { get; }

    /// <summary>
    ///     Gets the "all items" tag for bulk eviction (e.g. <c>umb-dapi-content-all</c>).
    /// </summary>
    protected abstract string AllItemsTag { get; }

    /// <summary>
    ///     Adds additional per-item tags to the output cache context. Called once per resolved item
    ///     during <c>ServeResponseAsync</c>. The default implementation does nothing.
    /// </summary>
    /// <param name="context">The output cache context.</param>
    /// <param name="item">The published content or media item.</param>
    /// <param name="services">The request service provider.</param>
    protected virtual void AddItemTags(OutputCacheContext context, IPublishedContent item, IServiceProvider services)
    {
    }

    /// <summary>
    ///     Determines whether the current caller has access to the endpoints this policy caches.
    /// </summary>
    /// <param name="apiAccessService">The API access service.</param>
    /// <returns><c>true</c> if the caller has access; otherwise <c>false</c>.</returns>
    protected abstract bool HasAccess(IApiAccessService apiAccessService);

    /// <summary>
    ///     Determines whether a response containing the given item may be stored in the output cache.
    ///     The default implementation allows every item.
    /// </summary>
    /// <param name="item">The published content or media item.</param>
    /// <param name="publicAccessService">The public access service.</param>
    /// <returns><c>true</c> if the response may be stored; otherwise <c>false</c>.</returns>
    protected virtual bool CanStore(IPublishedContent item, IPublicAccessService publicAccessService) => true;

    /// <inheritdoc />
    async ValueTask IOutputCachePolicy.CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        IServiceProvider services = context.HttpContext.RequestServices;
        ILogger logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());

        // The Delivery API decides access after the output cache has answered, and the cache key doesn't reflect
        // that decision. Only requests whose access doesn't depend on who is calling may use the cache.
        if (HasAccess(services.GetRequiredService<IApiAccessService>()) is false)
        {
            context.EnableOutputCaching = false;
            logger.LogDebug("Caller has no access to the endpoint — skipping output cache.");
            return;
        }

        if (services.GetRequiredService<IBasicAuthService>().IsBasicAuthEnabled())
        {
            context.EnableOutputCaching = false;
            logger.LogDebug("Basic authentication is enabled — skipping output cache.");
            return;
        }

        if (await HasCredentialsAsync(context.HttpContext, services))
        {
            context.EnableOutputCaching = false;
            logger.LogDebug("Request carries credentials — skipping output cache.");
            return;
        }

        IDeliveryApiOutputCacheRequestFilter requestFilter = services.GetRequiredService<IDeliveryApiOutputCacheRequestFilter>();
        if (requestFilter.IsCacheable(context.HttpContext) is false)
        {
            context.EnableOutputCaching = false;
            logger.LogDebug("Request filter returned not cacheable — skipping output cache.");
            return;
        }

        context.EnableOutputCaching = true;
        context.AllowCacheLookup = true;
        context.AllowCacheStorage = true;
        context.AllowLocking = true;
        context.ResponseExpirationTimeSpan = _defaultDuration;

        // Set default vary-by headers.
        context.CacheVaryByRules.HeaderNames = _defaultVaryByHeaders;

        // Invoke custom vary-by providers (additive, runs after defaults).
        IEnumerable<IDeliveryApiOutputCacheVaryByProvider> varyByProviders = services.GetServices<IDeliveryApiOutputCacheVaryByProvider>();
        foreach (IDeliveryApiOutputCacheVaryByProvider varyByProvider in varyByProviders)
        {
            varyByProvider.ConfigureVaryBy(context.HttpContext, context.CacheVaryByRules);
        }

        // Add base tags for bulk eviction.
        context.Tags.Add(AllItemsTag);
        context.Tags.Add(Constants.DeliveryApi.OutputCache.AllTag);
    }

    private static async Task<bool> HasCredentialsAsync(HttpContext httpContext, IServiceProvider services)
    {
        if (httpContext.User.Identity?.IsAuthenticated is true
            || StringValues.IsNullOrEmpty(httpContext.Request.Headers.Authorization) is false)
        {
            return true;
        }

        // Member access tokens may arrive in other places than the Authorization header, so authenticate the
        // request the same way member access is resolved for Delivery API responses.
        if (services.GetRequiredService<IOptions<DeliveryApiSettings>>().Value.MemberAuthorizationIsEnabled() is false)
        {
            return false;
        }

        AuthenticateResult result = await httpContext.AuthenticateAsync(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        return result.Succeeded;
    }

    /// <inheritdoc />
    ValueTask IOutputCachePolicy.ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken)
        => ValueTask.CompletedTask;

    /// <inheritdoc />
    ValueTask IOutputCachePolicy.ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        if (context.HttpContext.Response.StatusCode != StatusCodes.Status200OK)
        {
            context.AllowCacheStorage = false;
            return ValueTask.CompletedTask;
        }

        if (context.HttpContext.Items[ResolvedItemsKey]
            is not IPublishedContent[] items || items.Length == 0)
        {
            return ValueTask.CompletedTask;
        }

        IServiceProvider services = context.HttpContext.RequestServices;
        ILogger logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());
        IDeliveryApiOutputCacheRequestFilter requestFilter = services.GetRequiredService<IDeliveryApiOutputCacheRequestFilter>();
        IEnumerable<IDeliveryApiOutputCacheTagProvider> tagProviders = services.GetServices<IDeliveryApiOutputCacheTagProvider>();
        IPublicAccessService publicAccessService = services.GetRequiredService<IPublicAccessService>();

        foreach (IPublishedContent item in items)
        {
            if (CanStore(item, publicAccessService) is false)
            {
                context.AllowCacheStorage = false;
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug("Item {ItemKey} may not be stored — disabling cache storage.", item.Key);
                }

                return ValueTask.CompletedTask;
            }

            // Check content-aware cacheability.
            if (requestFilter.IsCacheable(context.HttpContext, item) is false)
            {
                context.AllowCacheStorage = false;
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug("Request filter returned not cacheable for item {ItemKey} — disabling cache storage.", item.Key);
                }

                return ValueTask.CompletedTask;
            }

            // Tag with specific item key for targeted eviction.
            context.Tags.Add(ItemTagPrefix + item.Key);

            // Allow subclasses to add additional per-item tags (e.g. ancestor tags for content).
            AddItemTags(context, item, services);

            // Invoke custom tag providers.
            foreach (IDeliveryApiOutputCacheTagProvider tagProvider in tagProviders)
            {
                foreach (var tag in tagProvider.GetTags(item))
                {
                    context.Tags.Add(tag);
                }
            }
        }

        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "Caching Delivery API response with {TagCount} tags, duration {Duration}",
                context.Tags.Count,
                context.ResponseExpirationTimeSpan);
        }

        return ValueTask.CompletedTask;
    }
}
