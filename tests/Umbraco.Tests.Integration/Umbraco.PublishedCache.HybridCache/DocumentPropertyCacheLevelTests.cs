using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.ContentTypeEditing;
using Umbraco.Cms.Tests.Common.Builders;

namespace Umbraco.Cms.Tests.Integration.Umbraco.PublishedCache.HybridCache;

public class DocumentPropertyCacheLevelTests : PropertyCacheLevelTestsBase
{
    private static readonly Guid _documentKey = new("9A526E75-DE41-4A81-8883-3E63F11A388D");

    private IDocumentCacheService DocumentCacheService => GetRequiredService<IDocumentCacheService>();

    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IContentTypeEditingService ContentTypeEditingService => GetRequiredService<IContentTypeEditingService>();

    [SetUp]
    public async Task SetUpTest()
    {
        PropertyValueLevelDetectionTestsConverter.Reset();

        var contentTypeCreateModel = ContentTypeEditingBuilder.CreateSimpleContentType();
        var contentTypeAttempt = await ContentTypeEditingService.CreateAsync(contentTypeCreateModel, Constants.Security.SuperUserKey);
        Assert.That(contentTypeAttempt.Success, Is.True);

        var contentCreateModel = ContentEditingBuilder.CreateSimpleContent(contentTypeAttempt.Result.Key);
        contentCreateModel.Key = _documentKey;
        var contentAttempt = await ContentEditingService.CreateAsync(contentCreateModel, Constants.Security.SuperUserKey);
        Assert.That(contentAttempt.Success, Is.True);

        await PublishPage(_documentKey, Constants.System.InvariantCulture);
    }

    [TestCase(PropertyCacheLevel.None, false, 1, 10)]
    [TestCase(PropertyCacheLevel.None, true, 2, 10)]
    [TestCase(PropertyCacheLevel.Element, false, 1, 1)]
    [TestCase(PropertyCacheLevel.Element, true, 2, 2)]
    [TestCase(PropertyCacheLevel.Elements, false, 1, 1)]
    [TestCase(PropertyCacheLevel.Elements, true, 2, 2)]
    public async Task Property_Value_Conversion_Respects_Property_Cache_Level(PropertyCacheLevel cacheLevel, bool preview, int expectedSourceConverts, int expectedInterConverts)
    {
        PropertyValueLevelDetectionTestsConverter.SetCacheLevel(cacheLevel);

        var publishedContent1 = await DocumentCacheService.GetByKeyAsync(_documentKey, preview);
        Assert.That(publishedContent1, Is.Not.Null);

        var publishedContent2 = await DocumentCacheService.GetByKeyAsync(_documentKey, preview);
        Assert.That(publishedContent2, Is.Not.Null);

        if (preview)
        {
            Assert.That(publishedContent2, Is.Not.SameAs(publishedContent1));
        }
        else
        {
            Assert.That(publishedContent2, Is.SameAs(publishedContent1));
        }

        var titleValue1 = publishedContent1.Value<string>("title");
        Assert.That(titleValue1, Is.Not.Null);

        var titleValue2 = publishedContent2.Value<string>("title");
        Assert.That(titleValue2, Is.Not.Null);

        Assert.That(titleValue2, Is.EqualTo(titleValue1));

        // fetch title values 10 times in total, 5 times from each published content instance
        titleValue1 = publishedContent1.Value<string>("title");
        titleValue1 = publishedContent1.Value<string>("title");
        titleValue1 = publishedContent1.Value<string>("title");
        titleValue1 = publishedContent1.Value<string>("title");

        titleValue2 = publishedContent2.Value<string>("title");
        titleValue2 = publishedContent2.Value<string>("title");
        titleValue2 = publishedContent2.Value<string>("title");
        titleValue2 = publishedContent2.Value<string>("title");

        Assert.That(PropertyValueLevelDetectionTestsConverter.SourceConverts, Is.EqualTo(expectedSourceConverts));
        Assert.That(PropertyValueLevelDetectionTestsConverter.InterConverts, Is.EqualTo(expectedInterConverts));
    }

    [TestCase(PropertyCacheLevel.None, false)]
    [TestCase(PropertyCacheLevel.None, true)]
    [TestCase(PropertyCacheLevel.Element, false)]
    [TestCase(PropertyCacheLevel.Element, true)]
    [TestCase(PropertyCacheLevel.Elements, false)]
    [TestCase(PropertyCacheLevel.Elements, true)]
    public async Task Property_Value_Conversion_Is_Triggered_After_Cache_Refresh(PropertyCacheLevel cacheLevel, bool preview)
    {
        PropertyValueLevelDetectionTestsConverter.SetCacheLevel(cacheLevel);

        var publishedContent1 = await DocumentCacheService.GetByKeyAsync(_documentKey, preview);
        Assert.That(publishedContent1, Is.Not.Null);

        var titleValue1 = publishedContent1.Value<string>("title");
        Assert.That(titleValue1, Is.Not.Null);

        // re-publish the page to trigger a cache refresh for the page
        await PublishPage(_documentKey, Constants.System.InvariantCulture);

        var publishedContent2 = await DocumentCacheService.GetByKeyAsync(_documentKey, preview);
        Assert.That(publishedContent2, Is.Not.Null);

        Assert.That(publishedContent2, Is.Not.SameAs(publishedContent1));

        var titleValue2 = publishedContent2.Value<string>("title");
        Assert.That(titleValue2, Is.Not.Null);

        Assert.That(titleValue2, Is.EqualTo(titleValue1));

        // expect conversions for each published content instance, due to the cache refresh
        Assert.That(PropertyValueLevelDetectionTestsConverter.SourceConverts, Is.EqualTo(2));
        Assert.That(PropertyValueLevelDetectionTestsConverter.InterConverts, Is.EqualTo(2));
    }

