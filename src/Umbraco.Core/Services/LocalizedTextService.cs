using System.Collections.Concurrent;
using System.Globalization;
using System.Xml.Linq;
using System.Xml.XPath;
using Microsoft.Extensions.Logging;

namespace Umbraco.Cms.Core.Services;

/// <inheritdoc />
/// <remarks>
///     A key missing from a culture's source falls back, in order, to the source for the culture's language
///     (for example <c>fr-CA</c> to <c>fr</c>), then to <c>en-US</c> and its language. A culture without a source of its
///     own resolves to the source for its language, so a regional source only needs to contain the keys that differ.
///     When there is no source for the language itself, the only other source of the same language is used, if there
///     is exactly one. The language step is skipped when the two cultures are written in different scripts, so
///     <c>zh-TW</c> (Traditional) does not fall back to a <c>zh-CN</c> (Simplified) source. A culture with no usable
///     source at all resolves to <c>en-US</c>.
/// </remarks>
public class LocalizedTextService : ILocalizedTextService
{
    private static readonly CultureInfo _defaultFallbackCulture = CultureInfo.GetCultureInfo("en-US");

    private readonly Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>>
        _dictionarySourceLazy;

    private readonly Lazy<LocalizedTextServiceFileSources>? _fileSources;
    private readonly ILogger<LocalizedTextService> _logger;

    private readonly Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>> _noAreaDictionarySourceLazy;

