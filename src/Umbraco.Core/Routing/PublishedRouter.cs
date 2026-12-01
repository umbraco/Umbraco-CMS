using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Umbraco.Cms.Core.Routing;

/// <summary>
///     Provides the default <see cref="IPublishedRouter" /> implementation.
/// </summary>
public class PublishedRouter : IPublishedRouter
{
    private readonly ContentFinderCollection _contentFinders;
    private readonly IContentLastChanceFinder _contentLastChanceFinder;
    private readonly IContentTypeService _contentTypeService;
    private readonly IEventAggregator _eventAggregator;
    private readonly IDomainCache _domainCache;
    private readonly ITemplateService _templateService;
    private readonly ILogger<PublishedRouter> _logger;
    private readonly IProfilingLogger _profilingLogger;
    private readonly IPublishedUrlProvider _publishedUrlProvider;
    private readonly IPublishedValueFallback _publishedValueFallback;
    private readonly IDocumentPublishStatusQueryService _publishStatusQueryService;
    private readonly IIdKeyMap _idKeyMap;
    private readonly IPreviewSessionService _previewSessionService;
    private readonly IRequestAccessor _requestAccessor;
    private readonly IUmbracoContextAccessor _umbracoContextAccessor;
    private readonly IVariationContextAccessor _variationContextAccessor;
    private WebRoutingSettings _webRoutingSettings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PublishedRouter" /> class.
    /// </summary>
    /// <param name="webRoutingSettings">The web routing settings.</param>
    /// <param name="contentFinders">The content finders.</param>
    /// <param name="contentLastChanceFinder">The content finder used when no other finder finds content.</param>
    /// <param name="variationContextAccessor">The variation context accessor.</param>
    /// <param name="proflog">The profiling logger.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="publishedUrlProvider">The published URL provider.</param>
    /// <param name="requestAccessor">The request accessor.</param>
    /// <param name="publishedValueFallback">The published value fallback.</param>
    /// <param name="templateService">The template service.</param>
    /// <param name="contentTypeService">The content type service.</param>
    /// <param name="umbracoContextAccessor">The Umbraco context accessor.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="domainCache">The domain cache.</param>
    /// <param name="publishStatusQueryService">The publish status, used to decide whether a domain's document is published without reading content.</param>
    /// <param name="idKeyMap">The map used to resolve template and domain document keys from their identifiers.</param>
    /// <param name="previewSessionService">The preview session, which decides whether domains resolve against the draft cache.</param>
    public PublishedRouter(
        IOptionsMonitor<WebRoutingSettings> webRoutingSettings,
        ContentFinderCollection contentFinders,
        IContentLastChanceFinder contentLastChanceFinder,
        IVariationContextAccessor variationContextAccessor,
        IProfilingLogger proflog,
        ILogger<PublishedRouter> logger,
        IPublishedUrlProvider publishedUrlProvider,
        IRequestAccessor requestAccessor,
        IPublishedValueFallback publishedValueFallback,
        ITemplateService templateService,
        IContentTypeService contentTypeService,
        IUmbracoContextAccessor umbracoContextAccessor,
        IEventAggregator eventAggregator,
        IDomainCache domainCache,
        IDocumentPublishStatusQueryService publishStatusQueryService,
        IIdKeyMap idKeyMap,
        IPreviewSessionService previewSessionService)
    {
        _webRoutingSettings = webRoutingSettings.CurrentValue ??
                              throw new ArgumentNullException(nameof(webRoutingSettings));
        _contentFinders = contentFinders ?? throw new ArgumentNullException(nameof(contentFinders));
        _contentLastChanceFinder =
            contentLastChanceFinder ?? throw new ArgumentNullException(nameof(contentLastChanceFinder));
        _profilingLogger = proflog ?? throw new ArgumentNullException(nameof(proflog));
        _variationContextAccessor = variationContextAccessor ??
                                    throw new ArgumentNullException(nameof(variationContextAccessor));
        _logger = logger;
        _publishedUrlProvider = publishedUrlProvider;
        _requestAccessor = requestAccessor;
        _publishedValueFallback = publishedValueFallback;
        _templateService = templateService;
        _contentTypeService = contentTypeService;
        _umbracoContextAccessor = umbracoContextAccessor;
        _eventAggregator = eventAggregator;
        _domainCache = domainCache;
        _publishStatusQueryService = publishStatusQueryService;
        _idKeyMap = idKeyMap;
        _previewSessionService = previewSessionService;
        webRoutingSettings.OnChange(x => _webRoutingSettings = x);
    }

