using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

public partial class ContentBlueprintEditingServiceTests
{
    [Test]
    public async Task Can_Create_From_Content()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = "Test Create" }],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value" }
            ],
        };

        var createContentResult = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(createContentResult.Success, Is.True);
            Assert.That(createContentResult.Result, Is.Not.Null);
        });

        const string name = "Test Create From Content Blueprint";

        var result = await ContentBlueprintEditingService.CreateFromContentAsync(
            createContentResult.Result.Content!.Key,
            name,
            null,
            null,
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(ContentEditingOperationStatus.Success));
        });
        VerifyCreate(result.Result.Content);

        // re-get and re-test
        VerifyCreate(await ContentBlueprintEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreate(IContent? createdBlueprint)
        {
            Assert.That(createdBlueprint, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(createdBlueprint.Key, Is.Not.Empty);
                Assert.That(createdBlueprint.HasIdentity, Is.True);
                Assert.That(createdBlueprint.Name, Is.EqualTo(name));
                Assert.That(createdBlueprint.GetValue<string>("title"), Is.EqualTo("The title value"));
            });
        }

        // ensures it's not found by normal content
        var contentFound = await ContentEditingService.GetAsync(result.Result.Content!.Key);
        Assert.That(contentFound, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Create_From_Content_With_Explicit_Key(bool variant)
    {
        var content = await (variant ? CreateCultureVariantContent() : CreateInvariantContent());

        var key = Guid.NewGuid();
        const string name = "Test Create From Content Blueprint";

        var result = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            name,
            key,
            null,
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(ContentEditingOperationStatus.Success));
            Assert.That(result.Result.Content, Is.Not.Null);
        });
        Assert.Multiple(() =>
        {
            Assert.That(result.Result.Content.HasIdentity, Is.True);
            Assert.That(result.Result.Content.Key, Is.EqualTo(key));
            Assert.That(result.Result.Content.Name, Is.EqualTo(name));
        });

        // re-get and verify creation
        var blueprint = await ContentBlueprintEditingService.GetAsync(key);
        Assert.That(blueprint, Is.Not.Null);
        Assert.That(blueprint.Id, Is.EqualTo(result.Result.Content.Id));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Cannot_Create_From_Content_With_Duplicate_Name(bool variant)
    {
        var content = await (variant ? CreateCultureVariantContent() : CreateInvariantContent());

        const string name = "Test Create From Content Blueprint";

        var result1 = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            name,
            null,
            null,
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result1.Success, Is.True);
            Assert.That(result1.Status, Is.EqualTo(ContentEditingOperationStatus.Success));
            Assert.That(result1.Result, Is.Not.Null);
        });

        // create another blueprint with the same name
        var result2 = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            name,
            null,
            null,
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result2.Success, Is.False);
            Assert.That(result2.Status, Is.EqualTo(ContentEditingOperationStatus.DuplicateName));
            Assert.That(result2.Result, Is.Not.Null);
        });
        Assert.That(result2.Result.Content, Is.Null);
    }

    [Test]
    public async Task Can_Create_From_Content_In_A_Folder()
    {
        var content = await CreateInvariantContent();

        var containerKey = Guid.NewGuid();
        var container = (await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey)).Result;

        var blueprintKey = Guid.NewGuid();
        var result = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            "Test Create From Content Blueprint",
            blueprintKey,
            containerKey,
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(ContentEditingOperationStatus.Success));
        });

        // re-get to prove the placement was persisted
        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(container!.Id));
            Assert.That(blueprint.Path, Is.EqualTo($"{container.Path},{blueprint.Id}"));
        });

        var children = GetBlueprintChildren(containerKey);
        Assert.Multiple(() =>
        {
            Assert.That(children.Length, Is.EqualTo(1));
            Assert.That(children.First().Key, Is.EqualTo(blueprintKey));
        });
    }

    [Test]
    public async Task Can_Create_From_Content_At_Root_When_No_Parent_Is_Specified()
    {
        var content = await CreateInvariantContent();

        var blueprintKey = Guid.NewGuid();
        var result = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            "Test Create From Content Blueprint",
            blueprintKey,
            null,
            Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.True);

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(Constants.System.Root));
            Assert.That(blueprint.Path, Is.EqualTo($"{Constants.System.Root},{blueprint.Id}"));
        });
    }

    [Test]
    public async Task Cannot_Create_From_Content_In_Non_Existent_Folder()
    {
        var content = await CreateInvariantContent();

        var result = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            "Test Create From Content Blueprint",
            null,
            Guid.NewGuid(),
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(ContentEditingOperationStatus.ParentNotFound));
        });
        Assert.That(result.Result.Content, Is.Null);
    }

    [Test]
    public async Task Cannot_Create_From_Content_For_Content_Type_Excluded_By_Content_Type_Filter()
    {
        var content = await CreateInvariantContent();
        ExcludingContentTypeFilter.ExcludedContentTypeKey = content.ContentType.Key;

        var result = await ContentBlueprintEditingService.CreateFromContentAsync(
            content.Key,
            "Test Create From Content Blueprint",
            null,
            null,
            Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(ContentEditingOperationStatus.NotAllowed));
        });
        Assert.That(result.Result.Content, Is.Null);
    }
}
