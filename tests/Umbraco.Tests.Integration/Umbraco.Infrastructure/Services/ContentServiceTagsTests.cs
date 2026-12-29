// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(
    Database = UmbracoTestOptions.Database.NewSchemaPerTest,
    PublishedRepositoryEvents = true,
    WithApplication = true,
    Logger = UmbracoTestOptions.Logger.Console)]
internal sealed class ContentServiceTagsTests : UmbracoIntegrationTest
{
    [SetUp]
    public new void Setup() => ContentRepositoryBase.ThrowOnWarning = true;

    [TearDown]
    public void Teardown() => ContentRepositoryBase.ThrowOnWarning = false;

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private ITagService TagService => GetRequiredService<ITagService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    private IJsonSerializer Serializer => GetRequiredService<IJsonSerializer>();

    private IConfigurationEditorJsonSerializer ConfigurationEditorJsonSerializer =>
        GetRequiredService<IConfigurationEditorJsonSerializer>();

    public PropertyEditorCollection PropertyEditorCollection => GetRequiredService<PropertyEditorCollection>();

    [Test]
    public async Task TagsCanBeInvariant()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" });
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        content1 = ContentService.GetById(content1.Id);

        var enTags = content1.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();
        Assert.That(enTags, Has.Length.EqualTo(4));
        Assert.That(enTags, Does.Contain("one"));
        Assert.That(enTags.IndexOf("plus"), Is.EqualTo(-1));

        var tagGroups = TagService.GetAllTags().GroupBy(x => x.LanguageId);
        foreach (var tag in TagService.GetAllTags())
        {
            Console.WriteLine($"{tag.Group}:{tag.Text} {tag.LanguageId}");
        }

