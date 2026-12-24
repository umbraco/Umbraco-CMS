// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Infrastructure.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Extensions;

[TestFixture]
public class BlockLayoutItemExtensionsTests
{
    private static readonly Guid _rootContainerKey = Guid.Parse("10000000-0000-0000-0000-000000000000");
    private static readonly Guid _nestedSiblingKey = Guid.Parse("20000000-0000-0000-0000-000000000000");
    private static readonly Guid _nestedContainerKey = Guid.Parse("30000000-0000-0000-0000-000000000000");
    private static readonly Guid _deepestKey = Guid.Parse("40000000-0000-0000-0000-000000000000");
    private static readonly Guid _rootSiblingKey = Guid.Parse("50000000-0000-0000-0000-000000000000");

    [Test]
    public void Includes_Contained_Layout_Items_At_Any_Depth()
    {
        Guid[] keys = CreateNestedLayout().FlattenLayoutItems().Select(item => item.ContentKey).ToArray();

        Assert.That(
            keys,
            Is.EquivalentTo(new[] { _rootContainerKey, _nestedSiblingKey, _nestedContainerKey, _deepestKey, _rootSiblingKey }));
    }

    [Test]
    public void Yields_Parent_Before_Its_Contained_Items()
    {
        Guid[] keys = CreateNestedLayout().FlattenLayoutItems().Select(item => item.ContentKey).ToArray();

        Assert.That(
            keys,
            Is.EqualTo(new[] { _rootContainerKey, _nestedSiblingKey, _nestedContainerKey, _deepestKey, _rootSiblingKey }).AsCollection);
    }

    [Test]
    public void Returns_Empty_For_Empty_Input()
        => Assert.That(Array.Empty<IBlockLayoutItem>().FlattenLayoutItems(), Is.Empty);

    [Test]
    public void Returns_Layout_Items_Without_Contained_Layouts_As_Is()
    {
        var first = new BlockListLayoutItem(_rootContainerKey);
        var second = new BlockListLayoutItem(_rootSiblingKey);

        Assert.That(new IBlockLayoutItem[] { first, second }.FlattenLayoutItems(), Is.EqualTo(new IBlockLayoutItem[] { first, second }).AsCollection);
    }

    private static IBlockLayoutItem[] CreateNestedLayout()
        =>
        [
            new BlockGridLayoutItem(_rootContainerKey)
            {
                Areas =
                [
                    new BlockGridLayoutAreaItem(Guid.NewGuid())
                    {
                        Items =
                        [
                            new BlockGridLayoutItem(_nestedSiblingKey),
                            new BlockGridLayoutItem(_nestedContainerKey)
                            {
                                Areas =
                                [
                                    new BlockGridLayoutAreaItem(Guid.NewGuid())
                                    {
                                        Items = [new BlockGridLayoutItem(_deepestKey)],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            new BlockGridLayoutItem(_rootSiblingKey),
        ];
}
