// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Text.RegularExpressions;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;

namespace Umbraco.Cms.Infrastructure.DeliveryApi;

/// <summary>
/// Orders rich text blocks so Delivery API output follows the markup.
/// </summary>
internal static class RichTextDeliveryBlockOrder
{
    /// <summary>
    /// Returns <paramref name="blocks"/> in the order their tags appear in <paramref name="markup"/>.
    /// </summary>
    /// <remarks>
    /// A content key is not unique when the same library element is placed more than once, and the
    /// Delivery API removes <c>data-key</c> from the markup, so a client can only pair a tag with an
    /// item by position. Each tag is matched by its layout key, then by content key when the markup
    /// has no layout key. Blocks that do not appear in the markup keep their original relative order
    /// after the ones that do.
    /// </remarks>
    /// <param name="markup">The rich text markup, still containing <c>data-key</c> when the editor wrote one.</param>
    /// <param name="blocks">The blocks stored for that markup.</param>
    /// <returns>The blocks in markup order.</returns>
    internal static List<RichTextBlockItem> InMarkupOrder(string? markup, IEnumerable<RichTextBlockItem> blocks)
    {
        List<RichTextBlockItem> source = blocks as List<RichTextBlockItem> ?? blocks.ToList();
        if (source.Count == 0 || string.IsNullOrEmpty(markup))
        {
            return source;
        }

        var blocksByLayoutKey = new Dictionary<Guid, RichTextBlockItem>();
        foreach (RichTextBlockItem block in source)
        {
            if (block.LayoutKey != Guid.Empty)
            {
                blocksByLayoutKey.TryAdd(block.LayoutKey, block);
            }
        }

        var used = new HashSet<RichTextBlockItem>();
        var ordered = new List<RichTextBlockItem>(source.Count);
        foreach (Match match in RichTextParsingRegexes.BlockRegex().Matches(markup))
        {
            RichTextBlockItem? item = null;
            Match layoutKeyMatch = RichTextParsingRegexes.BlockLayoutKeyRegex().Match(match.Value);
            if (layoutKeyMatch.Success
                && Guid.TryParse(layoutKeyMatch.Groups["key"].ValueSpan, out Guid layoutKey)
                && blocksByLayoutKey.TryGetValue(layoutKey, out RichTextBlockItem? blockByLayoutKey)
                && used.Contains(blockByLayoutKey) is false)
            {
                item = blockByLayoutKey;
            }
            else if (layoutKeyMatch.Success is false
                     && Guid.TryParse(match.Groups["key"].ValueSpan, out Guid contentKey))
            {
                foreach (RichTextBlockItem candidate in source)
                {
                    if (used.Contains(candidate) is false && candidate.ContentKey == contentKey)
                    {
                        item = candidate;
                        break;
                    }
                }
            }

            if (item is null)
            {
                continue;
            }

            used.Add(item);
            ordered.Add(item);
        }

        foreach (RichTextBlockItem block in source)
        {
            if (used.Add(block))
            {
                ordered.Add(block);
            }
        }

        return ordered;
    }
}
