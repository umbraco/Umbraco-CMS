using System.Collections.Concurrent;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Collections;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.HybridCache;

internal sealed class PublishedProperty : PublishedPropertyBase
{
    private readonly IPublishedElement _element;
    private readonly bool _isPreviewing;
    private readonly IVariationContextAccessor _variationContextAccessor;
    private readonly IPropertyRenderingContextAccessor _propertyRenderingContextAccessor;
    private readonly IElementsCache _elementsCache;
    private readonly bool _isMember;
    private readonly int? _owningContentId;
    private string? _valuesCacheKey;

    // the invariant-neutral source and inter values
    private readonly object? _sourceValue;
    private readonly ContentVariation _variations;
    private readonly ContentVariation _sourceVariations;

    private readonly string _propertyTypeAlias;

    // the variant and non-variant object values
    private bool _interInitialized;
    private object? _interValue;
    private CacheValues? _cacheValues;

    // the variant source and inter values
    private readonly Lock _locko = new();
    private ConcurrentDictionary<CompositeStringStringKey, SourceInterValue>? _sourceValues;

    private static readonly IReadOnlyList<string> _noSegments = Array.AsReadOnly(Array.Empty<string>());

    private Dictionary<string, IReadOnlyList<string>>? _sourceSegmentsByCulture;

    // initializes a published content property with a value
    public PublishedProperty(
        IPublishedPropertyType propertyType,
        IPublishedElement element,
        IVariationContextAccessor variationContextAccessor,
        IPropertyRenderingContextAccessor propertyRenderingContextAccessor,
        bool preview,
        PropertyData[]? sourceValues,
        IElementsCache elementsElementsCache,
        PropertyCacheLevel referenceCacheLevel = PropertyCacheLevel.Element)
        : base(propertyType, referenceCacheLevel)
    {
        if (sourceValues != null)
        {
            foreach (PropertyData sourceValue in sourceValues)
            {
                if (sourceValue.Culture == string.Empty && sourceValue.Segment == string.Empty)
                {
                    _sourceValue = sourceValue.Value;
                }
                else
                {
                    EnsureSourceValuesInitialized();

                    _sourceValues![new CompositeStringStringKey(sourceValue.Culture, sourceValue.Segment)]
                        = new SourceInterValue
                        {
                            Culture = sourceValue.Culture,
                            Segment = sourceValue.Segment,
                            SourceValue = sourceValue.Value,
                        };
                }
            }
        }

        _element = element;
        _variationContextAccessor = variationContextAccessor;
        _propertyRenderingContextAccessor = propertyRenderingContextAccessor;
        _isPreviewing = preview;
        _isMember = element.ContentType.ItemType == PublishedItemType.Member;
        _elementsCache = elementsElementsCache;
        _owningContentId = element.OwningContentId;

        // this variable is used for contextualizing the variation level when calculating property values.
        // it must be set to the union of variance (the combination of content type and property type variance).
        _variations = propertyType.Variations | element.ContentType.Variations;
        _sourceVariations = propertyType.Variations;

        _propertyTypeAlias = propertyType.Alias;
    }

    // used to cache the CacheValues of this property
    internal string ValuesCacheKey => _valuesCacheKey ??= PropertyCacheValues(_element.Key, Alias, _isPreviewing);

    private static string PropertyCacheValues(Guid contentUid, string typeAlias, bool previewing)
    {
        if (previewing)
        {
            return CacheKeys.PreviewPropertyCacheKeyPrefix + contentUid + ":" + typeAlias + "]";
        }

        return CacheKeys.PropertyCacheKeyPrefix + contentUid + ":" + typeAlias + "]";
    }

    // determines whether a property has value
    public override bool HasValue(string? culture = null, string? segment = null)
    {
        _variationContextAccessor.ContextualizeVariation(_variations, ContentIdForContextualization, PropertyType.Alias, ref culture, ref segment, SegmentsForCultureFactory(_variations, segment));

        var value = GetSourceValue(culture, segment);
        var isValue = PropertyType.IsValue(value, PropertyValueLevel.Source);
        if (isValue.HasValue)
        {
            return isValue.Value;
        }

        value = GetInterValue(culture, segment);
        isValue = PropertyType.IsValue(value, PropertyValueLevel.Inter);
        if (isValue.HasValue)
        {
            return isValue.Value;
        }

        value = GetValue(culture, segment);
        isValue = PropertyType.IsValue(value, PropertyValueLevel.Object);

        return isValue ?? false;
    }

