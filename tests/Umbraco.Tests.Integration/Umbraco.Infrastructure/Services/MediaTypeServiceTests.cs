// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Attributes;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, PublishedRepositoryEvents = true)]
internal sealed class MediaTypeServiceTests : UmbracoIntegrationTest
{
    private IMediaService MediaService => GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder
        .AddNotificationAsyncHandler<MediaMovedToRecycleBinNotification, ContentNotificationHandler>();

    [Test]
    public void Get_With_Missing_Guid()
    {
        // Arrange
        // Act
        var result = MediaTypeService.GetAsync(Guid.NewGuid()).GetAwaiter().GetResult();

        // Assert
        Assert.IsNull(result);
    }

    [Test]
    public async Task Empty_Description_Is_Always_Null_After_Saving_Media_Type()
    {
        var mediaType = MediaTypeBuilder.CreateSimpleMediaType("mediaType", "Media Type");
        mediaType.Description = null;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        var mediaType2 = MediaTypeBuilder.CreateSimpleMediaType("mediaType2", "Media Type 2");
        mediaType2.Description = string.Empty;
        await MediaTypeService.CreateAsync(mediaType2, Constants.Security.SuperUserKey);

        Assert.IsNull(mediaType.Description);
        Assert.IsNull(mediaType2.Description);
    }

    [Test]
    public async Task Deleting_Media_Type_With_Hierarchy_Of_Media_Items_Moves_Orphaned_Media_To_Recycle_Bin()
    {
        IMediaType contentType1 = MediaTypeBuilder.CreateSimpleMediaType("test1", "Test1");
        await MediaTypeService.CreateAsync(contentType1, Constants.Security.SuperUserKey);
        IMediaType contentType2 = MediaTypeBuilder.CreateSimpleMediaType("test2", "Test2");
        await MediaTypeService.CreateAsync(contentType2, Constants.Security.SuperUserKey);
        IMediaType contentType3 = MediaTypeBuilder.CreateSimpleMediaType("test3", "Test3");
        await MediaTypeService.CreateAsync(contentType3, Constants.Security.SuperUserKey);

        IMediaType[] contentTypes = { contentType1, contentType2, contentType3 };
        var parentId = -1;

        var keys = new List<Guid>();

        for (var i = 0; i < 2; i++)
        {
            for (var index = 0; index < contentTypes.Length; index++)
            {
                var contentType = contentTypes[index];
                var contentItem = MediaBuilder.CreateSimpleMedia(contentType, "MyName_" + index + "_" + i, parentId);
                await MediaService.SaveAsync(contentItem, Constants.Security.SuperUserKey, CancellationToken.None);
                parentId = contentItem.Id;

                keys.Add(contentItem.Key);
            }
        }

        // delete the first content type, all other content of different content types should be in the recycle bin
        await MediaTypeService.DeleteAsync(contentTypes[0], Constants.Security.SuperUserKey);

        var found = await MediaService.GetByIdsAsync(keys, CancellationToken.None);

        Assert.AreEqual(4, found.Count());
        foreach (var content in found)
        {
            Assert.IsTrue(content.Trashed);
        }
    }

    [Test]
    [LongRunning]
    public async Task Deleting_Media_Types_With_Hierarchy_Of_Media_Items_Doesnt_Raise_Trashed_Event_For_Deleted_Items()
    {
        ContentNotificationHandler.MovedMediaToRecycleBin = MovedMediaToRecycleBin;

        try
        {
            IMediaType contentType1 = MediaTypeBuilder.CreateSimpleMediaType("test1", "Test1");
            await MediaTypeService.CreateAsync(contentType1, Constants.Security.SuperUserKey);
            IMediaType contentType2 = MediaTypeBuilder.CreateSimpleMediaType("test2", "Test2");
            await MediaTypeService.CreateAsync(contentType2, Constants.Security.SuperUserKey);
            IMediaType contentType3 = MediaTypeBuilder.CreateSimpleMediaType("test3", "Test3");
            await MediaTypeService.CreateAsync(contentType3, Constants.Security.SuperUserKey);

            IMediaType[] contentTypes = { contentType1, contentType2, contentType3 };
            var parentId = -1;

            for (var i = 0; i < 2; i++)
            {
                for (var index = 0; index < contentTypes.Length; index++)
                {
                    var contentType = contentTypes[index];
                    var contentItem =
                        MediaBuilder.CreateSimpleMedia(contentType, "MyName_" + index + "_" + i, parentId);
                    await MediaService.SaveAsync(contentItem, Constants.Security.SuperUserKey, CancellationToken.None);
                    parentId = contentItem.Id;
                }
            }

            foreach (var contentType in contentTypes.Reverse())
            {
                await MediaTypeService.DeleteAsync(contentType, Constants.Security.SuperUserKey);
            }
        }
        finally
        {
            ContentNotificationHandler.MovedMediaToRecycleBin = null;
        }
    }

