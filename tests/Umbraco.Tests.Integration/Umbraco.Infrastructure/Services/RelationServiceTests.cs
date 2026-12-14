// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Relations;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class RelationServiceTests : UmbracoIntegrationTest
{
    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMemberTypeService MemberTypeService => GetRequiredService<IMemberTypeService>();

    private IMemberService MemberService => GetRequiredService<IMemberService>();

    private IRelationService RelationService => GetRequiredService<IRelationService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);
        builder
            .AddNotificationHandler<ContentSavedNotification, ContentRelationsUpdate>();
    }

    [Test]
    public async Task Get_Paged_Relations_By_Relation_Type()
    {
        // Create content
        var createdContent = new List<IContent>();
        var contentType = ContentTypeBuilder.CreateBasicContentType("blah");
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        for (var i = 0; i < 3; i++)
        {
            var c1 = ContentBuilder.CreateBasicContent(contentType);
            await ContentService.SaveAsync(c1, Constants.Security.SuperUserKey, null, CancellationToken.None);
            createdContent.Add(c1);
        }

        // Create media
        var createdMedia = new List<IMedia>();
        var imageType = MediaTypeBuilder.CreateImageMediaType("myImage");
        await MediaTypeService.CreateAsync(imageType, Constants.Security.SuperUserKey);
        for (var i = 0; i < 3; i++)
        {
            var c1 = MediaBuilder.CreateMediaImage(imageType, -1);
            await MediaService.SaveAsync(c1, Constants.Security.SuperUserKey, CancellationToken.None);
            createdMedia.Add(c1);
        }

        var relType = await RelationService.GetRelationTypeByAliasAsync(Constants.Conventions.RelationTypes.RelatedMediaAlias);

        // Relate content to media
        foreach (var content in createdContent)
        {
            foreach (var media in createdMedia)
            {
                await RelationService.RelateAsync(content.Id, media.Id, relType!);
            }
        }

        var firstPage = await RelationService.GetPagedByRelationTypeIdAsync(relType!.Id, 0, 4);
        var paged = firstPage.Items.ToList();

        Assert.AreEqual(9, firstPage.Total);
        Assert.AreEqual(4, paged.Count);

        // next page
        var secondPage = await RelationService.GetPagedByRelationTypeIdAsync(relType.Id, 4, 4);
        paged.AddRange(secondPage.Items);

        Assert.AreEqual(9, secondPage.Total);
        Assert.AreEqual(8, paged.Count);

        Assert.IsTrue(createdContent.Select(x => x.Id).ContainsAll(paged.Select(x => x.ParentId)));
        Assert.IsTrue(createdMedia.Select(x => x.Id).ContainsAll(paged.Select(x => x.ChildId)));
    }

    [Test]
    public async Task Return_List_Of_Content_Items_Where_Media_Item_Referenced()
    {
        var mt = MediaTypeBuilder.CreateSimpleMediaType("testMediaType", "Test Media Type");
        await MediaTypeService.CreateAsync(mt, Constants.Security.SuperUserKey);
        var m1 = MediaBuilder.CreateSimpleMedia(mt, "hello 1", -1);
        await MediaService.SaveAsync(m1, Constants.Security.SuperUserKey, CancellationToken.None);

        var ct = ContentTypeBuilder.CreateTextPageContentType("richTextTest");
        ct.AllowedTemplates = Enumerable.Empty<ITemplate>();
        await ContentTypeService.CreateAsync(ct, Constants.Security.SuperUserKey);

        async Task CreateContentWithMediaRefs()
        {
            var content = ContentBuilder.CreateTextpageContent(ct, "my content 2", -1);

            // 'bodyText' is a property with a RTE property editor which we knows automatically tracks relations
            content.Properties["bodyText"].SetValue(@"<p>
        <img src='/media/12312.jpg' data-udi='umb://media/" + m1.Key.ToString("N") + @"' />
</p>");
            await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);
        }

        for (var i = 0; i < 6; i++)
        {
            await CreateContentWithMediaRefs(); // create 6 content items referencing the same media
        }

        var relations = (await RelationService.GetByChildIdAsync(m1.Id, Constants.Conventions.RelationTypes.RelatedMediaAlias))
            .ToList();
        Assert.AreEqual(6, relations.Count);

        var entities = RelationService.GetParentEntitiesFromRelations(relations).ToList();
        Assert.AreEqual(6, entities.Count);
    }

    [Test]
    public async Task Return_List_Of_Content_Items_Where_Member_Item_Referenced()
    {
        var memberType = MemberTypeBuilder.CreateSimpleMemberType("testMemberType", "Test Member Type");
        await MemberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var member = MemberBuilder.CreateSimpleMember(memberType, "Test Member", "test@test.com", "xxxxxxxx", "testMember");
        await MemberService.SaveAsync(member, Constants.Security.SuperUserKey, CancellationToken.None);

        var ct = ContentTypeBuilder.CreateTextPageContentType("richTextTest");
        ct.AllowedTemplates = Enumerable.Empty<ITemplate>();
        await ContentTypeService.CreateAsync(ct, Constants.Security.SuperUserKey);

        async Task CreateContentWithMemberRefs()
        {
            var content = ContentBuilder.CreateTextpageContent(ct, "my content 2", -1);

            // 'bodyText' is a property with a RTE property editor which we knows automatically tracks relations
            content.Properties["bodyText"].SetValue(@"<div data-udi='umb://member/" + member.Key.ToString("N") + @"'></div>");
            await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);
        }

        for (var i = 0; i < 6; i++)
        {
            await CreateContentWithMemberRefs(); // create 6 content items referencing the same member
        }

        var relations = (await RelationService.GetByChildIdAsync(member.Id, Constants.Conventions.RelationTypes.RelatedMemberAlias)).ToList();
        Assert.AreEqual(6, relations.Count);

        var entities = RelationService.GetParentEntitiesFromRelations(relations).ToList();
        Assert.AreEqual(6, entities.Count);
    }

    [Test]
    public async Task GetParentEntitiesByChildIds_Returns_Parents_For_All_Children_Filtered_By_Alias()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType("blah");
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var parentA = ContentBuilder.CreateBasicContent(contentType);
        await ContentService.SaveAsync(parentA, Constants.Security.SuperUserKey, null, CancellationToken.None);
        var childA = ContentBuilder.CreateBasicContent(contentType);
        await ContentService.SaveAsync(childA, Constants.Security.SuperUserKey, null, CancellationToken.None);
        var parentB = ContentBuilder.CreateBasicContent(contentType);
        await ContentService.SaveAsync(parentB, Constants.Security.SuperUserKey, null, CancellationToken.None);
        var childB = ContentBuilder.CreateBasicContent(contentType);
        await ContentService.SaveAsync(childB, Constants.Security.SuperUserKey, null, CancellationToken.None);

        await RelationService.RelateAsync(parentA.Id, childA.Id, Constants.Conventions.RelationTypes.RelatedElementAlias);
        await RelationService.RelateAsync(parentB.Id, childB.Id, Constants.Conventions.RelationTypes.RelatedElementAlias);

        // A single batched call returns the union of parents for all supplied children (parent-side rows only).
        var parents = (await RelationService.GetParentEntitiesByChildIdsAsync(
            new[] { childA.Id, childB.Id },
            new[] { Constants.Conventions.RelationTypes.RelatedElementAlias },
            UmbracoObjectTypes.Document)).Select(x => x.Id).ToArray();
        CollectionAssert.AreEquivalent(new[] { parentA.Id, parentB.Id }, parents);

        // A non-matching alias filters everything out, rather than falling back to "all".
        var none = (await RelationService.GetParentEntitiesByChildIdsAsync(
            new[] { childA.Id, childB.Id },
            new[] { "aliasThatDoesNotExist" },
            UmbracoObjectTypes.Document)).ToArray();
        Assert.IsEmpty(none);
    }

    [Test]
    public async Task Can_Create_RelationType_Without_Name()
    {
        var rs = RelationService;
        IRelationType rt = new RelationType(
            "Test",
            "repeatedEventOccurence",
            false,
            Constants.ObjectTypes.Document,
            Constants.ObjectTypes.Media,
            false);

        Assert.DoesNotThrowAsync(async () => await rs.SaveAsync(rt));

        // re-get
        rt = (await RelationService.GetRelationTypeByIdAsync(rt.Id))!;

        Assert.AreEqual("Test", rt.Name);
        Assert.AreEqual("repeatedEventOccurence", rt.Alias);
        Assert.AreEqual(false, rt.IsBidirectional);
        Assert.AreEqual(Constants.ObjectTypes.Document, rt.ParentObjectType.Value);
        Assert.AreEqual(Constants.ObjectTypes.Media, rt.ChildObjectType.Value);
    }

    [Test]
    public async Task Create_Relation_Type_Without_Object_Types()
    {
        var rs = RelationService;
        IRelationType rt = new RelationType("repeatedEventOccurence", "repeatedEventOccurence", false, null, null, false);

        Assert.DoesNotThrowAsync(async () => await rs.SaveAsync(rt));

        // re-get
        rt = (await RelationService.GetRelationTypeByIdAsync(rt.Id))!;

        Assert.IsNull(rt.ChildObjectType);
        Assert.IsNull(rt.ParentObjectType);
    }

    [Test]
    public async Task Relation_Returns_Parent_Child_Object_Types_When_Creating()
    {
        var r = await CreateAndSaveRelationAsync("Test", "test");

        Assert.AreEqual(Constants.ObjectTypes.Document, r.ParentObjectType);
        Assert.AreEqual(Constants.ObjectTypes.Media, r.ChildObjectType);
    }

    [Test]
    public async Task Relation_Returns_Parent_Child_Object_Types_When_Getting()
    {
        var r = await CreateAndSaveRelationAsync("Test", "test");

        // re-get
        r = (await RelationService.GetByIdAsync(r.Id))!;

        Assert.AreEqual(Constants.ObjectTypes.Document, r.ParentObjectType);
        Assert.AreEqual(Constants.ObjectTypes.Media, r.ChildObjectType);
    }

    [Test]
    public async Task Insert_Bulk_Relations()
    {
        var rs = RelationService;

        var newRelations = await CreateRelationsAsync(10);

        Assert.IsTrue(newRelations.All(x => !x.HasIdentity));

        await RelationService.SaveAsync(newRelations);

        Assert.IsTrue(newRelations.All(x => x.HasIdentity));
    }

    [Test]
    public async Task Update_Bulk_Relations()
    {
        var rs = RelationService;

        var date = DateTime.UtcNow.AddDays(-10);
        var newRelations = await CreateRelationsAsync(10);
        foreach (var r in newRelations)
        {
            r.CreateDate = date;
            r.UpdateDate = date;
        }

        // insert
        await RelationService.SaveAsync(newRelations);
        Assert.IsTrue(newRelations.All(x => x.UpdateDate == date));

        var newDate = DateTime.UtcNow.AddDays(-5);
        foreach (var r in newRelations)
        {
            r.UpdateDate = newDate;
        }

        // update
        await RelationService.SaveAsync(newRelations);
        Assert.IsTrue(newRelations.All(x => x.UpdateDate == newDate));
    }

    private async Task<IRelation> CreateAndSaveRelationAsync(string name, string alias)
    {
        var rs = RelationService;
        var rt = new RelationType(name, alias, false, null, null, false);
        await rs.SaveAsync(rt);

        var ct = ContentTypeBuilder.CreateBasicContentType();
        await ContentTypeService.CreateAsync(ct, Constants.Security.SuperUserKey);

        var mt = MediaTypeBuilder.CreateImageMediaType("img");
        await MediaTypeService.CreateAsync(mt, Constants.Security.SuperUserKey);

        var c1 = ContentBuilder.CreateBasicContent(ct);
        var c2 = MediaBuilder.CreateMediaImage(mt, -1);
        await ContentService.SaveAsync(c1, Constants.Security.SuperUserKey, null, CancellationToken.None);
        await MediaService.SaveAsync(c2, Constants.Security.SuperUserKey, CancellationToken.None);

        var r = new Relation(c1.Id, c2.Id, rt);
        await RelationService.SaveAsync(r);

        return r;
    }

    /// <summary>
    ///     Creates a bunch of content/media items return relation objects for them (unsaved)
    /// </summary>
    /// <param name="count"></param>
    /// <returns></returns>
    private async Task<IEnumerable<IRelation>> CreateRelationsAsync(int count)
    {
        var rs = RelationService;
        var rtName = Guid.NewGuid().ToString();
        var rt = new RelationType(rtName, rtName, false, null, null, false);
        await rs.SaveAsync(rt);

        var ct = ContentTypeBuilder.CreateBasicContentType();
        await ContentTypeService.CreateAsync(ct, Constants.Security.SuperUserKey);

        var mt = MediaTypeBuilder.CreateImageMediaType("img");
        await MediaTypeService.CreateAsync(mt, Constants.Security.SuperUserKey);

        var relations = new List<IRelation>();
        foreach (var index in Enumerable.Range(1, count))
        {
            var c1 = ContentBuilder.CreateBasicContent(ct);
            var c2 = MediaBuilder.CreateMediaImage(mt, -1);
            await ContentService.SaveAsync(c1, Constants.Security.SuperUserKey, null, CancellationToken.None);
            await MediaService.SaveAsync(c2, Constants.Security.SuperUserKey, CancellationToken.None);

            relations.Add(new Relation(c1.Id, c2.Id, rt));
        }

        return relations;
    }

    // TODO: Create a relation for entities of the wrong Entity Type (GUID) based on the Relation Type's defined parent/child object types
}