    [TestCase(PropertyCacheLevel.Element, false)]
    [TestCase(PropertyCacheLevel.Element, true)]
    [TestCase(PropertyCacheLevel.Elements, false)]
    [TestCase(PropertyCacheLevel.Elements, true)]
    public async Task Invariant_Property_Values_Are_Cached_Per_Context_Culture(PropertyCacheLevel cacheLevel, bool preview)
    {
        PropertyValueLevelDetectionTestsConverter.SetCacheLevel(cacheLevel);
        var publishedContent = await DocumentCacheService.GetByKeyAsync(_documentKey, preview);
        Assert.That(publishedContent, Is.Not.Null);

        var variationContextAccessor = GetRequiredService<IVariationContextAccessor>();
        VariationContext? originalContext = variationContextAccessor.VariationContext;
        // EN-US checks casing for the inline value of the first culture, NL-nl for a dictionary entry.
        string[] cultures = ["en-US", "nl-NL", "en-US", "EN-US", "NL-nl"];
        var conversionCounts = new List<int>(cultures.Length);

        try
        {
            foreach (string culture in cultures)
            {
                variationContextAccessor.VariationContext = new VariationContext(culture);
                Assert.That(publishedContent!.Value<string>("title"), Is.Not.Null);
                conversionCounts.Add(PropertyValueLevelDetectionTestsConverter.InterConverts);
            }
        }
        finally
        {
            variationContextAccessor.VariationContext = originalContext;
        }

        Assert.That(conversionCounts, Is.EqualTo(new[] { 1, 2, 2, 2, 2 }));
        Assert.That(PropertyValueLevelDetectionTestsConverter.SourceConverts, Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Explicit_Culture_Reads_Cache_Values_Per_Context_Culture(bool preview)
    {
        PropertyValueLevelDetectionTestsConverter.SetCacheLevel(PropertyCacheLevel.Elements);
        Guid documentKey = await CreatePublishedVariantPageAsync();
        var publishedContent = await DocumentCacheService.GetByKeyAsync(documentKey, preview);
        Assert.That(publishedContent, Is.Not.Null);
        IPublishedProperty? title = publishedContent!.GetProperty("title");
        Assert.That(title, Is.Not.Null);

        var variationContextAccessor = GetRequiredService<IVariationContextAccessor>();
        VariationContext? originalContext = variationContextAccessor.VariationContext;

        try
        {
            variationContextAccessor.VariationContext = new VariationContext("en-US");
            Assert.That(title!.GetValue("nl-NL"), Is.EqualTo("Dutch title"));

            variationContextAccessor.VariationContext = new VariationContext("nl-NL");
            Assert.That(title.GetValue(), Is.EqualTo("Dutch title"));
            Assert.That(PropertyValueLevelDetectionTestsConverter.InterConverts, Is.EqualTo(2));
        }
        finally
        {
            variationContextAccessor.VariationContext = originalContext;
        }
    }

    private async Task<Guid> CreatePublishedVariantPageAsync()
    {
        var languageAttempt = await GetRequiredService<ILanguageService>().CreateAsync(
            new Language("nl-NL", "Dutch"),
            Constants.Security.SuperUserKey);
        Assert.That(languageAttempt.Success, Is.True);

        var contentType = ContentTypeEditingBuilder.CreateSimpleContentType("variantPage");
        contentType.VariesByCulture = true;
        var title = contentType.Properties.Single();
        title.VariesByCulture = true;
        // The builder recreates Properties on each enumeration, so keep the changed instance.
        contentType.Properties = [title];
        var contentTypeAttempt = await ContentTypeEditingService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        Assert.That(contentTypeAttempt.Success, Is.True);

        var content = ContentEditingBuilder.CreateContentWithTwoVariantProperties(
            contentTypeAttempt.Result.Key,
            "en-US",
            "nl-NL",
            "title",
            "English title");
        content.Properties.Single(property => property.Culture == "nl-NL").Value = "Dutch title";
        var contentAttempt = await ContentEditingService.CreateAsync(content, Constants.Security.SuperUserKey);
        Assert.That(contentAttempt.Success, Is.True, contentAttempt.Status.ToString());

        Guid documentKey = contentAttempt.Result.Content.Key;
        await PublishPage(documentKey, "en-US", "nl-NL");
        return documentKey;
    }

    private async Task PublishPage(Guid documentKey, params string[] cultures)
    {
        var publishAttempt = await ContentPublishingService.PublishAsync(
            documentKey,
            cultures.Select(culture => new CulturePublishScheduleModel { Culture = culture }).ToArray(),
            Constants.Security.SuperUserKey);
        Assert.That(publishAttempt.Success, Is.True, publishAttempt.Status.ToString());
    }
}