    /// <inheritdoc />
    public async Task<IPublishedRequestBuilder> CreateRequestAsync(Uri uri)
    {
        // trigger the Creating event - at that point the URL can be changed
        // this is based on this old task here: https://issues.umbraco.org/issue/U4-7914 which was fulfiled by
        // this PR https://github.com/umbraco/Umbraco-CMS/pull/1137
        // It's to do with proxies, quote:

        /*
            "Thinking about another solution.
            We already have an event, PublishedContentRequest.Prepared, which triggers once the request has been prepared and domain, content, template have been figured out -- but before it renders -- so ppl can change things before rendering.
            Wondering whether we could have a event, PublishedContentRequest.Preparing, which would trigger before the request is prepared, and would let ppl change the value of the request's URI (which by default derives from the HttpContext request).
            That way, if an in-between equipement changes the URI, you could replace it with the original, public-facing URI before we process the request, meaning you could register your HTTPS domain and it would work. And you would have to supply code for each equipment. Less magic in Core."
         */

        // but now we'll just have one event for creating so if people wish to change the URL here they can but nothing else
        var creatingRequest = new CreatingRequestNotification(uri);
        await _eventAggregator.PublishAsync(creatingRequest);

        var publishedRequestBuilder = new PublishedRequestBuilder(creatingRequest.Url, _templateService);
        return publishedRequestBuilder;
    }

    /// <inheritdoc />
    public async Task<IPublishedRequest> RouteRequestAsync(
        IPublishedRequestBuilder builder,
        RouteRequestOptions options)
    {
        // outbound routing performs different/simpler logic
        if (options.RouteDirection == RouteDirection.Outbound)
        {
            return await TryRouteRequest(builder);
        }

        // find domain
        if (builder.Domain == null)
        {
            FindAndSetDomain(builder);
        }

        await RouteRequestInternalAsync(builder);

        // complete the PCR and assign the remaining values
        return BuildRequest(builder);
    }

    /// <inheritdoc />
    public async Task<IPublishedRequest> UpdateRequestAsync(
        IPublishedRequest request,
        IPublishedContent? publishedContent)
    {
        // store the original (if any)
        IPublishedContent? content = request.PublishedContent;

        IPublishedRequestBuilder builder = new PublishedRequestBuilder(request.Uri, _templateService);

        // ensure we keep the previous domain and culture
        if (request.Domain is not null)
        {
            builder.SetDomain(request.Domain);
        }
        builder.SetCulture(request.Culture);
        builder.SetSegment(request.Segment);

        // set to the new content (or null if specified)
        builder.SetPublishedContent(publishedContent);

        // re-route
        await RouteRequestInternalAsync(builder, true);

        // return if we are redirect
        if (builder.IsRedirect())
        {
            return BuildRequest(builder);
        }

        // this will occur if publishedContent is null and the last chance finders also don't assign content
        if (!builder.HasPublishedContent())
        {
            // means the engine could not find a proper document to handle 404
            // restore the saved content so we know it exists
            builder.SetPublishedContent(content);
        }

        return BuildRequest(builder);
    }