    public override object? GetSourceValue(string? culture = null, string? segment = null)
    {
        _variationContextAccessor.ContextualizeVariation(_sourceVariations, ContentIdForContextualization, PropertyType.Alias, ref culture, ref segment, SegmentsForCultureFactory(_sourceVariations, segment));

        // source values are tightly bound to the property/schema culture and segment configurations, so we need to
        // sanitize the contextualized culture/segment states before using them to access the source values.
        culture = _sourceVariations.VariesByCulture() ? culture : string.Empty;
        segment = _sourceVariations.VariesBySegment() ? segment : string.Empty;

        if (culture == string.Empty && segment == string.Empty)
        {
            return _sourceValue;
        }

        if (_sourceValues == null)
        {
            return null;
        }

        return _sourceValues.TryGetValue(
            new CompositeStringStringKey(culture, segment),
            out SourceInterValue? sourceValue)
            ? sourceValue.SourceValue
            : null;
    }

    private object? GetInterValue(string? culture, string? segment)
    {
        if (culture is "" && segment is "")
        {
            if (_interInitialized)
            {
                return _interValue;
            }

            _interValue = PropertyType.ConvertSourceToInter(_element, _sourceValue, _isPreviewing);
            _interInitialized = true;
            return _interValue;
        }

        return PropertyType.ConvertSourceToInter(_element, GetSourceValue(culture, segment), _isPreviewing);
    }

    public override object? GetValue(string? culture = null, string? segment = null)
    {
        _variationContextAccessor.ContextualizeVariation(_variations, ContentIdForContextualization, PropertyType.Alias, ref culture, ref segment, SegmentsForCultureFactory(_variations, segment));

        // Include the fallback policy in the cache key so that different fallback strategies
        // produce separate cached values (e.g., block editors filter differently with Fallback.ToLanguage).
        Fallback fallback = _propertyRenderingContextAccessor.PropertyRenderingContext?.Fallback ?? default;

        CacheValue cacheValues = GetCacheValues(PropertyType.CacheLevel).For(culture, segment, ContextCulture, fallback);

        // initial reference cache level always is .Content
        const PropertyCacheLevel initialCacheLevel = PropertyCacheLevel.Element;

        if (cacheValues.ObjectInitialized)
        {
            return cacheValues.ObjectValue;
        }

        cacheValues.ObjectValue = PropertyType.ConvertInterToObject(_element, initialCacheLevel, GetInterValue(culture, segment), _isPreviewing);
        cacheValues.ObjectInitialized = true;

        return cacheValues.ObjectValue;
    }

    // Converters can depend on the context culture independently of the culture used to read the property.
    private string? ContextCulture => _variationContextAccessor.VariationContext?.Culture;

    private CacheValues GetCacheValues(PropertyCacheLevel cacheLevel)
    {
        CacheValues cacheValues;
        IAppCache? cache;
        switch (cacheLevel)
        {
            case PropertyCacheLevel.None:
            case PropertyCacheLevel.Snapshot: // Snapshot is obsolete, so for now treat as None
                // never cache anything
                cacheValues = new CacheValues();
                break;
            case PropertyCacheLevel.Element:
                // cache within the property object itself, ie within the content object
                cacheValues = _cacheValues ??= new CacheValues();
                break;
            case PropertyCacheLevel.Elements when _isPreviewing:
                // a preview value depends on who is previewing (unpublished content they may not access
                // resolves to its published version), so it can't be shared with other requests through
                // the elements cache; cache within the property object itself instead
                cacheValues = _cacheValues ??= new CacheValues();
                break;
            case PropertyCacheLevel.Elements:
                // cache within the elements cache
                // for members, never cache - never pollute elements cache
                cache = _isMember == false ? _elementsCache : null;
                cacheValues = GetCacheValues(cache);
                break;
            default:
                throw new InvalidOperationException("Invalid cache level.");
        }

        return cacheValues;
    }

    private CacheValues GetCacheValues(IAppCache? cache)
    {
        // no cache, don't cache
        if (cache == null)
        {
            return new CacheValues();
        }

        return (CacheValues)cache.Get(ValuesCacheKey, () => new CacheValues())!;
    }

