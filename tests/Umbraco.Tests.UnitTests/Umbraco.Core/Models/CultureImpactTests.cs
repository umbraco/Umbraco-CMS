// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Models;

[TestFixture]
public class CultureImpactTests
{
    private CultureImpactFactory BasicImpactFactory => CreateCultureImpactService();

    [Test]
    public void Get_Culture_For_Invariant_Errors()
    {
        var result = BasicImpactFactory.GetCultureForInvariantErrors(
            Mock.Of<IContent>(x => x.Published == true),
            new[] { "en-US", "fr-FR" },
            "en-US");
        Assert.That(result, Is.EqualTo("en-US")); // default culture is being saved so use it

        result = BasicImpactFactory.GetCultureForInvariantErrors(
            Mock.Of<IContent>(x => x.Published == false),
            new[] { "fr-FR" },
            "en-US");
        Assert.That(result, Is.EqualTo("fr-FR")); // default culture not being saved with not published version,
                                          // use the first culture being saved

        result = BasicImpactFactory.GetCultureForInvariantErrors(
            Mock.Of<IContent>(x => x.Published == true),
            new[] { "fr-FR" },
            "en-US");
        Assert.That(result, Is.EqualTo(null)); // default culture not being saved with published version, use null
    }

    [Test]
    public void All_Cultures()
    {
        var impact = BasicImpactFactory.ImpactAll();

        Assert.That("*", Is.EqualTo(impact.Culture));

        Assert.That(impact.ImpactsAlsoInvariantProperties, Is.False);
        Assert.That(impact.ImpactsOnlyInvariantCulture, Is.False);
        Assert.That(impact.ImpactsExplicitCulture, Is.False);
        Assert.That(impact.ImpactsAllCultures, Is.True);
    }

    [Test]
    public void Invariant_Culture()
    {
        var impact = BasicImpactFactory.ImpactInvariant();

        Assert.That(null, Is.EqualTo(impact.Culture));

        Assert.That(impact.ImpactsAlsoInvariantProperties, Is.False);
        Assert.That(impact.ImpactsOnlyInvariantCulture, Is.True);
        Assert.That(impact.ImpactsExplicitCulture, Is.False);
        Assert.That(impact.ImpactsAllCultures, Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Explicit_Culture(bool allowEditInvariantForVariant)
    {
        var impact = BasicImpactFactory.ImpactExplicit("en-US", allowEditInvariantForVariant);

        Assert.That("en-US", Is.EqualTo(impact.Culture));

        Assert.That(impact.ImpactsAlsoInvariantProperties, Is.EqualTo(allowEditInvariantForVariant));
        Assert.That(impact.ImpactsOnlyInvariantCulture, Is.False);
        Assert.That(impact.ImpactsExplicitCulture, Is.True);
        Assert.That(impact.ImpactsAllCultures, Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TryCreate_Explicit_Culture(bool allowEditInvariantForVariant)
    {
        var success =
            BasicImpactFactory.TryCreate("en-US", ContentVariation.Culture, false, allowEditInvariantForVariant, out var impact);
        Assert.That(success, Is.True);

        Assert.That(impact, Is.Not.Null);
        Assert.That("en-US", Is.EqualTo(impact.Culture));

        Assert.That(impact.ImpactsAlsoInvariantProperties, Is.EqualTo(allowEditInvariantForVariant));
        Assert.That(impact.ImpactsOnlyInvariantCulture, Is.False);
        Assert.That(impact.ImpactsExplicitCulture, Is.True);
        Assert.That(impact.ImpactsAllCultures, Is.False);
    }

    [Test]
    public void TryCreate_AllCultures_For_Invariant()
    {
        var success = BasicImpactFactory.TryCreate("*", ContentVariation.Nothing, false, false, out var impact);
        Assert.That(success, Is.True);

        Assert.That(impact, Is.Not.Null);
        Assert.That(null, Is.EqualTo(impact.Culture));

        Assert.That(impact, Is.SameAs(BasicImpactFactory.ImpactInvariant()));
    }

    [Test]
    public void TryCreate_AllCultures_For_Variant()
    {
        var success = BasicImpactFactory.TryCreate("*", ContentVariation.Culture, false, false, out var impact);
        Assert.That(success, Is.True);

        Assert.That(impact, Is.Not.Null);
        Assert.That("*", Is.EqualTo(impact.Culture));

        Assert.That(impact, Is.SameAs(BasicImpactFactory.ImpactAll()));
    }

    [Test]
    public void TryCreate_Invariant_For_Variant()
    {
        var success = BasicImpactFactory.TryCreate(null, ContentVariation.Culture, false, false, out var impact);
        Assert.That(success, Is.False);
    }

    [Test]
    public void TryCreate_Invariant_For_Invariant()
    {
        var success = BasicImpactFactory.TryCreate(null,  ContentVariation.Nothing, false, false, out var impact);
        Assert.That(success, Is.True);

        Assert.That(impact, Is.SameAs(BasicImpactFactory.ImpactInvariant()));
    }

    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public void Edit_Invariant_From_Variant_Impacts_Invariant_Properties(bool allowEditInvariantFromVariant)
    {
        var sut = CreateCultureImpactService();
        var impact = sut.ImpactExplicit("da", allowEditInvariantFromVariant);

        Assert.That(impact.ImpactsAlsoInvariantProperties, Is.EqualTo(allowEditInvariantFromVariant));
    }

    private CultureImpactFactory CreateCultureImpactService() => new CultureImpactFactory();
}