    private async Task MovedMediaToRecycleBin(MediaMovedToRecycleBinNotification notification)
    {
        foreach (var item in notification.MoveInfoCollection)
        {
            // if this item doesn't exist then Fail!
            var exists = await MediaService.GetByIdAsync(item.Entity.Key, CancellationToken.None);
            if (exists == null)
            {
                Assert.Fail("The item doesn't exist");
            }
        }
    }

    [Test]
    public async Task Can_Copy_MediaType_By_Performing_Clone()
    {
        // Arrange
        var mediaType = MediaTypeBuilder.CreateImageMediaType("Image2") as IMediaType;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        // Act
        var sut = mediaType.DeepCloneWithResetIdentities("Image2_2");
        Assert.IsNotNull(sut);
        await MediaTypeService.CreateAsync(sut, Constants.Security.SuperUserKey);

        // Assert
        Assert.That(sut.HasIdentity, Is.True);
        Assert.AreEqual(mediaType.ParentId, sut.ParentId);
        Assert.AreEqual(mediaType.Level, sut.Level);
        Assert.AreEqual(mediaType.PropertyTypes.Count(), sut.PropertyTypes.Count());
        Assert.AreNotEqual(mediaType.Id, sut.Id);
        Assert.AreNotEqual(mediaType.Key, sut.Key);
        Assert.AreNotEqual(mediaType.Path, sut.Path);
        Assert.AreNotEqual(mediaType.SortOrder, sut.SortOrder);
        Assert.AreNotEqual(
            mediaType.PropertyTypes.First(x => x.Alias.Equals("umbracoFile")).Id,
            sut.PropertyTypes.First(x => x.Alias.Equals("umbracoFile")).Id);
        Assert.AreNotEqual(
            mediaType.PropertyGroups.First(x => x.Name.Equals("Media")).Id,
            sut.PropertyGroups.First(x => x.Name.Equals("Media")).Id);
    }

    [Test]
    public async Task Can_Copy_MediaType_To_New_Parent_By_Performing_Clone()
    {
        // Arrange
        var parentMediaType1 = MediaTypeBuilder.CreateSimpleMediaType("parent1", "Parent1");
        await MediaTypeService.CreateAsync(parentMediaType1, Constants.Security.SuperUserKey);
        var parentMediaType2 = MediaTypeBuilder.CreateSimpleMediaType("parent2", "Parent2", null, true);
        await MediaTypeService.CreateAsync(parentMediaType2, Constants.Security.SuperUserKey);
        var mediaType = MediaTypeBuilder.CreateImageMediaType("Image2") as IMediaType;
        await MediaTypeService.CreateAsync(mediaType, Constants.Security.SuperUserKey);

        // Act
        var clone = mediaType.DeepCloneWithResetIdentities("newcategory");
        Assert.IsNotNull(clone);
        clone.RemoveContentType("parent1");
        clone.AddContentType(parentMediaType2);
        clone.ParentId = parentMediaType2.Id;
        await MediaTypeService.CreateAsync(clone, Constants.Security.SuperUserKey);

        // Assert
        Assert.That(clone.HasIdentity, Is.True);

        var clonedMediaType = await MediaTypeService.GetAsync(clone.Id);
        var originalMediaType = await MediaTypeService.GetAsync(mediaType.Id);

        Assert.That(clonedMediaType.CompositionAliases().Any(x => x.Equals("parent2")), Is.True);
        Assert.That(clonedMediaType.CompositionAliases().Any(x => x.Equals("parent1")), Is.False);

        Assert.AreEqual(clonedMediaType.Path, "-1," + parentMediaType2.Id + "," + clonedMediaType.Id);
        Assert.AreEqual(clonedMediaType.PropertyTypes.Count(), originalMediaType.PropertyTypes.Count());

        Assert.AreNotEqual(clonedMediaType.ParentId, originalMediaType.ParentId);
        Assert.AreEqual(clonedMediaType.ParentId, parentMediaType2.Id);

        Assert.AreNotEqual(clonedMediaType.Id, originalMediaType.Id);
        Assert.AreNotEqual(clonedMediaType.Key, originalMediaType.Key);
        Assert.AreNotEqual(clonedMediaType.Path, originalMediaType.Path);

        Assert.AreNotEqual(
            clonedMediaType.PropertyTypes.First(x => x.Alias.StartsWith("umbracoFile")).Id,
            originalMediaType.PropertyTypes.First(x => x.Alias.StartsWith("umbracoFile")).Id);
        Assert.AreNotEqual(
            clonedMediaType.PropertyGroups.First(x => x.Name.StartsWith("Media")).Id,
            originalMediaType.PropertyGroups.First(x => x.Name.StartsWith("Media")).Id);
    }

