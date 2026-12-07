using System.Collections.Frozen;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Extensions;

/// <summary>
///     Provides extension methods for <see cref="IDictionaryItem" />.
/// </summary>
public static class DictionaryItemExtensions
{
    /// <summary>
    ///     Returns the translation value for the language ISO code, if no translation is found it returns an empty string
    /// </summary>
    /// <param name="d"></param>
    /// <param name="isoCode"></param>
    /// <returns></returns>
    public static string GetTranslatedValue(this IDictionaryItem d, string isoCode)
    {
        IDictionaryTranslation? trans = d.Translations.FirstOrDefault(x => x.LanguageIsoCode == isoCode);
        return trans == null ? string.Empty : trans.Value;
    }

    /// <summary>
    ///     Gets the translations of dictionary items for a language, by dictionary item key.
    /// </summary>
    /// <param name="items">The dictionary items.</param>
    /// <param name="isoCode">The ISO code of the language.</param>
    /// <returns>
    ///     The translations by case-insensitive dictionary item key. Dictionary items without a translation for the
    ///     language are not included, and when keys differ only by case the first dictionary item wins.
    /// </returns>
    public static IReadOnlyDictionary<string, string> ToTranslations(this IEnumerable<IDictionaryItem> items, string isoCode)
    {
        var translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (IDictionaryItem item in items)
        {
            IDictionaryTranslation? translation = item.Translations.FirstOrDefault(x => x.LanguageIsoCode == isoCode);
            if (translation is not null)
            {
                translations.TryAdd(item.ItemKey, translation.Value);
            }
        }

        return translations.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Adds or updates a translation for a dictionary item and language
    /// </summary>
    /// <param name="item"></param>
    /// <param name="language"></param>
    /// <param name="value"></param>
    public static void AddOrUpdateDictionaryValue(this IDictionaryItem item, ILanguage language, string value)
    {
        IDictionaryTranslation? existing = item.Translations?.FirstOrDefault(x => x.LanguageIsoCode.Equals(language.IsoCode));
        if (existing != null)
        {
            existing.Value = value;
        }
        else
        {
            if (item.Translations is not null)
            {
                item.Translations = new List<IDictionaryTranslation>(item.Translations)
                {
                    new DictionaryTranslation(language, value),
                };
            }
            else
            {
                item.Translations = new List<IDictionaryTranslation> { new DictionaryTranslation(language, value) };
            }
        }
    }
}
