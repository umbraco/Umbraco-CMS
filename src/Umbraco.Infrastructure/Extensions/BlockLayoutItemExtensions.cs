using Umbraco.Cms.Core.Models.Blocks;

namespace Umbraco.Cms.Infrastructure.Extensions;

internal static class BlockLayoutItemExtensions
{
    /// <summary>
    /// Recursively flattens a set of layout items and the layout items they contain, at any depth.
    /// </summary>
    /// <param name="layoutItems">The layout items to flatten.</param>
    /// <returns>The layout items, each followed by all of its contained layout items.</returns>
    internal static IEnumerable<IBlockLayoutItem> FlattenLayoutItems(this IEnumerable<IBlockLayoutItem> layoutItems)
    {
        foreach (IBlockLayoutItem layoutItem in layoutItems)
        {
            yield return layoutItem;

            foreach (IBlockLayoutItem containedLayoutItem in layoutItem.GetContainedLayouts().FlattenLayoutItems())
            {
                yield return containedLayoutItem;
            }
        }
    }
}