    /// <summary>
    ///     This method finalizes/builds the PCR with the values assigned.
    /// </summary>
    /// <returns>
    ///     Returns false if the request was not successfully configured
    /// </returns>
    /// <remarks>
    ///     This method logic has been put into it's own method in case developers have created a custom PCR or are assigning
    ///     their own values
    ///     but need to finalize it themselves.
    /// </remarks>
    internal IPublishedRequest BuildRequest(IPublishedRequestBuilder builder)
    {
        IPublishedRequest result = builder.Build();

        if (!builder.HasPublishedContent())
        {
            return result;
        }

        // set the culture -- again, 'cos it might have changed in the event handler
        SetVariationContext(result.Culture, result.Segment);

        return result;
    }

    private async Task<IPublishedRequest> TryRouteRequest(IPublishedRequestBuilder request)
    {
        FindAndSetDomain(request);

        if (request.IsRedirect())
        {
            return request.Build();
        }

        if (request.HasPublishedContent())
        {
            return request.Build();
        }

        await FindPublishedContent(request);

        return request.Build();
    }

    private void SetVariationContext(string? culture, string? segment)
    {
        VariationContext? variationContext = _variationContextAccessor.VariationContext;
        if (variationContext != null && variationContext.Culture == culture && variationContext.Segment == segment)
        {
            return;
        }

        _variationContextAccessor.VariationContext = new VariationContext(culture, segment);
    }

    private async Task RouteRequestInternalAsync(IPublishedRequestBuilder builder, bool skipContentFinders = false)
    {
        // if request builder was already flagged to redirect then return
        // whoever called us is in charge of actually redirecting
        if (builder.IsRedirect())
        {
            return;
        }

        // set the culture
        SetVariationContext(builder.Culture, builder.Segment);

        var foundContentByFinders = false;

        // Find the published content if it's not assigned.
        // This could be manually assigned with a custom route handler, etc...
        // which in turn could call this method
        // to setup the rest of the pipeline but we don't want to run the finders since there's one assigned.
        if (!builder.HasPublishedContent() && !skipContentFinders)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("FindPublishedContentAndTemplate: Path={UriAbsolutePath}", builder.Uri.AbsolutePath);
            }