    public override object? GetDeliveryApiValue(bool expanding, string? culture = null, string? segment = null)
    {
        _variationContextAccessor.ContextualizeVariation(_variations, ContentIdForContextualization, PropertyType.Alias, ref culture, ref segment, SegmentsForCultureFactory(_variations, segment));

        // A Delivery API value is rendered for the request's culture and segment even when neither the property nor its
        // item varies by them, for example when it holds the names and URLs of picked items or the media in rich text, so
        // a value cached across requests is kept per requested culture (the context culture) and segment.
        VariationContext? requestVariation = _variationContextAccessor.VariationContext;
        object? value;
        CacheValue cacheValues = GetCacheValues(expanding ? PropertyType.DeliveryApiCacheLevelForExpansion : PropertyType.DeliveryApiCacheLevel)
            .For(culture, string.IsNullOrEmpty(segment) ? requestVariation?.Segment : segment, ContextCulture);

        // initial reference cache level always is .Content
        const PropertyCacheLevel initialCacheLevel = PropertyCacheLevel.Element;

        object? GetDeliveryApiObject() => PropertyType.ConvertInterToDeliveryApiObject(_element, initialCacheLevel, GetInterValue(culture, segment), _isPreviewing, expanding);
        value = expanding
            ? GetDeliveryApiExpandedObject(cacheValues, GetDeliveryApiObject)
            : GetDeliveryApiDefaultObject(cacheValues, GetDeliveryApiObject);

        return value;
    }

    private static object? GetDeliveryApiDefaultObject(CacheValue cacheValues, Func<object?> getValue)
    {
        if (cacheValues.DeliveryApiDefaultObjectInitialized == false)
        {
            cacheValues.DeliveryApiDefaultObjectValue = getValue();
            cacheValues.DeliveryApiDefaultObjectInitialized = true;
        }

        return cacheValues.DeliveryApiDefaultObjectValue;
    }

    private static object? GetDeliveryApiExpandedObject(CacheValue cacheValues, Func<object?> getValue)
    {
        if (cacheValues.DeliveryApiExpandedObjectInitialized == false)
        {
            cacheValues.DeliveryApiExpandedObjectValue = getValue();
            cacheValues.DeliveryApiExpandedObjectInitialized = true;
        }

        return cacheValues.DeliveryApiExpandedObjectValue;
    }

    private sealed class SourceInterValue
    {
        private string? _culture;
        private string? _segment;

        public string? Culture
        {
            get => _culture;
            internal set => _culture = value?.ToLowerInvariant();
        }

        public string? Segment
        {
            get => _segment;
            internal set => _segment = value?.ToLowerInvariant();
        }

        public object? SourceValue { get; set; }
    }

    private sealed class CacheValues : CacheValue
    {
        private readonly Lock _locko = new();
        private string? _invariantContextCulture;
        private ConcurrentDictionary<CacheValueKey, CacheValue>? _values;

        public CacheValue For(string? culture, string? segment, string? contextCulture, Fallback fallback = default)
        {
            // As noted on IPropertyValue, null value means invariant
            // But as we need an actual string value to build a cache key
            // We need to convert null to empty
            culture ??= string.Empty;
            segment ??= string.Empty;
            contextCulture ??= string.Empty;

            // CacheValues is itself a CacheValue, so it can hold one value without the dictionary. Invariant reads
            // use it for the first context culture, so a property only ever read under one context culture never
            // allocates the dictionary.
            bool isInvariantRead = culture.Length == 0 && segment.Length == 0 && fallback.HasPolicies is false;
            if (isInvariantRead && TryUseInvariantValue(contextCulture))
            {
                return this;
            }

            return GetOrAddValue(new CacheValueKey(culture, segment, contextCulture, ToFallbackKey(fallback)));
        }

        private CacheValue GetOrAddValue(CacheValueKey key)
        {
            if (_values == null)
            {
                lock (_locko)
                {
                    _values ??= InitializeConcurrentDictionary<CacheValueKey, CacheValue>();
                }
            }

            return _values.GetOrAdd(key, static _ => new CacheValue());
        }

        private bool TryUseInvariantValue(string contextCulture)
        {
            // Reserve the inline value for the first context culture so it can skip the dictionary.
            string firstCulture = _invariantContextCulture
                ?? Interlocked.CompareExchange(ref _invariantContextCulture, contextCulture, null)
                ?? contextCulture;
            return StringComparer.OrdinalIgnoreCase.Equals(firstCulture, contextCulture);
        }

