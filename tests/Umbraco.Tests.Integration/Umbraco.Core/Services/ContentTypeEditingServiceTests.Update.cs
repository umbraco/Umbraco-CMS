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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("content", contentType!.PropertyGroups.Single(g => g.Key == tab1.Key).Alias);
        Assert.AreEqual("content1", contentType.PropertyGroups.Single(g => g.Key == tab2.Key).Alias);
        Assert.AreEqual(2, contentType.PropertyTypes.Count());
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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.IsNotNull(contentType);

        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual("test", contentType.Alias);
        Assert.AreEqual("Test updated", contentType.Name);
        Assert.AreEqual(result.Result.Id, contentType.Id);
        Assert.AreEqual(result.Result.Key, contentType.Key);
        Assert.AreEqual("This is the Test description updated", contentType.Description);
        Assert.AreEqual("icon icon-something-updated", contentType.Icon);
        Assert.IsFalse(contentType.AllowedAsRoot);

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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.IsNotNull(contentType);

        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual("testUpdated", contentType.Alias);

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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.IsNotNull(contentType);

        Assert.AreEqual(!variesByCulture, contentType.VariesByCulture());
        Assert.AreEqual(!variesBySegment, contentType.VariesBySegment());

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
            Assert.AreEqual("testProperty", propertyType.Alias);
            Assert.IsTrue(propertyType.VariesByNothing());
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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.IsNotNull(contentType);

        propertyType = contentType.PropertyTypes.Single();
        Assert.Multiple(() =>
        {
            Assert.AreEqual("testProperty", propertyType.Alias);
            Assert.AreEqual(variesByCulture, propertyType.VariesByCulture());
            Assert.AreEqual(variesBySegment, propertyType.VariesBySegment());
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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.IsNotNull(contentType);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.IsNotNull(allowedContentTypes);
        Assert.AreEqual(2, allowedContentTypes.Length);
        Assert.IsTrue(allowedContentTypes.Any(c => c.Key == allowedOne.Key && c.SortOrder == 0 && c.Alias == allowedOne.Alias));
        Assert.IsTrue(allowedContentTypes.Any(c => c.Key == allowedTwo.Key && c.SortOrder == 1 && c.Alias == allowedTwo.Alias));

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.IsNotNull(contentType);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.IsNotNull(allowedContentTypes);
        Assert.AreEqual(0, allowedContentTypes.Length);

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.IsNotNull(contentType);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.IsNotNull(allowedContentTypes);
        Assert.AreEqual(2, allowedContentTypes.Length);
        Assert.IsTrue(allowedContentTypes.Any(c => c.Key == allowedOne.Key && c.SortOrder == 1 && c.Alias == allowedOne.Alias));
        Assert.IsTrue(allowedContentTypes.Any(c => c.Key == allowedTwo.Key && c.SortOrder == 0 && c.Alias == allowedTwo.Alias));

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        contentType = await ContentTypeService.GetAsync(result.Result.Key);
        Assert.IsNotNull(contentType);

        var allowedContentTypes = contentType.AllowedContentTypes?.ToArray();
        Assert.IsNotNull(allowedContentTypes);
        Assert.AreEqual(1, allowedContentTypes.Length);
        Assert.IsTrue(allowedContentTypes.Any(c => c.Key == contentType.Key && c.SortOrder == 0 && c.Alias == contentType.Alias));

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual(1, contentType.PropertyGroups.Count);
        Assert.AreEqual(2, contentType.PropertyTypes.Count());
        Assert.AreEqual(2, contentType.PropertyGroups.First().PropertyTypes!.Count);

        var allPropertyTypes = contentType.PropertyTypes.OrderBy(p => p.SortOrder).ToArray();
        Assert.AreEqual("testProperty2", allPropertyTypes.First().Alias);
        Assert.AreEqual("testProperty", allPropertyTypes.Last().Alias);

        var propertyTypesInContainer = contentType.PropertyGroups.First().PropertyTypes!.OrderBy(p => p.SortOrder).ToArray();
        Assert.AreEqual("testProperty2", propertyTypesInContainer.First().Alias);
        Assert.AreEqual("testProperty", propertyTypesInContainer.Last().Alias);

        Assert.IsEmpty(contentType.NoGroupPropertyTypes);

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual(0, contentType.PropertyGroups.Count);
        Assert.AreEqual(0, contentType.PropertyTypes.Count());

        Assert.AreEqual(0, contentType.NoGroupPropertyTypes.Count());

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
        Assert.AreEqual(1, contentType.PropertyGroups.Count);
        Assert.AreEqual(2, contentType.PropertyTypes.Count());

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual(1, contentType.PropertyGroups.Count);
        Assert.AreEqual(1, contentType.PropertyTypes.Count());
        Assert.AreEqual("testProperty2", contentType.PropertyTypes.Single().Alias);

        Assert.AreEqual(0, contentType.NoGroupPropertyTypes.Count());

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
        Assert.IsTrue(contentTypeCreateAttempt.Success);
        Assert.IsNotNull(contentTypeCreateAttempt.Result);

        // Verify the property was created without a container (should be in NoGroupPropertyTypes).
        var contentType = contentTypeCreateAttempt.Result;
        Assert.AreEqual(1, contentType.NoGroupPropertyTypes.Count());
        Assert.AreEqual("testProperty", contentType.NoGroupPropertyTypes.Single().Alias);
        Assert.AreEqual(0, contentType.PropertyGroups.Count);

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        // Update the content type removing the property.
        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        updateModel.Properties = Array.Empty<ContentTypePropertyTypeModel>();

        var contentTypeUpdateAttempt = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(contentTypeUpdateAttempt.Success);
        Assert.IsNotNull(contentTypeUpdateAttempt.Result);

        // Ensure it's actually persisted - retrieve from database to verify deletion.
        contentType = await ContentTypeService.GetAsync(contentTypeUpdateAttempt.Result.Key);

        Assert.IsNotNull(contentType);
        Assert.IsTrue(contentType.IsElement);
        Assert.AreEqual(0, contentType.PropertyGroups.Count);
        Assert.AreEqual(0, contentType.PropertyTypes.Count());
        Assert.AreEqual(0, contentType.NoGroupPropertyTypes.Count());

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual(0, contentType.PropertyGroups.Count);
        Assert.AreEqual(1, contentType.PropertyTypes.Count());

        var property = contentType.PropertyTypes.First();
        Assert.AreEqual("Test Property 2", property.Name);
        Assert.AreEqual("testProperty", property.Alias);
        Assert.AreEqual("The updated description", property.Description);
        Assert.AreEqual(originalPropertyTypeKey, property.Key);

        Assert.AreEqual(1, contentType.NoGroupPropertyTypes.Count());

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
        Assert.IsTrue(ContentService.Publish(content, ["*"]).Success);
        content.SetValue("oldAlias", "The draft value");
        ContentService.Save(content);

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.AllowedAsRoot = true;
        updateModel.Properties = [ContentTypePropertyTypeModel("Test Property", "newAlias", key: originalPropertyType.Key)];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        IContent? updatedContent = ContentService.GetById(content.Key);

        Assert.Multiple(() =>
        {
            IPropertyType propertyType = contentType!.PropertyTypes.Single();
            Assert.AreEqual("newAlias", propertyType.Alias);
            Assert.AreEqual(originalPropertyType.Key, propertyType.Key);
            Assert.AreEqual(originalPropertyType.Id, propertyType.Id);

            Assert.IsNotNull(updatedContent);
            Assert.IsFalse(updatedContent!.HasProperty("oldAlias"));
            Assert.AreEqual("The draft value", updatedContent.GetValue("newAlias"));
            Assert.AreEqual("The published value", updatedContent.GetValue("newAlias", published: true));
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        IPropertyType propertyType = contentType!.PropertyTypes.Single();
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Test Property 2", propertyType.Name);
            Assert.AreEqual(originalPropertyType.Key, propertyType.Key);
            Assert.AreEqual(originalPropertyType.Id, propertyType.Id);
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
        Assert.IsTrue(result.Success);

        IContent? updatedContent = ContentService.GetById(content.Key);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Value 1", updatedContent!.GetValue("aliasTwo"));
            Assert.AreEqual("Value 2", updatedContent.GetValue("aliasOne"));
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
            Assert.IsTrue(createAttempt.Success);
            Assert.AreEqual(ContentTypeOperationStatus.Success, createAttempt.Status);
            Assert.IsNotNull(createAttempt.Result);

            Assert.AreEqual(4, createAttempt.Result.PropertyTypes.Count());
            Assert.AreEqual(2, createAttempt.Result.PropertyGroups.Count);
            var createdContainer1 = createAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container1.Key);
            Assert.NotNull(createdContainer1);
            Assert.NotNull(createdContainer1.PropertyTypes);
            Assert.AreEqual(2, createdContainer1.PropertyTypes.Count);
            Assert.AreEqual("Test Property 1", createdContainer1.PropertyTypes[0].Name);
            Assert.AreEqual("Test Property 2", createdContainer1.PropertyTypes[1].Name);
            var createdContainer2 = createAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container2.Key);
            Assert.NotNull(createdContainer2);
            Assert.NotNull(createdContainer2.PropertyTypes);
            Assert.AreEqual(2, createdContainer2.PropertyTypes?.Count);
            Assert.AreEqual("Test Property 3", createdContainer2.PropertyTypes[0].Name);
            Assert.AreEqual("Test Property 4", createdContainer2.PropertyTypes[1].Name);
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
            Assert.IsTrue(updateAttempt.Success);
            Assert.AreEqual(ContentTypeOperationStatus.Success, updateAttempt.Status);
            Assert.AreEqual(4, updateAttempt.Result!.PropertyTypes.Count());
            Assert.AreEqual(2, updateAttempt.Result.PropertyGroups.Count);

            var updatedContainer1 = updateAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container1.Key);
            Assert.NotNull(updatedContainer1?.PropertyTypes);
            var updatedContainer2 = updateAttempt.Result.PropertyGroups.SingleOrDefault(x => x.Key == container2.Key);
            Assert.NotNull(updatedContainer2?.PropertyTypes);
            if (propertyMoveOperation == PropertyMoveOperation.ToEarlier)
            {
                Assert.AreEqual(3, updatedContainer1.PropertyTypes.Count);
                Assert.AreEqual("Test Property 1", updatedContainer1.PropertyTypes[0].Name);
                Assert.AreEqual("Test Property 2", updatedContainer1.PropertyTypes[1].Name);
                Assert.AreEqual("Test Property 3", updatedContainer1.PropertyTypes[2].Name);
                Assert.AreEqual(1, updatedContainer2.PropertyTypes.Count);
                Assert.AreEqual("Test Property 4", updatedContainer2.PropertyTypes[0].Name);
            }
            else
            {
                Assert.AreEqual(1, updatedContainer1.PropertyTypes.Count);
                Assert.AreEqual("Test Property 2", updatedContainer1.PropertyTypes[0].Name);
                Assert.AreEqual(3, updatedContainer2.PropertyTypes.Count);
                Assert.AreEqual("Test Property 1", updatedContainer2.PropertyTypes[0].Name);
                Assert.AreEqual("Test Property 3", updatedContainer2.PropertyTypes[1].Name);
                Assert.AreEqual("Test Property 4", updatedContainer2.PropertyTypes[2].Name);
            }

            Assert.AreEqual(0, updateAttempt.Result.NoGroupPropertyTypes.Count());

            var updatedContent = ContentService.GetById(content.Id);
            foreach (var property in properties)
            {
                Assert.AreEqual(property.Name, updatedContent?.Properties[property.Alias]?.GetValue());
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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual(2, contentType.PropertyGroups.Count);

        var sortedPropertyGroups = contentType.PropertyGroups.OrderBy(g => g.SortOrder).ToArray();
        Assert.AreEqual("testProperty2", sortedPropertyGroups.First().PropertyTypes!.Single().Alias);
        Assert.AreEqual("testProperty1", sortedPropertyGroups.Last().PropertyTypes!.Single().Alias);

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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("Technical data - Display", contentType!.PropertyGroups.Single().Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("renamedTab", contentType!.PropertyGroups.Single().Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("Legacy Tab", contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias);
        Assert.AreEqual("Legacy Tab/Legacy Group", contentType.PropertyGroups.Single(g => g.Key == group.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("Legacy Tab/newGroup", contentType!.PropertyGroups.Single(g => g.Key == newGroup.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("renamedTab", contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias);
        Assert.AreEqual("renamedTab/Legacy Group", contentType.PropertyGroups.Single(g => g.Key == group.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("two/Legacy Group", contentType!.PropertyGroups.Single(g => g.Key == group.Key).Alias);
    }

    [Test]
    public async Task Keeps_Existing_Group_Alias_When_Its_Tab_Belongs_To_A_Composition()
    {
        var compositionTab = ContentTypePropertyContainerModel("Content");
        var compositionCreateModel = ContentTypeCreateModel("Composition", "composition");
        compositionCreateModel.Containers = [compositionTab];
        compositionCreateModel.Properties = [ContentTypePropertyTypeModel("Composition Property", "compositionProperty", containerKey: compositionTab.Key)];
        var compositionContentType = (await ContentTypeEditingService.CreateAsync(compositionCreateModel, Constants.Security.SuperUserKey)).Result!;
        Assert.AreEqual("content", compositionContentType.PropertyGroups.Single().Alias);

        Composition[] compositions = [new Composition { Key = compositionContentType.Key, CompositionType = CompositionType.Composition }];
        var group = ContentTypePropertyContainerModel("SEO", type: GroupContainerType);
        var propertyType = ContentTypePropertyTypeModel("Test Property", "testProperty", containerKey: group.Key);
        var createModel = ContentTypeCreateModel("Test", "test", compositions: compositions);
        createModel.Containers = [group];
        createModel.Properties = [propertyType];
        IContentType contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        contentType.PropertyGroups.Single().Alias = "content/seo";
        Assert.IsTrue((await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey)).Success);
        contentType = (await ContentTypeService.GetAsync(contentType.Key))!;

        var updateModel = ContentTypeUpdateModel("Test", "test", compositions: compositions);
        updateModel.Description = "Changed";
        updateModel.Containers = [group];
        updateModel.Properties = [propertyType];

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("content/seo", contentType!.PropertyGroups.Single().Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("Legacy Group", contentType!.PropertyGroups.Single(g => g.Key == group.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("foo", contentType!.PropertyGroups.Single(g => g.Key == tab1.Key).Alias);
        Assert.AreEqual("foo1", contentType.PropertyGroups.Single(g => g.Key == tab2.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("foo", contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias);
        Assert.AreEqual("foo1", contentType.PropertyGroups.Single(g => g.Key == newTab.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("two/shared", contentType!.PropertyGroups.Single(g => g.Key == group2.Key).Alias);
        Assert.AreEqual("two/shared1", contentType.PropertyGroups.Single(g => g.Key == group1.Key).Alias);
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
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(contentType.Key);
        Assert.AreEqual("Legacy Tab", contentType!.PropertyGroups.Single(g => g.Key == tab.Key).Alias);
        Assert.AreEqual("myGroup", contentType.PropertyGroups.Single(g => g.Key == group.Key).Alias);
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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(isElement, contentType.IsElement);
        Assert.AreEqual(1, contentType.PropertyGroups.Count);
        Assert.AreEqual(2, contentType.PropertyTypes.Count());
        Assert.AreEqual(1, contentType.PropertyGroups.First().PropertyTypes!.Count);
        Assert.AreEqual(1, contentType.NoGroupPropertyTypes.Count());

        Assert.AreEqual("testProperty1", contentType.PropertyGroups.First().PropertyTypes!.Single().Alias);
        Assert.AreEqual("testProperty2", contentType.NoGroupPropertyTypes.Single().Alias);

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(1, contentType.ContentTypeComposition.Count());
        Assert.AreEqual(compositionContentType.Key, contentType.ContentTypeComposition.Single().Key);
        var propertyTypeAliases = contentType.CompositionPropertyTypes.Select(c => c.Alias).ToArray();
        Assert.AreEqual(2, propertyTypeAliases.Length);
        Assert.IsTrue(propertyTypeAliases.Contains("testProperty1"));
        Assert.IsTrue(propertyTypeAliases.Contains("testProperty2"));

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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(1, contentType.ContentTypeComposition.Count());
        Assert.AreEqual(compositionContentType.Key, contentType.ContentTypeComposition.Single().Key);
        var propertyTypeAliases = contentType.CompositionPropertyTypes.Select(c => c.Alias).ToArray();
        Assert.AreEqual(2, propertyTypeAliases.Length);
        Assert.IsTrue(propertyTypeAliases.Contains("testProperty1"));
        Assert.IsTrue(propertyTypeAliases.Contains("testProperty2"));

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
        Assert.IsTrue(result.Success);

        // The composing content type now exposes the added property, so it has to be refreshed alongside the
        // content type the property was added to. The new alias has no stored value, so neither needs a rebuild.
        Assert.IsNotNull(refreshedPayloads);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, refreshedPayloads!.Length);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, compositionContentType.Id, ContentTypeChangeTypes.PropertyAdded);
            AssertContentTypeRefreshPayloadFor(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
            Assert.IsFalse(refreshedPayloads.Any(x => x.ChangeTypes.RequiresRawDataRebuild()), "no payload should require a raw data rebuild");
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
        Assert.IsTrue(result.Success, result.Status.ToString());

        // The stored values change shape on every type that inherits the property, at any depth.
        Assert.IsNotNull(refreshedPayloads);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(3, refreshedPayloads!.Length);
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
        Assert.IsTrue(result.Success, result.Status.ToString());

        // Every type that inherited the property loses it, at any depth, but the orphaned stored value is never
        // read again, so none of them needs a rebuild.
        Assert.IsNotNull(refreshedPayloads);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(3, refreshedPayloads!.Length);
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
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.IsEmpty(contentType.ContentTypeComposition);
        Assert.AreEqual(1, contentType.CompositionPropertyTypes.Count());
        Assert.AreEqual("testProperty2", contentType.CompositionPropertyTypes.Single().Alias);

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
        Assert.IsTrue(result.Success);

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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);

        Assert.IsNotNull(contentType);
        Assert.AreEqual(1, contentType.ContentTypeComposition.Count());
        Assert.AreEqual(parentContentType.Id, contentType.ParentId);
        Assert.AreEqual(originalPath, contentType.Path);
        Assert.AreEqual($"-1,{parentContentType.Id},{contentType.Id}", contentType.Path);

        // expect RefreshOther when re-applying inheritance (in principle, nothing changes)
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Update_History_Cleanup()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Cleanup = new ContentTypeCleanup
        {
#pragma warning disable CS0618 // Type or member is obsolete
            PreventCleanup = true, KeepAllVersionsNewerThanDays = 123, KeepLatestVersionPerDayForDays = 456
#pragma warning restore CS0618 // Type or member is obsolete
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads = null;
        ContentTypeCacheRefreshedNotificationHandler.ContentTypeCacheRefreshed = payloads
            => refreshedPayloads = payloads;

        var updateModel = ContentTypeUpdateModel("Test updated", "test");
        updateModel.Cleanup = new ContentTypeCleanup
        {
#pragma warning disable CS0618 // Type or member is obsolete
            PreventCleanup = false, KeepAllVersionsNewerThanDays = 234, KeepLatestVersionPerDayForDays = 567
#pragma warning restore CS0618 // Type or member is obsolete
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.IsNotNull(contentType);

        Assert.IsNotNull(contentType.HistoryCleanup);
        Assert.IsFalse(contentType.HistoryCleanup.PreventCleanup);
#pragma warning disable CS0618 // Type or member is obsolete
        Assert.AreEqual(234, contentType.HistoryCleanup.KeepAllVersionsNewerThanDays);
        Assert.AreEqual(567, contentType.HistoryCleanup.KeepLatestVersionPerDayForDays);
#pragma warning restore CS0618 // Type or member is obsolete

        // expect RefreshOther when changing name.
        AssertContentTypeRefreshPayload(refreshedPayloads, contentType.Id, ContentTypeChangeTypes.RefreshOther);
    }

    [Test]
    public async Task Can_Update_History_Cleanup_Retention_Rules()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.Cleanup = new ContentTypeCleanup
        {
            Rules = new ContentVersionRetentionRules { KeepLast = 10, KeepWithinWeekly = new CalendarDuration(months: 6) },
        };
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel("Test", "test");
        updateModel.Cleanup = new ContentTypeCleanup
        {
            Rules = new ContentVersionRetentionRules { KeepLast = 3, KeepMonthly = -1 },
        };

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);

        contentType = await ContentTypeService.GetAsync(result.Result!.Key);
        Assert.That(contentType!.HistoryCleanup!.Rules, Is.EqualTo(new ContentVersionRetentionRules { KeepLast = 3, KeepMonthly = -1 }));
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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        parentContentType = await ContentTypeService.GetAsync(parentContentType.Key);

        Assert.IsNotNull(parentContentType);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Parent Updated", parentContentType.Name);
            Assert.AreEqual(1, parentContentType.ContentTypeComposition.Count());
            Assert.AreEqual(compositionContentType.Key, parentContentType.ContentTypeComposition.Single().Key);
        });

        childContentType = await ContentTypeService.GetAsync(childContentType.Key);

        Assert.IsNotNull(childContentType);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Child", childContentType.Name);
            Assert.AreEqual(1, childContentType.ContentTypeComposition.Count());
            Assert.AreEqual(parentContentType.Key, childContentType.ContentTypeComposition.Single().Key);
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
        Assert.IsTrue(result.Success);

        // Ensure it's actually persisted
        parentContentType = await ContentTypeService.GetAsync(parentContentType.Key);

        Assert.IsNotNull(parentContentType);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Parent Updated", parentContentType.Name);
            Assert.IsEmpty(parentContentType.ContentTypeComposition);
        });

        childContentType = await ContentTypeService.GetAsync(childContentType.Key);

        Assert.IsNotNull(childContentType);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Child", childContentType.Name);
            Assert.AreEqual(1, childContentType.ContentTypeComposition.Count());
            Assert.AreEqual(parentContentType.Key, childContentType.ContentTypeComposition.Single().Key);
        });

        // expect CompositionRemoved for the parent and RefreshMain for the child (affected through composition propagation)
        Assert.IsNotNull(refreshedPayloads);
        Assert.AreEqual(2, refreshedPayloads.Length);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.MissingContainer, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.MissingContainer, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidComposition, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidInheritance, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidInheritance, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidInheritance, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidInheritance, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidInheritance, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidInheritance, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidContainerType, result.Status);

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
        Assert.IsTrue(result.Success, result.Status.ToString());

        // The composition is persisted on the (inherited-from) parent
        parentContentType = await ContentTypeService.GetAsync(parentContentType.Key);

        Assert.IsNotNull(parentContentType);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, parentContentType.ContentTypeComposition.Count());
            Assert.AreEqual(compositionContentType.Key, parentContentType.ContentTypeComposition.Single().Key);
        });

        // The child still inherits from the parent
        childContentType = await ContentTypeService.GetAsync(childContentType.Key);

        Assert.IsNotNull(childContentType);
        Assert.Multiple(() =>
        {
            Assert.AreEqual("Child", childContentType.Name);
            Assert.AreEqual(1, childContentType.ContentTypeComposition.Count());
            Assert.AreEqual(parentContentType.Key, childContentType.ContentTypeComposition.Single().Key);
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
            Assert.IsFalse(result.Success);
            Assert.AreEqual(ContentTypeOperationStatus.DuplicatePropertyTypeAlias, result.Status);
        });

        // no changes should have been notified
        Assert.IsNull(refreshedPayloads);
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
            Assert.IsTrue(result.Success);
            Assert.AreEqual(ContentTypeOperationStatus.Success, result.Status);
        });

        // Verify the composition was added and the property from the composition is accessible.
        var updatedContentType = result.Result!;
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, updatedContentType.ContentTypeComposition.Count());
            Assert.AreEqual(compositionContentType.Key, updatedContentType.ContentTypeComposition.Single().Key);

            // The property should come from the composition, not be a local property
            Assert.AreEqual(0, updatedContentType.PropertyTypes.Count());

            // The property from the composition should be accessible via CompositionPropertyTypes
            Assert.AreEqual(1, updatedContentType.CompositionPropertyTypes.Count());
            var compositionProperty = updatedContentType.CompositionPropertyTypes.Single();
            Assert.AreEqual("testProperty", compositionProperty.Alias);
            Assert.AreEqual("Same Test Property Alias", compositionProperty.Name);
        });

        // expect PropertyRemoved (which includes RefreshMain), because a property was removed to "make room" for the
        // new composition - AND CompositionAdded, because the composition was also added in the same operation
        AssertContentTypeRefreshPayload(refreshedPayloads, targetContentType.Id, ContentTypeChangeTypes.PropertyRemoved | ContentTypeChangeTypes.CompositionAdded);
    }

    private static void AssertContentTypeRefreshPayload(ContentTypeCacheRefresher.JsonPayload[]? refreshedPayloads, int expectedContentTypeId, ContentTypeChangeTypes expectedChangeTypes)
    {
        Assert.IsNotNull(refreshedPayloads);
        Assert.AreEqual(1, refreshedPayloads.Length);
        Assert.Multiple(() => AssertContentTypeRefreshPayloadFor(refreshedPayloads, expectedContentTypeId, expectedChangeTypes));
    }

    private static void AssertContentTypeRefreshPayloadFor(ContentTypeCacheRefresher.JsonPayload[] refreshedPayloads, int expectedContentTypeId, ContentTypeChangeTypes expectedChangeTypes)
    {
        ContentTypeCacheRefresher.JsonPayload? payload = refreshedPayloads.SingleOrDefault(x => x.Id == expectedContentTypeId);
        Assert.IsNotNull(payload, $"expected a single payload for content type {expectedContentTypeId}");
        Assert.AreEqual(expectedChangeTypes, payload!.ChangeTypes);
        Assert.AreEqual(nameof(IContentType), payload.ItemType);
    }

    [Test]
    public async Task Can_Update_Element_Type_With_Segment_Variation()
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: true);
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        updateModel.VariesBySegment = true;

        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.Success, result.Status);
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

        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.Success, result.Status);
    }

    [Test]
    public async Task Cannot_Switch_Document_To_Element_When_Content_Exists()
    {
        var createModel = ContentTypeCreateModel("Test", "test");
        createModel.AllowedAsRoot = true;
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var content = ContentService.Create("Test Content", Constants.System.Root, contentType.Alias);
        var saveResult = ContentService.Save(content);
        Assert.IsTrue(saveResult.Success);

        var updateModel = ContentTypeUpdateModel("Test", "test", isElement: true);
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidElementFlagDocumentHasContent, result.Status);
    }

    [Test]
    public async Task Cannot_Switch_Element_To_Document_When_Element_Instances_Exist()
    {
        var createModel = ContentTypeCreateModel("Test", "test", isElement: true);
        createModel.AllowedInLibrary = true;
        var contentType = (await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey)).Result!;

        var element = new Element("Test Element", contentType);
        var saveResult = ElementService.Save(element);
        Assert.IsTrue(saveResult.Success);

        var updateModel = ContentTypeUpdateModel("Test", "test");
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidElementFlagElementHasContent, result.Status);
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
        Assert.IsTrue(dataTypeResult.Success);

        var updateModel = ContentTypeUpdateModel("Test", "test");
        var result = await ContentTypeEditingService.UpdateAsync(contentType, updateModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidElementFlagElementIsUsedInPropertyEditorConfiguration, result.Status);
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
        Assert.IsTrue(result.Success, result.Status.ToString());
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
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidComposition, result.Status);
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

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.DuplicatePropertyTypeAlias, result.Status);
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

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidComposition, result.Status);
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

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentTypeOperationStatus.InvalidComposition, result.Status);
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
        Assert.IsTrue(result.Success, result.Status.ToString());

        // the child inherits the composition's property through its (now-composed) parent
        child = await ContentTypeService.GetAsync(child.Key);
        Assert.IsNotNull(child);
        Assert.IsTrue(child.CompositionPropertyTypes.Any(p => p.Alias == "compProperty"));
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

        Assert.IsTrue(result.Success, result.Status.ToString());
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

        Assert.IsTrue(result.Success, result.Status.ToString());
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

        Assert.IsTrue((await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey)).Success);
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
