using NUnit.Framework;
using Umbraco.Cms.Core.PropertyEditors;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.PropertyEditors;

[TestFixture]
public class BlockLayoutItemKeyGeneratorTests
{
    private static readonly Guid _contentKey = Guid.Parse("6f1c2b3a-4d5e-4f60-8a71-92b3c4d5e6f7");

    [TestCase(1, "c03aa58d-cf4d-3aa5-847c-e9913a3d0b2d")]
    [TestCase(2, "6fc28686-af6f-3718-9df4-da820dc84a2b")]
    public void CreateKey_Returns_The_Same_Key_In_Every_Version(int occurrence, string expectedKey)
        => Assert.AreEqual(
            Guid.Parse(expectedKey),
            BlockLayoutItemKeyGenerator.CreateKey(_contentKey, occurrence),
            "Derived keys are assigned to stored values on read, so changing the derivation changes the keys of existing content.");

    [Test]
    public void CreateKey_Returns_A_Name_Based_Uuid()
        => Assert.AreEqual(3, BlockLayoutItemKeyGenerator.CreateKey(_contentKey, 1).Version);

    [Test]
    public void CreateKey_Returns_Distinct_Keys_For_Each_Occurrence()
    {
        Guid[] keys = Enumerable.Range(1, 100).Select(occurrence => BlockLayoutItemKeyGenerator.CreateKey(_contentKey, occurrence)).ToArray();

        Assert.AreEqual(keys.Length, keys.Distinct().Count());
        CollectionAssert.DoesNotContain(keys, _contentKey);
    }

    [Test]
    public void CreateKey_Returns_Distinct_Keys_For_Different_Content()
        => Assert.AreNotEqual(
            BlockLayoutItemKeyGenerator.CreateKey(_contentKey, 1),
            BlockLayoutItemKeyGenerator.CreateKey(Guid.NewGuid(), 1));
}
