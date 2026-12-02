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
    private static readonly CultureInfo DefaultFallbackCulture = CultureInfo.GetCultureInfo("en-US");

    private readonly Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>>
        _dictionarySourceLazy;

    private readonly Lazy<LocalizedTextServiceFileSources>? _fileSources;
    private readonly ILogger<LocalizedTextService> _logger;

    private readonly Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>> _noAreaDictionarySourceLazy;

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
                WithFallbackAreaValues(FileSourcesToAreaDictionarySources(fileSources.Value)));
        _noAreaDictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>>(() =>
                WithFallbackValues(FileSourcesToNoAreaDictionarySources(fileSources.Value)));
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
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _dictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>>(() =>
                WithFallbackAreaValues(XmlSourcesToAreaDictionary(source)));
        _noAreaDictionarySourceLazy =
            new Lazy<IDictionary<CultureInfo, Lazy<IDictionary<string, string>>>>(() =>
                WithFallbackValues(XmlSourceToNoAreaDictionary(source)));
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
                WithFallbackAreaValues(dictionarySource));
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
                WithFallbackValues(cultureNoAreaDictionary));
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> DictionarySource =>
        _dictionarySourceLazy.Value;

    private IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> NoAreaDictionarySource =>
        _noAreaDictionarySourceLazy.Value;

    /// <inheritdoc/>
    public string Localize(string? area, string? alias, CultureInfo? culture, IDictionary<string, string?>? tokens = null)
    {
        if (culture == null)
        {
            throw new ArgumentNullException(nameof(culture));
        }

        // This is what the legacy ui service did
        if (string.IsNullOrEmpty(alias))
        {
            return string.Empty;
        }

        culture = ResolveSupportedCulture(culture);

        return GetFromDictionarySource(culture, area, alias, tokens);
    }

    /// <summary>
    ///     Returns all key/values in storage for the given culture
    /// </summary>
    public IDictionary<string, string> GetAllStoredValues(CultureInfo culture)
    {
        if (culture == null)
        {
            throw new ArgumentNullException(nameof(culture));
        }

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

    /// <summary>
    ///     Returns a list of all currently supported cultures
    /// </summary>
    /// <returns></returns>
    public IEnumerable<CultureInfo> GetSupportedCultures() => DictionarySource.Keys;

    /// <summary>
    ///     Tries to resolve a full 4 letter culture from a 2 letter culture name
    /// </summary>
    /// <param name="currentCulture">
    ///     The culture to determine if it is only a 2 letter culture, if so we'll try to convert it, otherwise it will just be
    ///     returned
    /// </param>
    /// <returns></returns>
    /// <remarks>
    ///     TODO: This is just a hack due to the way we store the language files, they should be stored with 4 letters since
    ///     that
    ///     is what they reference but they are stored with 2, further more our user's languages are stored with 2. So this
    ///     attempts
    ///     to resolve the full culture if possible.
    ///     This only works when this service is constructed with the LocalizedTextServiceFileSources
    /// </remarks>
    public CultureInfo ConvertToSupportedCultureWithRegionCode(CultureInfo currentCulture)
    {
        if (currentCulture == null)
        {
            throw new ArgumentNullException("currentCulture");
        }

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

    /// <summary>
    ///     Returns all key/values in storage for the given culture
    /// </summary>
    /// <returns></returns>
    public IDictionary<string, IDictionary<string, string>> GetAllStoredValuesByAreaAndAlias(CultureInfo culture)
    {
        if (culture == null)
        {
            throw new ArgumentNullException("culture");
        }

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
    /// <param name="key">The key in the format "area/alias" or just "alias".</param>
    /// <param name="culture">The culture to localize for.</param>
    /// <param name="tokens">Optional token replacements. This can be null.</param>
    /// <returns>The localized string, or the key wrapped in brackets if not found.</returns>
    public string Localize(string key, CultureInfo culture, IDictionary<string, string?>? tokens = null)
    {
        if (culture == null)
        {
            throw new ArgumentNullException(nameof(culture));
        }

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
    ///     Parses the tokens in the value
    /// </summary>
    /// <param name="value"></param>
    /// <param name="tokens"></param>
    /// <returns></returns>
    /// <remarks>
    ///     This is based on how the legacy ui localized text worked, each token was just a sequential value delimited with a %
    ///     symbol.
    ///     For example: hello %0%, you are %1% !
    ///     Since we're going to continue using the same language files for now, the token system needs to remain the same.
    ///     With our new service
    ///     we support a dictionary which means in the future we can really have any sort of token system.
    ///     Currently though, the token key's will need to be an integer and sequential - though we aren't going to throw
    ///     exceptions if that is not the case.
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
    {
        culture = ConvertToSupportedCultureWithRegionCode(culture);
        if (DictionarySource.ContainsKey(culture))
        {
            return culture;
        }

        return GetLanguageCulture(culture, DictionarySource.Keys)
               ?? GetCulturesInFallbackOrder(DefaultFallbackCulture, DictionarySource.Keys).FirstOrDefault()
               ?? culture;
    }

    private CultureInfo? GetLanguageCulture(CultureInfo culture, ICollection<CultureInfo> availableCultures)
    {
        var language = culture.TwoLetterISOLanguageName;
        CultureInfo? neutralCulture = availableCultures.FirstOrDefault(x => x.Name.Equals(language, StringComparison.OrdinalIgnoreCase));
        if (neutralCulture is not null && HaveCompatibleScripts(culture, neutralCulture))
        {
            return neutralCulture;
        }

        if (_fileSources is not null)
        {
            // Language files are named by language but declare a specific culture (fr.xml holds fr-FR).
            Attempt<CultureInfo?> attempt = _fileSources.Value.TryConvert2LetterCultureTo4Letter(language);
            if (attempt.Result is { } specificCulture
                && availableCultures.Contains(specificCulture)
                && HaveCompatibleScripts(culture, specificCulture))
            {
                return specificCulture;
            }
        }

        // Otherwise use another culture of the same language, but only when there is no choice to make.
        CultureInfo[] sameLanguageCultures = availableCultures
            .Where(x => x.Equals(culture) is false
                        && x.TwoLetterISOLanguageName.Equals(language, StringComparison.OrdinalIgnoreCase)
                        && HaveCompatibleScripts(culture, x))
            .Take(2)
            .ToArray();
        return sameLanguageCultures.Length == 1 ? sameLanguageCultures[0] : null;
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
        CultureInfo?[] candidates =
        [
            culture,
            GetLanguageCulture(culture, availableCultures),
            DefaultFallbackCulture,
            GetLanguageCulture(DefaultFallbackCulture, availableCultures),
        ];

        return candidates
            .OfType<CultureInfo>()
            .Where(availableCultures.Contains)
            .Distinct()
            .ToArray();
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> WithFallbackAreaValues(
        IDictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>> source)
    {
        var result = new Dictionary<CultureInfo, Lazy<IDictionary<string, IDictionary<string, string>>>>();
        foreach (CultureInfo culture in source.Keys)
        {
            CultureInfo[] cultures = GetCulturesInFallbackOrder(culture, source.Keys);
            result.Add(
                culture,
                new Lazy<IDictionary<string, IDictionary<string, string>>>(() =>
                {
                    var merged = new Dictionary<string, IDictionary<string, string>>(StringComparer.InvariantCulture);
                    foreach (CultureInfo sourceCulture in cultures)
                    {
                        foreach (KeyValuePair<string, IDictionary<string, string>> area in source[sourceCulture].Value)
                        {
                            if (merged.TryGetValue(area.Key, out IDictionary<string, string>? mergedArea) is false)
                            {
                                mergedArea = new Dictionary<string, string>(StringComparer.InvariantCulture);
                                merged.Add(area.Key, mergedArea);
                            }

                            foreach (KeyValuePair<string, string> value in area.Value)
                            {
                                mergedArea.TryAdd(value.Key, value.Value);
                            }
                        }
                    }

                    return merged;
                }));
        }

        return result;
    }

    private IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> WithFallbackValues(
        IDictionary<CultureInfo, Lazy<IDictionary<string, string>>> source)
    {
        var result = new Dictionary<CultureInfo, Lazy<IDictionary<string, string>>>();
        foreach (CultureInfo culture in source.Keys)
        {
            CultureInfo[] cultures = GetCulturesInFallbackOrder(culture, source.Keys);
            result.Add(
                culture,
                new Lazy<IDictionary<string, string>>(() =>
                {
                    var merged = new Dictionary<string, string>(StringComparer.InvariantCulture);
                    foreach (CultureInfo sourceCulture in cultures)
                    {
                        foreach (KeyValuePair<string, string> value in source[sourceCulture].Value)
                        {
                            merged.TryAdd(value.Key, value.Value);
                        }
                    }

                    return merged;
                }));
        }

        return result;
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
