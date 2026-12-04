// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Globalization;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Extensions;

/// <summary>
///     Extension methods for ILocalizedTextService
/// </summary>
public static class LocalizedTextServiceExtensions
{
    /// <summary>
    ///     Localizes a key using an enum value and the current thread culture.
    /// </summary>
    /// <typeparam name="T">The enum type.</typeparam>
    /// <param name="manager">The localized text service.</param>
    /// <param name="area">The area/category of the localization key.</param>
    /// <param name="key">The enum value representing the localization key.</param>
    /// <returns>The localized string.</returns>
    public static string Localize<T>(this ILocalizedTextService manager, string area, T key)
        where T : Enum =>
        manager.Localize(area, key.ToString(), Thread.CurrentThread.CurrentUICulture);

    /// <summary>
    ///     Localizes a key using the current thread culture.
    /// </summary>
    /// <param name="manager">The localized text service.</param>
    /// <param name="area">The area/category of the localization key.</param>
    /// <param name="alias">The alias/key to localize.</param>
    /// <returns>The localized string.</returns>
    public static string Localize(this ILocalizedTextService manager, string? area, string? alias)
        => manager.Localize(area, alias, Thread.CurrentThread.CurrentUICulture);

    /// <summary>
    ///     Localize using the current thread culture
    /// </summary>
    /// <param name="manager"></param>
    /// <param name="area"></param>
    /// <param name="alias"></param>
    /// <param name="tokens"></param>
    /// <returns></returns>
    public static string Localize(this ILocalizedTextService manager, string? area, string alias, string?[]? tokens)
        => manager.Localize(area, alias, Thread.CurrentThread.CurrentUICulture, ConvertToDictionaryVars(tokens));

    /// <summary>
    ///     Localize a key without any variables
    /// </summary>
    /// <param name="manager"></param>
    /// <param name="area"></param>
    /// <param name="alias"></param>
    /// <param name="culture"></param>
    /// <param name="tokens"></param>
    /// <returns></returns>
    public static string Localize(this ILocalizedTextService manager, string area, string alias, CultureInfo culture, string?[] tokens)
        => manager.Localize(area, alias, culture, ConvertToDictionaryVars(tokens));

    /// <summary>
    ///     Translates text using the Umbraco dictionary, falling back to localized text service.
    /// </summary>
    /// <param name="manager">The localized text service.</param>
    /// <param name="cultureDictionary">The culture dictionary.</param>
    /// <param name="text">The text to translate. If it starts with '#', it will be looked up in the dictionary.</param>
    /// <returns>
    ///     The translated text, or the original text (including any leading '#') if no translation is found, so
    ///     that a consumer with its own localization source can still resolve the key.
    /// </returns>
    public static string? UmbracoDictionaryTranslate(
        this ILocalizedTextService manager,
        ICultureDictionary cultureDictionary,
        string? text)
    {
        if (text == null)
        {
            return null;
        }

        if (text.StartsWith('#') == false)
        {
            return text;
        }

        var key = text.Substring(1);
        var value = cultureDictionary[key];
        if (value.IsNullOrWhiteSpace() == false)
        {
            return value;
        }

        if (!key.Contains('_'))
        {
            return text;
        }

        var areaAndKey = key.Split('_');

        if (areaAndKey.Length < 2)
        {
            return text;
        }

        value = manager.Localize(areaAndKey[0], areaAndKey[1]);
        return value.StartsWith('[') ? text : value;
    }

    /// <summary>
    ///     Convert an array of strings to a dictionary of indices -> values
    /// </summary>
    /// <param name="variables"></param>
    /// <returns></returns>
    internal static IDictionary<string, string?>? ConvertToDictionaryVars(string?[]? variables)
    {
        if (variables == null)
        {
            return null;
        }

        if (variables.Any() == false)
        {
            return null;
        }

        return variables.Select((s, i) => new { index = i.ToString(CultureInfo.InvariantCulture), value = s })
            .ToDictionary(keyvals => keyvals.index, keyvals => keyvals.value);
    }
}
