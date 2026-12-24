using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

internal sealed class PublishedUrlInfoProviderTests : PublishedUrlInfoProviderTestsBase
{
    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IDomainService DomainService => GetRequiredService<IDomainService>();

    public static void ConfigureHideTopLevelNodeFalse(IUmbracoBuilder builder)
        => builder.Services.Configure<GlobalSettings>(x => x.HideTopLevelNodeFromPath = false);

    [Test]
    public async Task Invariant_Content_Without_Domain_Returns_Only_Default_Language_Url()
    {
        // Arrange: Add a second language (Danish) alongside the default English
        var danishLanguage = new LanguageBuilder()
            .WithCultureInfo("da-DK")
            .WithCultureName("Danish")
            .Build();
        await LanguageService.CreateAsync(danishLanguage, Constants.Security.SuperUserKey);

        // The base class creates invariant content (ContentType doesn't vary by culture)
        // Publish the root content
        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);

        // Act: Get all URLs for the invariant content
        var urls = await PublishedUrlInfoProvider.GetAllAsync(Textpage);

        // Assert: Invariant content should only return ONE URL (for the default language)
        // not multiple URLs for each configured language
        Assert.That(urls.Count, Is.EqualTo(1), "Invariant content should only return one URL for the default language, not URLs for all configured languages");
        Assert.That(urls.First().Url, Is.Not.Null);
        Assert.That(urls.First().Culture, Is.EqualTo("en-US"), "The URL should be for the default language (en-US)");
    }

    [Test]
    public async Task Can_Ignore_Requested_Culture_For_Invariant_Content()
    {
        // Arrange: Add a second language (Danish) alongside the default English
        var danishLanguage = new LanguageBuilder()
            .WithCultureInfo("da-DK")
            .WithCultureName("Danish")
            .Build();
        await LanguageService.CreateAsync(danishLanguage, Constants.Security.SuperUserKey);

        // The base class creates invariant content
        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);

        // Act: request with and without a culture
        var allUrls = await PublishedUrlInfoProvider.GetAllAsync(Textpage);
        var cultureScopedUrls = await PublishedUrlInfoProvider.GetAllAsync(Textpage, "da-DK");

        // Assert: invariant content ignores the requested culture and returns the same urls
        Assert.That(
            cultureScopedUrls.Select(x => x.Url?.ToString()),
            Is.EquivalentTo(allUrls.Select(x => x.Url?.ToString())));
    }

    [Test]
    public async Task Invariant_Content_Under_Non_Default_Language_Domain_Returns_Only_Domain_Url()
    {
        // Arrange: Add a second language (Danish) alongside the default English
        var danishLanguage = new LanguageBuilder()
            .WithCultureInfo("da-DK")
            .WithCultureName("Danish")
            .Build();
        await LanguageService.CreateAsync(danishLanguage, Constants.Security.SuperUserKey);

        // Publish the branch (invariant content from base class)
        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);

        // Assign a domain with the non-default culture (da-DK) to the root node
        var updateDomainResult = await DomainService.UpdateDomainsAsync(
            Textpage.Key,
            new DomainsUpdateModel
            {
                Domains = [new DomainModel { DomainName = "test.dk", IsoCode = "da-DK" }],
            });
        Assert.That(updateDomainResult.Success, Is.True, "Domain assignment should succeed");

        // Act: Get all URLs for a child of the root with the da-DK domain
        var urls = await PublishedUrlInfoProvider.GetAllAsync(Subpage);

        // Assert: Should contain only the da-DK domain URL, not the default culture fallback
        Assert.That(urls.Count, Is.EqualTo(1), "Should return exactly one URL (the domain-based URL)");
        Assert.That(urls.First().Url, Is.Not.Null);
        Assert.That(urls.First().Culture, Is.EqualTo("da-DK"), "The URL should be for the domain culture (da-DK)");
        Assert.That(urls.First().Url!.Host, Is.EqualTo("test.dk"), "The URL should use the assigned domain");
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureHideTopLevelNodeFalse))]
    public async Task Two_Items_In_Level_1_With_Same_Name_Will_Not_Have_Conflicting_Routes_When_HideTopLevel_False()
    {
        // Create a second root
        var secondRoot = ContentBuilder.CreateSimpleContent(ContentType, "Second Root", null);
        var contentSchedule = ContentScheduleCollection.CreateWithEntry(DateTime.UtcNow.AddMinutes(-5), null);
        ContentService.Save(secondRoot, -1, contentSchedule);

        // Create a child of second root
        var childOfSecondRoot = ContentBuilder.CreateSimpleContent(ContentType, Subpage.Name, secondRoot);
        childOfSecondRoot.Key = new Guid("FF6654FB-BC68-4A65-8C6C-135567F50BD6");
        ContentService.Save(childOfSecondRoot, -1, contentSchedule);

        // Publish both the main root and the second root with descendants
        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        ContentService.PublishBranch(secondRoot, PublishBranchFilter.IncludeUnpublished, ["*"]);

        var subPageUrls = await PublishedUrlInfoProvider.GetAllAsync(Subpage);
        var childOfSecondRootUrls = await PublishedUrlInfoProvider.GetAllAsync(childOfSecondRoot);

        Assert.That(subPageUrls.Count, Is.EqualTo(1));
        Assert.That(subPageUrls.First().Url, Is.Not.Null);
        Assert.That(subPageUrls.First().Url!.ToString(), Is.EqualTo("/textpage/text-page-1/"));
        Assert.That(subPageUrls.First().Provider, Is.EqualTo(Constants.UrlProviders.Content));

        Assert.That(childOfSecondRootUrls.Count, Is.EqualTo(1));
        Assert.That(childOfSecondRootUrls.First().Url, Is.Not.Null);
        Assert.That(childOfSecondRootUrls.First().Url!.ToString(), Is.EqualTo("/second-root/text-page-1/"));
        Assert.That(childOfSecondRootUrls.First().Provider, Is.EqualTo(Constants.UrlProviders.Content));
    }

    [Test]
    public async Task Two_Items_In_Level_1_With_Same_Name_Will_Have_Conflicting_Routes()
    {
        // Create a second root
        var secondRoot = ContentBuilder.CreateSimpleContent(ContentType, "Second Root", null);
        var contentSchedule = ContentScheduleCollection.CreateWithEntry(DateTime.UtcNow.AddMinutes(-5), null);
        ContentService.Save(secondRoot, -1, contentSchedule);

        // Create a child of second root
        var childOfSecondRoot = ContentBuilder.CreateSimpleContent(ContentType, Subpage.Name, secondRoot);
        childOfSecondRoot.Key = new Guid("FF6654FB-BC68-4A65-8C6C-135567F50BD6");
        ContentService.Save(childOfSecondRoot, -1, contentSchedule);

        // Publish both the main root and the second root with descendants
        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        ContentService.PublishBranch(secondRoot, PublishBranchFilter.IncludeUnpublished, ["*"]);

        var subPageUrls = await PublishedUrlInfoProvider.GetAllAsync(Subpage);
        var childOfSecondRootUrls = await PublishedUrlInfoProvider.GetAllAsync(childOfSecondRoot);

        // Assert the url of subpage is correct
        Assert.That(subPageUrls.Count, Is.EqualTo(1));
        Assert.That(subPageUrls.First().Url, Is.Not.Null);
        Assert.That(subPageUrls.First().Url!.ToString(), Is.EqualTo("/text-page-1/"));
        Assert.That(subPageUrls.First().Provider, Is.EqualTo(Constants.UrlProviders.Content));
        Assert.That(DocumentUrlService.GetDocumentKeyByRoute("/text-page-1/", "en-US", null, false), Is.EqualTo(Subpage.Key));

        // Assert the url of child of second root is not exposed
        Assert.That(childOfSecondRootUrls.Count, Is.EqualTo(1));
        Assert.That(childOfSecondRootUrls.First().Url, Is.Null);
        Assert.That(childOfSecondRootUrls.First().Message, Does.Contain("Textpage > Text Page 1"), "The colliding document should be reported by its path.");
        Assert.That(childOfSecondRootUrls.First().Provider, Is.EqualTo(Constants.UrlProviders.Content));

        // Ensure the url without hide top level is not finding the child of second root
        Assert.That(DocumentUrlService.GetDocumentKeyByRoute("/second-root/text-page-1/", "en-US", null, false), Is.Not.EqualTo(childOfSecondRoot.Key));
    }

    [Test]
    public async Task Cannot_Get_Url_For_Non_Default_Culture_Without_Hostname_And_Reports_The_Language()
    {
        var danishLanguage = new LanguageBuilder().WithCultureInfo("da-DK").WithCultureName("Danish").Build();
        await LanguageService.CreateAsync(danishLanguage, Constants.Security.SuperUserKey);
        IContentType variantType = await CreateVariantContentTypeAsync();

        var rootPage = new ContentBuilder().WithContentType(variantType).WithCultureName("da-DK", "Forside").Build();
        ContentService.Save(rootPage, -1);
        ContentService.PublishBranch(rootPage, PublishBranchFilter.IncludeUnpublished, ["da-DK"]);

        var urls = await PublishedUrlInfoProvider.GetAllAsync(rootPage, "da-DK");

        UrlInfo info = urls.Single();
        Assert.That(info.Url, Is.Null);
        Assert.That(
            info.Message,
            Is.EqualTo(GetRequiredService<ILocalizedTextService>().Localize("content", "routeErrorNoDomainForCulture", ["Danish"])));
    }

    [Test]
    public async Task Cannot_Get_Url_When_Ancestor_Is_Unpublished_In_Culture_And_Reports_The_Ancestor()
    {
        var danishLanguage = new LanguageBuilder().WithCultureInfo("da-DK").WithCultureName("Danish").Build();
        await LanguageService.CreateAsync(danishLanguage, Constants.Security.SuperUserKey);
        IContentType variantType = await CreateVariantContentTypeAsync();

        var rootPage = new ContentBuilder().WithContentType(variantType).WithCultureName("en-US", "Root Page").WithCultureName("da-DK", "Forside").Build();
        ContentService.Save(rootPage, -1);
        var childPage = new ContentBuilder().WithContentType(variantType).WithParent(rootPage).WithCultureName("en-US", "Child Page").WithCultureName("da-DK", "Underside").Build();
        ContentService.Save(childPage, -1);
        ContentService.PublishBranch(rootPage, PublishBranchFilter.IncludeUnpublished, ["en-US", "da-DK"]);
        ContentService.Unpublish(rootPage, "en-US");

        // Re-read the child so its publish state reflects the branch publish, not the pre-publish in-memory instance.
        IContent publishedChild = ContentService.GetById(childPage.Key)!;
        var urls = await PublishedUrlInfoProvider.GetAllAsync(publishedChild, "en-US");

        UrlInfo info = urls.Single();
        Assert.That(info.Url, Is.Null);
        Assert.That(
            info.Message,
            Is.EqualTo(GetRequiredService<ILocalizedTextService>().Localize("content", "parentCultureNotPublished", ["Root Page"])));
    }

    [Test]
    public async Task Can_Treat_Invariant_Ancestor_As_Published_In_Every_Culture()
    {
        var danishLanguage = new LanguageBuilder().WithCultureInfo("da-DK").WithCultureName("Danish").Build();
        await LanguageService.CreateAsync(danishLanguage, Constants.Security.SuperUserKey);
        IContentType variantType = await CreateVariantContentTypeAsync();

        // A variant child, published only in the non-default culture, under the fixture's invariant root.
        ContentService.PublishBranch(Textpage, PublishBranchFilter.IncludeUnpublished, ["*"]);
        var childPage = new ContentBuilder().WithContentType(variantType).WithParent(Textpage).WithCultureName("da-DK", "Underside").Build();
        ContentService.Save(childPage, -1);
        ContentService.Publish(childPage, ["da-DK"]);

        var urls = await PublishedUrlInfoProvider.GetAllAsync(ContentService.GetById(childPage.Key)!, "da-DK");

        // The invariant root must not be reported as unpublished in the culture; the real reason is the missing hostname.
        UrlInfo info = urls.Single();
        Assert.That(info.Url, Is.Null);
        Assert.That(
            info.Message,
            Is.EqualTo(GetRequiredService<ILocalizedTextService>().Localize("content", "routeErrorNoDomainForCulture", ["Danish"])));
    }

    private async Task<IContentType> CreateVariantContentTypeAsync()
    {
        var template = TemplateBuilder.CreateTextPageTemplate("variantTemplate");
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);
        var contentType = new ContentTypeBuilder()
            .WithAlias("variantPage")
            .WithName("Variant Page")
            .WithContentVariation(ContentVariation.Culture)
            .WithAllowAsRoot(true)
            .WithDefaultTemplateId(template.Id)
            .Build();
        contentType.AllowedContentTypes = [new ContentTypeSort(contentType.Key, 0, contentType.Alias)];
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }
}
