// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class TagRepositoryTest : UmbracoIntegrationTest
{
    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    private IContentTypeRepository ContentTypeRepository => GetRequiredService<IContentTypeRepository>();

    private IDocumentRepository DocumentRepository => GetRequiredService<IDocumentRepository>();

    private IMediaRepository MediaRepository => GetRequiredService<IMediaRepository>();

    private IMediaTypeRepository MediaTypeRepository => GetRequiredService<IMediaTypeRepository>();

    [Test]
    public void Can_Perform_Add_On_Repository()
    {
        var provider = ScopeProvider;
        using (ScopeProvider.CreateScope())
        {
            var repository = CreateRepository(provider);

            var tag = new Tag { Group = "Test", Text = "Test" };

            repository.Save(tag);

            Assert.That(tag.HasIdentity, Is.True);
        }
    }

    [Test]
    public void Can_Perform_Multiple_Adds_On_Repository()
    {
        var provider = ScopeProvider;
        using (ScopeProvider.CreateScope())
        {
            var repository = CreateRepository(provider);

            var tag = new Tag { Group = "Test", Text = "Test" };

            repository.Save(tag);

            var tag2 = new Tag { Group = "Test", Text = "Test2" };

            repository.Save(tag2);

            Assert.That(tag.HasIdentity, Is.True);
            Assert.That(tag2.HasIdentity, Is.True);
            Assert.That(tag2.Id, Is.Not.EqualTo(tag.Id));
        }
    }

    [Test]
    public async Task Can_Create_Tag_Relations()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            var repository = CreateRepository(provider);
            Tag[] tags = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Assert.That(repository.GetTagsForEntity(content.Id).Count(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Create_Tag_Relations_With_Non_Latin_Text_And_Group()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            // Characters outside a Latin1 code page must survive in both the tag and the group.
            var repository = CreateRepository(provider);
            Tag[] tags = { new Tag { Text = "тег-ł", Group = "γκρουπ-ł" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            ITag stored = repository.GetTagsForEntity(content.Id).Single();
            Assert.Multiple(() =>
            {
                Assert.That(stored.Text, Is.EqualTo("тег-ł"));
                Assert.That(stored.Group, Is.EqualTo("γκρουπ-ł"));
            });
        }
    }

    [Test]
    public async Task Can_Append_Tag_Relations()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            var repository = CreateRepository(provider);
            Tag[] tags = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag3", Group = "test" }, new Tag { Text = "tag4", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            Assert.That(repository.GetTagsForEntity(content.Id).Count(), Is.EqualTo(4));
        }
    }

    [Test]
    public async Task Can_Replace_Tag_Relations()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            var repository = CreateRepository(provider);
            Tag[] tags = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag3", Group = "test" }, new Tag { Text = "tag4", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags2);

            var result = repository.GetTagsForEntity(content.Id).ToArray();
            Assert.That(result, Has.Length.EqualTo(2));
            Assert.That(result[0].Text, Is.EqualTo("tag3"));
            Assert.That(result[1].Text, Is.EqualTo("tag4"));
        }
    }

    [Test]
    public async Task Can_Merge_Tag_Relations()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            var repository = CreateRepository(provider);
            Tag[] tags = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag2", Group = "test" }, new Tag { Text = "tag3", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            var result = repository.GetTagsForEntity(content.Id);
            Assert.That(result.Count(), Is.EqualTo(3));
        }
    }

    [Test]
    public async Task Can_Clear_Tag_Relations()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            var repository = CreateRepository(provider);
            Tag[] tags = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                Enumerable.Empty<ITag>());

            var result = repository.GetTagsForEntity(content.Id);
            Assert.That(result.Count(), Is.EqualTo(0));
        }
    }

    [Test]
    public async Task Can_Remove_Specific_Tags_From_Property()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tagsToRemove = { new Tag { Text = "tag2", Group = "test" }, new Tag { Text = "tag3", Group = "test" } };
            repository.Remove(
                content.Id,
                contentType.PropertyTypes.First().Id,
                tagsToRemove);

            var result = repository.GetTagsForEntity(content.Id).ToArray();
            Assert.That(result, Has.Length.EqualTo(2));
            Assert.That(result[0].Text, Is.EqualTo("tag1"));
            Assert.That(result[1].Text, Is.EqualTo("tag4"));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Content_By_Id()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);
            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            var result = repository.GetTagsForEntity(content2.Id);
            Assert.That(result.Count(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Content_By_Key()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);
            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            // get by key
            var result = repository.GetTagsForEntity(content2.Key);
            Assert.That(result.Count(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Get_All()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);
            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            var result = repository.GetMany();
            Assert.That(result.Count(), Is.EqualTo(4));
        }
    }

    [Test]
    public async Task Can_Get_All_With_Ids()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);
            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            // TODO: This would be nice to be able to map the ids back but unfortunately we are not doing this
            // var result = repository.GetAll(new[] {tags[0].Id, tags[1].Id, tags[2].Id});
            var all = repository.GetMany().ToArray();

            var result = repository.GetMany(all[0].Id, all[1].Id, all[2].Id);
            Assert.That(result.Count(), Is.EqualTo(3));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Content_For_Group()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);
            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test1"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            var result = repository.GetTagsForEntity(content1.Id, "test1");
            Assert.That(result.Count(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Property_By_Id()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.Last().Id,
                tags2,
                false);

            var result1 = repository.GetTagsForProperty(content1.Id, contentType.PropertyTypes.First().Alias).ToArray();
            var result2 = repository.GetTagsForProperty(content1.Id, contentType.PropertyTypes.Last().Alias).ToArray();
            Assert.That(result1, Has.Length.EqualTo(4));
            Assert.That(result2, Has.Length.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Property_By_Key()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test" } };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.Last().Id,
                tags2,
                false);

            var result1 = repository.GetTagsForProperty(content1.Key, contentType.PropertyTypes.First().Alias)
                .ToArray();
            var result2 = repository.GetTagsForProperty(content1.Key, contentType.PropertyTypes.Last().Alias).ToArray();
            Assert.That(result1, Has.Length.EqualTo(4));
            Assert.That(result2, Has.Length.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Property_For_Group()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test1"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test1" } };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.Last().Id,
                tags2,
                false);

            var result1 = repository.GetTagsForProperty(content1.Id, contentType.PropertyTypes.First().Alias, "test1")
                .ToArray();
            var result2 = repository.GetTagsForProperty(content1.Id, contentType.PropertyTypes.Last().Alias, "test1")
                .ToArray();

            Assert.That(result1, Has.Length.EqualTo(2));
            Assert.That(result2, Has.Length.EqualTo(1));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Entity_Type_Excluding_Trashed_Entity()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType = ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            content1.PublishCulture(CultureImpact.Invariant, DateTime.UtcNow, GetRequiredService<PropertyEditorCollection>());
            content1.PublishedState = PublishedState.Publishing;
            DocumentRepository.Save(content1);

            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            content2.PublishCulture(CultureImpact.Invariant, DateTime.UtcNow, GetRequiredService<PropertyEditorCollection>());
            content2.PublishedState = PublishedState.Publishing;
            content2.Trashed = true;
            DocumentRepository.Save(content2);

            var mediaType = MediaTypeBuilder.CreateImageMediaType("image2");
            MediaTypeRepository.Save(mediaType);

            var media1 = MediaBuilder.CreateMediaImage(mediaType, -1);
            MediaRepository.Save(media1);

            var media2 = MediaBuilder.CreateMediaImage(mediaType, -1);
            media2.Trashed = true;
            MediaRepository.Save(media2);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"},
                new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}
            };

            Tag[] tags2 =
{
                new Tag {Text = "tag4", Group = "test"},
                new Tag {Text = "tag5", Group = "test1"},
                new Tag {Text = "tag6", Group = "test"}
            };

            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            repository.Assign(
                media1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            repository.Assign(
                media2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            var result1 = repository.GetTagsForEntityType(TaggableObjectTypes.Content).ToArray();
            var result2 = repository.GetTagsForEntityType(TaggableObjectTypes.Media).ToArray();
            var result3 = repository.GetTagsForEntityType(TaggableObjectTypes.All).ToArray();

            const string ExpectedTags = "tag1,tag2,tag3";
            Assert.That(string.Join(",", result1.Select(x => x.Text)), Is.EqualTo(ExpectedTags));
            Assert.That(string.Join(",", result2.Select(x => x.Text)), Is.EqualTo(ExpectedTags));
            Assert.That(string.Join(",", result3.Select(x => x.Text)), Is.EqualTo(ExpectedTags));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Entity_Type()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var mediaType = MediaTypeBuilder.CreateImageMediaType("image2");
            MediaTypeRepository.Save(mediaType);

            var media1 = MediaBuilder.CreateMediaImage(mediaType, -1);
            MediaRepository.Save(media1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag4", Group = "test1" } };
            repository.Assign(
                media1.Id,
                mediaType.PropertyTypes.Last().Id,
                tags2,
                false);

            var result1 = repository.GetTagsForEntityType(TaggableObjectTypes.Content).ToArray();
            var result2 = repository.GetTagsForEntityType(TaggableObjectTypes.Media).ToArray();
            var result3 = repository.GetTagsForEntityType(TaggableObjectTypes.All).ToArray();

            Assert.That(result1, Has.Length.EqualTo(3));
            Assert.That(result2, Has.Length.EqualTo(2));
            Assert.That(result3, Has.Length.EqualTo(4));

            Assert.That(result1.Single(x => x.Text == "tag1").NodeCount, Is.EqualTo(1));
            Assert.That(result3.Single(x => x.Text == "tag1").NodeCount, Is.EqualTo(2));
            Assert.That(result3.Single(x => x.Text == "tag4").NodeCount, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Can_Get_Tags_For_Entity_Type_For_Group()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var mediaType = MediaTypeBuilder.CreateImageMediaType("image2");
            MediaTypeRepository.Save(mediaType);

            var media1 = MediaBuilder.CreateMediaImage(mediaType, -1);
            MediaRepository.Save(media1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test1"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test1" } };
            repository.Assign(
                media1.Id,
                mediaType.PropertyTypes.Last().Id,
                tags2,
                false);

            var result1 = repository.GetTagsForEntityType(TaggableObjectTypes.Content, "test1").ToArray();
            var result2 = repository.GetTagsForEntityType(TaggableObjectTypes.Media, "test1").ToArray();

            Assert.That(result1, Has.Length.EqualTo(2));
            Assert.That(result2, Has.Length.EqualTo(1));
        }
    }

    [Test]
    public async Task Cascade_Deletes_Tag_Relations()
    {
        var provider = ScopeProvider;
        await using (var scope = ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test"},
                new Tag {Text = "tag3", Group = "test"}, new Tag {Text = "tag4", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            DocumentRepository.Delete(content1);

            Assert.That(ScopeAccessor.AmbientScope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTagRelationship WHERE nodeId=@nodeId AND propertyTypeId=@propTypeId",
                new { nodeId = content1.Id, propTypeId = contentType.PropertyTypes.First().Id }), Is.EqualTo(0));
        }
    }

    [Test]
    public async Task Can_Get_Tagged_Entities_For_Tag_Group()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var mediaType = MediaTypeBuilder.CreateImageMediaType("image2");
            MediaTypeRepository.Save(mediaType);

            var media1 = MediaBuilder.CreateMediaImage(mediaType, -1);
            MediaRepository.Save(media1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}
            };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.Last().Id,
                tags2,
                false);

            Tag[] tags3 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test1" } };
            repository.Assign(
                media1.Id,
                mediaType.PropertyTypes.Last().Id,
                tags3,
                false);

            var contentTestIds = repository.GetTaggedEntitiesByTagGroup(TaggableObjectTypes.Content, "test").ToArray();

            // there are two content items tagged against the 'test' group
            Assert.That(contentTestIds, Has.Length.EqualTo(2));

            // there are a total of two property types tagged against the 'test' group
            Assert.That(contentTestIds.SelectMany(x => x.TaggedProperties).Count(), Is.EqualTo(2));

            // there are a total of 2 tags tagged against the 'test' group
            Assert.That(
                contentTestIds.SelectMany(x => x.TaggedProperties).SelectMany(x => x.Tags).Select(x => x.Id).Distinct()
                    .Count(),
                Is.EqualTo(2));

            var contentTest1Ids =
                repository.GetTaggedEntitiesByTagGroup(TaggableObjectTypes.Content, "test1").ToArray();

            // there are two content items tagged against the 'test1' group
            Assert.That(contentTest1Ids, Has.Length.EqualTo(2));

            // there are a total of two property types tagged against the 'test1' group
            Assert.That(contentTest1Ids.SelectMany(x => x.TaggedProperties).Count(), Is.EqualTo(2));

            // there are a total of 1 tags tagged against the 'test1' group
            Assert.That(
                contentTest1Ids.SelectMany(x => x.TaggedProperties).SelectMany(x => x.Tags).Select(x => x.Id).Distinct()
                    .Count(),
                Is.EqualTo(1));

            var mediaTestIds = repository.GetTaggedEntitiesByTagGroup(TaggableObjectTypes.Media, "test");
            Assert.That(mediaTestIds.Count(), Is.EqualTo(1));

            var mediaTest1Ids = repository.GetTaggedEntitiesByTagGroup(TaggableObjectTypes.Media, "test1");
            Assert.That(mediaTest1Ids.Count(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Can_Get_Tagged_Entities_For_Tag()
    {
        var provider = ScopeProvider;
        await using (ScopeProvider.CreateScope())
        {
            // create data to relate to
            // We have to create and save a template, otherwise we get an FK violation on contentType.
            var template = TemplateBuilder.CreateTextPageTemplate();
            await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

            var contentType =
                ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
            ContentTypeRepository.Save(contentType);

            var content1 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content1);

            var content2 = ContentBuilder.CreateSimpleContent(contentType);
            DocumentRepository.Save(content2);

            var mediaType = MediaTypeBuilder.CreateImageMediaType("image2");
            MediaTypeRepository.Save(mediaType);

            var media1 = MediaBuilder.CreateMediaImage(mediaType, -1);
            MediaRepository.Save(media1);

            var repository = CreateRepository(provider);
            Tag[] tags =
            {
                new Tag {Text = "tag1", Group = "test"}, new Tag {Text = "tag2", Group = "test1"},
                new Tag {Text = "tag3", Group = "test"}
            };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags,
                false);

            Tag[] tags2 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test1" } };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.Last().Id,
                tags2,
                false);

            Tag[] tags3 = { new Tag { Text = "tag1", Group = "test" }, new Tag { Text = "tag2", Group = "test1" } };
            repository.Assign(
                media1.Id,
                mediaType.PropertyTypes.Last().Id,
                tags3,
                false);

            var contentTestIds = repository.GetTaggedEntitiesByTag(TaggableObjectTypes.Content, "tag1").ToArray();

            // there are two content items tagged against the 'tag1' tag
            Assert.That(contentTestIds, Has.Length.EqualTo(2));

            // there are a total of two property types tagged against the 'tag1' tag
            Assert.That(contentTestIds.SelectMany(x => x.TaggedProperties).Count(), Is.EqualTo(2));

            // there are a total of 1 tags since we're only looking against one tag
            Assert.That(
                contentTestIds.SelectMany(x => x.TaggedProperties).SelectMany(x => x.Tags).Select(x => x.Id).Distinct()
                    .Count(),
                Is.EqualTo(1));

            var contentTest1Ids = repository.GetTaggedEntitiesByTag(TaggableObjectTypes.Content, "tag3").ToArray();

            // there are 1 content items tagged against the 'tag3' tag
            Assert.That(contentTest1Ids, Has.Length.EqualTo(1));

            // there are a total of two property types tagged against the 'tag3' tag
            Assert.That(contentTest1Ids.SelectMany(x => x.TaggedProperties).Count(), Is.EqualTo(1));

            // there are a total of 1 tags since we're only looking against one tag
            Assert.That(
                contentTest1Ids.SelectMany(x => x.TaggedProperties).SelectMany(x => x.Tags).Select(x => x.Id).Distinct()
                    .Count(),
                Is.EqualTo(1));

            var mediaTestIds = repository.GetTaggedEntitiesByTag(TaggableObjectTypes.Media, "tag1");
            Assert.That(mediaTestIds.Count(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task Can_Create_Tag_Relations_With_Mixed_Casing_For_Tag()
    {
        var provider = ScopeProvider;
        await using (var scope = ScopeProvider.CreateScope())
        {
            (IContentType contentType, IContent content1, IContent content2) = await CreateContentForCreateTagTests();

            var repository = CreateRepository(provider);

            // Note two tags are applied, but they differ only in case for the tag.
            Tag[] tags1 = { new() { Text = "tag1", Group = "test" }, new() { Text = "Tag1", Group = "test" } };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags1,
                false);

            // Note the casing is different from the tag in tags1, but both should be considered equivalent.
            Tag[] tags2 = { new() { Text = "TAG1", Group = "test" } };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            // Only one tag should have been saved.
            var tagCount = scope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTags WHERE [group] = 'test'");
            Assert.That(tagCount, Is.EqualTo(1));

            // Both content items should be found as tagged by the tag, even though one was assigned with the tag differing in case.
            Assert.That(repository.GetTaggedEntitiesByTag(TaggableObjectTypes.Content, "tag1").Count(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task Can_Create_Tag_Relations_With_Mixed_Casing_For_Group()
    {
        var provider = ScopeProvider;
        await using (var scope = ScopeProvider.CreateScope())
        {
            (IContentType contentType, IContent content1, IContent content2) = await CreateContentForCreateTagTests();

            var repository = CreateRepository(provider);

            // Note two tags are applied, but they differ only in case for the group.
            Tag[] tags1 = { new() { Text = "tag1", Group = "group1" }, new() { Text = "tag1", Group = "Group1" } };
            repository.Assign(
                content1.Id,
                contentType.PropertyTypes.First().Id,
                tags1,
                false);

            // Note the casing is different from the group in tags1, but both should be considered equivalent.
            Tag[] tags2 = { new() { Text = "tag1", Group = "GROUP1" } };
            repository.Assign(
                content2.Id,
                contentType.PropertyTypes.First().Id,
                tags2,
                false);

            // Only one tag/group should have been saved.
            var tagCount = scope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTags WHERE [tag] = 'tag1'");
            Assert.That(tagCount, Is.EqualTo(1));

            var groupCount = scope.Database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM cmsTags WHERE [group] = 'group1'");
            Assert.That(groupCount, Is.EqualTo(1));

            // Both content items should be found as tagged by the tag, even though one was assigned with the group differing in case.
            Assert.That(repository.GetTaggedEntitiesByTagGroup(TaggableObjectTypes.Content, "group1").Count(), Is.EqualTo(2));
        }
    }

    private async Task<(IContentType ContentType, IContent Content1, IContent Content2)> CreateContentForCreateTagTests()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateSimpleContentType("test", "Test", defaultTemplateId: template.Id);
        ContentTypeRepository.Save(contentType);

        var content1 = ContentBuilder.CreateSimpleContent(contentType);
        var content2 = ContentBuilder.CreateSimpleContent(contentType);
        DocumentRepository.Save(content1);
        DocumentRepository.Save(content2);

        return (contentType, content1, content2);
    }

    private TagRepository CreateRepository(IScopeProvider provider) =>
        new((IScopeAccessor)provider, AppCaches.Disabled, LoggerFactory.CreateLogger<TagRepository>(), Mock.Of<IRepositoryCacheVersionService>(), Mock.Of<ICacheSyncService>());
}
