using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Configuration;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Integration.Testing.Search;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

/// <summary>
/// Verifies that culture variant media is indexed per culture and segment.
/// </summary>
public class VariantMediaTests : ContentBaseTestBase
{
    private const string PublishedMediaIndexAlias = "Umb_PublishedVariantMedia_Test";
    private const string DraftMediaIndexAlias = "Umb_DraftVariantMedia_Test";

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);

        builder.Services.Configure<IndexOptions>(options =>
        {
            options.RegisterContentIndex<IIndexer, ISearcher, IPublishedContentChangeStrategy>(PublishedMediaIndexAlias, UmbracoObjectTypes.Media);
            options.RegisterContentIndex<IIndexer, ISearcher, IDraftContentChangeStrategy>(DraftMediaIndexAlias, UmbracoObjectTypes.Media);
        });
    }

    [SetUp]
    public async Task SetupLanguages()
        => await GetRequiredService<ILanguageService>().CreateAsync(
            new LanguageBuilder().WithCultureInfo("da-DK").Build(),
            Constants.Security.SuperUserKey);

    [TestCase(PublishedMediaIndexAlias)]
    [TestCase(DraftMediaIndexAlias)]
    public async Task Culture_Variant_Media_Is_Indexed_Per_Culture(string indexAlias)
    {
        IMedia media = await CreateMediaAsync(ContentVariation.Culture);

        TestIndexDocument document = IndexerAndSearcher.Dump(indexAlias).Single(d => d.Id == media.Key);

        IndexField[] nameFields = document.Fields.Where(f => f.FieldName == Constants.Search.FieldNames.Name).ToArray();
        IndexField[] titleFields = document.Fields.Where(f => f.FieldName == "title").ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(document.Variations.Select(v => v.Culture), Is.EquivalentTo(new[] { "en-US", "da-DK" }));
            Assert.That(nameFields.SingleOrDefault(f => f.Culture.InvariantEquals("en-US"))?.Value.TextsR1?.SingleOrDefault(), Is.EqualTo("Media EN"));
            Assert.That(nameFields.SingleOrDefault(f => f.Culture.InvariantEquals("da-DK"))?.Value.TextsR1?.SingleOrDefault(), Is.EqualTo("Media DA"));
            Assert.That(titleFields.SingleOrDefault(f => f.Culture.InvariantEquals("en-US"))?.Value.Texts?.SingleOrDefault(), Is.EqualTo("Title EN"));
            Assert.That(titleFields.SingleOrDefault(f => f.Culture.InvariantEquals("da-DK"))?.Value.Texts?.SingleOrDefault(), Is.EqualTo("Title DA"));
        });
    }

    [Test]
    public async Task Culture_And_Segment_Variant_Media_Is_Indexed_Per_Culture_And_Segment()
    {
        IMedia media = await CreateMediaAsync(ContentVariation.CultureAndSegment);

        TestIndexDocument document = IndexerAndSearcher.Dump(PublishedMediaIndexAlias).Single(d => d.Id == media.Key);

        Assert.That(
            document.Variations.Select(v => (v.Culture, v.Segment)),
            Is.EquivalentTo(new[] { ("en-US", (string?)null), ("en-US", "segment-1"), ("da-DK", null), ("da-DK", "segment-1") }));
    }

    [TestCase(PublishedMediaIndexAlias)]
    [TestCase(DraftMediaIndexAlias)]
    public async Task Deleting_A_Language_Removes_It_From_Indexed_Media(string indexAlias)
    {
        IMedia media = await CreateMediaAsync(ContentVariation.Culture);
        Assert.That(
            IndexerAndSearcher.Dump(indexAlias).Single(d => d.Id == media.Key).Variations.Select(v => v.Culture),
            Is.EquivalentTo(new[] { "en-US", "da-DK" }));

        await GetRequiredService<ILanguageService>().DeleteAsync("da-DK", Constants.Security.SuperUserKey);

        Assert.That(
            IndexerAndSearcher.Dump(indexAlias).Single(d => d.Id == media.Key).Variations.Select(v => v.Culture),
            Is.EquivalentTo(new[] { "en-US" }));
    }

    private async Task<IMedia> CreateMediaAsync(ContentVariation variation)
    {
        IMediaType mediaType = new MediaTypeBuilder()
            .WithAlias("variantMedia")
            .AddPropertyGroup()
                .WithName("Group")
                .AddPropertyType()
                    .WithAlias("title")
                    .WithVariations(variation)
                    .WithDataTypeId(Constants.DataTypes.Textbox)
                    .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                    .Done()
                .Done()
            .Build();
        mediaType.AllowedAsRoot = true;
        mediaType.Variations = variation;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        IMedia media = MediaService.CreateMedia("ignored", Constants.System.Root, mediaType.Alias);
        media.SetCultureName("Media EN", "en-US");
        media.SetCultureName("Media DA", "da-DK");
        media.SetValue("title", "Title EN", "en-US");
        media.SetValue("title", "Title DA", "da-DK");
        if (variation.VariesBySegment())
        {
            media.SetValue("title", "Title EN segment", "en-US", "segment-1");
            media.SetValue("title", "Title DA segment", "da-DK", "segment-1");
        }

        MediaService.Save(media);
        return media;
    }
}
