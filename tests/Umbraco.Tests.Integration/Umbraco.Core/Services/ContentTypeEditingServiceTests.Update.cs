using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentTypeEditing;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Builders;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

internal sealed partial class ContentTypeEditingServiceTests
{
    [Test]
    public async Task Renamed_Property_Container_Gets_A_Unique_Alias_When_Its_Name_Generates_One_In_Use()
    {
        var tab1 = ContentTypePropertyContainerModel("Content");
        var tab2 = ContentTypePropertyContainerModel("Settings");
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: tab1.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: tab2.Key);
        var createModel = ContentTypeCreateModel("Test", "test", propertyTypes: [propertyType1, propertyType2]);
        createModel.Containers = [tab1, tab2];
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        tab2.Name = "Content!";
        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Containers = [tab1, tab2];
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == tab1.Key).Alias, Is.EqualTo("content"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == tab2.Key).Alias, Is.EqualTo("content1"));
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(2));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Update_All_Basic_Settings(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        createModel.Description = "This is the Test description";
        createModel.Icon = "icon icon-something";
        createModel.AllowedAsRoot = true;
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test updated", "test", isElement: isElement);
        updateModel.Description = "This is the Test description updated";
        updateModel.Icon = "icon icon-something-updated";
        updateModel.AllowedAsRoot = false;

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.That(contentType, Is.Not.Null);

        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.Alias, Is.EqualTo("test"));
        Assert.That(contentType.Name, Is.EqualTo("Test updated"));
        Assert.That(contentType.Id, Is.EqualTo(result.Result.Id));
        Assert.That(contentType.Key, Is.EqualTo(result.Result.Key));
        Assert.That(contentType.Description, Is.EqualTo("This is the Test description updated"));
        Assert.That(contentType.Icon, Is.EqualTo("icon icon-something-updated"));
        Assert.That(contentType.AllowedAsRoot, Is.False);

        // expect RefreshOther when changing basic settings only
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Update_Alias(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test updated", "testUpdated", isElement: isElement);
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.That(contentType, Is.Not.Null);

        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.Alias, Is.EqualTo("testUpdated"));

        // expect AliasChanged (which includes RefreshMain) when changing alias
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.AliasChanged);
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task Can_Update_Variation(bool variesByCulture, bool variesBySegment)
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.VariesByCulture = variesByCulture;
        createModel.VariesBySegment = variesBySegment;

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.VariesByCulture = !variesByCulture;
        updateModel.VariesBySegment = !variesBySegment;

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.That(contentType, Is.Not.Null);

        Assert.That(contentType.VariesByCulture(), Is.EqualTo(!variesByCulture));
        Assert.That(contentType.VariesBySegment(), Is.EqualTo(!variesBySegment));

        // expect RefreshMain | VariationChanged when changing variation at content type level
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.VariationChanged);
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task Can_Update_Property_Variation(bool variesByCulture, bool variesBySegment)
    {
        var createModel = ContentTypeCreateModel("Test", "test");

        var container = ContentTypePropertyContainerModel();
        createModel.Containers = [container];

        var propertyTypeModel = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        createModel.Properties = [propertyTypeModel];

        createModel.VariesByCulture = variesByCulture;
        createModel.VariesBySegment = variesBySegment;

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        var propertyType = contentType.PropertyTypes.Single();
        Assert.Multiple(() =>
        {
            Assert.That(propertyType.Alias, Is.EqualTo("testProperty"));
            Assert.That(propertyType.VariesByNothing(), Is.True);
        });

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.VariesByCulture = variesByCulture;
        updateModel.VariesBySegment = variesBySegment;

        updateModel.Containers = [container];

        propertyTypeModel = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        propertyTypeModel.VariesByCulture = variesByCulture;
        propertyTypeModel.VariesBySegment = variesBySegment;
        updateModel.Properties = [propertyTypeModel];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.That(contentType, Is.Not.Null);

        propertyType = contentType.PropertyTypes.Single();
        Assert.Multiple(() =>
        {
            Assert.That(propertyType.Alias, Is.EqualTo("testProperty"));
            Assert.That(propertyType.VariesByCulture(), Is.EqualTo(variesByCulture));
            Assert.That(propertyType.VariesBySegment(), Is.EqualTo(variesBySegment));
        });

        if (variesByCulture || variesBySegment)
        {
            // expect PropertyVariationChanged (which includes RefreshMain) when changing variation at property type level
            AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.PropertyVariationChanged);
        }
        else
        {
            // expect RefreshOther when not property level variation (in effect, no real changes were made here)
            AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
        }
    }

    [Test]
    public async Task Can_Add_Allowed_Types()
    {
        var allowedOne = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Allowed One", "allowedOne"), Constants.Security.SuperUserKey)).Result!;
        var allowedTwo = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Allowed Two", "allowedTwo"), Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedContentTypes = new[]
        {
            new ContentTypeSort(allowedOne.Key, 10, allowedOne.Alias),
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedContentTypes = new[]
        {
            new ContentTypeSort(allowedOne.Key, 10, allowedOne.Alias),
            new ContentTypeSort(allowedTwo.Key, 20, allowedTwo.Alias),
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.That(contentType, Is.Not.Null);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.That(allowedContentTypes, Is.Not.Null);
        Assert.That(allowedContentTypes.Length, Is.EqualTo(2));
        Assert.That(allowedContentTypes.Any(c => c.Key == allowedOne.Key && c.SortOrder == 0 && c.Alias == allowedOne.Alias), Is.True);
        Assert.That(allowedContentTypes.Any(c => c.Key == allowedTwo.Key && c.SortOrder == 1 && c.Alias == allowedTwo.Alias), Is.True);

        // expect RefreshOther when changing allowed types
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Remove_Allowed_Types()
    {
        var allowedOne = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Allowed One", "allowedOne"), Constants.Security.SuperUserKey)).Result!;
        var allowedTwo = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Allowed Two", "allowedTwo"), Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedContentTypes = new[]
        {
            new ContentTypeSort(allowedOne.Key, 10, allowedOne.Alias),
            new ContentTypeSort(allowedTwo.Key, 20, allowedTwo.Alias),
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedContentTypes = Array.Empty<ContentTypeSort>();

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.That(contentType, Is.Not.Null);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.That(allowedContentTypes, Is.Not.Null);
        Assert.That(allowedContentTypes, Is.Empty);

        // expect RefreshOther when changing allowed types
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Rearrange_Allowed_Types()
    {
        var allowedOne = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Allowed One", "allowedOne"), Constants.Security.SuperUserKey)).Result!;
        var allowedTwo = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Allowed Two", "allowedTwo"), Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedContentTypes = new[]
        {
            new ContentTypeSort(allowedOne.Key, 0, allowedOne.Alias),
            new ContentTypeSort(allowedTwo.Key, 1, allowedTwo.Alias),
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedContentTypes = new[]
        {
            new ContentTypeSort(allowedOne.Key, 1, allowedOne.Alias),
            new ContentTypeSort(allowedTwo.Key, 0, allowedTwo.Alias),
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.That(contentType, Is.Not.Null);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.That(allowedContentTypes, Is.Not.Null);
        Assert.That(allowedContentTypes.Length, Is.EqualTo(2));
        Assert.That(allowedContentTypes.Any(c => c.Key == allowedOne.Key && c.SortOrder == 1 && c.Alias == allowedOne.Alias), Is.True);
        Assert.That(allowedContentTypes.Any(c => c.Key == allowedTwo.Key && c.SortOrder == 0 && c.Alias == allowedTwo.Alias), Is.True);

        // expect RefreshOther when only rearranging sort order (UnsortedSequenceEqual means AllowedContentTypes is not dirty)
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Add_Self_To_Allowed_Types()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        var id = contentType.Id;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedContentTypes = new[]
        {
            new ContentTypeSort(contentType.Key, 0, contentType.Alias)
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.That(contentType, Is.Not.Null);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.That(allowedContentTypes, Is.Not.Null);
        Assert.That(allowedContentTypes.Length, Is.EqualTo(1));
        Assert.That(allowedContentTypes.Any(c => c.Key == contentType.Key && c.SortOrder == 0 && c.Alias == contentType.Alias), Is.True);

        // expect RefreshOther when changing allowed types
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Add_Properties(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container = ContentTypePropertyContainerModel();
        createModel.Containers = new[] { container };

        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        createModel.Properties = new[] { propertyType };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        updateModel.Containers = new[] { container };
        var newPropertyType = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: container.Key);
        newPropertyType.SortOrder = 0;
        propertyType.SortOrder = 1;
        updateModel.Properties = new[] { propertyType, newPropertyType };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.PropertyGroups.Count, Is.EqualTo(1));
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(2));
        Assert.That(contentType.PropertyGroups.First().PropertyTypes!.Count, Is.EqualTo(2));

        var allPropertyTypes = contentType.PropertyTypes.OrderBy(p => p.SortOrder).ToArray();
        Assert.That(allPropertyTypes.First().Alias, Is.EqualTo("testProperty2"));
        Assert.That(allPropertyTypes.Last().Alias, Is.EqualTo("testProperty"));

        var propertyTypesInContainer = contentType.PropertyGroups.First().PropertyTypes!.OrderBy(p => p.SortOrder).ToArray();
        Assert.That(propertyTypesInContainer.First().Alias, Is.EqualTo("testProperty2"));
        Assert.That(propertyTypesInContainer.Last().Alias, Is.EqualTo("testProperty"));

        Assert.That(contentType.NoGroupPropertyTypes, Is.Empty);

        // expect PropertyAdded (which includes RefreshOther) when adding properties
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.PropertyAdded);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Remove_Properties(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container = ContentTypePropertyContainerModel();
        createModel.Containers = new[] { container };

        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        createModel.Properties = new[] { propertyType };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        updateModel.Containers = new[] { container };
        updateModel.Properties = Array.Empty<ContentTypePropertyTypeModel>();

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.PropertyGroups, Is.Empty);
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(0));

        Assert.That(contentType.NoGroupPropertyTypes.Count(), Is.EqualTo(0));

        // expect PropertyRemoved (which includes RefreshMain) flagged RawDataUnaffected when the only change is
        // removing properties — the stored cmsContentNu blob stays valid, so no raw rebuild is required
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.PropertyRemoved | ContentTypeChangeTypes.RawDataUnaffected);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Remove_Single_Property_From_Container(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container = ContentTypePropertyContainerModel();
        createModel.Containers = [container];

        createModel.Properties =
        [
            ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key),
            ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: container.Key),
        ];

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        Assert.That(contentType.PropertyGroups.Count, Is.EqualTo(1));
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(2));

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        updateModel.Containers = [container];
        updateModel.Properties =
        [
            ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: container.Key),
        ];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.PropertyGroups.Count, Is.EqualTo(1));
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(1));
        Assert.That(contentType.PropertyTypes.Single().Alias, Is.EqualTo("testProperty2"));

        Assert.That(contentType.NoGroupPropertyTypes.Count(), Is.EqualTo(0));

        // expect PropertyRemoved (which includes RefreshMain) flagged RawDataUnaffected when the only change is
        // removing properties — the stored cmsContentNu blob stays valid, so no raw rebuild is required
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.PropertyRemoved | ContentTypeChangeTypes.RawDataUnaffected);
    }

    [Test]
    public async Task Can_Remove_Properties_Without_Container()
    {
        // Create a content type with a property that has no container (no tab/group).
        var createModel = ContentTypeCreateModel("Test", "test", isElement: true);
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty");
        createModel.Properties = new[] { propertyType };

        var contentTypeCreateAttempt = await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.That(contentTypeCreateAttempt.Success, Is.True);
        Assert.That(contentTypeCreateAttempt.Result, Is.Not.Null);

        // Verify the property was created without a container (should be in NoGroupPropertyTypes).
        var contentType = contentTypeCreateAttempt.Result;
        Assert.That(contentType.NoGroupPropertyTypes.Count(), Is.EqualTo(1));
        Assert.That(contentType.NoGroupPropertyTypes.Single().Alias, Is.EqualTo("testProperty"));
        Assert.That(contentType.PropertyGroups, Is.Empty);

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        // Update the content type removing the property.
        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        updateModel.Properties = Array.Empty<ContentTypePropertyTypeModel>();

        var contentTypeUpdateAttempt = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(contentTypeUpdateAttempt.Success, Is.True);
        Assert.That(contentTypeUpdateAttempt.Result, Is.Not.Null);

        // Ensure it's actually persisted - retrieve from database to verify deletion.
        contentType = await ContentTypeService.GetAsync(contentTypeUpdateAttempt.Result.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.True);
        Assert.That(contentType.PropertyGroups, Is.Empty);
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(0));
        Assert.That(contentType.NoGroupPropertyTypes.Count(), Is.EqualTo(0));

        // expect PropertyRemoved (which includes RefreshMain) flagged RawDataUnaffected when the only change is
        // removing properties — the stored cmsContentNu blob stays valid, so no raw rebuild is required
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.PropertyRemoved | ContentTypeChangeTypes.RawDataUnaffected);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Edit_Properties(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty");
        propertyType.Description = "The description";
        createModel.Properties = new[] { propertyType };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        var originalPropertyTypeKey = contentType.PropertyTypes.First().Key;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        propertyType = ContentTypePropertyTypeModel("Test Property 2", "testProperty", key: originalPropertyTypeKey);
        propertyType.Description = "The updated description";
        updateModel.Properties = new[] { propertyType };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.PropertyGroups, Is.Empty);
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(1));

        var property = contentType.PropertyTypes.First();
        Assert.That(property.Name, Is.EqualTo("Test Property 2"));
        Assert.That(property.Alias, Is.EqualTo("testProperty"));
        Assert.That(property.Description, Is.EqualTo("The updated description"));
        Assert.That(property.Key, Is.EqualTo(originalPropertyTypeKey));

        Assert.That(contentType.NoGroupPropertyTypes.Count(), Is.EqualTo(1));

        // expect RefreshOther when changing basic property info (not alias and not variance)
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Changing_Property_Alias_Retains_The_Property_Type_And_Its_Values()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedAsRoot = true;
        createModel.Properties = [ContentTypePropertyTypeModel("Test Property", "oldAlias")];

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        IPropertyType originalPropertyType = contentType.PropertyTypes.Single();

        Content content = ContentBuilder.CreateBasicContent(contentType);
        content.SetValue("oldAlias", "The published value");
        ContentService.Save(content);
        Assert.That(ContentService.Publish(content, ["*"]).Success, Is.True);
        content.SetValue("oldAlias", "The draft value");
        ContentService.Save(content);

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedAsRoot = true;
        updateModel.Properties = [ContentTypePropertyTypeModel("Test Property", "newAlias", key: originalPropertyType.Key)];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        IContent? updatedContent = ContentService.GetById(content.Key);

        Assert.Multiple(() =>
        {
            IPropertyType propertyType = contentType!.PropertyTypes.Single();
            Assert.That(propertyType.Alias, Is.EqualTo("newAlias"));
            Assert.That(propertyType.Key, Is.EqualTo(originalPropertyType.Key));
            Assert.That(propertyType.Id, Is.EqualTo(originalPropertyType.Id));

            Assert.That(updatedContent, Is.Not.Null);
            Assert.That(updatedContent!.HasProperty("oldAlias"), Is.False);
            Assert.That(updatedContent.GetValue("newAlias"), Is.EqualTo("The draft value"));
            Assert.That(updatedContent.GetValue("newAlias", published: true), Is.EqualTo("The published value"));
        });

        // expect PropertyAliasChanged (which includes RefreshMain) when changing a property alias
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType!.Id, ContentTypeChangeTypes.PropertyAliasChanged);
    }

    [Test]
    public async Task Property_Matched_By_Alias_Keeps_Its_Key_When_The_Model_Has_An_Unknown_Key()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Properties = [ContentTypePropertyTypeModel("Test Property", "testProperty")];

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        IPropertyType originalPropertyType = contentType.PropertyTypes.Single();

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Properties = [ContentTypePropertyTypeModel("Test Property 2", "testProperty", key: Guid.NewGuid())];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        IPropertyType propertyType = contentType!.PropertyTypes.Single();
        Assert.Multiple(() =>
        {
            Assert.That(propertyType.Name, Is.EqualTo("Test Property 2"));
            Assert.That(propertyType.Key, Is.EqualTo(originalPropertyType.Key));
            Assert.That(propertyType.Id, Is.EqualTo(originalPropertyType.Id));
        });
    }

    [Test]
    public async Task Can_Swap_Property_Aliases()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedAsRoot = true;
        createModel.Properties =
        [
            ContentTypePropertyTypeModel("Property 1", "aliasOne"),
            ContentTypePropertyTypeModel("Property 2", "aliasTwo"),
        ];

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        Guid propertyKeyOne = contentType.PropertyTypes.Single(pt => pt.Alias == "aliasOne").Key;
        Guid propertyKeyTwo = contentType.PropertyTypes.Single(pt => pt.Alias == "aliasTwo").Key;

        Content content = ContentBuilder.CreateBasicContent(contentType);
        content.SetValue("aliasOne", "Value 1");
        content.SetValue("aliasTwo", "Value 2");
        ContentService.Save(content);

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedAsRoot = true;
        updateModel.Properties =
        [
            ContentTypePropertyTypeModel("Property 1", "aliasTwo", key: propertyKeyOne),
            ContentTypePropertyTypeModel("Property 2", "aliasOne", key: propertyKeyTwo),
        ];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        IContent? updatedContent = ContentService.GetById(content.Key);
        Assert.Multiple(() =>
        {
            Assert.That(updatedContent!.GetValue("aliasTwo"), Is.EqualTo("Value 1"));
            Assert.That(updatedContent.GetValue("aliasOne"), Is.EqualTo("Value 2"));
        });
    }

    public enum PropertyMoveOperation
    {
        ToEarlier,
        ToLater,
    }

    [TestCase(GroupContainerType, PropertyMoveOperation.ToEarlier, false)]
    [TestCase(TabContainerType, PropertyMoveOperation.ToEarlier, false)]
    [TestCase(GroupContainerType, PropertyMoveOperation.ToLater, false)]
    [TestCase(TabContainerType, PropertyMoveOperation.ToLater, false)]
    [TestCase(GroupContainerType, PropertyMoveOperation.ToEarlier, true)]
    [TestCase(TabContainerType, PropertyMoveOperation.ToEarlier, true)]
    [TestCase(GroupContainerType, PropertyMoveOperation.ToLater, true)]
    [TestCase(TabContainerType, PropertyMoveOperation.ToLater, true)]
    public async Task Can_Move_Properties_To_Another_Container(string containerType, PropertyMoveOperation propertyMoveOperation, bool isElement)
    {
        var container1 = ContentTypePropertyContainerModel($"{containerType} 1", containerType);
        var container2 = ContentTypePropertyContainerModel($"{containerType} 2", containerType);
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: container1.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: container1.Key);
        var propertyType3 = ContentTypePropertyTypeModel("Test Property 3", "testProperty3", containerKey: container2.Key);
        var propertyType4 = ContentTypePropertyTypeModel("Test Property 4", "testProperty4", containerKey: container2.Key);
        List<ContentTypePropertyTypeModel> properties = [propertyType1, propertyType2, propertyType3, propertyType4];
        var createModel = ContentTypeCreateModel(
            "Test Content Type",
            containers: [container1, container2],
            propertyTypes: properties,
            isElement: isElement);

        var createAttempt = await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(createAttempt.Success, Is.True);
            Assert.That(createAttempt.Status, Is.EqualTo(ContentTypeOperationStatus.Success));
            Assert.That(createAttempt.Result, Is.Not.Null);

            Assert.That(createAttempt.Result.PropertyTypes.Count(), Is.EqualTo(4));
            Assert.That(createAttempt.Result.PropertyGroups.Count, Is.EqualTo(2));
            var createdContainer1 = createAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container1.Key);
            Assert.That(createdContainer1, Is.Not.Null);
            Assert.That(createdContainer1.PropertyTypes, Is.Not.Null);
            Assert.That(createdContainer1.PropertyTypes.Count, Is.EqualTo(2));
            Assert.That(createdContainer1.PropertyTypes[0].Name, Is.EqualTo("Test Property 1"));
            Assert.That(createdContainer1.PropertyTypes[1].Name, Is.EqualTo("Test Property 2"));
            var createdContainer2 = createAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container2.Key);
            Assert.That(createdContainer2, Is.Not.Null);
            Assert.That(createdContainer2.PropertyTypes, Is.Not.Null);
            Assert.That(createdContainer2.PropertyTypes?.Count, Is.EqualTo(2));
            Assert.That(createdContainer2.PropertyTypes[0].Name, Is.EqualTo("Test Property 3"));
            Assert.That(createdContainer2.PropertyTypes[1].Name, Is.EqualTo("Test Property 4"));
        });

        Content content = ContentBuilder.CreateBasicContent(createAttempt.Result!);
        foreach (var property in properties)
        {
            content.Properties[property.Alias]!.SetValue(property.Name);
        }

        ContentService.Save(content);

        if (propertyMoveOperation == PropertyMoveOperation.ToEarlier)
        {
            propertyType3.ContainerKey = container1.Key;
        }
        else
        {
            propertyType1.ContainerKey = container2.Key;
        }

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Test Content Type",
            isElement: isElement,
            containers: [container1, container2],
            propertyTypes: [propertyType1, propertyType2, propertyType3, propertyType4]);
        var updateAttempt = await ContentTypeEditingService.UpdateAsync(createAttempt.Result, updateModel, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(updateAttempt.Success, Is.True);
            Assert.That(updateAttempt.Status, Is.EqualTo(ContentTypeOperationStatus.Success));
            Assert.That(updateAttempt.Result!.PropertyTypes.Count(), Is.EqualTo(4));
            Assert.That(updateAttempt.Result.PropertyGroups.Count, Is.EqualTo(2));

            var updatedContainer1 = updateAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container1.Key);
            Assert.That(updatedContainer1?.PropertyTypes, Is.Not.Null);
            var updatedContainer2 = updateAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container2.Key);
            Assert.That(updatedContainer2?.PropertyTypes, Is.Not.Null);
            if (propertyMoveOperation == PropertyMoveOperation.ToEarlier)
            {
                Assert.That(updatedContainer1.PropertyTypes.Count, Is.EqualTo(3));
                Assert.That(updatedContainer1.PropertyTypes[0].Name, Is.EqualTo("Test Property 1"));
                Assert.That(updatedContainer1.PropertyTypes[1].Name, Is.EqualTo("Test Property 2"));
                Assert.That(updatedContainer1.PropertyTypes[2].Name, Is.EqualTo("Test Property 3"));
                Assert.That(updatedContainer2.PropertyTypes.Count, Is.EqualTo(1));
                Assert.That(updatedContainer2.PropertyTypes[0].Name, Is.EqualTo("Test Property 4"));
            }
            else
            {
                Assert.That(updatedContainer1.PropertyTypes.Count, Is.EqualTo(1));
                Assert.That(updatedContainer1.PropertyTypes[0].Name, Is.EqualTo("Test Property 2"));
                Assert.That(updatedContainer2.PropertyTypes.Count, Is.EqualTo(3));
                Assert.That(updatedContainer2.PropertyTypes[0].Name, Is.EqualTo("Test Property 1"));
                Assert.That(updatedContainer2.PropertyTypes[1].Name, Is.EqualTo("Test Property 3"));
                Assert.That(updatedContainer2.PropertyTypes[2].Name, Is.EqualTo("Test Property 4"));
            }

            Assert.That(updateAttempt.Result.NoGroupPropertyTypes.Count(), Is.EqualTo(0));

            var updatedContent = ContentService.GetById(content.Id);
            foreach (var property in properties)
            {
                Assert.That(updatedContent?.Properties[property.Alias]?.GetValue(), Is.EqualTo(property.Name));
            }
        });

        // expect RefreshOther when changing moving properties around internally on the content type
        AssertContentTypeRefreshPayload(refreshedPayloads, createAttempt.Result.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Rearrange_Containers(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container1 = ContentTypePropertyContainerModel("One");
        container1.SortOrder = 0;
        var container2 = ContentTypePropertyContainerModel("Two");
        container2.SortOrder = 1;
        createModel.Containers = new[] { container1, container2 };

        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: container1.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: container2.Key);
        createModel.Properties = new[] { propertyType1, propertyType2 };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        container2.SortOrder = 0;
        container1.SortOrder = 1;
        updateModel.Containers = new[] { container1, container2 };
        updateModel.Properties = new[] { propertyType1, propertyType2 };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.PropertyGroups.Count, Is.EqualTo(2));

        var sortedPropertyGroups = contentType.PropertyGroups.OrderBy(g => g.SortOrder).ToArray();
        Assert.That(sortedPropertyGroups.First().PropertyTypes!.Single().Alias, Is.EqualTo("testProperty2"));
        Assert.That(sortedPropertyGroups.Last().PropertyTypes!.Single().Alias, Is.EqualTo("testProperty1"));

        // expect RefreshOther when only rearranging container sort order (PropertyGroups is not dirty for reordering)
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Keeps_Existing_Container_Alias_When_Container_Is_Unchanged()
    {
        var tab = ContentTypePropertyContainerModel("#Technical data - Display");
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: tab.Key);
        var contentType = await CreateWithContainerAliasesAsync([tab], [propertyType], (tab.Key, "Technical data - Display"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Description = "Changed";
        updateModel.Containers = [tab];
        updateModel.Properties = [propertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single().Alias, Is.EqualTo("Technical data - Display"));
    }

    [Test]
    public async Task Generates_Container_Alias_When_Container_Is_Renamed()
    {
        var tab = ContentTypePropertyContainerModel("My Tab");
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: tab.Key);
        var contentType = await CreateWithContainerAliasesAsync([tab], [propertyType], (tab.Key, "Legacy Tab"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        tab.Name = "Renamed Tab";
        updateModel.Containers = [tab];
        updateModel.Properties = [propertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single().Alias, Is.EqualTo("renamedTab"));
    }

    [Test]
    public async Task Keeps_Existing_Container_Aliases_When_Tab_And_Group_Are_Unchanged()
    {
        var tab = ContentTypePropertyContainerModel("My Tab");
        var group = ContentTypePropertyContainerModel("My Group", type: GroupContainerType);
        group.ParentKey = tab.Key;
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: group.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab, group],
            [propertyType],
            (tab.Key, "Legacy Tab"),
            (group.Key, "Legacy Tab/Legacy Group"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Description = "Changed";
        updateModel.Containers = [tab, group];
        updateModel.Properties = [propertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias, Is.EqualTo("Legacy Tab"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == group.Key).Alias, Is.EqualTo("Legacy Tab/Legacy Group"));
    }

    [Test]
    public async Task Prefixes_New_Group_Alias_With_The_Existing_Alias_Of_Its_Tab()
    {
        var tab = ContentTypePropertyContainerModel("My Tab");
        var group = ContentTypePropertyContainerModel("My Group", type: GroupContainerType);
        group.ParentKey = tab.Key;
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: group.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab, group],
            [propertyType],
            (tab.Key, "Legacy Tab"),
            (group.Key, "Legacy Tab/Legacy Group"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        var newGroup = ContentTypePropertyContainerModel("New Group", type: GroupContainerType);
        newGroup.ParentKey = tab.Key;
        var newPropertyType = ContentTypePropertyTypeModel("New Property", "newProperty", containerKey: newGroup.Key);
        updateModel.Containers = [tab, group, newGroup];
        updateModel.Properties = [propertyType, newPropertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == newGroup.Key).Alias, Is.EqualTo("Legacy Tab/newGroup"));
    }

    [Test]
    public async Task Prefixes_Unchanged_Group_Alias_With_The_New_Alias_Of_A_Renamed_Tab()
    {
        var tab = ContentTypePropertyContainerModel("My Tab");
        var group = ContentTypePropertyContainerModel("My Group", type: GroupContainerType);
        group.ParentKey = tab.Key;
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: group.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab, group],
            [propertyType],
            (tab.Key, "Legacy Tab"),
            (group.Key, "Legacy Tab/Legacy Group"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        tab.Name = "Renamed Tab";
        updateModel.Containers = [tab, group];
        updateModel.Properties = [propertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias, Is.EqualTo("renamedTab"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == group.Key).Alias, Is.EqualTo("renamedTab/Legacy Group"));
    }

    [Test]
    public async Task Keeps_Existing_Group_Alias_Under_The_New_Tab_When_Group_Is_Moved()
    {
        var tab1 = ContentTypePropertyContainerModel("One");
        var tab2 = ContentTypePropertyContainerModel("Two");
        var group = ContentTypePropertyContainerModel("My Group", type: GroupContainerType);
        group.ParentKey = tab1.Key;
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: tab2.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: group.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab1, tab2, group],
            [propertyType1, propertyType2],
            (group.Key, "one/Legacy Group"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        group.ParentKey = tab2.Key;
        updateModel.Containers = [tab2, group];
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == group.Key).Alias, Is.EqualTo("two/Legacy Group"));
    }

    [Test]
    public async Task Keeps_Existing_Group_Alias_When_Its_Tab_Belongs_To_A_Composition()
    {
        var compositionTab = ContentTypePropertyContainerModel("Content");
        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition");
        compositionCreateModel.Containers = [compositionTab];
        compositionCreateModel.Properties = [ContentTypePropertyTypeModel("Composition Property", "compositionProperty", containerKey: compositionTab.Key)];
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;
        Assert.That(compositionContentType.PropertyGroups.Single().Alias, Is.EqualTo("content"));

        Composition[] compositions = [new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition }];
        var group = ContentTypePropertyContainerModel("SEO", type: GroupContainerType);
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: group.Key);
        var createModel = ContentTypeCreateModel("Test", "test", compositions: compositions);
        createModel.Containers = [group];
        createModel.Properties = [propertyType];
        IContentType contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        contentType.PropertyGroups.Single().Alias = "content/seo";
        Assert.That((await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey)).Success, Is.True);
        contentType = (await ContentTypeService.GetAsync(contentType.Key))!;

        var updateModel = ContentTypeUpdateModel("Test", "test", compositions: compositions);
        updateModel.Description = "Changed";
        updateModel.Containers = [group];
        updateModel.Properties = [propertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single().Alias, Is.EqualTo("content/seo"));
    }

    [Test]
    public async Task Removes_Tab_Prefix_When_Group_Is_Moved_Out_Of_Its_Tab()
    {
        var tab = ContentTypePropertyContainerModel("My Tab");
        var group = ContentTypePropertyContainerModel("My Group", type: GroupContainerType);
        group.ParentKey = tab.Key;
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: tab.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: group.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab, group],
            [propertyType1, propertyType2],
            (tab.Key, "Legacy Tab"),
            (group.Key, "Legacy Tab/Legacy Group"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        group.ParentKey = null;
        updateModel.Containers = [tab, group];
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == group.Key).Alias, Is.EqualTo("Legacy Group"));
    }

    [Test]
    public async Task Makes_Alias_Of_Renamed_Container_Unique()
    {
        var tab1 = ContentTypePropertyContainerModel("Bar");
        var tab2 = ContentTypePropertyContainerModel("Baz");
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: tab1.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: tab2.Key);
        var contentType = await CreateWithContainerAliasesAsync([tab1, tab2], [propertyType1, propertyType2], (tab1.Key, "foo"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        tab2.Name = "Foo";
        updateModel.Containers = [tab2, tab1];
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == tab1.Key).Alias, Is.EqualTo("foo"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == tab2.Key).Alias, Is.EqualTo("foo1"));
    }

    [Test]
    public async Task Makes_Alias_Of_New_Container_Unique()
    {
        var tab = ContentTypePropertyContainerModel("Bar");
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: tab.Key);
        var contentType = await CreateWithContainerAliasesAsync([tab], [propertyType], (tab.Key, "foo"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        var newTab = ContentTypePropertyContainerModel("Foo");
        var newPropertyType = ContentTypePropertyTypeModel("New Property", "newProperty", containerKey: newTab.Key);
        updateModel.Containers = [newTab, tab];
        updateModel.Properties = [propertyType, newPropertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias, Is.EqualTo("foo"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == newTab.Key).Alias, Is.EqualTo("foo1"));
    }

    [Test]
    public async Task Makes_Alias_Of_Moved_Group_Unique()
    {
        var tab1 = ContentTypePropertyContainerModel("One");
        var tab2 = ContentTypePropertyContainerModel("Two");
        var group1 = ContentTypePropertyContainerModel("Group A", type: GroupContainerType);
        group1.ParentKey = tab1.Key;
        var group2 = ContentTypePropertyContainerModel("Group B", type: GroupContainerType);
        group2.ParentKey = tab2.Key;
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: group1.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: group2.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab1, tab2, group1, group2],
            [propertyType1, propertyType2],
            (group1.Key, "one/shared"),
            (group2.Key, "two/shared"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        group1.ParentKey = tab2.Key;
        updateModel.Containers = [tab2, group1, group2];
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == group2.Key).Alias, Is.EqualTo("two/shared"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == group1.Key).Alias, Is.EqualTo("two/shared1"));
    }

    [Test]
    public async Task Generates_Container_Alias_When_Group_Is_Converted_To_Tab()
    {
        var tab = ContentTypePropertyContainerModel("My Tab");
        var group = ContentTypePropertyContainerModel("My Group", type: GroupContainerType);
        group.ParentKey = tab.Key;
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: tab.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: group.Key);
        var contentType = await CreateWithContainerAliasesAsync(
            [tab, group],
            [propertyType1, propertyType2],
            (tab.Key, "Legacy Tab"),
            (group.Key, "Legacy Tab/Legacy Group"));

        var updateModel = ContentTypeUpdateModel("Test", "test");
        group.Type = TabContainerType;
        group.ParentKey = null;
        updateModel.Containers = [tab, group];
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.That(contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias, Is.EqualTo("Legacy Tab"));
        Assert.That(contentType.PropertyGroups.Single(g => g.Key == group.Key).Alias, Is.EqualTo("myGroup"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Can_Make_Properties_Orphaned(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container1 = ContentTypePropertyContainerModel("One");
        var container2 = ContentTypePropertyContainerModel("Two");
        createModel.Containers = [container1, container2];

        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1", containerKey: container1.Key);
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2", containerKey: container2.Key);
        createModel.Properties = [propertyType1, propertyType2];

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        updateModel.Containers = [container1];
        propertyType2.ContainerKey = null;
        updateModel.Properties = [propertyType1, propertyType2];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.IsElement, Is.EqualTo(isElement));
        Assert.That(contentType.PropertyGroups.Count, Is.EqualTo(1));
        Assert.That(contentType.PropertyTypes.Count(), Is.EqualTo(2));
        Assert.That(contentType.PropertyGroups.First().PropertyTypes!.Count, Is.EqualTo(1));
        Assert.That(contentType.NoGroupPropertyTypes.Count(), Is.EqualTo(1));

        Assert.That(contentType.PropertyGroups.First().PropertyTypes!.Single().Alias, Is.EqualTo("testProperty1"));
        Assert.That(contentType.NoGroupPropertyTypes.Single().Alias, Is.EqualTo("testProperty2"));

        // expect RefreshOther when modifying container structure
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Removing_Composition_Deletes_The_Composition_Property_Data_Of_The_Composing_Blueprints()
    {
        var compositionProperty = ContentTypePropertyTypeModel("Composition text", "compositionText");
        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition", propertyTypes: [compositionProperty]);
        var composition = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;
        var compositionPropertyTypeIds = composition.PropertyTypes.Select(x => x.Id).ToArray();
        Composition[] compositions = [new() { Key = composition.Key, CompositionType = CompositionType.Composition }];

        var composingProperty = ContentTypePropertyTypeModel("Composing text", "composingText");
        var composingCreateModel = ContentTypeCreateModel("Composing", "composing", propertyTypes: [composingProperty], compositions: compositions);
        var composingType = (await ContentTypeEditingService.CreateAsync(composingCreateModel, Constants.Security.SuperUserKey)).Result!;

        var otherComposingProperty = ContentTypePropertyTypeModel("Other composing text", "otherComposingText");
        var otherComposingCreateModel = ContentTypeCreateModel("Other composing", "otherComposing", propertyTypes: [otherComposingProperty], compositions: compositions);
        var otherComposingType = (await ContentTypeEditingService.CreateAsync(otherComposingCreateModel, Constants.Security.SuperUserKey)).Result!;

        async Task<IContent> CreateBlueprint(IContentType contentType, string ownAlias, string name)
        {
            var createModel = new ContentBlueprintCreateModel
            {
                ContentTypeKey = contentType.Key,
                Variants = [new VariantModel { Name = name }],
                Properties =
                [
                    new PropertyValueModel { Alias = "compositionText", Value = $"{name} compositionText" },
                    new PropertyValueModel { Alias = ownAlias, Value = $"{name} {ownAlias}" },
                ],
            };
            var result = await ContentBlueprintEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
            Assert.That(result.Success, Is.True, result.Status.ToString());
            return result.Result.Content!;
        }

        var composingBlueprints = new List<IContent>();
        for (var i = 0; i < 3; i++)
        {
            composingBlueprints.Add(await CreateBlueprint(composingType, "composingText", $"Composing {i}"));
        }

        var otherComposingBlueprints = new List<IContent>();
        for (var i = 0; i < 2; i++)
        {
            otherComposingBlueprints.Add(await CreateBlueprint(otherComposingType, "otherComposingText", $"Other composing {i}"));
        }

        List<PropertyDataDto> before = FetchAllPropertyData();

        var updateModel = ContentTypeUpdateModel("Composing", "composing", propertyTypes: [composingProperty]);
        var updateResult = await ContentTypeEditingService.UpdateAsync(composingType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(updateResult.Success, Is.True);

        AssertOnlyPropertyDataDeleted(before, compositionPropertyTypeIds, composingBlueprints.Select(x => x.Id).ToArray());
        foreach (IContent blueprint in composingBlueprints)
        {
            Assert.That(ContentService.GetBlueprintById(blueprint.Key)!.Properties.Contains("compositionText"), Is.False);
        }

        foreach (IContent blueprint in otherComposingBlueprints)
        {
            Assert.That(ContentService.GetBlueprintById(blueprint.Key)!.GetValue<string>("compositionText"), Is.Not.Empty);
        }
    }

    [Test]
    public async Task Removing_Composition_Deletes_The_Composition_Property_Data_Of_The_Composing_Elements()
    {
        var compositionProperty = ContentTypePropertyTypeModel("Composition text", "compositionText");
        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition", isElement: true, propertyTypes: [compositionProperty]);
        var composition = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;
        var compositionPropertyTypeIds = composition.PropertyTypes.Select(x => x.Id).ToArray();
        Composition[] compositions = [new() { Key = composition.Key, CompositionType = CompositionType.Composition }];

        var composingProperty = ContentTypePropertyTypeModel("Composing text", "composingText");
        var composingCreateModel = ContentTypeCreateModel("Composing", "composing", isElement: true, propertyTypes: [composingProperty], compositions: compositions);
        composingCreateModel.AllowedInLibrary = true;
        var composingType = (await ContentTypeEditingService.CreateAsync(composingCreateModel, Constants.Security.SuperUserKey)).Result!;

        var otherComposingProperty = ContentTypePropertyTypeModel("Other composing text", "otherComposingText");
        var otherComposingCreateModel = ContentTypeCreateModel("Other composing", "otherComposing", isElement: true, propertyTypes: [otherComposingProperty], compositions: compositions);
        otherComposingCreateModel.AllowedInLibrary = true;
        var otherComposingType = (await ContentTypeEditingService.CreateAsync(otherComposingCreateModel, Constants.Security.SuperUserKey)).Result!;

        async Task<IElement> CreateElement(IContentType contentType, string ownAlias, string name)
        {
            var createModel = new ElementCreateModel
            {
                ContentTypeKey = contentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants = [new VariantModel { Name = name }],
                Properties =
                [
                    new PropertyValueModel { Alias = "compositionText", Value = $"{name} compositionText" },
                    new PropertyValueModel { Alias = ownAlias, Value = $"{name} {ownAlias}" },
                ],
            };
            var result = await ElementEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
            Assert.That(result.Success, Is.True, result.Status.ToString());
            return result.Result.Content!;
        }

        var composingElements = new List<IElement>();
        for (var i = 0; i < 3; i++)
        {
            composingElements.Add(await CreateElement(composingType, "composingText", $"Composing {i}"));
        }

        var otherComposingElements = new List<IElement>();
        for (var i = 0; i < 2; i++)
        {
            otherComposingElements.Add(await CreateElement(otherComposingType, "otherComposingText", $"Other composing {i}"));
        }

        List<PropertyDataDto> before = FetchAllPropertyData();

        var updateModel = ContentTypeUpdateModel("Composing", "composing", isElement: true, propertyTypes: [composingProperty]);
        updateModel.AllowedInLibrary = true;
        var updateResult = await ContentTypeEditingService.UpdateAsync(composingType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(updateResult.Success, Is.True);

        AssertOnlyPropertyDataDeleted(before, compositionPropertyTypeIds, composingElements.Select(x => x.Id).ToArray());
        foreach (IElement element in composingElements)
        {
            Assert.That(ElementService.GetById(element.Key)!.Properties.Contains("compositionText"), Is.False);
        }

        foreach (IElement element in otherComposingElements)
        {
            Assert.That(ElementService.GetById(element.Key)!.GetValue<string>("compositionText"), Is.Not.Empty);
        }
    }

    [Test]
    public async Task Can_Add_Compositions()
    {
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1");
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2");

        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition");
        compositionCreateModel.Properties = new[] { propertyType1 };
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Properties = new[] { propertyType2 };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Properties = new[] { propertyType2 };
        updateModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition }
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.ContentTypeComposition.Count(), Is.EqualTo(1));
        Assert.That(contentType.ContentTypeComposition.Single().Key, Is.EqualTo(compositionContentType.Key));
        var propertyTypeAliases = contentType.CompositionPropertyTypes.Select(c => c.Alias).ToArray();
        Assert.That(propertyTypeAliases.Length, Is.EqualTo(2));
        Assert.That(propertyTypeAliases.Contains("testProperty1"), Is.True);
        Assert.That(propertyTypeAliases.Contains("testProperty2"), Is.True);

        // expect RefreshMain when adding compositions - the composition's properties become part of this
        // content type (and any type composed of or inheriting from it), so it is a main-impact change.
        // It is also flagged RawDataUnaffected: the composed-in aliases have no stored values yet, so the
        // cmsContentNu blobs stay valid and only the converted content cache needs clearing (no rebuild).
        // CompositionAdded (which includes RefreshOther) is still reported alongside it as the granular reason.
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RawDataUnaffected | ContentTypeChangeTypes.CompositionAdded);
    }

    [Test]
    public async Task Can_Reapply_Compositions()
    {
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1");
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2");

        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition");
        compositionCreateModel.Properties = new[] { propertyType1 };
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Properties = new[] { propertyType2 };
        createModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition }
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Properties = new[] { propertyType2 };
        updateModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition }
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.ContentTypeComposition.Count(), Is.EqualTo(1));
        Assert.That(contentType.ContentTypeComposition.Single().Key, Is.EqualTo(compositionContentType.Key));
        var propertyTypeAliases = contentType.CompositionPropertyTypes.Select(c => c.Alias).ToArray();
        Assert.That(propertyTypeAliases.Length, Is.EqualTo(2));
        Assert.That(propertyTypeAliases.Contains("testProperty1"), Is.True);
        Assert.That(propertyTypeAliases.Contains("testProperty2"), Is.True);

        // expect RefreshOther when re-applying the same compositions (in principle, nothing changes)
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Adding_A_Property_Refreshes_The_Content_Types_Composed_Of_It()
    {
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(
            ContentTypeCreateModel("Composition", "composition"),
            Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition },
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Composition", "composition");
        updateModel.Properties = new[] { ContentTypePropertyTypeModel("Test Property", "testProperty") };

        var result = await ContentTypeEditingService.UpdateAsync(compositionContentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // The composing content type now exposes the added property, so it has to be refreshed alongside the
        // content type the property was added to. The new alias has no stored value, so neither needs a rebuild.
        Assert.That(refreshedPayloads, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(refreshedPayloads!.Length, Is.EqualTo(2));
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, compositionContentType.Id, ContentTypeChangeTypes.PropertyAdded);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
            Assert.That(refreshedPayloads.Any(x => x.ChangeTypes.RequiresRawDataRebuild()), Is.False, "no payload should require a raw data rebuild");
        });
    }

    [Test]
    public async Task Changing_Property_Variation_Rebuilds_Every_Content_Type_Deriving_From_It()
    {
        var (root, middle, leaf) = await CreateInheritanceChainAsync(variesByCulture: true);

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var container = ContentTypePropertyContainerModel(key: root.PropertyGroups.Single().Key);
        var propertyTypeModel = ContentTypePropertyTypeModel("rootProperty", "rootProperty", containerKey: container.Key);
        propertyTypeModel.VariesByCulture = true;
        var updateModel = ContentTypeUpdateModel("Root", alias: root.Alias, propertyTypes: [propertyTypeModel], containers: [container]);
        updateModel.VariesByCulture = true;

        var result = await ContentTypeEditingService.UpdateAsync(root, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        // The stored values change shape on every type that inherits the property, at any depth.
        Assert.That(refreshedPayloads, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(refreshedPayloads!.Length, Is.EqualTo(3));
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, root.Id, ContentTypeChangeTypes.PropertyVariationChanged);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, middle.Id, ContentTypeChangeTypes.RefreshMain);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, leaf.Id, ContentTypeChangeTypes.RefreshMain);
        });
    }

    [Test]
    public async Task Removing_A_Property_Refreshes_Every_Content_Type_Deriving_From_It_Without_A_Rebuild()
    {
        var (root, middle, leaf) = await CreateInheritanceChainAsync();

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Root",
            alias: root.Alias,
            propertyTypes: [],
            containers: [ContentTypePropertyContainerModel(key: root.PropertyGroups.Single().Key)]);

        var result = await ContentTypeEditingService.UpdateAsync(root, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        // Every type that inherited the property loses it, at any depth, but the orphaned stored value is never
        // read again, so none of them needs a rebuild.
        Assert.That(refreshedPayloads, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(refreshedPayloads!.Length, Is.EqualTo(3));
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, root.Id, ContentTypeChangeTypes.PropertyRemoved | ContentTypeChangeTypes.RawDataUnaffected);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, middle.Id, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RawDataUnaffected);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, leaf.Id, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RawDataUnaffected);
        });
    }

    [Test]
    public async Task Can_Remove_Compositions()
    {
        var propertyType1 = ContentTypePropertyTypeModel("Test Property 1", "testProperty1");
        var propertyType2 = ContentTypePropertyTypeModel("Test Property 2", "testProperty2");

        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition");
        compositionCreateModel.Properties = new[] { propertyType1 };
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Properties = new[] { propertyType2 };
        createModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition }
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Properties = new[] { propertyType2 };
        updateModel.Compositions = Array.Empty<Composition>();

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.ContentTypeComposition, Is.Empty);
        Assert.That(contentType.CompositionPropertyTypes.Count(), Is.EqualTo(1));
        Assert.That(contentType.CompositionPropertyTypes.Single().Alias, Is.EqualTo("testProperty2"));

        // expect CompositionRemoved (which includes RefreshMain) when removing compositions
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.CompositionRemoved);
    }

    [Test]
    public async Task Updating_Compositions_Deletes_Only_The_Property_Data_Of_The_Removed_Composition()
    {
        async Task<IContentType> CreateComposition(string name, string propertyAlias)
        {
            var model = ContentTypeCreateModel(name, propertyTypes: [ContentTypePropertyTypeModel(name, propertyAlias)]);
            return (await ContentTypeEditingService.CreateAsync(model, Constants.Security.SuperUserKey)).Result!;
        }

        var removedComposition = await CreateComposition("Removed", "removedProperty");
        var keptComposition = await CreateComposition("Kept", "keptProperty");
        var addedComposition = await CreateComposition("Added", "addedProperty");

        var ownProperty = ContentTypePropertyTypeModel("Own Property", "ownProperty");
        var createModel = ContentTypeCreateModel(
            "Test",
            "test",
            propertyTypes: [ownProperty],
            compositions:
            [
                new Composition { Key = removedComposition.Key, CompositionType = CompositionType.Composition },
                new Composition { Key = keptComposition.Key, CompositionType = CompositionType.Composition },
            ]);
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        for (var i = 0; i < 2; i++)
        {
            var content = ContentBuilder.CreateBasicContent(contentType);
            content.Name = $"Content {i}";
            content.SetValue("removedProperty", $"Removed value {i}");
            content.SetValue("keptProperty", $"Kept value {i}");
            content.SetValue("ownProperty", $"Own value {i}");
            ContentService.Save(content);
            ContentService.Publish(content, ["*"]);
        }

        var removedPropertyTypeIds = removedComposition.PropertyTypes.Select(x => x.Id).ToArray();
        List<PropertyDataDto> before = FetchAllPropertyData();
        Assert.That(before.Count(x => removedPropertyTypeIds.Contains(x.PropertyTypeId)), Is.GreaterThan(0));

        // Swapping compositions in one save removes before it adds, so the added composition must be unaffected too.
        var updateModel = ContentTypeUpdateModel(
            "Test",
            "test",
            propertyTypes: [ownProperty],
            compositions:
            [
                new Composition { Key = keptComposition.Key, CompositionType = CompositionType.Composition },
                new Composition { Key = addedComposition.Key, CompositionType = CompositionType.Composition },
            ]);
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        var expectedRemainingIds = before
            .Where(x => removedPropertyTypeIds.Contains(x.PropertyTypeId) is false)
            .Select(x => x.Id)
            .ToArray();
        Assert.That(FetchAllPropertyData().Select(x => x.Id), Is.EquivalentTo(expectedRemainingIds));
    }

    private List<PropertyDataDto> FetchAllPropertyData()
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        return scope.Database.Fetch<PropertyDataDto>();
    }

    [Test]
    public async Task Can_Reapply_Inheritance()
    {
        var parentContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }
            });

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;
        var originalPath = contentType.Path;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }
            });

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.That(contentType, Is.Not.Null);
        Assert.That(contentType.ContentTypeComposition.Count(), Is.EqualTo(1));
        Assert.That(contentType.ParentId, Is.EqualTo(parentContentType.Id));
        Assert.That(contentType.Path, Is.EqualTo(originalPath));
        Assert.That(contentType.Path, Is.EqualTo($"-1,{parentContentType.Id},{contentType.Id}"));

        // expect RefreshOther when re-applying inheritance (in principle, nothing changes)
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Update_History_Cleanup()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Cleanup = new ContentTypeCleanup
        {
            PreventCleanup = true, KeepAllVersionsNewerThanDays = 123, KeepLatestVersionPerDayForDays = 456
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test updated", "test");
        updateModel.Cleanup = new ContentTypeCleanup
        {
            PreventCleanup = false, KeepAllVersionsNewerThanDays = 234, KeepLatestVersionPerDayForDays = 567
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.That(contentType, Is.Not.Null);

        Assert.That(contentType.HistoryCleanup, Is.Not.Null);
        Assert.That(contentType.HistoryCleanup.PreventCleanup, Is.False);
        Assert.That(contentType.HistoryCleanup.KeepAllVersionsNewerThanDays, Is.EqualTo(234));
        Assert.That(contentType.HistoryCleanup.KeepLatestVersionPerDayForDays, Is.EqualTo(567));

        // expect RefreshOther when changing name.
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Reapply_Compositions_For_Content_Type_With_Children()
    {
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Composition"), Constants.Security.SuperUserKey)).Result!;
        var parentContentType = (await ContentTypeEditingService.CreateAsync(
                ContentTypeCreateModel(
                    "Parent",
                    compositions: [new Composition { CompositionType = CompositionType.Composition, Key = compositionContentType.Key }]),
                Constants.Security.SuperUserKey)).Result!;
        var childContentType = (await ContentTypeEditingService.CreateAsync(
                ContentTypeCreateModel(
                    "Child",
                    compositions: [new Composition { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }]),
                Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Parent Updated",
            alias: parentContentType.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = compositionContentType.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parentContentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        parentContentType = await ContentTypeService.GetAsync(parentContentType.Key);

        Assert.That(parentContentType, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(parentContentType.Name, Is.EqualTo("Parent Updated"));
            Assert.That(parentContentType.ContentTypeComposition.Count(), Is.EqualTo(1));
            Assert.That(parentContentType.ContentTypeComposition.Single().Key, Is.EqualTo(compositionContentType.Key));
        });

        childContentType = await ContentTypeService.GetAsync(childContentType.Key);

        Assert.That(childContentType, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(childContentType.Name, Is.EqualTo("Child"));
            Assert.That(childContentType.ContentTypeComposition.Count(), Is.EqualTo(1));
            Assert.That(childContentType.ContentTypeComposition.Single().Key, Is.EqualTo(parentContentType.Key));
        });

        // expect RefreshOther when re-applying compositions with a name change
        AssertContentTypeRefreshPayload(refreshedPayloads, parentContentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Remove_Compositions_For_Content_Type_With_Children()
    {
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Composition"), Constants.Security.SuperUserKey)).Result!;
        var parentContentType = (await ContentTypeEditingService.CreateAsync(
                ContentTypeCreateModel(
                    "Parent",
                    compositions: [new Composition { CompositionType = CompositionType.Composition, Key = compositionContentType.Key }]),
                Constants.Security.SuperUserKey)).Result!;
        var childContentType = (await ContentTypeEditingService.CreateAsync(
                ContentTypeCreateModel(
                    "Child",
                    compositions: [new Composition { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }]),
                Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Parent Updated", alias: parentContentType.Alias, compositions: []);

        var result = await ContentTypeEditingService.UpdateAsync(parentContentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        // Ensure it's actually persisted
        parentContentType = await ContentTypeService.GetAsync(parentContentType.Key);

        Assert.That(parentContentType, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(parentContentType.Name, Is.EqualTo("Parent Updated"));
            Assert.That(parentContentType.ContentTypeComposition, Is.Empty);
        });

        childContentType = await ContentTypeService.GetAsync(childContentType.Key);

        Assert.That(childContentType, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(childContentType.Name, Is.EqualTo("Child"));
            Assert.That(childContentType.ContentTypeComposition.Count(), Is.EqualTo(1));
            Assert.That(childContentType.ContentTypeComposition.Single().Key, Is.EqualTo(parentContentType.Key));
        });

        // expect CompositionRemoved for the parent and RefreshMain for the child (affected through composition propagation)
        Assert.That(refreshedPayloads, Is.Not.Null);
        Assert.That(refreshedPayloads.Length, Is.EqualTo(2));
        AssertContentTypeRefreshPayload([refreshedPayloads.First()], parentContentType.Id, ContentTypeChangeTypes.CompositionRemoved);
        AssertContentTypeRefreshPayload([refreshedPayloads.Last()], childContentType.Id, ContentTypeChangeTypes.RefreshMain);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Cannot_Move_Properties_To_Non_Existing_Containers(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container = ContentTypePropertyContainerModel("One");
        createModel.Containers = new[] { container };

        var property = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        createModel.Properties = new[] { property };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        property.ContainerKey = Guid.NewGuid();
        updateModel.Containers = new[] { container };
        updateModel.Properties = new[] { property };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.MissingContainer));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Cannot_Move_Containers_To_Non_Existing_Containers(bool isElement)
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: isElement);
        var container = ContentTypePropertyContainerModel("One");
        createModel.Containers = new[] { container };

        var property = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        createModel.Properties = new[] { property };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: isElement);
        container.ParentKey = Guid.NewGuid();
        updateModel.Containers = new[] { container };
        updateModel.Properties = new[] { property };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.MissingContainer));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Cannot_Add_Self_As_Composition()
    {
        var property = ContentTypePropertyTypeModel("Test Property", "testProperty");
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Properties = new[] { property };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Properties = new[] { property };
        updateModel.Compositions = new[]
        {
            new Composition { Key = contentType.Key, CompositionType = CompositionType.Composition }
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidComposition));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Cannot_Change_Inheritance()
    {
        var parentContentType1 = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent1"), Constants.Security.SuperUserKey)).Result!;
        var parentContentType2 = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent2"), Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType1.Key }
            });

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType2.Key }
            });

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidInheritance));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Cannot_Add_Inheritance()
    {
        var parentContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        var contentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Child"), Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }
            });

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidInheritance));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Cannot_Add_Multiple_Inheritance()
    {
        var parentContentType1 = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent1"), Constants.Security.SuperUserKey)).Result!;
        var parentContentType2 = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent2"), Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType1.Key }
            });

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType1.Key },
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType2.Key }
            });

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidInheritance));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Cannot_Add_Self_As_Inheritance()
    {
        var createModel = ContentTypeCreateModel("Test", "test");

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Compositions = new Composition[]
        {
            new() { CompositionType = CompositionType.Inheritance, Key = contentType.Key }
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidInheritance));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Cannot_Add_Inheritance_When_Created_In_A_Folder()
    {
        EntityContainer container = ContentTypeService.CreateContainer(Constants.System.Root, Guid.NewGuid(), "Test folder").Result!.Entity;

        var parentContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        var contentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Child", containerKey: container.Key), Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Child",
            compositions: new Composition[]
            {
                new() { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }
            });

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidInheritance));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [TestCase(CompositionType.Composition, CompositionType.Inheritance)]
    [TestCase(CompositionType.Inheritance, CompositionType.Composition)]
    public async Task Cannot_Change_Composition_To_Inheritance(CompositionType from, CompositionType to)
    {
        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition");
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;

        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = from }
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Compositions = new[]
        {
            new Composition { Key = compositionContentType.Key, CompositionType = to }
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidInheritance));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [TestCase("something")]
    [TestCase("tab")]
    [TestCase("group")]
    public async Task Cannot_Update_Container_Types_To_Unknown_Types(string containerType)
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        var container = ContentTypePropertyContainerModel("One");
        createModel.Containers = new[] { container };

        var property = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: container.Key);
        createModel.Properties = new[] { property };

        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        container.Type = containerType;
        updateModel.Containers = new[] { container };
        updateModel.Properties = new[] { property };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidContainerType));

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }


    // A content type that is only inherited from (not used as a true composition) can still gain
    // compositions of its own - being inherited from must not lock its compositions. See issue #23103.
    [Test]
    public async Task Can_Add_Compositions_For_Content_Type_With_Children()
    {
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Composition"), Constants.Security.SuperUserKey)).Result!;
        var parentContentType = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        var childContentType = (await ContentTypeEditingService.CreateAsync(
                ContentTypeCreateModel(
                    "Child",
                    compositions: [new Composition { CompositionType = CompositionType.Inheritance, Key = parentContentType.Key }]),
                Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parentContentType.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = compositionContentType.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parentContentType, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        // The composition is persisted on the (inherited-from) parent
        parentContentType = await ContentTypeService.GetAsync(parentContentType.Key);

        Assert.That(parentContentType, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(parentContentType.ContentTypeComposition.Count(), Is.EqualTo(1));
            Assert.That(parentContentType.ContentTypeComposition.Single().Key, Is.EqualTo(compositionContentType.Key));
        });

        // The child still inherits from the parent
        childContentType = await ContentTypeService.GetAsync(childContentType.Key);

        Assert.That(childContentType, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(childContentType.Name, Is.EqualTo("Child"));
            Assert.That(childContentType.ContentTypeComposition.Count(), Is.EqualTo(1));
            Assert.That(childContentType.ContentTypeComposition.Single().Key, Is.EqualTo(parentContentType.Key));
        });
    }

    [Test]
    public async Task Cannot_Add_Composition_With_Conflicting_Property_Type_Alias()
    {
        var targetContentTypePropertyType = ContentTypePropertyTypeModel("Test Property", "testProperty");
        var targetContentType = (await ContentTypeEditingService.CreateAsync(
            ContentTypeCreateModel(
                "Target",
                propertyTypes: [targetContentTypePropertyType]),
            Constants.Security.SuperUserKey)).Result!;

        var compositionContentType = (await ContentTypeEditingService.CreateAsync(
            ContentTypeCreateModel(
                "Composition",
                propertyTypes: [ContentTypePropertyTypeModel("Same Test Property Alias", "testProperty")]),
            Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Target",
            propertyTypes: [targetContentTypePropertyType],
            compositions: [new() { CompositionType = CompositionType.Composition, Key = compositionContentType.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(targetContentType, updateModel, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.DuplicatePropertyTypeAlias));
        });

        // no changes should have been notified
        Assert.That(refreshedPayloads, Is.Null);
    }

    [Test]
    public async Task Can_Add_Composition_With_Conflicting_Property_Type_Alias_When_The_Property_Type_Is_Removed_From_Target()
    {
        var targetContentType = (await ContentTypeEditingService.CreateAsync(
            ContentTypeCreateModel(
                "Target",
                propertyTypes: [ContentTypePropertyTypeModel("Test Property", "testProperty")]),
            Constants.Security.SuperUserKey)).Result!;

        var compositionContentType = (await ContentTypeEditingService.CreateAsync(
            ContentTypeCreateModel(
                "Composition",
                propertyTypes: [ContentTypePropertyTypeModel("Same Test Property Alias", "testProperty")]),
            Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel(
            "Target",
            propertyTypes: [],
            compositions: [new() { CompositionType = CompositionType.Composition, Key = compositionContentType.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(targetContentType, updateModel, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.Success));
        });

        // Verify the composition was added and the property from the composition is accessible.
        var updatedContentType = result.Result!;
        Assert.Multiple(() =>
        {
            Assert.That(updatedContentType.ContentTypeComposition.Count(), Is.EqualTo(1));
            Assert.That(updatedContentType.ContentTypeComposition.Single().Key, Is.EqualTo(compositionContentType.Key));

            // The property should come from the composition, not be a local property
            Assert.That(updatedContentType.PropertyTypes.Count(), Is.EqualTo(0));

            // The property from the composition should be accessible via CompositionPropertyTypes
            Assert.That(updatedContentType.CompositionPropertyTypes.Count(), Is.EqualTo(1));
            var compositionProperty = updatedContentType.CompositionPropertyTypes.Single();
            Assert.That(compositionProperty.Alias, Is.EqualTo("testProperty"));
            Assert.That(compositionProperty.Name, Is.EqualTo("Same Test Property Alias"));
        });

        // expect PropertyRemoved (which includes RefreshMain), because a property was removed to "make room" for the
        // new composition - AND CompositionAdded, because the composition was also added in the same operation
        AssertContentTypeRefreshPayload(refreshedPayloads, targetContentType.Id, ContentTypeChangeTypes.PropertyRemoved | ContentTypeChangeTypes.CompositionAdded);
    }

    private static void AssertContentTypeRefreshPayload(ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads, int expectedContentTypeId, ContentTypeChangeTypes expectedChangeTypes)
    {
        Assert.That(refreshedPayloads, Is.Not.Null);
        Assert.That(refreshedPayloads.Length, Is.EqualTo(1));
        Assert.Multiple(() => AssertContentTypeRefreshPayloadFor(refreshedPayloads, expectedContentTypeId, expectedChangeTypes));
    }

    private static void AssertContentTypeRefreshPayloadFor(ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads, int expectedContentTypeId, ContentTypeChangeTypes expectedChangeTypes)
    {
        ContentTypeCacheRefresher.JsonPayload? payload = refreshedPayloads.SingleOrDefault(x => x.Id == expectedContentTypeId);
        Assert.That(payload, Is.Not.Null, $"expected a single payload for content type {expectedContentTypeId}");
        Assert.That(payload!.ChangeTypes, Is.EqualTo(expectedChangeTypes));
        Assert.That(payload.ItemType, Is.EqualTo(nameof(IContentType)));
    }

    [Test]
    public async Task Can_Update_Element_Type_With_Segment_Variation()
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: true);
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        updateModel.VariesBySegment = true;

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.Success));
    }

    [Test]
    public async Task Can_Switch_To_Element_Type_With_Existing_Segment_Variation()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.VariesBySegment = true;
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        updateModel.VariesBySegment = true;

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.Success));
    }

    [Test]
    public async Task Cannot_Switch_Document_To_Element_When_Content_Exists()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedAsRoot = true;
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var content = ContentService.Create("Test Content", Constants.System.Root, contentType.Alias);
        var saveResult = ContentService.Save(content);
        Assert.That(saveResult.Success, Is.True);

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidElementFlagDocumentHasContent));
    }

    [Test]
    public async Task Cannot_Switch_Element_To_Document_When_Element_Instances_Exist()
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: true);
        createModel.AllowedInLibrary = true;
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var element = new Element("Test Element", contentType);
        var saveResult = ElementService.Save(element);
        Assert.That(saveResult.Success, Is.True);

        var updateModel = ContentTypeUpdateModel("Test", "test");
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidElementFlagElementHasContent));
    }

    [Test]
    public async Task Cannot_Switch_Element_To_Document_When_Used_In_Block_Structure()
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: true);
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var dataType = DataTypeBuilder.CreateSimpleElementDataType(
            IOHelper,
            Constants.PropertyEditors.Aliases.BlockList,
            contentType.Key,
            elementSettingKey: null);
        var dataTypeResult = await DataTypeService.CreateAsync(dataType, Constants.Security.SuperUserKey);
        Assert.That(dataTypeResult.Success, Is.True);

        var updateModel = ContentTypeUpdateModel("Test", "test");
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidElementFlagElementIsUsedInPropertyEditorConfiguration));
    }

    [Test]
    public async Task Can_Add_Composition_With_Non_Colliding_Property_To_Inherited_Parent()
    {
        var composition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Composition", "compositionProperty"), Constants.Security.SuperUserKey)).Result!;
        var parent = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key, "childProperty"), Constants.Security.SuperUserKey);

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = composition.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        // no alias collision with the descendant, so the composition is allowed
        Assert.That(result.Success, Is.True, result.Status.ToString());
    }

    [Test]
    public async Task Cannot_Add_Composition_Whose_Property_Alias_Collides_With_Descendant_Own_Property()
    {
        var composition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Composition", "sharedAlias"), Constants.Security.SuperUserKey)).Result!;
        var parent = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key, "sharedAlias"), Constants.Security.SuperUserKey);

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = composition.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        // the collision is caught while validating the requested composition itself, not the content type's own properties
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidComposition));
    }

    [Test]
    public async Task Cannot_Add_Property_Whose_Alias_Collides_With_Descendant_Own_Property()
    {
        var parent = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key, "sharedAlias"), Constants.Security.SuperUserKey);

        var container = ContentTypePropertyContainerModel();
        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            propertyTypes: [ContentTypePropertyTypeModel("sharedAlias", "sharedAlias", containerKey: container.Key)],
            containers: [container]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.DuplicatePropertyTypeAlias));
    }

    [Test]
    public async Task Cannot_Add_Composition_Whose_Property_Alias_Collides_With_Grandchild_Own_Property()
    {
        var composition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Composition", "sharedAlias"), Constants.Security.SuperUserKey)).Result!;
        var parent = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        var child = (await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key), Constants.Security.SuperUserKey)).Result!;
        await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Grandchild", child.Key, "sharedAlias"), Constants.Security.SuperUserKey);

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = composition.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidComposition));
    }

    [Test]
    public async Task Cannot_Add_Composition_Whose_Property_Alias_Collides_With_Descendant_Inherited_Composition_Property()
    {
        var sharedComposition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Shared Composition", "sharedAlias"), Constants.Security.SuperUserKey)).Result!;
        var parent = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;

        // the child inherits from the parent AND composes sharedComposition, so it gets "sharedAlias" from one
        // of its own compositions rather than as an own property
        var childModel = ContentTypeCreateModel(
            "Child",
            compositions:
            [
                new Composition { CompositionType = CompositionType.Inheritance, Key = parent.Key },
                new Composition { CompositionType = CompositionType.Composition, Key = sharedComposition.Key },
            ]);
        await ContentTypeEditingService.CreateAsync(childModel, Constants.Security.SuperUserKey);

        // adding another composition carrying "sharedAlias" to the parent would give the child that alias twice
        var newComposition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("New Composition", "sharedAlias"), Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = newComposition.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Status, Is.EqualTo(ContentTypeOperationStatus.InvalidComposition));
    }

    [Test]
    public async Task Descendant_Inherits_Property_From_Composition_Added_To_Parent()
    {
        var composition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Composition", "compProperty"), Constants.Security.SuperUserKey)).Result!;
        var parent = (await ContentTypeEditingService.CreateAsync(ContentTypeCreateModel("Parent"), Constants.Security.SuperUserKey)).Result!;
        var child = (await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key), Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = composition.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        // the child inherits the composition's property through its (now-composed) parent
        child = await ContentTypeService.GetAsync(child.Key);
        Assert.That(child, Is.Not.Null);
        Assert.That(child.CompositionPropertyTypes.Any(p => p.Alias == "compProperty"), Is.True);
    }

    [Test]
    public async Task Can_Reapply_Composition_With_Property_When_It_Has_An_Inheriting_Child()
    {
        var composition = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Composition C", "shared"), Constants.Security.SuperUserKey)).Result!;
        var parent = (await ContentTypeEditingService.CreateAsync(
                ContentTypeCreateModel(
                    "Parent",
                    compositions: [new Composition { CompositionType = CompositionType.Composition, Key = composition.Key }]),
                Constants.Security.SuperUserKey)).Result!;
        await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key), Constants.Security.SuperUserKey);

        var updateModel = ContentTypeUpdateModel(
            "Parent",
            alias: parent.Alias,
            compositions: [new() { CompositionType = CompositionType.Composition, Key = composition.Key }]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.True, result.Status.ToString());
    }

    [Test]
    public async Task Can_Resave_Own_Property_When_Content_Type_Has_An_Inheriting_Child()
    {
        var parent = (await ContentTypeEditingService.CreateAsync(CompositionModelWithProperty("Parent", "own1"), Constants.Security.SuperUserKey)).Result!;
        await ContentTypeEditingService.CreateAsync(ChildModelInheriting("Child", parent.Key), Constants.Security.SuperUserKey);

        var container = ContentTypePropertyContainerModel();
        var updateModel = ContentTypeUpdateModel(
            "Parent Renamed",
            alias: parent.Alias,
            propertyTypes: [ContentTypePropertyTypeModel("own1", "own1", containerKey: container.Key)],
            containers: [container]);

        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.True, result.Status.ToString());
    }

    private ContentTypeCreateModel ChildModelInheriting(string name, Guid parentKey, string? ownPropertyAlias = null)
    {
        IEnumerable<ContentTypePropertyTypeModel> properties = Enumerable.Empty<ContentTypePropertyTypeModel>();
        IEnumerable<ContentTypePropertyContainerModel> containers = Enumerable.Empty<ContentTypePropertyContainerModel>();
        if (ownPropertyAlias is not null)
        {
            var container = ContentTypePropertyContainerModel();
            properties = [ContentTypePropertyTypeModel(ownPropertyAlias, ownPropertyAlias, containerKey: container.Key)];
            containers = [container];
        }

        return ContentTypeCreateModel(
            name,
            propertyTypes: properties,
            containers: containers,
            compositions: [new Composition { CompositionType = CompositionType.Inheritance, Key = parentKey }]);
    }

    private async Task<(IContentType Root, IContentType Middle, IContentType Leaf)> CreateInheritanceChainAsync(bool variesByCulture = false)
    {
        var rootModel = CompositionModelWithProperty("Root", "rootProperty");
        rootModel.VariesByCulture = variesByCulture;
        var root = (await ContentTypeEditingService.CreateAsync(rootModel, Constants.Security.SuperUserKey)).Result!;

        var middleModel = ChildModelInheriting("Middle", root.Key);
        middleModel.VariesByCulture = variesByCulture;
        var middle = (await ContentTypeEditingService.CreateAsync(middleModel, Constants.Security.SuperUserKey)).Result!;

        var leafModel = ChildModelInheriting("Leaf", middle.Key);
        leafModel.VariesByCulture = variesByCulture;
        var leaf = (await ContentTypeEditingService.CreateAsync(leafModel, Constants.Security.SuperUserKey)).Result!;

        return (root, middle, leaf);
    }

    private async Task<IContentType> CreateWithContainerAliasesAsync(
        ContentTypePropertyContainerModel[] containers,
        ContentTypePropertyTypeModel[] propertyTypes,
        params (Guid Key, string Alias)[] containerAliases)
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Containers = containers;
        createModel.Properties = propertyTypes;
        IContentType contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        // the editing service only generates aliases from names; others come from e.g. migrations or packages
        foreach ((Guid key, string alias) in containerAliases)
        {
            contentType.PropertyGroups.Single(g => g.Key == key).Alias = alias;
        }

        Assert.That((await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey)).Success, Is.True);
        return (await ContentTypeService.GetAsync(contentType.Key))!;
    }

    private ContentTypeCreateModel CompositionModelWithProperty(string name, string propertyAlias)
    {
        var container = ContentTypePropertyContainerModel();
        return ContentTypeCreateModel(
            name,
            propertyTypes: [ContentTypePropertyTypeModel(propertyAlias, propertyAlias, containerKey: container.Key)],
            containers: [container]);
    }
}
