namespace Umbraco.Cms.Core.Models.Entities;

public interface IPublishableContentEntitySlim : IContentEntitySlim
{
    /// <summary>
    ///     Gets the variant name for each culture
    /// </summary>
    IReadOnlyDictionary<string, string> CultureNames { get; }

    /// <summary>
    ///     Gets the published cultures.
    /// </summary>
    IEnumerable<string> PublishedCultures { get; }

    /// <summary>
    ///     Gets the edited cultures.
    /// </summary>
    IEnumerable<string> EditedCultures { get; }

    /// <summary>
    ///     Gets the content variation of the content type.
    /// </summary>
    ContentVariation Variations { get; }

    /// <summary>
    ///     Gets a value indicating whether the content is published.
    /// </summary>
    bool Published { get; }

    /// <summary>
    ///     Gets a value indicating whether the content has been edited.
    /// </summary>
    bool Edited { get; }

    /// <summary>
    ///     Gets a value indicating whether an invariant property has been edited.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Distinct from <see cref="Edited" />: this reflects only invariant property values, never
    ///         a specific culture's own values.
    ///     </para>
    ///     <para>
    ///         Only populated for content that varies by culture. For content that does not, <see cref="Edited" />
    ///         is the authoritative signal.
    ///     </para>
    /// </remarks>
    bool InvariantEdited { get; }
}
