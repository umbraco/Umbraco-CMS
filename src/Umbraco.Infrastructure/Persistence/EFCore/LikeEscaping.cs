namespace Umbraco.Cms.Infrastructure.Persistence.EFCore;

/// <summary>
///     Escapes text so that an <c>EF.Functions.Like</c> comparison matches it literally.
/// </summary>
/// <remarks>
///     The escaped value is meant for a LIKE comparison that names <see cref="EscapeCharacter" /> as its escape
///     character. Every character that any supported database reads as a LIKE wildcard is escaped; a database
///     that reads one of them literally still matches it, because an escaped character always matches itself.
///     A database whose LIKE has wildcards of its own needs them added to <see cref="EscapeValue" />.
/// </remarks>
internal static class LikeEscaping
{
    /// <summary>
    ///     The escape character to pass to <c>EF.Functions.Like</c> with a value escaped by <see cref="EscapeValue" />.
    /// </summary>
    public const string EscapeCharacter = @"\";

    /// <summary>
    ///     Escapes the escape character and the LIKE wildcards in a value: <c>%</c>, <c>_</c>, and <c>[</c>, which
    ///     opens a character set on some databases.
    /// </summary>
    /// <param name="value">The text to match literally.</param>
    /// <returns>The escaped value.</returns>
    public static string EscapeValue(string value) =>
        value
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_")
            .Replace("[", @"\[");
}
