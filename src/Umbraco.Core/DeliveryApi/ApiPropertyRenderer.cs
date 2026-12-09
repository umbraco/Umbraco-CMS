using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.DeliveryApi;

/// <summary>
///     Default implementation of <see cref="IApiPropertyRenderer"/> that renders property values for the Delivery API.
/// </summary>
public class ApiPropertyRenderer : IApiPropertyRenderer
{
    private readonly IPublishedValueFallback _publishedValueFallback;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ApiPropertyRenderer"/> class.
    /// </summary>
    /// <param name="publishedValueFallback">The published value fallback service.</param>
    public ApiPropertyRenderer(IPublishedValueFallback publishedValueFallback)
        => _publishedValueFallback = publishedValueFallback;

    /// <inheritdoc />
    public object? GetPropertyValue(IPublishedProperty property, bool expanding)
    {
        if (property.HasValue())
        {
            return property.GetDeliveryApiValue(expanding);
        }

        // The active segment can differ per content item, which only the property resolves correctly. Falling back to
        // the default segment here also keeps the value in the Delivery API format.
        if (property.PropertyType.VariesBySegment() && property.HasValue(segment: string.Empty))
        {
            return property.GetDeliveryApiValue(expanding, segment: string.Empty);
        }

        return _publishedValueFallback.TryGetValue(property, null, null, Fallback.To(Fallback.None), null, out var fallbackValue)
            ? fallbackValue
            : null;
    }
}
