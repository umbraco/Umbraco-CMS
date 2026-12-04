using System.Text.Json.Nodes;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaEditingServiceTests : UmbracoIntegrationTest
{
    private IMediaTypeService MediaTypeService => GetRequiredService<IMediaTypeService>();

    private IMediaEditingService MediaEditingService => GetRequiredService<IMediaEditingService>();

    private IMediaType ImageMediaType { get; set; }

    private IMediaType ArticleMediaType { get; set; }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.AddNotificationHandler<MediaSavingNotification, IncompleteScopeMediaSavingNotificationHandler>();

    [SetUp]
    public new async Task Setup()
    {
        ImageMediaType = MediaTypeService.Get(Constants.Conventions.MediaTypes.Image);
        ArticleMediaType = MediaTypeService.Get(Constants.Conventions.MediaTypes.ArticleAlias);
        IncompleteScopeMediaSavingNotificationHandler.LeaveScopeIncomplete = false;
    }

    [Test]
    public async Task Cannot_Create_Media_With_Mandatory_File_Property_Without_Providing_File()
    {
        var imageModel = CreateMediaCreateModel("Image", Guid.NewGuid(), ImageMediaType.Key);
        var imageCreateAttempt = await MediaEditingService.CreateAsync(imageModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(imageCreateAttempt.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyValidationError, imageCreateAttempt.Status);
    }

    [Test]
    public async Task Can_Create_Media_With_Mandatory_File_Property_With_File_Provided()
    {
        var imageModel = CreateMediaCreateModelWithFile("Image", Guid.NewGuid(), ArticleMediaType.Key);
        var imageCreateAttempt = await MediaEditingService.CreateAsync(imageModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(imageCreateAttempt.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, imageCreateAttempt.Status);
    }

    [Test]
    public async Task Cannot_Create_Media_With_Guid_7_When_Default_Media_Path_Scheme_Is_Registered()
    {
        var imageModel = CreateMediaCreateModelWithFile("Image", Guid.CreateVersion7(), ArticleMediaType.Key);
        var imageCreateAttempt = await MediaEditingService.CreateAsync(imageModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(imageCreateAttempt.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidKey, imageCreateAttempt.Status);
    }

    [Test]
    public async Task Can_Create_Media_With_Optional_File_Property_Without_Providing_File()
    {
        ImageMediaType.PropertyTypes.First(x => x.Alias == Constants.Conventions.Media.File).Mandatory = false;
        await MediaTypeService.CreateAsync(ImageMediaType, Constants.Security.SuperUserKey);
        var imageModel = CreateMediaCreateModel("Image", Guid.NewGuid(), ImageMediaType.Key);
        var imageCreateAttempt = await MediaEditingService.CreateAsync(imageModel, Constants.Security.SuperUserKey);

        // Assert
        Assert.IsTrue(imageCreateAttempt.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, imageCreateAttempt.Status);
    }

    [Test]
    public async Task Can_Update_Media_With_Mandatory_File_Property_With_File_Provided()
    {
        Guid articleKey = Guid.NewGuid();
        var articleModel = CreateMediaCreateModelWithFile("Article", articleKey, ArticleMediaType.Key);
        var articleCreateAttempt = await MediaEditingService.CreateAsync(articleModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(articleCreateAttempt.Success);

        var updateModel = new MediaUpdateModel
        {
            Properties =
            [
                new PropertyValueModel
                {
                    Alias = Constants.Conventions.Media.File,
                    Value = new JsonObject
                    {
                        { "src", string.Empty },
                    },
                }
            ],
            Variants = articleModel.Variants,
        };
        var articleUpdateAttempt = await MediaEditingService.ValidateUpdateAsync(articleKey, updateModel);
        Assert.IsFalse(articleUpdateAttempt.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyValidationError, articleUpdateAttempt.Status);
    }

    [Test]
    public async Task Can_Update_Media_With_An_Unchanged_Image_Cropper_File()
    {
        Guid imageKey = Guid.NewGuid();
        var imageModel = CreateMediaCreateModel("Image", imageKey, ImageMediaType.Key);
        imageModel.Properties = [CreateImageCropperValue()];
        var imageCreateAttempt = await MediaEditingService.CreateAsync(imageModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(imageCreateAttempt.Success);

        var updateModel = new MediaUpdateModel
        {
            Properties = [CreateImageCropperValue()],
            Variants = [new() { Name = "Updated Image" }],
        };
        var imageUpdateAttempt = await MediaEditingService.UpdateAsync(imageKey, updateModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(imageUpdateAttempt.Success);

        // The entity service reads the stored name, not the cached media.
        Assert.AreEqual("Updated Image", GetRequiredService<IEntityService>().Get(imageKey, UmbracoObjectTypes.Media)!.Name);
    }

    [Test]
    public async Task Cannot_Create_Media_When_A_Nested_Scope_Is_Not_Completed()
    {
        IncompleteScopeMediaSavingNotificationHandler.LeaveScopeIncomplete = true;

        Guid articleKey = Guid.NewGuid();
        var articleCreateAttempt = await MediaEditingService.CreateAsync(
            CreateMediaCreateModelWithFile("Article", articleKey, ArticleMediaType.Key),
            Constants.Security.SuperUserKey);

        Assert.IsFalse(articleCreateAttempt.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Unknown, articleCreateAttempt.Status);
        Assert.IsNull(GetRequiredService<IEntityService>().Get(articleKey, UmbracoObjectTypes.Media));
    }

    private static PropertyValueModel CreateImageCropperValue()
        => new()
        {
            Alias = Constants.Conventions.Media.File,
            Value = new JsonObject
            {
                { "src", "/media/abcdefgh/image.png" },
            },
        };

    private static MediaCreateModel CreateMediaCreateModel(string name, Guid key, Guid mediaTypeKey)
        => new()
        {
            ContentTypeKey = mediaTypeKey,
            ParentKey = Constants.System.RootKey,
            Variants = [new() { Name = name }],
            Key = key,
        };

    private static MediaCreateModel CreateMediaCreateModelWithFile(string name, Guid key, Guid mediaTypeKey)
    {
        var model = CreateMediaCreateModel(name, key, mediaTypeKey);
        model.Properties = [
                new PropertyValueModel
                {
                    Alias = Constants.Conventions.Media.File,
                    Value = new JsonObject
                    {
                        { "src", "reference-to-file" },
                    },
                }
            ];
        return model;
    }

    private sealed class IncompleteScopeMediaSavingNotificationHandler : INotificationHandler<MediaSavingNotification>
    {
        private readonly ICoreScopeProvider _coreScopeProvider;

        public IncompleteScopeMediaSavingNotificationHandler(ICoreScopeProvider coreScopeProvider)
            => _coreScopeProvider = coreScopeProvider;

        public static bool LeaveScopeIncomplete { get; set; }

        public void Handle(MediaSavingNotification notification)
        {
            if (LeaveScopeIncomplete)
            {
                using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
            }
        }
    }
}
