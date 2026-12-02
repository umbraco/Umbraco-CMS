namespace Umbraco.Cms.Core.Models.Entities;

public abstract class PublishableContentEntitySlim : ContentEntitySlim
{
    private IEnumerable<string>? _editedCultures;
    private IEnumerable<string>? _publishedCultures;

    /// <inheritdoc />
    public IEnumerable<string> PublishedCultures
    {
        get => _publishedCultures ?? Enumerable.Empty<string>();
        set => _publishedCultures = value;
    }

    /// <inheritdoc />
    public IEnumerable<string> EditedCultures
    {
        get => _editedCultures ?? Enumerable.Empty<string>();
        set => _editedCultures = value;
    }

    /// <inheritdoc />
    public bool Published { get; set; }

    /// <inheritdoc />
    public bool Edited { get; set; }
}
