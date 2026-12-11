// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common.Attributes;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Mapper = true, Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class EntityRepositoryTest : UmbracoIntegrationTest
{
    [Test]
    [LongRunning]
    public async Task Get_Paged_Mixed_Entities_By_Ids()
    {
        // Create content
        var contentService = GetRequiredService<IContentService>();
        var contentTypeService = GetRequiredService<IContentTypeService>();
        var createdContent = new List<IContent>();
        var contentType = ContentTypeBuilder.CreateBasicContentType("blah");
        await contentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        for (var i = 0; i < 10; i++)
        {
            var c1 = ContentBuilder.CreateBasicContent(contentType);
            await contentService.SaveAsync(c1, Constants.Security.SuperUserKey, null, CancellationToken.None);
            createdContent.Add(c1);
        }

        // Create media
        var mediaService = GetRequiredService<IMediaService>();
        var mediaTypeService = GetRequiredService<IMediaTypeService>();
        var createdMedia = new List<IMedia>();
        var imageType = MediaTypeBuilder.CreateImageMediaType("myImage");
        await mediaTypeService.CreateAsync(imageType, Constants.Security.SuperUserKey);
        for (var i = 0; i < 10; i++)
        {
            var c1 = MediaBuilder.CreateMediaImage(imageType, -1);
            await mediaService.SaveAsync(c1, Constants.Security.SuperUserKey, CancellationToken.None);
            createdMedia.Add(c1);
        }

        // Create members
        var memberService = GetRequiredService<IMemberService>();
        var memberTypeService = GetRequiredService<IMemberTypeService>();
        var memberType = MemberTypeBuilder.CreateSimpleMemberType("simple");
        await memberTypeService.CreateAsync(memberType, Constants.Security.SuperUserKey);
        var createdMembers = MemberBuilder.CreateMultipleSimpleMembers(memberType, 10).ToList();
        await memberService.SaveAsync(createdMembers, Constants.Security.SuperUserKey, CancellationToken.None);

        var provider = ScopeProvider;
        using (provider.CreateScope())
        {
            var repo = CreateRepository((IScopeAccessor)provider);

            var ids = createdContent.Select(x => x.Id).Concat(createdMedia.Select(x => x.Id))
                .Concat(createdMembers.Select(x => x.Id));

            Guid[] objectTypes =
            {
                Constants.ObjectTypes.Document, Constants.ObjectTypes.Media, Constants.ObjectTypes.Member
            };

            var query = provider.CreateQuery<IUmbracoEntity>()
                .WhereIn(e => e.Id, ids);

            var entities = repo.GetPagedResultsByQuery(query, objectTypes, 0, 20, out var totalRecords, null, null)
                .ToList();

            Assert.AreEqual(20, entities.Count);
            Assert.AreEqual(30, totalRecords);

            // add the next page
            entities.AddRange(repo.GetPagedResultsByQuery(query, objectTypes, 1, 20, out totalRecords, null, null));

            Assert.AreEqual(30, entities.Count);
            Assert.AreEqual(30, totalRecords);

            var contentEntities = entities.OfType<IDocumentEntitySlim>().ToList();
            var mediaEntities = entities.OfType<IMediaEntitySlim>().ToList();
            var memberEntities = entities.OfType<IMemberEntitySlim>().ToList();

            Assert.AreEqual(10, contentEntities.Count);
            Assert.AreEqual(10, mediaEntities.Count);
            Assert.AreEqual(10, memberEntities.Count);
        }
    }

    private EntityRepository CreateRepository(IScopeAccessor scopeAccessor) => new(scopeAccessor, AppCaches.Disabled);
}
