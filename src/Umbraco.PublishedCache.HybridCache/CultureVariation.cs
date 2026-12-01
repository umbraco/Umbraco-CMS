using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Infrastructure.HybridCache;

/// <summary>
///     Represents the culture variation information on a content item
/// </summary>
[DataContract] // NOTE: Use DataContract annotations here to control how MessagePack serializes/deserializes the data to use INT keys
public class CultureVariation
{
    /// <summary>
    /// Gets or sets the name of the content item in the culture.
    /// </summary>
    [DataMember(Order = 0)]
    [JsonPropertyName("nm")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the URL segment of the content item in the culture.
    /// </summary>
    [DataMember(Order = 1)]
    [JsonPropertyName("us")]
    public string? UrlSegment { get; set; }

    /// <summary>
    /// Gets or sets the date the culture was last updated.
    /// </summary>
    [DataMember(Order = 2)]
    [JsonPropertyName("dt")]
    [JsonConverter(typeof(JsonUniversalDateTimeConverter))]
    public DateTime Date { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the culture has changes that are not published.
    /// </summary>
    /// <remarks>
    /// Only set on the culture variations of a draft version.
    /// </remarks>
    [DataMember(Order = 3)]
    [JsonPropertyName("isd")]
    public bool IsDraft { get; set; }
}