            // run the document finders
            foundContentByFinders = await FindPublishedContent(builder);
        }

        // if we are not a redirect
        if (!builder.IsRedirect())
        {
            // handle not-found, redirects, access...
            await HandlePublishedContent(builder);

            // find a template
            await FindTemplateAsync(builder, foundContentByFinders);

            // handle umbracoRedirect
            FollowExternalRedirect(builder);

            // handle wildcard domains
            HandleWildcardDomains(builder);

            // set the culture  -- again, 'cos it might have changed due to a finder or wildcard domain
            SetVariationContext(builder.Culture, builder.Segment);
        }

        // trigger the routing request (used to be called Prepared) event - at that point it is still possible to change about anything
        // even though the request might be flagged for redirection - we'll redirect _after_ the event
        var routingRequest = new RoutingRequestNotification(builder);
        await _eventAggregator.PublishAsync(routingRequest);

        // we don't take care of anything so if the content has changed, it's up to the user
        // to find out the appropriate template
    }

    /// <inheritdoc />
    public bool RouteDomain(IPublishedRequestBuilder request)
    {
        var found = FindAndSetDomain(request);
        HandleWildcardDomains(request);
        SetVariationContext(request.Culture, request.Segment);
        return found;
    }

    /// <inheritdoc />
    public bool UpdateVariationContext(Uri uri)
    {
        DomainAndUri? domain = FindDomain(uri, out _);
        SetVariationContext(domain?.Culture, null);
        return domain?.Culture is not null;
    }

    private DomainAndUri? FindDomain(Uri uri, out string? defaultCulture)
    {
        const string tracePrefix = "FindDomain: ";

        // note - we are not handling schemes nor ports here.
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("{TracePrefix}Uri={RequestUri}", tracePrefix, uri);
        }

        IUmbracoContext umbracoContext = _umbracoContextAccessor.GetRequiredUmbracoContext();
        IDomainCache? domainsCache = umbracoContext.Domains;
        var domains = domainsCache?.GetAll(false).ToList();

        // determines whether a domain corresponds to a published document, since some
        // domains may exist but on a document that has been unpublished - as a whole - or
        // that is not published for the domain's culture - in which case the domain does
        // not apply
        bool IsPublishedContentDomain(Domain domain)
        {
            // Previewing resolves the document from the draft cache, which the publish status doesn't cover. The
            // decision is taken from the preview session, as the content cache does, so both agree on what is a preview.
            if (_previewSessionService.IsActive())
            {
                return IsPublishedContentDomainInPreview(umbracoContext, domain);
            }

            // The publish status is held in memory, so this is answered without reading content from the cache,
            // which would block the request thread whenever the cache has to read through. The key map answers
            // from its own cache, so bridging its asynchronous lookup here does not reach the database in steady state.
            Attempt<Guid> keyAttempt = _idKeyMap.GetKeyForIdAsync(domain.ContentId, UmbracoObjectTypes.Document).GetAwaiter().GetResult();
            if (keyAttempt.Success is false)
            {
                return false;
            }

            Guid key = keyAttempt.Result;
            if (_publishStatusQueryService.HasPublishedAncestorPath(key) is false)
            {
                return false;
            }

            // Invariant documents report as published in every culture, variant documents per culture.
            return domain.Culture is null
                ? _publishStatusQueryService.IsPublishedInAnyCulture(key)
                : _publishStatusQueryService.IsPublished(key, domain.Culture);
        }

        domains = domains?.Where(IsPublishedContentDomain).ToList();

        defaultCulture = domainsCache?.DefaultCulture;

        return DomainUtilities.SelectDomain(domains, uri, defaultCulture: defaultCulture);
    }

    private static bool IsPublishedContentDomainInPreview(IUmbracoContext umbracoContext, Domain domain)
    {
        IPublishedContent? domainDocument = umbracoContext.Content?.GetById(domain.ContentId);

        if (domainDocument == null)
        {
            return false;
        }

        if (!domainDocument.ContentType.VariesByCulture())
        {
            return true;
        }

        return domain.Culture is not null && domainDocument.Cultures.ContainsKey(domain.Culture);
    }

    /// <summary>
    ///     Finds the site root (if any) matching the http request, and updates the PublishedRequest accordingly.
    /// </summary>
    /// <returns>A value indicating whether a domain was found.</returns>
    internal bool FindAndSetDomain(IPublishedRequestBuilder request)
    {
        const string tracePrefix = "FindDomain: ";
        // try to find a domain matching the current request
        DomainAndUri? domainAndUri = FindDomain(request.Uri, out var defaultCulture);

        // handle domain - always has a contentId and a culture
        if (domainAndUri != null)
        {
            // matching an existing domain
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "{TracePrefix}Matches domain={Domain}, rootId={RootContentId}, culture={Culture}",
                    tracePrefix,
                    domainAndUri.Name,
                    domainAndUri.ContentId,
                    domainAndUri.Culture);
            }

            request.SetDomain(domainAndUri);

            // canonical? not implemented at the moment
            // if (...)
            // {
            //  _pcr.RedirectUrl = "...";
            //  return true;
            // }
        }
        else
        {
            // not matching any existing domain
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("{TracePrefix}Matches no domain", tracePrefix);
            }

            request.SetCulture(defaultCulture ?? CultureInfo.CurrentUICulture.Name);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("{TracePrefix}Culture={CultureName}", tracePrefix, request.Culture);
        }

        return request.Domain != null;
    }

    /// <summary>
    ///     Looks for wildcard domains in the path and updates <c>Culture</c> accordingly.
    /// </summary>
    internal void HandleWildcardDomains(IPublishedRequestBuilder request)
    {
        const string tracePrefix = "HandleWildcardDomains: ";

        if (request.PublishedContent == null)
        {
            return;
        }

        var nodePath = request.PublishedContent.Path;
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("{TracePrefix}Path={NodePath}", tracePrefix, nodePath);
        }

        var rootNodeId = request.Domain != null ? request.Domain.ContentId : (int?)null;
        Domain? domain =
            DomainUtilities.FindWildcardDomainInPath(_domainCache.GetAll(true), nodePath, rootNodeId);


        if (domain != null)
        {
            request.SetCulture(domain.Culture);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "{TracePrefix}Got domain on node {DomainContentId}, set culture to {CultureName}",
                    tracePrefix,
                    domain.ContentId,
                    request.Culture);
            }
        }
        else
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("{TracePrefix}No match.", tracePrefix);
            }
        }
    }

    /// <summary>
    ///     Finds a template rendering engine in the specified directory.
    /// </summary>
    /// <param name="directory">The directory to search.</param>
    /// <param name="alias">The template alias.</param>
    /// <param name="extensions">The file extensions to search for.</param>
    /// <returns><c>true</c> if the template was found; otherwise, <c>false</c>.</returns>
    internal bool FindTemplateRenderingEngineInDirectory(DirectoryInfo? directory, string alias, string[] extensions)
    {
        if (directory == null || directory.Exists == false)
        {
            return false;
        }

        var pos = alias.IndexOf('/', StringComparison.Ordinal);
        if (pos > 0)
        {
            // recurse
            DirectoryInfo? subdir = directory.GetDirectories(alias.Substring(0, pos)).FirstOrDefault();
            alias = alias.Substring(pos + 1);
            return subdir != null && FindTemplateRenderingEngineInDirectory(subdir, alias, extensions);
        }

        // look here
        return directory.GetFiles().Any(f => extensions.Any(e => f.Name.InvariantEquals(alias + e)));
    }

    /// <summary>
    ///     Tries to find the document matching the request, by running the IPublishedContentFinder instances.
    /// </summary>
    /// <exception cref="InvalidOperationException">There is no finder collection.</exception>
    internal async Task<bool> FindPublishedContent(IPublishedRequestBuilder request)
    {
        const string tracePrefix = "FindPublishedContent: ";

        // look for the document
        // the first successful finder, if any, will set this.PublishedContent, and may also set this.Template
        // some finders may implement caching
        DisposableTimer? profilingScope = null;
        try
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                profilingScope = _profilingLogger.DebugDuration<PublishedRouter>(
                    $"{tracePrefix}Begin finders",
                    $"{tracePrefix}End finders");
            }

            // iterate but return on first one that finds it
            var found = false;
            foreach (IContentFinder contentFinder in _contentFinders)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Finder {ContentFinderType}", contentFinder.GetType().FullName);
                }

                found = await contentFinder.TryFindContent(request);
                if (found)
                {
                    break;
                }
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "Found? {Found}, Content: {PublishedContentId} (key {PublishedContentKey}), Template: {TemplateAlias}, Domain: {Domain}, Culture: {Culture}, StatusCode: {StatusCode}",
                    found,
                    request.HasPublishedContent() ? request.PublishedContent?.Id : "NULL",
                    request.HasPublishedContent() ? request.PublishedContent?.Key : "NULL",
                    request.HasTemplate() ? request.Template?.Alias : "NULL",
                    request.HasDomain() ? request.Domain?.ToString() : "NULL",
                    request.Culture ?? "NULL",
                    request.ResponseStatusCode);
            }

            return found;
        }
        finally
        {
            profilingScope?.Dispose();
        }
    }

    /// <summary>
    ///     Handles the published content (if any).
    /// </summary>
    /// <param name="request">The request builder.</param>
    /// <remarks>
    ///     Handles "not found", internal redirects ...
    ///     things that must be handled in one place because they can create loops
    /// </remarks>
    private async Task HandlePublishedContent(IPublishedRequestBuilder request)
    {
        // because these might loop, we have to have some sort of infinite loop detection
        int i = 0, j = 0;
        const int maxLoop = 8;
        do
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("HandlePublishedContent: Loop {LoopCounter}", i);
            }

            // handle not found
            if (request.PublishedContent == null)
            {
                request.SetIs404();
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("HandlePublishedContent: No document, try last chance lookup");
                }

                // if it fails then give up, there isn't much more that we can do
                if (await _contentLastChanceFinder.TryFindContent(request) == false)
                {
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug("HandlePublishedContent: Failed to find a document, give up");
                    }

                    break;
                }

                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("HandlePublishedContent: Found a document");
                }
            }

            // follow internal redirects as long as it's not running out of control ie infinite loop of some sort
            j = 0;
            while (FollowInternalRedirects(request) && j++ < maxLoop)
            {
            }

            // we're running out of control
            if (j == maxLoop)
            {
                break;
            }

            // loop while we don't have page, ie the redirect or access
            // got us to nowhere and now we need to run the notFoundLookup again
            // as long as it's not running out of control ie infinite loop of some sort
        }
        while (request.PublishedContent == null && i++ < maxLoop);

        if (i == maxLoop || j == maxLoop)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("HandlePublishedContent: Looks like we are running into an infinite loop, abort");
            }

            request.SetPublishedContent(null);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("HandlePublishedContent: End");
        }
    }

    /// <summary>
    ///     Follows internal redirections through the <c>umbracoInternalRedirectId</c> document property.
    /// </summary>
    /// <param name="request">The request builder.</param>
    /// <returns>A value indicating whether redirection took place and led to a new published document.</returns>
    /// <remarks>
    ///     <para>Redirecting to a different site root and/or culture will not pick the new site root nor the new culture.</para>
    ///     <para>As per legacy, if the redirect does not work, we just ignore it.</para>
    /// </remarks>
    private bool FollowInternalRedirects(IPublishedRequestBuilder request)
    {
        if (request.PublishedContent == null)
        {
            throw new InvalidOperationException("There is no PublishedContent.");
        }

        // don't try to find a redirect if the property doesn't exist
        if (request.PublishedContent.HasProperty(Constants.Conventions.Content.InternalRedirectId) == false)
        {
            return false;
        }

        var redirect = false;
        var valid = false;
        IPublishedContent? internalRedirectNode = null;
        var internalRedirectId = request.PublishedContent.Value(
            _publishedValueFallback,
            Constants.Conventions.Content.InternalRedirectId,
            defaultValue: -1);
        IUmbracoContext umbracoContext = _umbracoContextAccessor.GetRequiredUmbracoContext();

        if (internalRedirectId > 0)
        {
            // try and get the redirect node from a legacy integer ID
            valid = true;
            internalRedirectNode = umbracoContext.Content?.GetById(internalRedirectId);
        }
        else
        {
            GuidUdi? udiInternalRedirectId = request.PublishedContent.Value<GuidUdi>(
                _publishedValueFallback,
                Constants.Conventions.Content.InternalRedirectId);
            if (udiInternalRedirectId is not null)
            {
                // try and get the redirect node from a UDI Guid
                valid = true;
                internalRedirectNode = umbracoContext.Content?.GetById(udiInternalRedirectId.Guid);
            }
        }

        if (valid == false)
        {
            // bad redirect - log and display the current page (legacy behavior)
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "FollowInternalRedirects: Failed to redirect to id={InternalRedirectId}: value is not an int nor a GuidUdi.",
                    request.PublishedContent.GetProperty(Constants.Conventions.Content.InternalRedirectId)?.GetSourceValue());
            }
        }

        if (internalRedirectNode == null)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "FollowInternalRedirects: Failed to redirect to id={InternalRedirectId}: no such published document.",
                    request.PublishedContent.GetProperty(Constants.Conventions.Content.InternalRedirectId)?.GetSourceValue());
            }
        }
        else if (internalRedirectId == request.PublishedContent.Id)
        {
            // redirect to self
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("FollowInternalRedirects: Redirecting to self, ignore");
            }
        }
        else
        {
            // save since it will be cleared
            ITemplate? template = request.Template;

            request.SetInternalRedirect(internalRedirectNode); // don't use .PublishedContent here

            // must restore the template if it's an internal redirect & the config option is set
            if (request.IsInternalRedirect && _webRoutingSettings.InternalRedirectPreservesTemplate)
            {
                // restore
                request.SetTemplate(template);
            }

            redirect = true;
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "FollowInternalRedirects: Redirecting to id={InternalRedirectId}, key={InternalRedirectKey}",
                    internalRedirectNode.Id,
                    internalRedirectNode.Key);
            }
        }

        return redirect;
    }

    /// <summary>
    ///     Finds a template for the current node, if any.
    /// </summary>
    /// <param name="request">The request builder.</param>
    /// <param name="contentFoundByFinders">
    ///     If the content was found by the finders, before anything such as 404, redirect...
    ///     took place.
    /// </param>
    private async Task FindTemplateAsync(IPublishedRequestBuilder request, bool contentFoundByFinders)
    {
        // TODO: We've removed the event, might need to re-add?
        // NOTE: at the moment there is only 1 way to find a template, and then ppl must
        // use the Prepared event to change the template if they wish. Should we also
        // implement an ITemplateFinder logic?
        if (request.PublishedContent == null)
        {
            request.SetTemplate(null);
            return;
        }

        // read the alternate template alias, from querystring, form, cookie or server vars,
        // only if the published content is the initial once, else the alternate template
        // does not apply
        // + optionally, apply the alternate template on internal redirects
        var useAltTemplate = contentFoundByFinders
                             || (_webRoutingSettings.InternalRedirectPreservesTemplate && request.IsInternalRedirect);

        var altTemplate = useAltTemplate
            ? _requestAccessor.GetRequestValue(Constants.Conventions.Url.AltTemplate)
            : null;

        if (string.IsNullOrWhiteSpace(altTemplate))
        {
            // we don't have an alternate template specified. use the current one if there's one already,
            // which can happen if a content lookup also set the template (LookupByNiceUrlAndTemplate...),
            // else lookup the template id on the document then lookup the template with that id.
            if (request.HasTemplate())
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("FindTemplate: Has a template already, and no alternate template.");
                }

                return;
            }

            // TODO: We need to limit altTemplate to only allow templates that are assigned to the current document type!
            // if the template isn't assigned to the document type we should log a warning and return 404
            if (request.PublishedContent.TemplateId is int templateId && templateId != default)
            {
                ITemplate? template = await GetTemplateAsync(templateId);
                request.SetTemplate(template);
                if (template != null)
                {
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug(
                            "FindTemplate: Running with template id={TemplateId} key={TemplateKey} alias={TemplateAlias}",
                            template.Id,
                            template.Key,
                            template.Alias);
                    }
                }
                else
                {
                    _logger.LogWarning("FindTemplate: Could not find template with id {TemplateId}", templateId);
                }
            }
        }
        else
        {
            // we have an alternate template specified. lookup the template with that alias
            // this means the we override any template that a content lookup might have set
            // so /path/to/page/template1?altTemplate=template2 will use template2

            // ignore if the alias does not match - just trace
            if (request.HasTemplate())
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("FindTemplate: Has a template already, but also an alternative template.");
                }
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("FindTemplate: Look for alternative template alias={AltTemplate}", altTemplate);
            }

            // Resolve once and reuse: combines existence check with the alt-template policy gate
            // (DisableAlternativeTemplates / ValidateAlternativeTemplates).
            ITemplate? altTemplateModel = await _templateService.GetAsync(altTemplate, CancellationToken.None);
            var altTemplateAllowed = altTemplateModel != null
                                     && request.PublishedContent.IsAllowedTemplate(
                                         _contentTypeService,
                                         _webRoutingSettings.DisableAlternativeTemplates,
                                         _webRoutingSettings.ValidateAlternativeTemplates,
                                         altTemplateModel.Id);

            if (altTemplateAllowed)
            {
                request.SetTemplate(altTemplateModel);
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(
                        "FindTemplate: Got alternative template id={TemplateId} key={TemplateKey} alias={TemplateAlias}",
                        altTemplateModel!.Id,
                        altTemplateModel.Key,
                        altTemplateModel.Alias);
                }
            }
            else if (altTemplateModel == null)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(
                        "FindTemplate: The alternative template with alias={AltTemplate} does not exist, ignoring.",
                        altTemplate);
                }
            }
            else
            {
                _logger.LogWarning(
                    "FindTemplate: Alternative template {TemplateAlias} is not allowed on node {NodeId} (key {NodeKey}), ignoring.",
                    altTemplate,
                    request.PublishedContent.Id,
                    request.PublishedContent.Key);

                // not allowed, back to default
                var templateId = request.PublishedContent.TemplateId;
                ITemplate? template = await GetTemplateAsync(templateId);
                request.SetTemplate(template);
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(
                        "FindTemplate: Running with template id={TemplateId} key={TemplateKey} alias={TemplateAlias}",
                        template?.Id,
                        template?.Key,
                        template?.Alias);
                }
            }
        }

        if (!request.HasTemplate())
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("FindTemplate: No template was found.");
            }

            // initial idea was: if we're not already 404 and UmbracoSettings.HandleMissingTemplateAs404 is true
            // then reset _pcr.Document to null to force a 404.
            //
            // but: because we want to let MVC hijack routes even though no template is defined, we decide that
            // a missing template is OK but the request will then be forwarded to MVC, which will need to take
            // care of everything.
            //
            // so, don't set _pcr.Document to null here
        }
    }

    private async Task<ITemplate?> GetTemplateAsync(int? templateId)
    {
        if (templateId.HasValue == false || templateId.Value == default)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("GetTemplateModel: No template.");
            }

            return null;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("GetTemplateModel: Get template id={TemplateId}", templateId);
        }

        Attempt<Guid> templateKeyAttempt = await _idKeyMap.GetKeyForIdAsync(templateId.Value, UmbracoObjectTypes.Template);
        ITemplate? template = templateKeyAttempt.Success
            ? await _templateService.GetAsync(templateKeyAttempt.Result, CancellationToken.None)
            : null;
        if (template == null)
        {
            throw new InvalidOperationException("The template with Id " + templateId +
                                                " does not exist, the page cannot render.");
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("GetTemplateModel: Got template id={TemplateId} key={TemplateKey} alias={TemplateAlias}", template.Id, template.Key, template.Alias);
        }

        return template;
    }

    /// <summary>
    ///     Follows external redirection through <c>umbracoRedirect</c> document property.
    /// </summary>
    /// <remarks>As per legacy, if the redirect does not work, we just ignore it.</remarks>
    private void FollowExternalRedirect(IPublishedRequestBuilder request)
    {
        if (request.PublishedContent == null)
        {
            return;
        }

        // don't try to find a redirect if the property doesn't exist
        if (request.PublishedContent.HasProperty(Constants.Conventions.Content.Redirect) == false)
        {
            return;
        }

        var redirectId = request.PublishedContent.Value(_publishedValueFallback, Constants.Conventions.Content.Redirect, defaultValue: -1);
        var redirectUrl = Constants.Routing.Unroutable;
        if (redirectId > 0)
        {
            redirectUrl = _publishedUrlProvider.GetUrl(redirectId);
        }
        else
        {
            // might be a UDI instead of an int Id
            GuidUdi? redirectUdi =
                request.PublishedContent.Value<GuidUdi>(
                    _publishedValueFallback,
                    Constants.Conventions.Content.Redirect);
            if (redirectUdi is not null)
            {
                redirectUrl = _publishedUrlProvider.GetUrl(redirectUdi.Guid);
            }
        }

        if (redirectUrl != Constants.Routing.Unroutable)
        {
            request.SetRedirect(redirectUrl);
        }
    }
}
