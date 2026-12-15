using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.DeliveryApi.Request;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
public class ApiContentResponseBuilderTests : UmbracoIntegrationTest
{
    private const string PickerAlias = "picker";

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IApiContentResponseBuilder ApiContentResponseBuilder => GetRequiredService<IApiContentResponseBuilder>();

    protected IUmbracoContextAccessor UmbracoContextAccessor => GetRequiredService<IUmbracoContextAccessor>();

    protected IUmbracoContextFactory UmbracoContextFactory => GetRequiredService<IUmbracoContextFactory>();

    protected IVariationContextAccessor VariationContextAccessor => GetRequiredService<IVariationContextAccessor>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.AddUmbracoHybridCache();
        builder.AddDeliveryApi();
    }

    [SetUp]
    public void SetUpTest()
    {
        var httpContextAccessor = GetRequiredService<IHttpContextAccessor>();

        httpContextAccessor.HttpContext = new DefaultHttpContext
        {
            Request =
            {
                Scheme = "https",
                Host = new HostString("localhost"),
                Path = "/",
                QueryString = new QueryString(string.Empty)
            },
            RequestServices = Services
        };
    }

    [Test]
    public async Task ContentBuilder_MapsContentDatesCorrectlyForCultureVariance()
    {
        await GetRequiredService<ILanguageService>().CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

        var contentType = new ContentTypeBuilder()
            .WithAlias("theContentType")
            .WithContentVariation(ContentVariation.Culture)
            .Build();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Content EN")
            .WithCultureName("da-DK", "Content DA")
            .Build();
        await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(content, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);

        Thread.Sleep(200);
        content.SetCultureName("Content DA updated", "da-DK");
        await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await ContentService.PublishAsync(content, ["da-DK"], Constants.Security.SuperUserKey, CancellationToken.None);

        RefreshContentCache();

        UmbracoContextAccessor.Clear();
        var umbracoContext = UmbracoContextFactory.EnsureUmbracoContext().UmbracoContext;
        var publishedContent = umbracoContext.Content.GetById(content.Key);
        Assert.IsNotNull(publishedContent);

        VariationContextAccessor.VariationContext = new VariationContext(culture: "en-US");
        var enResult = ApiContentResponseBuilder.Build(publishedContent);
        Assert.IsNotNull(enResult);

        VariationContextAccessor.VariationContext = new VariationContext(culture: "da-DK");
        var daResult = ApiContentResponseBuilder.Build(publishedContent);
        Assert.IsNotNull(daResult);

        Assert.GreaterOrEqual((daResult.UpdateDate - enResult.UpdateDate).TotalMilliseconds, 200);
    }

    [TestCase("en-US", "nl-NL", false)]
    [TestCase("nl-NL", "en-US", false)]
    [TestCase("en-US", "nl-NL", true)]
    [TestCase("nl-NL", "en-US", true)]
    public async Task ContentBuilder_UsesCurrentCultureForCachedContentPickerValues(string firstCulture, string secondCulture, bool preview)
    {
        Guid ownerKey = await CreateContentPickerOwnerAsync();
        RefreshContentCache();

        if (preview)
        {
            var httpContextAccessor = GetRequiredService<IHttpContextAccessor>();
            httpContextAccessor.HttpContext!.Request.Headers[Constants.DeliveryApi.HeaderNames.Preview] = "true";
        }

        UmbracoContextAccessor.Clear();
        using var contextReference = UmbracoContextFactory.EnsureUmbracoContext();
        // Reuse the owner across cultures because preview caches conversions on the property instance.
        var ownerVersion = contextReference.UmbracoContext.Content.GetById(preview, ownerKey)!;
        Assert.That(ownerVersion, Is.Not.Null);
        Assert.That(ownerVersion.IsDraft(), Is.EqualTo(preview));

        IApiContent firstPick = ReadPick(firstCulture);
        IApiContent secondPick = ReadPick(secondCulture);
        IApiContent firstPickAgain = ReadPick(firstCulture);

        Assert.Multiple(() =>
        {
            AssertPick(firstCulture, firstPick);
            AssertPick(secondCulture, secondPick);
            Assert.That(firstPickAgain, Is.SameAs(firstPick));
        });

        IApiContent ReadPick(string culture)
        {
            VariationContextAccessor.VariationContext = new VariationContext(culture);
            var response = ApiContentResponseBuilder.Build(ownerVersion);
            Assert.That(response, Is.Not.Null, culture);
            Assert.That(response!.Properties[PickerAlias], Is.InstanceOf<IApiContent>(), culture);
            return (IApiContent)response.Properties[PickerAlias]!;
        }

        static void AssertPick(string culture, IApiContent pick)
        {
            bool isEnglish = culture == "en-US";
            Assert.That(pick.Name, Is.EqualTo(isEnglish ? "English target" : "Dutch target"), culture);
            Assert.That(pick.Route.Path, Is.EqualTo(isEnglish ? "/english-target/" : "/dutch-target/"), culture);
        }
    }

    private async Task<Guid> CreateContentPickerOwnerAsync()
    {
        var createLanguage = await GetRequiredService<ILanguageService>().CreateAsync(
            new Language("nl-NL", "Dutch"), Constants.Security.SuperUserKey);
        Assert.That(createLanguage.Success, Is.True);

        var targetType = new ContentTypeBuilder()
            .WithAlias("pickerTarget")
            .WithContentVariation(ContentVariation.Culture)
            .Build();
        Assert.That((await ContentTypeService.CreateAsync(targetType, Constants.Security.SuperUserKey)).Success, Is.True);

        var ownerType = new ContentTypeBuilder().WithAlias("pickerOwner").Build();
        ownerType.AllowedAsRoot = true;
        ownerType.AllowedContentTypes = [new() { Alias = targetType.Alias, Key = targetType.Key }];
        var picker = await GetRequiredService<IDataTypeService>().GetAsync(Constants.DataTypes.Guids.ContentPickerGuid);
        Assert.That(picker, Is.Not.Null);
        ownerType.AddPropertyType(new PropertyType(GetRequiredService<IShortStringHelper>(), picker!, PickerAlias) { Name = "Picker" });
        Assert.That((await ContentTypeService.CreateAsync(ownerType, Constants.Security.SuperUserKey)).Success, Is.True);

        var owner = new ContentBuilder().WithContentType(ownerType).WithName("Picker owner").Build();
        Assert.That((await ContentService.SaveAsync(owner, Constants.Security.SuperUserKey, null, CancellationToken.None)).Success, Is.True);

        var target = new ContentBuilder()
            .WithContentType(targetType)
            .WithParent(owner)
            .WithCultureName("en-US", "English target")
            .WithCultureName("nl-NL", "Dutch target")
            .Build();
        Assert.That((await ContentService.SaveAsync(target, Constants.Security.SuperUserKey, null, CancellationToken.None)).Success, Is.True);

        owner.SetValue(PickerAlias, Udi.Create(Constants.UdiEntityType.Document, target.Key).ToString());
        Assert.That((await ContentService.SaveAsync(owner, Constants.Security.SuperUserKey, null, CancellationToken.None)).Success, Is.True);
        Assert.That((await ContentService.PublishAsync(owner, ["*"], Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That((await ContentService.PublishAsync(target, ["*"], Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        return owner.Key;
    }

    private void RefreshContentCache()
    {
        var refresher = GetRequiredService<ContentCacheRefresher>();
        ContentCacheRefresher.JsonPayload[] payloads =
        [
            new() { ChangeTypes = TreeChangeTypes.RefreshAll }
        ];

        refresher.RefreshInternal(payloads);
        refresher.Refresh(payloads);
    }
}
