using System.Globalization;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
/// Derives layout item keys for block layout items that were stored without one.
/// </summary>
internal static class BlockLayoutItemKeyGenerator
{
    /// <summary>
    /// Creates the key for a repeated placement of the same content within one block value.
    /// </summary>
    /// <param name="contentKey">The content key of the layout item.</param>
    /// <param name="occurrence">The occurrence of the content key within the block value, starting at 1.</param>
    /// <returns>A name-based key that is the same for the same input on every server and in every version.</returns>
    /// <remarks>
    /// Keys derived here are assigned on read without being persisted, so changing the derivation changes the
    /// keys of stored values.
    /// </remarks>
    public static Guid CreateKey(Guid contentKey, int occurrence)
        => string.Create(CultureInfo.InvariantCulture, $"{contentKey}:{occurrence}").ToGuid();
}