    private readonly ConcurrentDictionary<CultureInfo, CultureInfo> _resolvedCultures = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="LocalizedTextService"/> class with file sources.
    /// </summary>
    /// <param name="fileSources">The lazy-loaded file sources for localized text.</param>
    /// <param name="logger">The logger instance.</param>
    public LocalizedTextService(
        Lazy<LocalizedTextServiceFileSources> fileSources,
        ILogger<LocalizedTextService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _fileSources = fileSources ?? throw new ArgumentNullException(nameof(fileSources));

        _dictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>>(() =>
                MergeFallbackCulturesIntoAreaDictionary(FileSourcesToAreaDictionarySources(fileSources.Value)));
        _noAreaDictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>>(() =>
                MergeFallbackCulturesIntoNoAreaDictionary(FileSourcesToNoAreaDictionarySources(fileSources.Value)));
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LocalizedTextService"/> class with an XML source.
    /// </summary>
    /// <param name="source">A dictionary mapping cultures to lazy-loaded XML documents containing translations.</param>
    /// <param name="logger">The logger instance.</param>
    public LocalizedTextService(
        IDictionary<CultureInfo, Lazy<XDocument>> source,
        ILogger<LocalizedTextService> logger)
    {
        ArgumentNullException.ThrowIfNull(source);

        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _dictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>>(() =>
                MergeFallbackCulturesIntoAreaDictionary(XmlSourcesToAreaDictionary(source)));
        _noAreaDictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>>(() =>
                MergeFallbackCulturesIntoNoAreaDictionary(XmlSourceToNoAreaDictionary(source)));
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LocalizedTextService"/> class with a dictionary source.
    /// </summary>
    /// <param name="source">A dictionary mapping cultures to lazy-loaded area dictionaries containing key/value translations.</param>
    /// <param name="logger">The logger instance.</param>
    public LocalizedTextService(
            IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> source,
            ILogger<LocalizedTextService> logger)
    {
        IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> dictionarySource =
        source ?? throw new ArgumentNullException(nameof(source));
        _dictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>>(() =>
                MergeFallbackCulturesIntoAreaDictionary(dictionarySource));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        var cultureNoAreaDictionary = new Dictionary<CultureInfo, Lazy<IDictionary<string, string>>>();
        foreach (KeyValuePair<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> cultureDictionary in
                 dictionarySource)
        {
            Dictionary<string, IDictionary<string, string>> areaAliaValue =
                GetAreaStoredTranslations(source, cultureDictionary.Key);

            cultureNoAreaDictionary.Add(
                cultureDictionary.Key,
                new Lazy<IDictionary<string, string>>(() => GetAliasValues(areaAliaValue)));
        }

        _noAreaDictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>>(() =>
                MergeFallbackCulturesIntoNoAreaDictionary(cultureNoAreaDictionary));
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> DictionarySource =>
        _dictionarySourceLazy.Value;

    private IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> NoAreaDictionarySource =>
        _noAreaDictionarySourceLazy.Value;

    /// <inheritdoc />
    public string Localize(string? area, string? alias, CultureInfo? culture, IDictionary<string, string?>? tokens = null)
    {
        ArgumentNullException.ThrowIfNull(culture);

        // This is what the legacy ui service did
        if (string.IsNullOrEmpty(alias))
        {
            return string.Empty;
        }

        culture = ResolveSupportedCulture(culture);

        return GetFromDictionarySource(culture, area, alias, tokens);
    }

    /// <inheritdoc />
    public IDictionary<string, string> GetAllStoredValues(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        culture = ResolveSupportedCulture(culture);

        if (DictionarySource.TryGetValue(culture, out Lazy<IDictionary<string, IDictionary<string, string>>>? valueForCulture) == false)
        {
            _logger.LogWarning(
                "The culture specified {Culture} was not found in any configured sources for this service",
                culture);
            return new Dictionary<string, string>(0);
        }

        IDictionary<string, string> result = new Dictionary<string, string>();

        // convert all areas + keys to a single key with a '/'
        foreach (KeyValuePair<string, IDictionary<string, string>> area in valueForCulture.Value)
        {
            foreach (KeyValuePair<string, string> key in area.Value)
            {
                var dictionaryKey = $"{area.Key}/{key.Key}";

                // i don't think it's possible to have duplicates because we're dealing with a dictionary in the first place, but we'll double check here just in case.
                result.TryAdd(dictionaryKey, key.Value);
            }
        }

        return result;
    }

    /// <inheritdoc />
    public IEnumerable<CultureInfo> GetSupportedCultures() => DictionarySource.Keys;

    /// <inheritdoc />
    /// <remarks>
    ///     Language files are named with two letters but hold the texts of a full culture, and user languages can also be
    ///     stored with two letters. Two-letter cultures are only resolved when the service is constructed with
    ///     <see cref="LocalizedTextServiceFileSources"/>; otherwise <paramref name="currentCulture"/> is returned as is.
    /// </remarks>
    public CultureInfo ConvertToSupportedCultureWithRegionCode(CultureInfo currentCulture)
    {
        ArgumentNullException.ThrowIfNull(currentCulture);

        if (_fileSources == null)
        {
            return currentCulture;
        }

        if (currentCulture.Name.Length > 2)
        {
            return currentCulture;
        }

        Attempt<CultureInfo?> attempt =
            _fileSources.Value.TryConvert2LetterCultureTo4Letter(currentCulture.TwoLetterISOLanguageName);
        return attempt.Success ? attempt.Result! : currentCulture;
    }

    /// <inheritdoc />
    public IDictionary<string, IDictionary<string, string>> GetAllStoredValuesByAreaAndAlias(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        culture = ResolveSupportedCulture(culture);

        if (DictionarySource.TryGetValue(culture, out Lazy<IDictionary<string, IDictionary<string, string>>>? valueForCulture) == false)
        {
            _logger.LogWarning(
                "The culture specified {Culture} was not found in any configured sources for this service",
                culture);
            return new Dictionary<string, IDictionary<string, string>>(0);
        }

        return valueForCulture.Value;
    }

    /// <summary>
    ///     Localizes a key by parsing the area and alias from the key string.
    /// </summary>
    /// <param name="key">The key in the format <c>area/alias</c>, or just <c>alias</c>.</param>
    /// <param name="culture">The culture to localize the text for.</param>
    /// <param name="tokens">The values to replace the <c>%0%</c>, <c>%1%</c>, etc. tokens in the text with, or <c>null</c>.</param>
    /// <returns>The localized text, or the alias in square brackets if it isn't found.</returns>
    public string Localize(string key, CultureInfo culture, IDictionary<string, string?>? tokens = null)
    {
        ArgumentNullException.ThrowIfNull(culture);

        // This is what the legacy ui service did
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        var keyParts = key.Split(Constants.CharArrays.ForwardSlash, StringSplitOptions.RemoveEmptyEntries);
        var area = keyParts.Length > 1 ? keyParts[0] : null;
        var alias = keyParts.Length > 1 ? keyParts[1] : keyParts[0];
        return Localize(area, alias, culture, tokens);
    }

    /// <summary>
    ///     Replaces the tokens in a text with their values.
    /// </summary>
    /// <param name="value">The text containing the tokens.</param>
    /// <param name="tokens">The token values, keyed by token, or <c>null</c>.</param>
    /// <returns>The text with each <c>%key%</c> token replaced by its value.</returns>
    /// <remarks>
    ///     This follows how the legacy UI localized text worked: each token is a sequential value delimited with a
    ///     <c>%</c> symbol, for example <c>hello %0%, you are %1%!</c>. The language files still use this format, so the
    ///     token keys are expected to be sequential integers, although no exception is thrown when they aren't. Because the
    ///     tokens are a dictionary, another token format could be supported in the future.
    /// </remarks>
    internal static string ParseTokens(string value, IDictionary<string, string?>? tokens)
    {
        if (tokens == null || tokens.Any() == false)
        {
            return value;
        }

        foreach (KeyValuePair<string, string?> token in tokens)
        {
            value = value.Replace(string.Concat("%", token.Key, "%"), token.Value);
        }

        return value;
    }

    private static Dictionary<string, string> GetAliasValues(
        Dictionary<string, IDictionary<string, string>> areaAliaValue)
    {
        var aliasValue = new Dictionary<string, string>();
        foreach (KeyValuePair<string, IDictionary<string, string>> area in areaAliaValue)
        {
            foreach (KeyValuePair<string, string> alias in area.Value)
            {
                aliasValue.TryAdd(alias.Key, alias.Value);
            }
        }

        return aliasValue;
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> FileSourcesToNoAreaDictionarySources(
        LocalizedTextServiceFileSources fileSources)
    {
        IDictionary<CultureInfo, Lazy<XDocument>> xmlSources = fileSources.GetXmlSources();

        return XmlSourceToNoAreaDictionary(xmlSources);
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> XmlSourceToNoAreaDictionary(
        IDictionary<CultureInfo, Lazy<XDocument>> xmlSources)
    {
        var cultureNoAreaDictionary = new Dictionary<CultureInfo, Lazy<IDictionary<string, string>>>();
        foreach (KeyValuePair<CultureInfo, Lazy<XDocument>> xmlSource in xmlSources)
        {
            var noAreaAliasValue =
                new Lazy<IDictionary<string, string>>(() => GetNoAreaStoredTranslations(xmlSources, xmlSource.Key));
            cultureNoAreaDictionary.Add(xmlSource.Key, noAreaAliasValue);
        }

        return cultureNoAreaDictionary;
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
        FileSourcesToAreaDictionarySources(LocalizedTextServiceFileSources fileSources)
    {
        IDictionary<CultureInfo, Lazy<XDocument>> xmlSources = fileSources.GetXmlSources();
        return XmlSourcesToAreaDictionary(xmlSources);
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>
        XmlSourcesToAreaDictionary(IDictionary<CultureInfo, Lazy<XDocument>> xmlSources)
    {
        var cultureDictionary =
            new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>();
        foreach (KeyValuePair<CultureInfo, Lazy<XDocument>> xmlSource in xmlSources)
        {
            var areaAliaValue =
                new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                    GetAreaStoredTranslations(xmlSources, xmlSource.Key));
            cultureDictionary.Add(xmlSource.Key, areaAliaValue);
        }

        return cultureDictionary;
    }

    private static IDictionary<string, IDictionary<string, string>> GetAreaStoredTranslations(
        IDictionary<CultureInfo, Lazy<XDocument>> xmlSource, CultureInfo cult)
    {
        var overallResult = new Dictionary<string, IDictionary<string, string>>(StringComparer.InvariantCulture);
        IEnumerable<XElement> areas = xmlSource[cult].Value.XPathSelectElements("//area");
        foreach (XElement area in areas)
        {
            var areaAlias = area.Attribute("alias")!.Value;

            if (!overallResult.TryGetValue(areaAlias, out IDictionary<string, string>? result))
            {
                result = new Dictionary<string, string>(StringComparer.InvariantCulture);
            }

            IEnumerable<XElement> keys = area.XPathSelectElements("./key");
            foreach (XElement key in keys)
            {
                var dictionaryKey =
                    (string)key.Attribute("alias")!;

                // there could be duplicates if the language file isn't formatted nicely - which is probably the case for quite a few lang files
                result.TryAdd(dictionaryKey, key.Value);
            }

            overallResult.TryAdd(areaAlias, result);
        }

        return overallResult;
    }

    private static Dictionary<string, string> GetNoAreaStoredTranslations(
        IDictionary<CultureInfo, Lazy<XDocument>> xmlSource, CultureInfo cult)
    {
        var result = new Dictionary<string, string>(StringComparer.InvariantCulture);
        IEnumerable<XElement> keys = xmlSource[cult].Value.XPathSelectElements("//key");

        foreach (XElement key in keys)
        {
            var dictionaryKey =
                (string)key.Attribute("alias")!;

            // there could be duplicates if the language file isn't formatted nicely - which is probably the case for quite a few lang files
            result.TryAdd(dictionaryKey, key.Value);
        }

        return result;
    }

    private static Dictionary<string, IDictionary<string, string>> GetAreaStoredTranslations(
        IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> dictionarySource,
        CultureInfo cult)
    {
        var overallResult = new Dictionary<string, IDictionary<string, string>>(StringComparer.InvariantCulture);
        Lazy<IDictionary<string, IDictionary<string, string>>> areaDict = dictionarySource[cult];

        foreach (KeyValuePair<string, IDictionary<string, string>> area in areaDict.Value)
        {
            var result = new Dictionary<string, string>(StringComparer.InvariantCulture);
            ICollection<string> keys = area.Value.Keys;
            foreach (var key in keys)
            {
                // there could be duplicates if the language file isn't formatted nicely - which is probably the case for quite a few lang files
                if (result.ContainsKey(key) == false)
                {
                    result.Add(key, area.Value[key]);
                }
            }

            overallResult.Add(area.Key, result);
        }

        return overallResult;
    }

    private CultureInfo ResolveSupportedCulture(CultureInfo culture)
        => _resolvedCultures.GetOrAdd(culture, static (key, service) => service.ResolveSupportedCultureUncached(key), this);

    private CultureInfo ResolveSupportedCultureUncached(CultureInfo culture)
    {
        culture = ConvertToSupportedCultureWithRegionCode(culture);
        if (DictionarySource.ContainsKey(culture))
        {
            return culture;
        }

        return GetLanguageCultures(culture, DictionarySource.Keys).FirstOrDefault()
               ?? GetCulturesInFallbackOrder(_defaultFallbackCulture, DictionarySource.Keys).FirstOrDefault()
               ?? culture;
    }

    private CultureInfo[] GetLanguageCultures(CultureInfo culture, ICollection<CultureInfo> availableCultures)
    {
        var language = culture.TwoLetterISOLanguageName;

        // The language file (named by language, but declaring a specific culture: fr.xml holds fr-FR) comes before a
        // source for the neutral culture, which may only hold a supplementary file's keys.
        CultureInfo?[] candidates =
        [
            GetLanguageFileCulture(language),
            availableCultures.FirstOrDefault(x => x.Name.Equals(language, StringComparison.OrdinalIgnoreCase)),
        ];
        CultureInfo[] languageCultures = candidates
            .OfType<CultureInfo>()
            .Where(x => availableCultures.Contains(x) && HaveCompatibleScripts(culture, x))
            .Distinct()
            .ToArray();
        if (languageCultures.Length > 0)
        {
            return languageCultures;
        }

        // Otherwise use another culture of the same language, but only when there is no choice to make.
        CultureInfo[] sameLanguageCultures = availableCultures
            .Where(x => x.Equals(culture) is false
                        && x.TwoLetterISOLanguageName.Equals(language, StringComparison.OrdinalIgnoreCase)
                        && HaveCompatibleScripts(culture, x))
            .Take(2)
            .ToArray();
        return sameLanguageCultures.Length == 1 ? sameLanguageCultures : [];
    }

    private CultureInfo? GetLanguageFileCulture(string language)
    {
        if (_fileSources is null)
        {
            return null;
        }

        Attempt<CultureInfo?> attempt = _fileSources.Value.TryConvert2LetterCultureTo4Letter(language);
        return attempt.Result;
    }

    private static bool HaveCompatibleScripts(CultureInfo culture, CultureInfo otherCulture)
    {
        var script = GetScript(culture);
        var otherScript = GetScript(otherCulture);
        return script is null || otherScript is null || script.Equals(otherScript, StringComparison.OrdinalIgnoreCase);
    }

    // The script is a four-letter subtag on the culture or one of its parents (zh-TW -> zh-Hant, sr-Latn-RS -> sr-Latn).
    private static string? GetScript(CultureInfo culture)
    {
        for (CultureInfo current = culture; current.Name.Length > 0; current = current.Parent)
        {
            var subtags = current.Name.Split('-');
            if (subtags.Length > 1 && subtags[1].Length == 4)
            {
                return subtags[1];
            }
        }

        return null;
    }

    private CultureInfo[] GetCulturesInFallbackOrder(CultureInfo culture, ICollection<CultureInfo> availableCultures)
    {
        CultureInfo[] candidates =
        [
            culture,
            .. GetLanguageCultures(culture, availableCultures),
            _defaultFallbackCulture,
            .. GetLanguageCultures(_defaultFallbackCulture, availableCultures),
        ];

        return candidates
            .Where(availableCultures.Contains)
            .Distinct()
            .ToArray();
    }

    private Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> MergeFallbackCulturesIntoAreaDictionary(
        IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> source)
        => MergeFallbackCultures(source, MergeAreas);

    private Dictionary<CultureInfo, Lazy<IDictionary<string, string>>> MergeFallbackCulturesIntoNoAreaDictionary(
        IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> source)
        => MergeFallbackCultures(source, MergeValues);

    /// <summary>
    ///     Gives each culture the lazily merged values of its cultures in fallback order, so the first value found for a key wins.
    /// </summary>
    private Dictionary<CultureInfo, Lazy<TValues>> MergeFallbackCultures<TValues>(
        IDictionary<CultureInfo, Lazy<TValues>> source,
        Func<IEnumerable<TValues>, TValues> merge)
        => source.Keys.ToDictionary(
            culture => culture,
            culture =>
            {
                CultureInfo[] cultures = GetCulturesInFallbackOrder(culture, source.Keys);
                return new Lazy<TValues>(() => merge(cultures.Select(x => source[x].Value)));
            });

    private static IDictionary<string, IDictionary<string, string>> MergeAreas(IEnumerable<IDictionary<string, IDictionary<string, string>>> sources)
        => sources
            .SelectMany(x => x)
            .GroupBy(area => area.Key, StringComparer.InvariantCulture)
            .ToDictionary(
                group => group.Key,
                group => MergeValues(group.Select(area => area.Value)),
                StringComparer.InvariantCulture);

    private static IDictionary<string, string> MergeValues(IEnumerable<IDictionary<string, string>> sources)
    {
        var merged = new Dictionary<string, string>(StringComparer.InvariantCulture);
        foreach (KeyValuePair<string, string> value in sources.SelectMany(x => x))
        {
            merged.TryAdd(value.Key, value.Value);
        }

        return merged;
    }

    private string GetFromDictionarySource(CultureInfo culture, string? area, string key, IDictionary<string, string?>? tokens)
    {
        if (DictionarySource.TryGetValue(culture, out Lazy<IDictionary<string, IDictionary<string, string>>>? valueForCulture) == false)
        {
            _logger.LogWarning(
                "The culture specified {Culture} was not found in any configured sources for this service",
                culture);
            return "[" + key + "]";
        }

        string? found = null;
        if (string.IsNullOrWhiteSpace(area))
        {
            NoAreaDictionarySource[culture].Value.TryGetValue(key, out found);
        }
        else
        {
            if (valueForCulture.Value.TryGetValue(area, out IDictionary<string, string>? areaDictionary))
            {
                areaDictionary.TryGetValue(key, out found);
            }

            if (found == null)
            {
                NoAreaDictionarySource[culture].Value.TryGetValue(key, out found);
            }
        }

        if (found != null)
        {
            return ParseTokens(found, tokens);
        }

        // NOTE: Based on how legacy works, the default text does not contain the area, just the key
        return "[" + key + "]";
    }
}
