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
    private MediaService MediaService => (MediaService)GetRequiredService<IMediaService>();

    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder
        .AddNotificationHandler<MediaMovedToRecycleBinNotification, ContentNotificationHandler>();

    [Test]
    public void Get_With_Missing_Guid()
    {
        // Arrange
        // Act
        var result = MediaTypeService.Get(Guid.NewGuid());

        // Assert
        Assert.That(result, Is.Null);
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

        Assert.That(mediaType.Description, Is.Null);
        Assert.That(mediaType2.Description, Is.Null);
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

        var ids = new List<int>();

        for (var i = 0; i < 2; i++)
        {
            for (var index = 0; index < contentTypes.Length; index++)
            {
                var contentType = contentTypes[index];
                var contentItem = MediaBuilder.CreateSimpleMedia(contentType, "MyName_" + index + "_" + i, parentId);
                MediaService.Save(contentItem);
                parentId = contentItem.Id;

                ids.Add(contentItem.Id);
            }
        }

        // delete the first content type, all other content of different content types should be in the recycle bin
        MediaTypeService.Delete(contentTypes[0]);

        var found = MediaService.GetByIds(ids);

        Assert.That(found.Count(), Is.EqualTo(4));
        foreach (var content in found)
        {
            Assert.That(content.Trashed, Is.True);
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

            var ids = new List<int>();

            for (var i = 0; i < 2; i++)
            {
                for (var index = 0; index < contentTypes.Length; index++)
                {
                    var contentType = contentTypes[index];
                    var contentItem =
                        MediaBuilder.CreateSimpleMedia(contentType, "MyName_" + index + "_" + i, parentId);
                    MediaService.Save(contentItem);
                    parentId = contentItem.Id;

                    ids.Add(contentItem.Id);
                }
            }

            foreach (var contentType in contentTypes.Reverse())
            {
                MediaTypeService.Delete(contentType);
            }
        }
        finally
        {
            ContentNotificationHandler.MovedMediaToRecycleBin = null;
        }
    }

    private void MovedMediaToRecycleBin(MediaMovedToRecycleBinNotification notification)
    {
        foreach (var item in notification.MoveInfoCollection)
        {
            // if this item doesn't exist then Fail!
            var exists = MediaService.GetById(item.Entity.Id);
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
        Assert.That(sut, Is.Not.Null);
        await MediaTypeService.CreateAsync(sut, Constants.Security.SuperUserKey);

        // Assert
        Assert.That(sut.HasIdentity, Is.True);
        Assert.That(sut.ParentId, Is.EqualTo(mediaType.ParentId));
        Assert.That(sut.Level, Is.EqualTo(mediaType.Level));
        Assert.That(sut.PropertyTypes.Count(), Is.EqualTo(mediaType.PropertyTypes.Count()));
        Assert.That(sut.Id, Is.Not.EqualTo(mediaType.Id));
        Assert.That(sut.Key, Is.Not.EqualTo(mediaType.Key));
        Assert.That(sut.Path, Is.Not.EqualTo(mediaType.Path));
        Assert.That(sut.SortOrder, Is.Not.EqualTo(mediaType.SortOrder));
        Assert.That(
            sut.PropertyTypes.First(x => x.Alias.Equals("umbracoFile")).Id,
            Is.Not.EqualTo(mediaType.PropertyTypes.First(x => x.Alias.Equals("umbracoFile")).Id));
        Assert.That(
            sut.PropertyGroups.First(x => x.Name.Equals("Media")).Id,
            Is.Not.EqualTo(mediaType.PropertyGroups.First(x => x.Name.Equals("Media")).Id));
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
        Assert.That(clone, Is.Not.Null);
        clone.RemoveContentType("parent1");
        clone.AddContentType(parentMediaType2);
        clone.ParentId = parentMediaType2.Id;
        await MediaTypeService.CreateAsync(clone, Constants.Security.SuperUserKey);

        // Assert
        Assert.That(clone.HasIdentity, Is.True);

        var clonedMediaType = MediaTypeService.Get(clone.Id);
        var originalMediaType = MediaTypeService.Get(mediaType.Id);

        Assert.That(clonedMediaType.CompositionAliases().Any(x => x.Equals("parent2")), Is.True);
        Assert.That(clonedMediaType.CompositionAliases().Any(x => x.Equals("parent1")), Is.False);

        Assert.That("-1," + parentMediaType2.Id + "," + clonedMediaType.Id, Is.EqualTo(clonedMediaType.Path));
        Assert.That(originalMediaType.PropertyTypes.Count(), Is.EqualTo(clonedMediaType.PropertyTypes.Count()));

        Assert.That(originalMediaType.ParentId, Is.Not.EqualTo(clonedMediaType.ParentId));
        Assert.That(parentMediaType2.Id, Is.EqualTo(clonedMediaType.ParentId));

        Assert.That(originalMediaType.Id, Is.Not.EqualTo(clonedMediaType.Id));
        Assert.That(originalMediaType.Key, Is.Not.EqualTo(clonedMediaType.Key));
        Assert.That(originalMediaType.Path, Is.Not.EqualTo(clonedMediaType.Path));

        Assert.That(
            originalMediaType.PropertyTypes.First(x => x.Alias.StartsWith("umbracoFile")).Id,
            Is.Not.EqualTo(clonedMediaType.PropertyTypes.First(x => x.Alias.StartsWith("umbracoFile")).Id));
        Assert.That(
            originalMediaType.PropertyGroups.First(x => x.Name.StartsWith("Media")).Id,
            Is.Not.EqualTo(clonedMediaType.PropertyGroups.First(x => x.Name.StartsWith("Media")).Id));
    }

    [TestCase(Constants.Conventions.MediaTypes.File)]
    [TestCase(Constants.Conventions.MediaTypes.Folder)]
    [TestCase(Constants.Conventions.MediaTypes.Image)]
    public void Cannot_Delete_System_Media_Type(string mediaTypeAlias)
    {
        // Arrange
        // Act
        var mediaType = MediaTypeService.Get(mediaTypeAlias);
        Assert.That(mediaType, Is.Not.Null);

        // Assert
        Assert.Throws<InvalidOperationException>(() => MediaTypeService.Delete(mediaType));
    }

    [TestCase(Constants.Conventions.MediaTypes.File)]
    [TestCase(Constants.Conventions.MediaTypes.Folder)]
    [TestCase(Constants.Conventions.MediaTypes.Image)]
    public void Cannot_Change_Alias_Of_System_Media_Type(string mediaTypeAlias)
    {
        // Arrange
        // Act
        var mediaType = MediaTypeService.Get(mediaTypeAlias);
        Assert.That(mediaType, Is.Not.Null);

        // Assert
        Assert.Throws<InvalidOperationException>(() => mediaType.Alias += "_updated");
    }

    [TestCase(Constants.Conventions.MediaTypes.File)]
    [TestCase(Constants.Conventions.MediaTypes.Folder)]
    [TestCase(Constants.Conventions.MediaTypes.Image)]
    public async Task Can_Copy_System_Media_Type(string mediaTypeAlias)
    {
        // Arrange
        var mediaType = MediaTypeService.Get(mediaTypeAlias);
        Assert.That(mediaType, Is.Not.Null);

        // Act
        var result = await MediaTypeService.CopyAsync(mediaType.Key, null);

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.Result, Is.Not.Null);
        Assert.That(result.Result!.Alias, Is.Not.EqualTo(mediaType.Alias));
        Assert.That(result.Result.Id, Is.Not.EqualTo(mediaType.Id));
        Assert.That(result.Result.Key, Is.Not.EqualTo(mediaType.Key));

        // Verify the copy's alias can be changed (it is not system-protected)
        result.Result.Alias = "myCustomAlias";
        Assert.That(result.Result.Alias, Is.EqualTo("myCustomAlias"));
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
        Assert.That(parentKeys, Has.Count.EqualTo(2));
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
        INotificationHandler<MediaMovedToRecycleBinNotification>
    {
        public static Action<MediaMovedToRecycleBinNotification> MovedMediaToRecycleBin { get; set; }

        public void Handle(MediaMovedToRecycleBinNotification notification) =>
            MovedMediaToRecycleBin?.Invoke(notification);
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
            Assert.That(result.Total, Is.EqualTo(baseline.Total + 1));
            Assert.That(result.Items.Any(x => x.Key == allowedAtRoot.Key), Is.True);
            Assert.That(result.Items.Any(x => x.Key == notAllowedAtRoot.Key), Is.False);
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

        Assert.That(result.Success, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Result!.Total, Is.EqualTo(3));
            Assert.That(result.Result.Items.Select(x => x.Key).ToArray(), Is.EqualTo(new[] { children[2].Key }));
        });
    }
}