        Assert.That(tagGroups.Count(), Is.EqualTo(1));
        var enTagGroup = tagGroups.FirstOrDefault(x => x.Key == null);
        Assert.That(enTagGroup, Is.Not.Null);
        Assert.That(enTagGroup.Count(), Is.EqualTo(4));
        Assert.That(enTagGroup.Any(x => x.Text == "one"), Is.True);
        Assert.That(enTagGroup.Any(x => x.Text == "plus"), Is.False);
    }

    [Test]
    public async Task TagsCanBeVariant()
    {
       var language = new LanguageBuilder()
            .WithCultureInfo("fr-FR")
            .Build();
        await LanguageService.CreateAsync(language, Constants.Security.SuperUserKey); // en-US is already there

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType, ContentVariation.Culture);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.SetCultureName("name-fr", "fr-FR");
        content1.SetCultureName("name-en", "en-US");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" },
            culture: "fr-FR");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" },
            culture: "en-US");
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        content1 = ContentService.GetById(content1.Id);

        var frTags = content1.Properties["tags"]
            .GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "fr-FR").ToArray();
        Assert.That(frTags, Has.Length.EqualTo(5));
        Assert.That(frTags, Does.Contain("plus"));
        Assert.That(frTags.IndexOf("one"), Is.EqualTo(-1));

        var enTags = content1.Properties["tags"]
            .GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "en-US").ToArray();
        Assert.That(enTags, Has.Length.EqualTo(4));
        Assert.That(enTags, Does.Contain("one"));
        Assert.That(enTags.IndexOf("plus"), Is.EqualTo(-1));

        var tagGroups = TagService.GetAllTags(culture: "*").GroupBy(x => x.LanguageId);
        foreach (var tag in TagService.GetAllTags())
        {
            Console.WriteLine($"{tag.Group}:{tag.Text} {tag.LanguageId}");
        }

        Assert.That(tagGroups.Count(), Is.EqualTo(2));
        var frTagGroup = tagGroups.FirstOrDefault(x => x.Key == 2);
        Assert.That(frTagGroup, Is.Not.Null);
        Assert.That(frTagGroup.Count(), Is.EqualTo(5));
        Assert.That(frTagGroup.Any(x => x.Text == "plus"), Is.True);
        Assert.That(frTagGroup.Any(x => x.Text == "one"), Is.False);
        var enTagGroup = tagGroups.FirstOrDefault(x => x.Key == 1);
        Assert.That(enTagGroup, Is.Not.Null);
        Assert.That(enTagGroup.Count(), Is.EqualTo(4));
        Assert.That(enTagGroup.Any(x => x.Text == "one"), Is.True);
        Assert.That(enTagGroup.Any(x => x.Text == "plus"), Is.False);
    }

    [Test]
    public async Task TagsCanBecomeVariant()
    {
        var enId = (await LanguageService.GetAsync("en-US"))!.Id;

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        var propertyType = CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" });
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        contentType.Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // no changes
        content1 = ContentService.GetById(content1.Id);

        var tags = content1.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();
        Assert.That(tags, Has.Length.EqualTo(4));
        Assert.That(tags, Does.Contain("one"));
        Assert.That(tags.IndexOf("plus"), Is.EqualTo(-1));

        var tagGroups = TagService.GetAllTags().GroupBy(x => x.LanguageId);
        foreach (var tag in TagService.GetAllTags())
        {
            Console.WriteLine($"{tag.Group}:{tag.Text} {tag.LanguageId}");
        }

        Assert.That(tagGroups.Count(), Is.EqualTo(1));
        var enTagGroup = tagGroups.FirstOrDefault(x => x.Key == null);
        Assert.That(enTagGroup, Is.Not.Null);
        Assert.That(enTagGroup.Count(), Is.EqualTo(4));
        Assert.That(enTagGroup.Any(x => x.Text == "one"), Is.True);
        Assert.That(enTagGroup.Any(x => x.Text == "plus"), Is.False);

        propertyType.Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // changes
        content1 = ContentService.GetById(content1.Id);

        // property value has been moved from invariant to en-US
        tags = content1.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();
        Assert.That(tags, Is.Empty);

        tags = content1.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "en-US")
            .ToArray();
        Assert.That(tags, Has.Length.EqualTo(4));
        Assert.That(tags, Does.Contain("one"));
        Assert.That(tags.IndexOf("plus"), Is.EqualTo(-1));

        // tags have been copied from invariant to en-US
        tagGroups = TagService.GetAllTags(culture: "*").GroupBy(x => x.LanguageId);
        foreach (var tag in TagService.GetAllTags("*"))
        {
            Console.WriteLine($"{tag.Group}:{tag.Text} {tag.LanguageId}");
        }

        Assert.That(tagGroups.Count(), Is.EqualTo(1));

        enTagGroup = tagGroups.FirstOrDefault(x => x.Key == enId);
        Assert.That(enTagGroup, Is.Not.Null);
        Assert.That(enTagGroup.Count(), Is.EqualTo(4));
        Assert.That(enTagGroup.Any(x => x.Text == "one"), Is.True);
        Assert.That(enTagGroup.Any(x => x.Text == "plus"), Is.False);
    }

    [Test]
    public async Task TagsCanBecomeInvariant()
    {
        var language = new LanguageBuilder()
            .WithCultureInfo("fr-FR")
            .Build();
        await LanguageService.CreateAsync(language, Constants.Security.SuperUserKey); // en-US is already there

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType, ContentVariation.Culture);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.SetCultureName("name-fr", "fr-FR");
        content1.SetCultureName("name-en", "en-US");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" },
            culture: "fr-FR");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" },
            culture: "en-US");
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        contentType.Variations = ContentVariation.Nothing;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // changes
        content1 = ContentService.GetById(content1.Id);

        // property value has been moved from en-US to invariant, fr-FR tags are gone
        Assert.That(content1.Properties["tags"]
            .GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "fr-FR"), Is.Empty);
        Assert.That(content1.Properties["tags"]
            .GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "en-US"), Is.Empty);

        var tags = content1.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();
        Assert.That(tags, Has.Length.EqualTo(4));
        Assert.That(tags, Does.Contain("one"));
        Assert.That(tags.IndexOf("plus"), Is.EqualTo(-1));

        // tags have been copied from en-US to invariant, fr-FR tags are gone
        var tagGroups = TagService.GetAllTags(culture: "*").GroupBy(x => x.LanguageId);
        foreach (var tag in TagService.GetAllTags("*"))
        {
            Console.WriteLine($"{tag.Group}:{tag.Text} {tag.LanguageId}");
        }

        Assert.That(tagGroups.Count(), Is.EqualTo(1));

        var enTagGroup = tagGroups.FirstOrDefault(x => x.Key == null);
        Assert.That(enTagGroup, Is.Not.Null);
        Assert.That(enTagGroup.Count(), Is.EqualTo(4));
        Assert.That(enTagGroup.Any(x => x.Text == "one"), Is.True);
        Assert.That(enTagGroup.Any(x => x.Text == "plus"), Is.False);
    }

    [Test]
    public async Task TagsCanBecomeInvariant2()
    {
        var language = new LanguageBuilder()
            .WithCultureInfo("fr-FR")
            .Build();
        await LanguageService.CreateAsync(language, Constants.Security.SuperUserKey); // en-US is already there

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        var propertyType = CreateAndAddTagsPropertyType(contentType, ContentVariation.Culture);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.SetCultureName("name-fr", "fr-FR");
        content1.SetCultureName("name-en", "en-US");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" },
            culture: "fr-FR");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" },
            culture: "en-US");
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        IContent content2 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 2");
        content2.SetCultureName("name-fr", "fr-FR");
        content2.SetCultureName("name-en", "en-US");
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" },
            culture: "fr-FR");
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" },
            culture: "en-US");
        ContentService.Save(content2);
        ContentService.Publish(content2, content2.AvailableCultures.ToArray());

        //// pretend we already have invariant values
        // using (var scope = ScopeProvider.CreateScope())
        // {
        //    scope.Database.Execute("INSERT INTO [cmsTags] ([tag], [group], [languageId]) SELECT DISTINCT [tag], [group], NULL FROM [cmsTags] WHERE [languageId] IS NOT NULL");
        // }

        // this should work
        propertyType.Variations = ContentVariation.Nothing;
        await Assert.ThatAsync(async () => await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey), Throws.Nothing);
    }

    [Test]
    public async Task TagsCanBecomeInvariantByPropertyType()
    {
        var language = new LanguageBuilder()
            .WithCultureInfo("fr-FR")
            .Build();
        await LanguageService.CreateAsync(language, Constants.Security.SuperUserKey); // en-US is already there

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        var propertyType = CreateAndAddTagsPropertyType(contentType, ContentVariation.Culture);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.SetCultureName("name-fr", "fr-FR");
        content1.SetCultureName("name-en", "en-US");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" },
            culture: "fr-FR");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "another", "one" },
            culture: "en-US");
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        propertyType.Variations = ContentVariation.Nothing;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // changes
        content1 = ContentService.GetById(content1.Id);

        // property value has been moved from en-US to invariant, fr-FR tags are gone
        Assert.That(content1.Properties["tags"]
            .GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "fr-FR"), Is.Empty);
        Assert.That(content1.Properties["tags"]
            .GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "en-US"), Is.Empty);

        var tags = content1.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();
        Assert.That(tags, Has.Length.EqualTo(4));
        Assert.That(tags, Does.Contain("one"));
        Assert.That(tags.IndexOf("plus"), Is.EqualTo(-1));

        // tags have been copied from en-US to invariant, fr-FR tags are gone
        var tagGroups = TagService.GetAllTags(culture: "*").GroupBy(x => x.LanguageId);
        foreach (var tag in TagService.GetAllTags("*"))
        {
            Console.WriteLine($"{tag.Group}:{tag.Text} {tag.LanguageId}");
        }

        Assert.That(tagGroups.Count(), Is.EqualTo(1));

        var enTagGroup = tagGroups.FirstOrDefault(x => x.Key == null);
        Assert.That(enTagGroup, Is.Not.Null);
        Assert.That(enTagGroup.Count(), Is.EqualTo(4));
        Assert.That(enTagGroup.Any(x => x.Text == "one"), Is.True);
        Assert.That(enTagGroup.Any(x => x.Text == "plus"), Is.False);
    }

    [Test]
    public async Task TagsCanBecomeInvariantByPropertyTypeAndBackToVariant()
    {
        var frValue = new string[] { "hello", "world", "some", "tags", "plus" };
        var enValue = new string[] { "hello", "world", "another", "one" };

        var language = new LanguageBuilder()
            .WithCultureInfo("fr-FR")
            .Build();
        await LanguageService.CreateAsync(language, Constants.Security.SuperUserKey); // en-US is already there

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        var propertyType = CreateAndAddTagsPropertyType(contentType, ContentVariation.Culture);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.SetCultureName("name-fr", "fr-FR");
        content1.SetCultureName("name-en", "en-US");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            frValue,
            culture: "fr-FR");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            enValue,
            culture: "en-US");
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        propertyType.Variations = ContentVariation.Nothing;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // TODO: This throws due to index violations
        propertyType.Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        Assert.That(Serializer.Deserialize<string[]>(content1.GetValue<string>("tags", "fr-FR")), Is.EqualTo(frValue));
        Assert.That(Serializer.Deserialize<string[]>(content1.GetValue<string>("tags", "en-US")), Is.EqualTo(enValue));
    }

    [Test]
    public async Task TagsAreUpdatedWhenContentIsTrashedAndUnTrashed_One()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" });
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        var content2 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 2");
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content2);
        ContentService.Publish(content2, content2.AvailableCultures.ToArray());

        // verify
        var tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(5));
        var allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(5));

        ContentService.MoveToRecycleBin(content1);
    }

    [Test]
    public async Task TagsAreUpdatedWhenContentIsTrashedAndUnTrashed_All()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "bam" });
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        var content2 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 2");
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content2);
        ContentService.Publish(content2, content2.AvailableCultures.ToArray());

        // verify
        var tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(5));
        var allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(5));

        ContentService.Unpublish(content1);
        ContentService.Unpublish(content2);
    }

    [Test]
    [Ignore("https://github.com/umbraco/Umbraco-CMS/issues/3821 (U4-8442), will need to be fixed.")]
    public async Task TagsAreUpdatedWhenContentIsTrashedAndUnTrashed_Tree()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "plus" });
        ContentService.Save(content1);
        ContentService.Publish(content1, Array.Empty<string>());

        var content2 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 2", content1.Id);
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content2);
        ContentService.Publish(content2, Array.Empty<string>());

        // verify
        var tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(5));
        var allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(5));

        ContentService.MoveToRecycleBin(content1);

        // no more tags
        tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(0));
        tags = TagService.GetTagsForEntity(content2.Id);
        Assert.That(tags.Count(), Is.EqualTo(0));

        // no more tags
        allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(0));

        ContentService.Move(content1, -1);

        Assert.That(content1.Published, Is.False);

        // no more tags
        tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(0));
        tags = TagService.GetTagsForEntity(content2.Id);
        Assert.That(tags.Count(), Is.EqualTo(0));

        // no more tags
        allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(0));

        ContentService.Save(content1);
        ContentService.Publish(content1, Array.Empty<string>());

        Assert.That(content1.Published, Is.True);

        // tags are back
        tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(5));

        // TODO: tag & tree issue
        // when we publish, we 'just' publish the top one and not the ones below = fails
        // what we should do is... NOT clear tags when unpublishing or trashing or...
        // and just update the tag service to NOT return anything related to trashed or
        // unpublished entities (since trashed is set on ALL entities in the trashed branch)
        tags = TagService.GetTagsForEntity(content2.Id); // including that one!
        Assert.That(tags.Count(), Is.EqualTo(4));

        // tags are back
        allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(5));
    }

    [Test]
    public async Task TagsAreUpdatedWhenContentIsUnpublishedAndRePublished()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "bam" });
        ContentService.Save(content1);
        ContentService.Publish(content1, content1.AvailableCultures.ToArray());

        var content2 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 2");
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content2);
        ContentService.Publish(content2, content2.AvailableCultures.ToArray());

        ContentService.Unpublish(content1);
        ContentService.Unpublish(content2);
    }

    [Test]
    [Ignore("https://github.com/umbraco/Umbraco-CMS/issues/3821 (U4-8442), will need to be fixed.")]
    public async Task TagsAreUpdatedWhenContentIsUnpublishedAndRePublished_Tree()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content1 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 1");
        content1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags", "bam" });
        ContentService.Save(content1);
        ContentService.Publish(content1, Array.Empty<string>());

        var content2 = ContentBuilder.CreateSimpleContent(contentType, "Tagged content 2", content1);
        content2.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content2);
        ContentService.Publish(content2, Array.Empty<string>());

        ContentService.Unpublish(content1);

        var tags = TagService.GetTagsForEntity(content1.Id);
        Assert.That(tags.Count(), Is.EqualTo(0));

        // TODO: tag & tree issue
        // when we (un)publish, we 'just' publish the top one and not the ones below = fails
        // see similar note above
        tags = TagService.GetTagsForEntity(content2.Id);
        Assert.That(tags.Count(), Is.EqualTo(0));
        var allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(0));

        ContentService.Publish(content1, Array.Empty<string>());

        tags = TagService.GetTagsForEntity(content2.Id);
        Assert.That(tags.Count(), Is.EqualTo(4));
        allTags = TagService.GetAllContentTags();
        Assert.That(allTags.Count(), Is.EqualTo(5));
    }

    [Test]
    public async Task Create_Tag_Data_Bulk_Publish_Operation()
    {
        // Arrange
        // set configuration
        var dataTypeKey = IdKeyMap.GetKeyForId(1041, UmbracoObjectTypes.DataType).Result;
        var dataType = await DataTypeService.GetAsync(dataTypeKey);
        dataType.ConfigurationData = dataType.Editor!.GetConfigurationEditor()
            .FromConfigurationObject(
                new TagConfiguration { Group = "test", StorageType = TagsStorageType.Csv },
                ConfigurationEditorJsonSerializer);

        // updating the data type with the new configuration
        await DataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey);

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        contentType.AllowedContentTypes =
            new[] { new ContentTypeSort(contentType.Key, 0, contentType.Alias) };

        var content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content);

        var child1 = ContentBuilder.CreateSimpleContent(contentType, "child 1 content", content.Id);
        child1.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello1", "world1", "some1" });
        ContentService.Save(child1);

        var child2 = ContentBuilder.CreateSimpleContent(contentType, "child 2 content", content.Id);
        child2.AssignTags(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "tags", new[] { "hello2", "world2" });
        ContentService.Save(child2);

        // Act
        ContentService.PublishBranch(content, PublishBranchFilter.IncludeUnpublished, content.AvailableCultures.ToArray());

        // Assert
        var propertyTypeId = contentType.PropertyTypes.Single(x => x.Alias == "tags").Id;

        await using (var scope = ScopeProvider.CreateScope())
        {
            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = content.Id, propTypeId = propertyTypeId }), Is.EqualTo(4));

            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = child1.Id, propTypeId = propertyTypeId }), Is.EqualTo(3));

            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = child2.Id, propTypeId = propertyTypeId }), Is.EqualTo(2));

            scope.Complete();
        }
    }

    [Test]
    public async Task Does_Not_Create_Tag_Data_For_Non_Published_Version()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        // create content type with a tag property
        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        // create a content with tags and publish
        var content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content);
        ContentService.Publish(content, content.AvailableCultures.ToArray());

        // edit tags and save
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "another", "world" },
            true);
        ContentService.Save(content);

        // the (edit) property does contain all tags
        Assert.That(content.Properties["tags"].GetValue().ToString().Split(',').Distinct().Count(), Is.EqualTo(5));

        // but the database still contains the initial two tags
        var propertyTypeId = contentType.PropertyTypes.Single(x => x.Alias == "tags").Id;
        await using (var scope = ScopeProvider.CreateScope())
        {
            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = content.Id, propTypeId = propertyTypeId }), Is.EqualTo(4));
            scope.Complete();
        }
    }

    [Test]
    public async Task Can_Replace_Tag_Data_To_Published_Content()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        // Arrange
        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");

        // Act
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content);
        ContentService.Publish(content, Array.Empty<string>());

        // Assert
        Assert.That(content.Properties["tags"].GetValue().ToString().Split(',').Distinct().Count(), Is.EqualTo(4));
        var propertyTypeId = contentType.PropertyTypes.Single(x => x.Alias == "tags").Id;
        await using (var scope = ScopeProvider.CreateScope())
        {
            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = content.Id, propTypeId = propertyTypeId }), Is.EqualTo(4));

            scope.Complete();
        }
    }

    [Test]
    public async Task Can_Append_Tag_Data_To_Published_Content()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        // Arrange
        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        var content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content);
        ContentService.Publish(content, Array.Empty<string>());

        // Act
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "another", "world" },
            true);
        ContentService.Save(content);
        ContentService.Publish(content, Array.Empty<string>());

        // Assert
        Assert.That(content.Properties["tags"].GetValue().ToString().Split(',').Distinct().Count(), Is.EqualTo(5));
        var propertyTypeId = contentType.PropertyTypes.Single(x => x.Alias == "tags").Id;
        await using (var scope = ScopeProvider.CreateScope())
        {
            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = content.Id, propTypeId = propertyTypeId }), Is.EqualTo(5));

            scope.Complete();
        }
    }

    [Test]
    public async Task Can_Remove_Tag_Data_To_Published_Content()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        // Arrange
        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        var content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello", "world", "some", "tags" });
        ContentService.Save(content);
        ContentService.Publish(content, Array.Empty<string>());

        // Act
        content.RemoveTags(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer, "tags", new[] { "some", "world" });
        ContentService.Save(content);
        ContentService.Publish(content, Array.Empty<string>());

        // Assert
        Assert.That(content.Properties["tags"].GetValue().ToString().Split(',').Distinct().Count(), Is.EqualTo(2));
        var propertyTypeId = contentType.PropertyTypes.Single(x => x.Alias == "tags").Id;
        await using (var scope = ScopeProvider.CreateScope())
        {
            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = content.Id, propTypeId = propertyTypeId }), Is.EqualTo(2));

            scope.Complete();
        }
    }

    [Test]
    public async Task Does_Not_Save_Multiple_Tags_As_One_When_CSV_Storage()
    {
        // Arrange
        // set configuration
        var dataTypeKey = IdKeyMap.GetKeyForId(1041, UmbracoObjectTypes.DataType).Result;
        var dataType = await DataTypeService.GetAsync(dataTypeKey);
        dataType.ConfigurationData = dataType.Editor!.GetConfigurationEditor()
            .FromConfigurationObject(
                new TagConfiguration { Group = "test", StorageType = TagsStorageType.Csv },
                ConfigurationEditorJsonSerializer);

        // updating the data type with the new configuration
        await DataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey);

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);

        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello,world,tags", "new" });

        ContentService.Save(content);
        ContentService.Publish(content, content.AvailableCultures.ToArray());

        // Act
        content = ContentService.GetById(content.Id);
        var savedTags = content.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();

        // Assert
        Assert.That(savedTags, Has.Length.EqualTo(4));
    }

    [Test]
    public async Task Can_Save_Tag_With_Comma_Separated_Values_As_One_When_JSON_Storage()
    {
        // Arrange
        // set configuration
        var dataTypeKey = IdKeyMap.GetKeyForId(1041, UmbracoObjectTypes.DataType).Result;
        var dataType = await DataTypeService.GetAsync(dataTypeKey);
        dataType.ConfigurationData = dataType.Editor!.GetConfigurationEditor()
            .FromConfigurationObject(
                new TagConfiguration { Group = "test", StorageType = TagsStorageType.Json },
                ConfigurationEditorJsonSerializer);

        var configuration = dataType.ConfigurationObject as TagConfiguration;
        Assert.That(configuration, Is.Not.Null);
        Assert.That(configuration.Group, Is.EqualTo("test"));
        Assert.That(configuration.StorageType, Is.EqualTo(TagsStorageType.Json));

        // updating the data type with the new configuration
        await DataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey);

        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType(
            "umbMandatory",
            "Mandatory Doc Type",
            mandatoryProperties: true,
            defaultTemplateId: template.Id);
        CreateAndAddTagsPropertyType(contentType);

        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        IContent content = ContentBuilder.CreateSimpleContent(contentType, "Tagged content");
        content.AssignTags(
            PropertyEditorCollection,
            DataTypeService,
            IdKeyMap,
            Serializer,
            "tags",
            new[] { "hello,world,tags", "new" });

        ContentService.Save(content);
        ContentService.Publish(content, content.AvailableCultures.ToArray());

        // Act
        content = ContentService.GetById(content.Id);
        var savedTags = content.Properties["tags"].GetTagsValue(PropertyEditorCollection, DataTypeService, IdKeyMap, Serializer)
            .ToArray();

        // Assert
        Assert.That(savedTags, Has.Length.EqualTo(2));
    }

    private PropertyType CreateAndAddTagsPropertyType(
        ContentType contentType,
        ContentVariation variations = ContentVariation.Nothing)
    {
        var propertyType = new PropertyTypeBuilder()
            .WithPropertyEditorAlias("test")
            .WithAlias("tags")
            .WithDataTypeId(1041)
            .WithVariations(variations)
            .Build();
        contentType.PropertyGroups.First().PropertyTypes.Add(propertyType);
        contentType.Variations = variations;
        return propertyType;
    }
}
