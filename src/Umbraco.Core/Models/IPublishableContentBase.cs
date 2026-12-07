namespace Umbraco.Cms.Core.Models;

public interface IPublishableContentBase : IContentBase
{
    /// <summary>
    ///     Gets a value indicating whether the content is published.
    /// </summary>
    /// <remarks>The <see cref="PublishedVersionId" /> property tells you which version of the content is currently published.</remarks>
    bool Published { get; set; }

    PublishedState PublishedState { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the content has been edited.
    /// </summary>
    /// <remarks>
    ///     Will return `true` once unpublished edits have been made after the version with
    ///     <see cref="PublishedVersionId" /> has been published.
    /// </remarks>
    bool Edited { get; set; }

    /// <summary>
    ///     Gets a value indicating whether an invariant property has been edited.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Distinct from <see cref="Edited" />: this reflects only invariant property values, never
    ///         a specific culture's own values. Set directly by persistence, mirroring <see cref="Edited" />.
    ///     </para>
    ///     <para>
    ///         Only tracked for content that varies by culture. For content that does not vary by culture this
    ///         is not maintained once the content is published, and <see cref="Edited" /> is the authoritative
    ///         signal; <see cref="IsCultureEdited" /> applies that rule for the invariant case.
    ///     </para>
    /// </remarks>
    bool InvariantEdited { get; set; }

    /// <summary>
    ///     Gets the version identifier for the currently published version of the content.
    /// </summary>
    int PublishedVersionId { get; set; }

    /// <summary>
    ///     Gets the name of the published version of the content.
    /// </summary>
    /// <remarks>When editing the content, the name can change, but this will not until the content is published.</remarks>
    string? PublishName { get; set; }

    /// <summary>
    ///     Gets the identifier of the user who published the content.
    /// </summary>
    int? PublisherId { get; set; }

    /// <summary>
    ///     Gets the date and time the content was published.
    /// </summary>
    DateTime? PublishDate { get; set; }

    /// <summary>
    ///     Gets the published culture infos of the content.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Because a dictionary key cannot be <c>null</c> this cannot get the invariant
    ///         name, which must be get via the <see cref="PublishName" /> property.
    ///     </para>
    /// </remarks>
    ContentCultureInfosCollection? PublishCultureInfos { get; set; }

    /// <summary>
    ///     Gets the published cultures.
    /// </summary>
    IEnumerable<string> PublishedCultures { get; }

    /// <summary>
    ///     Gets the edited cultures.
    /// </summary>
    IEnumerable<string>? EditedCultures { get; set; }

    /// <summary>
    ///     Gets a value indicating whether a culture is published.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A culture becomes published whenever values for this culture are published,
    ///         and the content published name for this culture is non-null. It becomes non-published
    ///         whenever values for this culture are unpublished.
    ///     </para>
    ///     <para>
    ///         A culture becomes published as soon as PublishCulture has been invoked,
    ///         even though the document might not have been saved yet (and can have no identity).
    ///     </para>
    ///     <para>Does not support the '*' wildcard (returns false).</para>
    /// </remarks>
    bool IsCulturePublished(string culture);

    /// <summary>
    ///     Gets the date a culture was published.
    /// </summary>
    DateTime? GetPublishDate(string culture);

    /// <summary>
    ///     Gets a value indicated whether a given culture, or the invariant part of the content, is edited.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A culture is edited when it is available, and not published or published but
    ///         with changes.
    ///     </para>
    ///     <para>A culture can be edited even though the document might now have been saved yet (and can have no identity).</para>
    ///     <para>
    ///         When <paramref name="culture" /> is <c>null</c> or the invariant culture wildcard ('*'),
    ///         this asks whether an invariant property is edited instead — see <see cref="InvariantEdited" />. This is
    ///         distinct from any specific culture's own edited state.
    ///     </para>
    /// </remarks>
    bool IsCultureEdited(string? culture);

    /// <summary>
    ///     Gets the name of the published version of the content for a given culture.
    /// </summary>
    /// <remarks>
    ///     <para>When editing the content, the name can change, but this will not until the content is published.</para>
    ///     <para>
    ///         When <paramref name="culture" /> is <c>null</c>, gets the invariant
    ///         language, which is the value of the <see cref="PublishName" /> property.
    ///     </para>
    /// </remarks>
    string? GetPublishName(string? culture);
}
