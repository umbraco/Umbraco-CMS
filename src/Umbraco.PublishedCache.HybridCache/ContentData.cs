using System.ComponentModel;

namespace Umbraco.Cms.Infrastructure.HybridCache;

/// <summary>
/// Represents everything that is specific to an edited or published content version
/// </summary>
// This is for cache performance reasons, see https://learn.microsoft.com/en-us/aspnet/core/performance/caching/hybrid?view=aspnetcore-9.0#reuse-objects
[ImmutableObject(true)]
public sealed class ContentData
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContentData"/> class.
    /// </summary>
    /// <param name="name">The name of the content version.</param>
    /// <param name="urlSegment">The URL segment of the content version, for content that does not vary by culture.</param>
    /// <param name="versionId">The identifier of the content version.</param>
    /// <param name="versionDate">The date of the content version.</param>
    /// <param name="writerId">The identifier of the user recorded as the writer of the content version.</param>
    /// <param name="templateId">The identifier of the template assigned to the content version, if any.</param>
    /// <param name="published">A value indicating whether this is the published content version.</param>
    /// <param name="properties">The property values, keyed by property alias.</param>
    /// <param name="cultureInfos">The culture variations, keyed by culture code, for content that varies by culture.</param>
    /// <remarks>
    /// Property aliases and culture codes are matched regardless of case. Dictionaries that do not use
    /// <see cref="StringComparer.OrdinalIgnoreCase"/> are copied into ones that do.
    /// </remarks>
    public ContentData(string? name, string? urlSegment, int versionId, DateTime versionDate, int writerId, int? templateId, bool published, Dictionary<string, PropertyData[]>? properties, IReadOnlyDictionary<string, CultureVariation>? cultureInfos)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        UrlSegment = urlSegment;
        VersionId = versionId;
        VersionDate = versionDate;
        WriterId = writerId;
        TemplateId = templateId;
        Published = published;
        Properties = EnsureCaseInsensitiveKeys(properties ?? throw new ArgumentNullException(nameof(properties)));
        CultureInfos = cultureInfos is null ? null : EnsureCaseInsensitiveKeys(cultureInfos);
    }

    /// <summary>
    /// Gets the name of the content version.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the URL segment of the content version, for content that does not vary by culture.
    /// </summary>
    public string? UrlSegment { get; }

    /// <summary>
    /// Gets the identifier of the content version.
    /// </summary>
    public int VersionId { get; }

    /// <summary>
    /// Gets the date of the content version.
    /// </summary>
    public DateTime VersionDate { get; }

    /// <summary>
    /// Gets the identifier of the user recorded as the writer of the content version.
    /// </summary>
    public int WriterId { get; }

    /// <summary>
    /// Gets the identifier of the template assigned to the content version, if any.
    /// </summary>
    public int? TemplateId { get; }

    /// <summary>
    /// Gets a value indicating whether this is the published content version.
    /// </summary>
    public bool Published { get; }

    /// <summary>
    /// Gets the property values, keyed by property alias, matched regardless of case.
    /// </summary>
    public Dictionary<string, PropertyData[]> Properties { get; }

    /// <summary>
    /// Gets the culture variations, keyed by culture code and matched regardless of case, or <c>null</c> for content
    /// that does not vary by culture.
    /// </summary>
    public IReadOnlyDictionary<string, CultureVariation>? CultureInfos { get; }

    // Dictionaries read from the database cache already ignore case, but other callers, such as the HybridCache
    // serializer reading a node back from the distributed cache, pass dictionaries with the default comparer.
    private static Dictionary<string, TValue> EnsureCaseInsensitiveKeys<TValue>(IReadOnlyDictionary<string, TValue> dictionary)
        => dictionary is Dictionary<string, TValue> source && source.Comparer == StringComparer.OrdinalIgnoreCase
            ? source
            : new Dictionary<string, TValue>(dictionary, StringComparer.OrdinalIgnoreCase);
}
