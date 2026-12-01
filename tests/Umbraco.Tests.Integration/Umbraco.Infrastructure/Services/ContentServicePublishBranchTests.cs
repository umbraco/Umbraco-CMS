// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Attributes;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

// ReSharper disable CommentTypo
// ReSharper disable StringLiteralTypo
namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(
    Database = UmbracoTestOptions.Database.NewSchemaPerTest,
    PublishedRepositoryEvents = true,
    WithApplication = true)]
internal sealed class ContentServicePublishBranchTests : UmbracoIntegrationTest
{
    private IContentService ContentService => GetRequiredService<IContentService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    [TestCase(1)] // publish w/ culture: content.AvailableCultures.ToArray()
    [TestCase(2)] // publish w/ cultures: new [] { "*" }
    [TestCase(3)] // publish w/ cultures: Array.Empty<string>()
    [LongRunning]
    public async Task Can_Publish_Invariant_Branch(int method)
    {
        var (iContentType, _) = await CreateTypes();

        IContent iRoot = new Content("iroot", -1, iContentType);
        iRoot.SetValue("ip", "iroot");
        await ContentService.SaveAsync(iRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        IContent ii1 = new Content("ii1", iRoot, iContentType);
        ii1.SetValue("ip", "vii1");
        await ContentService.SaveAsync(ii1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        IContent ii2 = new Content("ii2", iRoot, iContentType);
        ii2.SetValue("ip", "vii2");
        await ContentService.SaveAsync(ii2, Constants.Security.SuperUserKey, null, CancellationToken.None);

        // iroot    !published   !edited
        //  ii1     !published   !edited
        //  ii2     !published   !edited

        // PublishBranchFilter.Default = publishes those that are actually published, and have changes
        // here: root (root is always published)
        var r = (await PublishInvariantBranchAsync(iRoot, PublishBranchFilter.Default, method)).ToArray();

        // not forcing, ii1 and ii2 not published yet: only root got published
        AssertPublishResults(r, x => x.Content.Name, "iroot");
        AssertPublishResults(r, x => x.Result, PublishResultType.SuccessPublish);

        // prepare
        await ContentService.PublishAsync(iRoot, iRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        await ContentService.PublishAsync(ii1, ii1.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        IContent ii11 = new Content("ii11", ii1, iContentType);
        ii11.SetValue("ip", "vii11");
        await ContentService.SaveAsync(ii11, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(ii11, ii11.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        IContent ii12 = new Content("ii12", ii1, iContentType);
        ii11.SetValue("ip", "vii12");
        await ContentService.SaveAsync(ii12, Constants.Security.SuperUserKey, null, CancellationToken.None);

        await ContentService.PublishAsync(ii2, ii2.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        IContent ii21 = new Content("ii21", ii2, iContentType);
        ii21.SetValue("ip", "vii21");
        await ContentService.SaveAsync(ii21, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(ii21, ii21.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        IContent ii22 = new Content("ii22", ii2, iContentType);
        ii22.SetValue("ip", "vii22");
        await ContentService.SaveAsync(ii22, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.UnpublishAsync(ii2, "*", Constants.Security.SuperUserKey, CancellationToken.None);

        // iroot    published    !edited
        //  ii1     published    !edited
        //    ii11  published    !edited
        //    ii12  !published   !edited
        //  ii2     !published   !edited
        //    ii21  (published)  !edited
        //    ii22  !published   !edited

        // PublishBranchFilter.Default = publishes those that are actually published, and have changes
        // here: nothing
        r = (await PublishInvariantBranchAsync(iRoot, PublishBranchFilter.Default, method)).ToArray();

        // not forcing, ii12 and ii2, ii21, ii22 not published yet: only root, ii1, ii11 got published
        AssertPublishResults(r, x => x.Content.Name, "iroot", "ii1", "ii11");
        AssertPublishResults(
            r,
            x => x.Result,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublishAlready);

        // prepare
        iRoot.SetValue("ip", "changed");
        await ContentService.SaveAsync(iRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        ii11.SetValue("ip", "changed");
        await ContentService.SaveAsync(ii11, Constants.Security.SuperUserKey, null, CancellationToken.None);

        // iroot    published    edited     ***
        //  ii1     published    !edited
        //    ii11  published    edited     ***
        //    ii12  !published   !edited
        //  ii2     !published   !edited
        //    ii21  (published)  !edited
        //    ii22  !published   !edited

        // PublishBranchFilter.Default = publishes those that are actually published, and have changes
        // here: iroot and ii11

        // not forcing, ii12 and ii2, ii21, ii22 not published yet: only root, ii1, ii11 got published
        r = (await PublishInvariantBranchAsync(iRoot, PublishBranchFilter.Default, method)).ToArray();
        AssertPublishResults(r, x => x.Content.Name, "iroot", "ii1", "ii11");
        AssertPublishResults(
            r,
            x => x.Result,
            PublishResultType.SuccessPublish,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublish);

        // PublishBranchFilter.IncludeUnpublished = publishes everything that has changes
        // here: ii12, ii2, ii22 - ii21 was published already but masked
        r = (await PublishInvariantBranchAsync(iRoot, PublishBranchFilter.IncludeUnpublished, method)).ToArray();
        AssertPublishResults(
            r,
            x => x.Content.Name,
            "iroot",
            "ii1",
            "ii11",
            "ii12",
            "ii2",
            "ii21",
            "ii22");
        AssertPublishResults(
            r,
            x => x.Result,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublish,
            PublishResultType.SuccessPublish,
            PublishResultType.SuccessPublishAlready, // was masked
            PublishResultType.SuccessPublish);

        ii21 = await ContentService.GetByIdAsync(ii21.Key, CancellationToken.None);
        Assert.IsTrue(ii21.Published);
    }

    [Test]
    public async Task Can_Publish_Variant_Branch_When_No_Changes_On_Root_All_Cultures()
    {
        var (_, vContentType) = await CreateTypes();

        // create/publish root
        IContent vRoot = new Content("vroot", -1, vContentType, "de");
        vRoot.SetCultureName("vroot.de", "de");
        vRoot.SetCultureName("vroot.ru", "ru");
        vRoot.SetCultureName("vroot.es", "es");
        vRoot.SetValue("ip", "vroot");
        vRoot.SetValue("vp", "vroot.de", "de");
        vRoot.SetValue("vp", "vroot.ru", "ru");
        vRoot.SetValue("vp", "vroot.es", "es");
        await ContentService.SaveAsync(vRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(vRoot, vRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        // create/publish child
        IContent iv1 = new Content("iv1", vRoot, vContentType, "de");
        iv1.SetCultureName("iv1.de", "de");
        iv1.SetCultureName("iv1.ru", "ru");
        iv1.SetCultureName("iv1.es", "es");
        iv1.SetValue("ip", "iv1");
        iv1.SetValue("vp", "iv1.de", "de");
        iv1.SetValue("vp", "iv1.ru", "ru");
        iv1.SetValue("vp", "iv1.es", "es");
        await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(iv1, iv1.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        // update the child
        iv1.SetValue("vp", "UPDATED-iv1.de", "de");
        await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None);

        var r = (await ContentService.PublishBranchAsync(vRoot, PublishBranchFilter.Default, vRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None))
            .ToArray(); // no culture specified so "*" is used, so all cultures
        Assert.AreEqual(PublishResultType.SuccessPublishAlready, r[0].Result);
        Assert.AreEqual(PublishResultType.SuccessPublishCulture, r[1].Result);
    }

    [Test]
    public async Task Can_Publish_Variant_Branch_When_No_Changes_On_Root_Specific_Culture()
    {
        var (_, vContentType) = await CreateTypes();

        // create/publish root
        IContent vRoot = new Content("vroot", -1, vContentType, "de");
        vRoot.SetCultureName("vroot.de", "de");
        vRoot.SetCultureName("vroot.ru", "ru");
        vRoot.SetCultureName("vroot.es", "es");
        vRoot.SetValue("ip", "vroot");
        vRoot.SetValue("vp", "vroot.de", "de");
        vRoot.SetValue("vp", "vroot.ru", "ru");
        vRoot.SetValue("vp", "vroot.es", "es");
        await ContentService.SaveAsync(vRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(vRoot, vRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        // create/publish child
        IContent iv1 = new Content("iv1", vRoot, vContentType, "de");
        iv1.SetCultureName("iv1.de", "de");
        iv1.SetCultureName("iv1.ru", "ru");
        iv1.SetCultureName("iv1.es", "es");
        iv1.SetValue("ip", "iv1");
        iv1.SetValue("vp", "iv1.de", "de");
        iv1.SetValue("vp", "iv1.ru", "ru");
        iv1.SetValue("vp", "iv1.es", "es");
        await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(iv1, iv1.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        // update the child
        iv1.SetValue("vp", "UPDATED-iv1.de", "de");
        var saveResult = await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None);

        var r = (await ContentService.PublishBranchAsync(vRoot, PublishBranchFilter.Default, ["de"], Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();
        Assert.AreEqual(PublishResultType.SuccessPublishAlready, r[0].Result);
        Assert.AreEqual(PublishResultType.SuccessPublishCulture, r[1].Result);
    }

    [Test]
    public async Task Can_Publish_Variant_Branch()
    {
        var (_, vContentType) = await CreateTypes();

        IContent vRoot = new Content("vroot", -1, vContentType, "de");
        vRoot.SetCultureName("vroot.de", "de");
        vRoot.SetCultureName("vroot.ru", "ru");
        vRoot.SetCultureName("vroot.es", "es");
        vRoot.SetValue("ip", "vroot");
        vRoot.SetValue("vp", "vroot.de", "de");
        vRoot.SetValue("vp", "vroot.ru", "ru");
        vRoot.SetValue("vp", "vroot.es", "es");
        await ContentService.SaveAsync(vRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent iv1 = new Content("iv1", vRoot, vContentType, "de");
        iv1.SetCultureName("iv1.de", "de");
        iv1.SetCultureName("iv1.ru", "ru");
        iv1.SetCultureName("iv1.es", "es");
        iv1.SetValue("ip", "iv1");
        iv1.SetValue("vp", "iv1.de", "de");
        iv1.SetValue("vp", "iv1.ru", "ru");
        iv1.SetValue("vp", "iv1.es", "es");
        await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent iv2 = new Content("iv2", vRoot, vContentType, "de");
        iv2.SetCultureName("iv2.de", "de");
        iv2.SetCultureName("iv2.ru", "ru");
        iv2.SetCultureName("iv2.es", "es");
        iv2.SetValue("ip", "iv2");
        iv2.SetValue("vp", "iv2.de", "de");
        iv2.SetValue("vp", "iv2.ru", "ru");
        iv2.SetValue("vp", "iv2.es", "es");
        await ContentService.SaveAsync(iv2, Constants.Security.SuperUserKey, null, CancellationToken.None);

        // vroot    !published   !edited
        //  iv1     !published   !edited
        //  iv2     !published   !edited

        // PublishBranchFilter.Default = publishes those that are actually published, and have changes
        // here: nothing
        var r = (await ContentService.PublishBranchAsync(vRoot, PublishBranchFilter.Default, ["*"], Constants.Security.SuperUserKey, CancellationToken.None)).ToArray(); // no culture specified = all cultures

        // not forcing, iv1 and iv2 not published yet: only root got published
        AssertPublishResults(r, x => x.Content.Name, "vroot.de");
        AssertPublishResults(r, x => x.Result, PublishResultType.SuccessPublishCulture);

        // prepare
        vRoot.SetValue("ip", "changed");
        vRoot.SetValue("vp", "changed.de", "de");
        vRoot.SetValue("vp", "changed.ru", "ru");
        vRoot.SetValue("vp", "changed.es", "es");
        await ContentService.SaveAsync(vRoot, Constants.Security.SuperUserKey, null, CancellationToken.None); // now root has drafts in all cultures

        await ContentService.PublishAsync(iv1, new[] { "de", "ru" }, Constants.Security.SuperUserKey, CancellationToken.None); // now iv1 de and ru are published

        iv1.SetValue("ip", "changed");
        iv1.SetValue("vp", "changed.de", "de");
        iv1.SetValue("vp", "changed.ru", "ru");
        iv1.SetValue("vp", "changed.es", "es");
        await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None); // now iv1 has drafts in all cultures

        // validate - everything published for root, because no culture was specified = all
        Assert.IsTrue(vRoot.Published);
        Assert.IsTrue(vRoot.IsCulturePublished("de"));
        Assert.IsTrue(vRoot.IsCulturePublished("ru"));
        Assert.IsTrue(vRoot.IsCulturePublished("es"));

        // validate - only some cultures published for iv1
        Assert.IsTrue(iv1.Published);
        Assert.IsTrue(iv1.IsCulturePublished("de"));
        Assert.IsTrue(iv1.IsCulturePublished("ru"));
        Assert.IsFalse(iv1.IsCulturePublished("es"));

        r = (await ContentService.PublishBranchAsync(vRoot, PublishBranchFilter.Default, ["de"], Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();

        // not forcing, iv2 not published yet: only root and iv1 got published
        AssertPublishResults(r, x => x.Content.Name, "vroot.de", "iv1.de");
        AssertPublishResults(
            r,
            x => x.Result,
            PublishResultType.SuccessPublishCulture,
            PublishResultType.SuccessPublishCulture);

        // reload - SaveAndPublishBranch has modified other instances
        Reload(ref iv1);
        Reload(ref iv2);

        // validate - root
        Assert.IsTrue(vRoot.Published);
        Assert.IsTrue(vRoot.IsCulturePublished("de"));
        Assert.IsFalse(vRoot.IsCultureEdited("de")); // no drafts, this was just published
        Assert.IsTrue(vRoot.IsCulturePublished("ru"));
        Assert.IsTrue(vRoot.IsCultureEdited("ru")); // has draft
        Assert.IsTrue(vRoot.IsCulturePublished("es"));
        Assert.IsTrue(vRoot.IsCultureEdited("es")); // has draft

        Assert.AreEqual("changed", vRoot.GetValue("ip", published: true)); // publishing de implies publishing invariants
        Assert.AreEqual("changed.de", vRoot.GetValue("vp", "de", published: true));

        // validate - de and ru are published, es has not been published
        Assert.IsTrue(iv1.Published);
        Assert.IsTrue(iv1.IsCulturePublished("de"));
        Assert.IsTrue(iv1.IsCulturePublished("ru"));
        Assert.IsFalse(iv1.IsCulturePublished("es"));
        Assert.AreEqual("changed", iv1.GetValue("ip", published: true));
        Assert.AreEqual("changed.de", iv1.GetValue("vp", "de", published: true));
        Assert.AreEqual("iv1.ru", iv1.GetValue("vp", "ru", published: true));
    }

    private async Task<(IContent IRoot, IContent Ii1, IContent Iv11)> Can_Publish_Mixed_Branch()
    {
        // invariant root -> variant -> invariant
        // variant root -> variant -> invariant
        // variant root -> invariant -> variant
        var (iContentType, vContentType) = await CreateTypes();

        // invariant root -> invariant -> variant
        IContent iRoot = new Content("iroot", -1, iContentType);
        iRoot.SetValue("ip", "iroot");
        await ContentService.SaveAsync(iRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(iRoot, iRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        IContent ii1 = new Content("ii1", iRoot, iContentType);
        ii1.SetValue("ip", "vii1");
        await ContentService.SaveAsync(ii1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(ii1, ii1.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        ii1.SetValue("ip", "changed");
        await ContentService.SaveAsync(ii1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        IContent iv11 = new Content("iv11.de", ii1, vContentType, "de");
        iv11.SetValue("ip", "iv11");
        iv11.SetValue("vp", "iv11.de", "de");
        iv11.SetValue("vp", "iv11.ru", "ru");
        iv11.SetValue("vp", "iv11.es", "es");
        await ContentService.SaveAsync(iv11, Constants.Security.SuperUserKey, null, CancellationToken.None);

        iv11.SetCultureName("iv11.ru", "ru");
        await ContentService.SaveAsync(iv11, Constants.Security.SuperUserKey, null, CancellationToken.None);
        var xxx = await ContentService.PublishAsync(iv11, new[] { "de", "ru" }, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.AreEqual("iv11.de", iv11.GetValue("vp", "de", published: true));
        Assert.AreEqual("iv11.ru", iv11.GetValue("vp", "ru", published: true));

        iv11.SetValue("ip", "changed");
        iv11.SetValue("vp", "changed.de", "de");
        iv11.SetValue("vp", "changed.ru", "ru");
        await ContentService.SaveAsync(iv11, Constants.Security.SuperUserKey, null, CancellationToken.None);

        return (iRoot, ii1, iv11);
    }

    [Test]
    public async Task Can_Publish_Mixed_Branch_1()
    {
        var (iRoot, ii1, iv11) = await Can_Publish_Mixed_Branch();

        var r = (await ContentService.PublishBranchAsync(iRoot, PublishBranchFilter.Default, ["de"], Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();
        AssertPublishResults(r, x => x.Content.Name, "iroot", "ii1", "iv11.de");
        AssertPublishResults(
            r,
            x => x.Result,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublish,
            PublishResultType.SuccessPublishCulture);

        // reload - SaveAndPublishBranch has modified other instances
        Reload(ref ii1);
        Reload(ref iv11);

        // the invariant child has been published
        // the variant child has been published for 'de' only
        Assert.AreEqual("changed", ii1.GetValue("ip", published: true));
        Assert.AreEqual("changed", iv11.GetValue("ip", published: true));
        Assert.AreEqual("changed.de", iv11.GetValue("vp", "de", published: true));
        Assert.AreEqual("iv11.ru", iv11.GetValue("vp", "ru", published: true));
    }

    [Test]
    public async Task Can_Publish_MixedBranch_2()
    {
        var (iRoot, ii1, iv11) = await Can_Publish_Mixed_Branch();

        var r = (await ContentService.PublishBranchAsync(iRoot, PublishBranchFilter.Default, ["de", "ru"], Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();
        AssertPublishResults(r, x => x.Content.Name, "iroot", "ii1", "iv11.de");
        AssertPublishResults(
            r,
            x => x.Result,
            PublishResultType.SuccessPublishAlready,
            PublishResultType.SuccessPublish,
            PublishResultType.SuccessPublishCulture);

        // reload - SaveAndPublishBranch has modified other instances
        Reload(ref ii1);
        Reload(ref iv11);

        // the invariant child has been published
        // the variant child has been published for 'de' and 'ru'
        Assert.AreEqual("changed", ii1.GetValue("ip", published: true));
        Assert.AreEqual("changed", iv11.GetValue("ip", published: true));
        Assert.AreEqual("changed.de", iv11.GetValue("vp", "de", published: true));
        Assert.AreEqual("changed.ru", iv11.GetValue("vp", "ru", published: true));
    }

    [TestCase(PublishBranchFilter.Default)]
    [TestCase(PublishBranchFilter.IncludeUnpublished)]
    [TestCase(PublishBranchFilter.ForceRepublish)]
    [TestCase(PublishBranchFilter.All)]
    public async Task Can_Publish_Invariant_Branch_With_Force_Options(PublishBranchFilter publishBranchFilter)
    {
        var (iContentType, _) = await CreateTypes();

        // Create content (published root, published child, unpublished child, changed child).
        IContent iRoot = new Content("iroot", -1, iContentType);
        iRoot.SetValue("ip", "iroot");
        await ContentService.SaveAsync(iRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(iRoot, iRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        IContent ii1 = new Content("ii1", iRoot, iContentType);
        ii1.SetValue("ip", "vii1");
        await ContentService.SaveAsync(ii1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(ii1, ii1.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        IContent ii2 = new Content("ii2", iRoot, iContentType);
        ii2.SetValue("ip", "vii2");
        await ContentService.SaveAsync(ii2, Constants.Security.SuperUserKey, null, CancellationToken.None);

        IContent ii3 = new Content("ii3", iRoot, iContentType);
        ii3.SetValue("ip", "vii3");
        await ContentService.SaveAsync(ii3, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(ii3, ii3.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        ii3.SetValue("ip", "vii3a");
        await ContentService.SaveAsync(ii3, Constants.Security.SuperUserKey, null, CancellationToken.None);

        var result = (await ContentService.PublishBranchAsync(iRoot, publishBranchFilter, ["*"], Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();

        var expectedContentNames = GetExpectedContentNamesForForceOptions(publishBranchFilter);
        var expectedPublishResultTypes = GetExpectedPublishResultTypesForForceOptions(publishBranchFilter);
        AssertPublishResults(result, x => x.Content.Name, expectedContentNames);
        AssertPublishResults(
            result,
            x => x.Result,
            expectedPublishResultTypes);
    }

    [TestCase(1)]
    [TestCase(2)]
    public async Task Can_Publish_Invariant_Branch_When_Invariant_Culture_Is_Provided_Any_Number_Of_Times(int count)
    {
        var (iContentType, _) = await CreateTypes();

        IContent iRoot = new Content("iroot", -1, iContentType);
        iRoot.SetValue("ip", "iroot");
        await ContentService.SaveAsync(iRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);

        var cultures = Enumerable.Repeat("invariant", count).ToArray();
        var result = (await ContentService.PublishBranchAsync(iRoot, PublishBranchFilter.Default, cultures, Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();

        AssertPublishResults(result, x => x.Content.Name, "iroot");
        AssertPublishResults(result, x => x.Result, PublishResultType.SuccessPublish);
        Assert.IsTrue((await ContentService.GetByIdAsync(iRoot.Key, CancellationToken.None))!.Published);
    }

    [TestCase("*", PublishBranchFilter.Default)]
    [TestCase("*", PublishBranchFilter.IncludeUnpublished)]
    [TestCase("*", PublishBranchFilter.ForceRepublish)]
    [TestCase("*", PublishBranchFilter.All)]
    [TestCase("de", PublishBranchFilter.Default)]
    [TestCase("de", PublishBranchFilter.IncludeUnpublished)]
    [TestCase("de", PublishBranchFilter.ForceRepublish)]
    [TestCase("de", PublishBranchFilter.All)]
    public async Task Can_Publish_Variant_Branch_With_Force_Options(string culture, PublishBranchFilter publishBranchFilter)
    {
        var (_, vContentType) = await CreateTypes();

        // Create content (published root, published child, unpublished child, changed child).
        IContent vRoot = new Content("vroot", -1, vContentType);
        vRoot.SetCultureName("vroot.de", "de");
        vRoot.SetCultureName("vroot.ru", "ru");
        vRoot.SetValue("ip", "vroot");
        vRoot.SetValue("vp", "vroot.de", "de");
        vRoot.SetValue("vp", "vroot.ru", "ru");
        await ContentService.SaveAsync(vRoot, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(vRoot, vRoot.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        IContent iv1 = new Content("iv1", vRoot, vContentType, "de");
        iv1.SetCultureName("iv1.de", "de");
        iv1.SetCultureName("iv1.ru", "ru");
        iv1.SetValue("ip", "iv1");
        iv1.SetValue("vp", "iv1.de", "de");
        iv1.SetValue("vp", "iv1.ru", "ru");
        await ContentService.SaveAsync(iv1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(iv1, iv1.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);

        IContent iv2 = new Content("iv2", vRoot, vContentType, "de");
        iv2.SetCultureName("iv2.de", "de");
        iv2.SetCultureName("iv2.ru", "ru");
        iv2.SetValue("ip", "iv2");
        iv2.SetValue("vp", "iv2.de", "de");
        iv2.SetValue("vp", "iv2.ru", "ru");
        await ContentService.SaveAsync(iv2, Constants.Security.SuperUserKey, null, CancellationToken.None);

        // When testing with a specific culture, publish the other one, so we can test that
        // the specified unpublished culture is handled correctly.
        if (culture != "*")
        {
            await ContentService.PublishAsync(iv2, ["ru"], Constants.Security.SuperUserKey, CancellationToken.None);
        }

        IContent iv3 = new Content("iv3", vRoot, vContentType, "de");
        iv3.SetCultureName("iv3.de", "de");
        iv3.SetCultureName("iv3.ru", "ru");
        iv3.SetValue("ip", "iv3");
        iv3.SetValue("vp", "iv3.de", "de");
        iv3.SetValue("vp", "iv3.ru", "ru");
        await ContentService.SaveAsync(iv3, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(iv3, iv3.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
        iv3.SetValue("ip", "iv3a");
        iv3.SetValue("vp", "iv3a.de", "de");
        iv3.SetValue("vp", "iv3a.ru", "ru");
        await ContentService.SaveAsync(iv3, Constants.Security.SuperUserKey, null, CancellationToken.None);

        var cultures = culture == "*" ? vRoot.AvailableCultures.ToArray() : new[] { culture };
        var result = (await ContentService.PublishBranchAsync(vRoot, publishBranchFilter, cultures, Constants.Security.SuperUserKey, CancellationToken.None)).ToArray();

        var expectedContentNames = GetExpectedContentNamesForForceOptions(publishBranchFilter, true);
        var expectedPublishResultTypes = GetExpectedPublishResultTypesForForceOptions(publishBranchFilter, true);
        AssertPublishResults(result, x => x.Content.Name, expectedContentNames);
        AssertPublishResults(
            result,
            x => x.Result,
            expectedPublishResultTypes);
    }

    private static string[] GetExpectedContentNamesForForceOptions(PublishBranchFilter options, bool isVariant = false)
    {
        var rootName = isVariant ? "vroot.de" : "iroot";
        var childPrefix = isVariant ? "iv" : "ii";
        var childSuffix = isVariant ? ".de" : string.Empty;
        if (options.HasFlag(PublishBranchFilter.IncludeUnpublished))
        {
            return [rootName, $"{childPrefix}1{childSuffix}", $"{childPrefix}2{childSuffix}", $"{childPrefix}3{childSuffix}"];
        }

        return [rootName, $"{childPrefix}1{childSuffix}", $"{childPrefix}3{childSuffix}"];
    }

    private static PublishResultType[] GetExpectedPublishResultTypesForForceOptions(PublishBranchFilter options, bool isVariant = false)
    {
        var successPublish = isVariant ? PublishResultType.SuccessPublishCulture : PublishResultType.SuccessPublish;
        if (options.HasFlag(PublishBranchFilter.IncludeUnpublished) && options.HasFlag(PublishBranchFilter.ForceRepublish))
        {
            return [successPublish,
                    successPublish,
                    successPublish,
                    successPublish];
        }

        if (options.HasFlag(PublishBranchFilter.IncludeUnpublished))
        {
            return [PublishResultType.SuccessPublishAlready,
                    PublishResultType.SuccessPublishAlready,
                    successPublish,
                    successPublish];
        }

        if (options.HasFlag(PublishBranchFilter.ForceRepublish))
        {
            return [successPublish,
                    successPublish,

                    successPublish];
        }

        return [PublishResultType.SuccessPublishAlready,
                PublishResultType.SuccessPublishAlready,
                successPublish];
    }

    private void AssertPublishResults<T>(PublishResult[] values, Func<PublishResult, T> getter, params T[] expected)
    {
        if (expected.Length != values.Length)
        {
            Console.WriteLine(string.Join(", ", values.Select(x => getter(x).ToString())));
        }

        Assert.AreEqual(expected.Length, values.Length);

        for (var i = 0; i < values.Length; i++)
        {
            var value = getter(values[i]);
            Assert.AreEqual(expected[i], value, $"Expected {expected[i]} at {i} but got {value}.");
        }
    }

    private void Reload(ref IContent document)
        => document = ContentService.GetByIdAsync(document.Key, CancellationToken.None).GetAwaiter().GetResult();

    private async Task<(IContentType IContentType, IContentType VContentType)> CreateTypes()
    {
        var langDe = new Language("de", "German") { IsDefault = true };
        await LanguageService.CreateAsync(langDe, Constants.Security.SuperUserKey);
        var langRu = new Language("ru", "Russian");
        await LanguageService.CreateAsync(langRu, Constants.Security.SuperUserKey);
        var langEs = new Language("es", "Spanish");
        await LanguageService.CreateAsync(langEs, Constants.Security.SuperUserKey);

        var iContentType = new ContentType(ShortStringHelper, -1)
        {
            Alias = "ict",
            Name = "Invariant Content Type",
            Variations = ContentVariation.Nothing
        };
        iContentType.AddPropertyType(
            new PropertyType(
                ShortStringHelper,
                Constants.PropertyEditors.Aliases.TextBox,
                ValueStorageType.Nvarchar,
                "ip")
            { Variations = ContentVariation.Nothing });
        await ContentTypeService.CreateAsync(iContentType, Constants.Security.SuperUserKey);

        var vContentType = new ContentType(ShortStringHelper, -1)
        {
            Alias = "vct",
            Name = "Variant Content Type",
            Variations = ContentVariation.Culture
        };
        vContentType.AddPropertyType(
            new PropertyType(
                ShortStringHelper,
                Constants.PropertyEditors.Aliases.TextBox,
                ValueStorageType.Nvarchar,
                "ip")
            { Variations = ContentVariation.Nothing });
        vContentType.AddPropertyType(
            new PropertyType(
                ShortStringHelper,
                Constants.PropertyEditors.Aliases.TextBox,
                ValueStorageType.Nvarchar,
                "vp")
            { Variations = ContentVariation.Culture });
        await ContentTypeService.CreateAsync(vContentType, Constants.Security.SuperUserKey);
        return (iContentType, vContentType);
    }

    private async Task<IEnumerable<PublishResult>> PublishInvariantBranchAsync(IContent content, PublishBranchFilter publishBranchFilter, int method)
    {
        // ReSharper disable RedundantArgumentDefaultValue
        // ReSharper disable ArgumentsStyleOther
        switch (method)
        {
            case 1:
                return await ContentService.PublishBranchAsync(content, publishBranchFilter, content.AvailableCultures.ToArray(), Constants.Security.SuperUserKey, CancellationToken.None);
            case 2:
                return await ContentService.PublishBranchAsync(content, publishBranchFilter, cultures: ["*"], Constants.Security.SuperUserKey, CancellationToken.None);
            case 3:
                return await ContentService.PublishBranchAsync(content, publishBranchFilter, cultures: Array.Empty<string>(), Constants.Security.SuperUserKey, CancellationToken.None);
            default:
                throw new ArgumentOutOfRangeException(nameof(method));
        }

        // ReSharper restore RedundantArgumentDefaultValue
        // ReSharper restore ArgumentsStyleOther
    }
}
