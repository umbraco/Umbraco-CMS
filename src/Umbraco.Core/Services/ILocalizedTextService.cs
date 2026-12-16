using System.Globalization;

namespace Umbraco.Cms.Core.Services;

// TODO: This needs to be merged into one interface in v9, but better yet
// the Localize method should just the based on area + alias and we should remove
// the one with the 'key' (the concatenated area/alias) to ensure that we never use that again.

/// <summary>
///     The entry point to localize any key in the text storage source for a given culture.
/// </summary>
/// <remarks>
///     This interface is kept as simple as possible so that it can be replaced easily. All other localization methods
///     are extension methods that call into it.
/// </remarks>
public interface ILocalizedTextService
{
    /// <summary>
    ///     Localizes the text for an area and alias in the given culture, replacing any tokens.
    /// </summary>
    /// <param name="area">The area of the text, or <c>null</c> for a text without an area.</param>
    /// <param name="alias">The alias of the text within the area.</param>
    /// <param name="culture">The culture to localize the text for.</param>
    /// <param name="tokens">The values to replace the <c>%0%</c>, <c>%1%</c>, etc. tokens in the text with, or <c>null</c>.</param>
    /// <returns>The localized text.</returns>
    string Localize(string? area, string? alias, CultureInfo? culture, IDictionary<string, string?>? tokens = null);

    /// <summary>
    ///     Gets all stored texts for the given culture, grouped by area.
    /// </summary>
    /// <param name="culture">The culture to get the texts for.</param>
    /// <returns>The texts, keyed by area and then by alias.</returns>
    IDictionary<string, IDictionary<string, string>> GetAllStoredValuesByAreaAndAlias(CultureInfo culture);

    /// <summary>
    ///     Gets all stored texts for the given culture.
    /// </summary>
    /// <param name="culture">The culture to get the texts for.</param>
    /// <returns>The texts, keyed by <c>area/alias</c>.</returns>
    IDictionary<string, string> GetAllStoredValues(CultureInfo culture);

    /// <summary>
    ///     Gets the cultures that texts are stored for.
    /// </summary>
    /// <returns>The supported cultures.</returns>
    IEnumerable<CultureInfo> GetSupportedCultures();

    /// <summary>
    ///     Resolves a two-letter culture to the full culture its texts are stored under, for example <c>fr</c> to
    ///     <c>fr-FR</c>.
    /// </summary>
    /// <param name="currentCulture">The culture to resolve.</param>
    /// <returns>
    ///     The full culture, or <paramref name="currentCulture"/> when it isn't a two-letter culture or can't be resolved.
    /// </returns>
    /// <remarks>
    ///     Language files are named with two letters but hold the texts of a full culture, and user languages can also
    ///     be stored with two letters.
    /// </remarks>
    CultureInfo ConvertToSupportedCultureWithRegionCode(CultureInfo currentCulture);
}