    [TestCase(Constants.Conventions.MediaTypes.File)]
    [TestCase(Constants.Conventions.MediaTypes.Folder)]
    [TestCase(Constants.Conventions.MediaTypes.Image)]
    public void Cannot_Delete_System_Media_Type(string mediaTypeAlias)
    {
        // Arrange
        // Act
        var mediaType = MediaTypeService.GetAsync(mediaTypeAlias).GetAwaiter().GetResult();
        Assert.IsNotNull(mediaType);

        // Assert
        Assert.ThrowsAsync<InvalidOperationException>(async () => await MediaTypeService.DeleteAsync(mediaType, Constants.Security.SuperUserKey));
    }

    [TestCase(Constants.Conventions.MediaTypes.File)]
    [TestCase(Constants.Conventions.MediaTypes.Folder)]
    [TestCase(Constants.Conventions.MediaTypes.Image)]
    public void Cannot_Change_Alias_Of_System_Media_Type(string mediaTypeAlias)
    {
        // Arrange
        // Act
        var mediaType = MediaTypeService.GetAsync(mediaTypeAlias).GetAwaiter().GetResult();
        Assert.IsNotNull(mediaType);

        // Assert
        Assert.Throws<InvalidOperationException>(() => mediaType.Alias += "_updated");
    }

    [TestCase(Constants.Conventions.MediaTypes.File)]
    [TestCase(Constants.Conventions.MediaTypes.Folder)]
    [TestCase(Constants.Conventions.MediaTypes.Image)]
    public async Task Can_Copy_System_Media_Type(string mediaTypeAlias)
    {
        // Arrange
        var mediaType = await MediaTypeService.GetAsync(mediaTypeAlias);
        Assert.IsNotNull(mediaType);

        // Act
        var result = await MediaTypeService.CopyAsync(mediaType.Key, null);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result);
        Assert.AreNotEqual(mediaType.Alias, result.Result!.Alias);
        Assert.AreNotEqual(mediaType.Id, result.Result.Id);
        Assert.AreNotEqual(mediaType.Key, result.Result.Key);

