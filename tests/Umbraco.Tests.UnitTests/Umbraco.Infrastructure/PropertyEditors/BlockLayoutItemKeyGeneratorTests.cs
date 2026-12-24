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
        => Assert.That(
            BlockLayoutItemKeyGenerator.CreateKey(_contentKey, occurrence),
            Is.EqualTo(Guid.Parse(expectedKey)),
            "Derived keys are assigned to stored values on read, so changing the derivation changes the keys of existing content.");

    [Test]
    public void CreateKey_Returns_A_Name_Based_Uuid()
        => Assert.That(BlockLayoutItemKeyGenerator.CreateKey(_contentKey, 1).Version, Is.EqualTo(3));

    [Test]
    public void CreateKey_Returns_Distinct_Keys_For_Each_Occurrence()
    {
        Guid[] keys = Enumerable.Range(1, 100).Select(occurrence => BlockLayoutItemKeyGenerator.CreateKey(_contentKey, occurrence)).ToArray();

        Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Length));
        Assert.That(keys, Has.No.Member(_contentKey));
    }

    [Test]
    public void CreateKey_Returns_Distinct_Keys_For_Different_Content()
        => Assert.That(
            BlockLayoutItemKeyGenerator.CreateKey(Guid.NewGuid(), 1),
            Is.Not.EqualTo(BlockLayoutItemKeyGenerator.CreateKey(_contentKey, 1)));
}