        private static string ToFallbackKey(Fallback fallback)
        {
            // Only language-related policies affect converter output.
            // Build a compact, deterministic string for cache differentiation.
            var hasLanguage = false;
            var hasDefaultLanguage = false;

            foreach (var policy in fallback)
            {
                switch (policy)
                {
                    case Fallback.Language:
                        hasLanguage = true;
                        break;
                    case Fallback.DefaultLanguage:
                        hasDefaultLanguage = true;
                        break;
                }
            }

            return (hasLanguage, hasDefaultLanguage) switch
            {
                (true, true) => "l+dl",
                (true, false) => "l",
                (false, true) => "dl",
                _ => string.Empty,
            };
        }
    }

    private readonly record struct CacheValueKey(string Culture, string Segment, string ContextCulture, string Fallback)
    {
        public bool Equals(CacheValueKey other)
            => StringComparer.OrdinalIgnoreCase.Equals(Culture, other.Culture)
               && StringComparer.OrdinalIgnoreCase.Equals(Segment, other.Segment)
               && StringComparer.OrdinalIgnoreCase.Equals(ContextCulture, other.ContextCulture)
               && Fallback == other.Fallback;

        public override int GetHashCode()
            => HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(Culture),
                StringComparer.OrdinalIgnoreCase.GetHashCode(Segment),
                StringComparer.OrdinalIgnoreCase.GetHashCode(ContextCulture),
                Fallback);
    }

    private class CacheValue
    {
        public bool ObjectInitialized { get; set; }

        public object? ObjectValue { get; set; }

        public bool DeliveryApiDefaultObjectInitialized { get; set; }

        public object? DeliveryApiDefaultObjectValue { get; set; }

        public bool DeliveryApiExpandedObjectInitialized { get; set; }

        public object? DeliveryApiExpandedObjectValue { get; set; }
    }

    private static ConcurrentDictionary<TKey, TValue> InitializeConcurrentDictionary<TKey, TValue>()
        where TKey : notnull
        => new(-1, 5);

    private void EnsureSourceValuesInitialized()
    {
        if (_sourceValues is not null)
        {
            return;
        }

        lock (_locko)
        {
            _sourceValues ??= InitializeConcurrentDictionary<CompositeStringStringKey, SourceInterValue>();
        }
    }

    private int ContentIdForContextualization => _owningContentId ?? _element.Id;

    private Func<string?, IEnumerable<string>?>? SegmentsForCultureFactory(ContentVariation variations, string? segment)
        => segment is null && variations.VariesBySegment() ? SourceSegmentsForCulture : null;

    private IEnumerable<string>? SourceSegmentsForCulture(string? culture)
    {
        if (_sourceValues is null)
        {
            return _noSegments;
        }

        // Computed lazily on this hot path (property rendering) to avoid adding memory to every published property,
        // even when segments are not in play. Source values are only populated by the constructor, so the result
        // never goes stale.
        if (_sourceSegmentsByCulture is null)
        {
            var segmentsByCulture = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (SourceInterValue sourceValue in _sourceValues.Values)
            {
                var valueCulture = sourceValue.Culture ?? string.Empty;
                if (segmentsByCulture.TryGetValue(valueCulture, out List<string>? segments) is false)
                {
                    segments = new List<string>();
                    segmentsByCulture[valueCulture] = segments;
                }

                if (sourceValue.Segment.IsNullOrWhiteSpace() is false)
                {
                    segments.Add(sourceValue.Segment);
                }
            }

            // Read-only, as the segments are shared across requests and handed out to variation contexts.
            var sourceSegmentsByCulture = new Dictionary<string, IReadOnlyList<string>>(segmentsByCulture.Count, StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, List<string>> segmentsForCulture in segmentsByCulture)
            {
                sourceSegmentsByCulture[segmentsForCulture.Key] = Array.AsReadOnly(segmentsForCulture.Value.ToArray());
            }

            _sourceSegmentsByCulture = sourceSegmentsByCulture;
        }

        return _sourceSegmentsByCulture.TryGetValue(_sourceVariations.VariesByCulture() ? culture ?? string.Empty : string.Empty, out var sourceSegmentsForCulture)
            ? sourceSegmentsForCulture
            : _noSegments;
    }
}
