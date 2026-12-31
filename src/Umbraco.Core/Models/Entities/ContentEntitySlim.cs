namespace Umbraco.Cms.Core.Models.Entities;

/// <summary>
///     Implements <see cref="IContentEntitySlim" />.
/// </summary>
public class ContentEntitySlim : EntitySlim, IContentEntitySlim
{
    private static readonly IReadOnlyDictionary<string, string> EmptyCultureNames = new Dictionary<string, string>();

    private IReadOnlyDictionary<string, string>? _cultureNames;

    /// <inheritdoc />
    public string ContentTypeAlias { get; set; } = string.Empty;

    /// <inheritdoc />
    public Guid ContentTypeKey { get; set; }

    /// <inheritdoc />
    public Guid? ListViewKey { get; set; }

    /// <inheritdoc />
    public string? ContentTypeIcon { get; set; }

    /// <inheritdoc />
    public string? ContentTypeThumbnail { get; set; }

    /// <inheritdoc />
    public ContentVariation Variations { get; set; }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> CultureNames
    {
        get => _cultureNames ?? EmptyCultureNames;
        set => _cultureNames = value;
    }
}