        // Verify the copy's alias can be changed (it is not system-protected)
        result.Result.Alias = "myCustomAlias";
        Assert.AreEqual("myCustomAlias", result.Result.Alias);
    }

    [Test]
    public async Task GetAllowedParentsAsync_ReturnsEmptyCollection_WhenNoParentsAllowChildType()
    {
        // Arrange
        var childMediaType = MediaTypeBuilder.CreateSimpleMediaType("child", "Child");
        await MediaTypeService.CreateAsync(childMediaType, Constants.Security.SuperUserKey);

        var parentMediaType = MediaTypeBuilder.CreateSimpleMediaType("parent", "Parent");

        // Parent does not allow child as a child type
        await MediaTypeService.CreateAsync(parentMediaType, Constants.Security.SuperUserKey);

        // Act
        var result = await MediaTypeService.GetAllowedParentKeysAsync(childMediaType.Key);

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);
        Assert.That(result.Result, Is.Empty);
    }

    [Test]
    public async Task GetAllowedParentsAsync_ReturnsParentKeys_WhenParentsAllowChildType()
    {
        // Arrange
        var childMediaType = MediaTypeBuilder.CreateSimpleMediaType("child", "Child");
        await MediaTypeService.CreateAsync(childMediaType, Constants.Security.SuperUserKey);

        var parentMediaType1 = MediaTypeBuilder.CreateSimpleMediaType("parent1", "Parent1");
        parentMediaType1.AllowedContentTypes = new[]
        {
            new ContentTypeSort(childMediaType.Key, 0, childMediaType.Alias)
        };
        await MediaTypeService.CreateAsync(parentMediaType1, Constants.Security.SuperUserKey);

        var parentMediaType2 = MediaTypeBuilder.CreateSimpleMediaType("parent2", "Parent2", null, true);
        parentMediaType2.AllowedContentTypes = new[]
        {
            new ContentTypeSort(childMediaType.Key, 0, childMediaType.Alias)
        };
        await MediaTypeService.CreateAsync(parentMediaType2, Constants.Security.SuperUserKey);

        // A parent that does NOT allow the child type
        var unrelatedParentMediaType = MediaTypeBuilder.CreateSimpleMediaType("unrelated", "Unrelated", null, true);
        await MediaTypeService.CreateAsync(unrelatedParentMediaType, Constants.Security.SuperUserKey);

        // Act
        var result = await MediaTypeService.GetAllowedParentKeysAsync(childMediaType.Key);

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);
        var parentKeys = result.Result!.ToList();
        Assert.That(parentKeys.Count, Is.EqualTo(2));
        Assert.That(parentKeys, Does.Contain(parentMediaType1.Key));
        Assert.That(parentKeys, Does.Contain(parentMediaType2.Key));
        Assert.That(parentKeys, Does.Not.Contain(unrelatedParentMediaType.Key));
    }

    [Test]
    public async Task GetAllowedParentsAsync_ReturnsSuccessFalse_WhenMediaTypeDoesNotExist()
    {
        // Arrange
        var nonExistentKey = Guid.NewGuid();

        // Act
        var result = await MediaTypeService.GetAllowedParentKeysAsync(nonExistentKey);

        // Assert
        Assert.That(result.Success, Is.False);
    }

    internal sealed class ContentNotificationHandler :
        INotificationAsyncHandler<MediaMovedToRecycleBinNotification>
    {
        public static Func<MediaMovedToRecycleBinNotification, Task> MovedMediaToRecycleBin { get; set; }

        public Task HandleAsync(MediaMovedToRecycleBinNotification notification, CancellationToken cancellationToken) =>
            MovedMediaToRecycleBin?.Invoke(notification) ?? Task.CompletedTask;
    }

    [Test]
    public async Task GetAllAllowedAsRootAsync_Returns_Only_MediaTypes_Allowed_At_Root()
    {
        // Arrange
        PagedModel<IMediaType> baseline = await MediaTypeService.GetAllAllowedAsRootAsync(0, 1000);

        var allowedAtRoot = MediaTypeBuilder.CreateSimpleMediaType("allowed", "Allowed");
        allowedAtRoot.AllowedAsRoot = true;
        await MediaTypeService.CreateAsync(allowedAtRoot, Constants.Security.SuperUserKey);

        var notAllowedAtRoot = MediaTypeBuilder.CreateSimpleMediaType("notAllowed", "Not Allowed");
        notAllowedAtRoot.AllowedAsRoot = false;
        await MediaTypeService.CreateAsync(notAllowedAtRoot, Constants.Security.SuperUserKey);

        // Act
        PagedModel<IMediaType> result = await MediaTypeService.GetAllAllowedAsRootAsync(0, 1000);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.AreEqual(baseline.Total + 1, result.Total);
            Assert.IsTrue(result.Items.Any(x => x.Key == allowedAtRoot.Key));
            Assert.IsFalse(result.Items.Any(x => x.Key == notAllowedAtRoot.Key));
        });
    }

    [Test]
    public async Task Can_Get_Last_Page_Of_Allowed_Children()
    {
        IMediaType[] children =
        [
            MediaTypeBuilder.CreateSimpleMediaType("childOne", "Child One"),
            MediaTypeBuilder.CreateSimpleMediaType("childTwo", "Child Two"),
            MediaTypeBuilder.CreateSimpleMediaType("childThree", "Child Three"),
        ];

        foreach (IMediaType child in children)
        {
            await MediaTypeService.CreateAsync(child, Constants.Security.SuperUserKey);
        }

        children[0].AllowedContentTypes = children
            .Select((child, index) => new ContentTypeSort(child.Key, index, child.Alias))
            .ToArray();
        await MediaTypeService.UpdateAsync(children[0], Constants.Security.SuperUserKey);

        Attempt<PagedModel<IMediaType>?, ContentTypeOperationStatus> result =
            await MediaTypeService.GetAllowedChildrenAsync(children[0].Key, skip: 2, take: 2);

        Assert.IsTrue(result.Success);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(3, result.Result!.Total);
            Assert.AreEqual(new[] { children[2].Key }, result.Result.Items.Select(x => x.Key).ToArray());
        });
    }
}
