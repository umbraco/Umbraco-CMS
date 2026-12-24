using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

[TestFixture]
internal sealed class ContentBlueprintContainerServiceTests : EntityTypeContainerServiceTestsBase<IContent>
{
    protected override IEntityTypeContainerService<IContent> ContainerService => ContentBlueprintContainerService;

    private IContentBlueprintEditingService ContentBlueprintEditingService => GetRequiredService<IContentBlueprintEditingService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    protected override async Task<Guid> CreateContainedEntityAsync(EntityContainer container)
    {
        // Deliberately not cached across calls: the fixture instance is reused for every test, while the database
        // is recreated per test, so a cached content type would not exist for the second test onwards.
        var contentType = ContentTypeBuilder.CreateBasicContentType($"test{Guid.NewGuid():N}", "Test");
        var contentTypeResult = await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        Assert.That(contentTypeResult.Success, Is.True, $"Failed to create content type: {contentTypeResult.Result}");

        var createModel = new ContentBlueprintCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = container.Key,
            Variants = [new VariantModel { Name = $"Blueprint {Guid.NewGuid():N}" }],
        };

        var result = await ContentBlueprintEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, $"Failed to create blueprint: {result.Status}");
        return result.Result.Content!.Key;
    }

    private IContentBlueprintContainerService ContentBlueprintContainerService => GetRequiredService<IContentBlueprintContainerService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private IDataValueEditorFactory DataValueEditorFactory => GetRequiredService<IDataValueEditorFactory>();

    private IConfigurationEditorJsonSerializer ConfigurationEditorJsonSerializer => GetRequiredService<IConfigurationEditorJsonSerializer>();

    [Test]
    public async Task Can_Create_Container_At_Root()
    {
        var result = await ContentBlueprintContainerService.CreateAsync(null, "Root Container", null, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        var created = await ContentBlueprintContainerService.GetAsync(result.Result.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("Root Container"));
            Assert.That(created.ParentId, Is.EqualTo(Constants.System.Root));
        });
    }

    [Test]
    public async Task Can_Create_Child_Container()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null, "Root Container", null, Constants.Security.SuperUserKey)).Result;

        var result = await ContentBlueprintContainerService.CreateAsync(null, "Child Container", root.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        var created = await ContentBlueprintContainerService.GetAsync(result.Result.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("Child Container"));
            Assert.That(created.ParentId, Is.EqualTo(root.Id));
        });
    }

    [Test]
    public async Task Can_Create_Container_With_Explicit_Key()
    {
        var key = Guid.NewGuid();
        var result = await ContentBlueprintContainerService.CreateAsync(key, "Root Container", null, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
            Assert.That(result.Result.Key, Is.EqualTo(key));
        });

        var created = await ContentBlueprintContainerService.GetAsync(key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("Root Container"));
            Assert.That(created.ParentId, Is.EqualTo(Constants.System.Root));
        });
    }

    [Test]
    public async Task Can_Update_Container_At_Root()
    {
        var key = (await ContentBlueprintContainerService.CreateAsync(null, "Root Container", null, Constants.Security.SuperUserKey)).Result.Key;

        var result = await ContentBlueprintContainerService.UpdateAsync(key, "Root Container UPDATED", Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        var updated = await ContentBlueprintContainerService.GetAsync(key);
        Assert.That(updated, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(updated.Name, Is.EqualTo("Root Container UPDATED"));
            Assert.That(updated.ParentId, Is.EqualTo(Constants.System.Root));
        });
    }

    [Test]
    public async Task Can_Update_Child_Container()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null, "Root Container", null, Constants.Security.SuperUserKey)).Result;
        EntityContainer child = (await ContentBlueprintContainerService.CreateAsync(null, "Child Container", root.Key, Constants.Security.SuperUserKey)).Result;

        var result = await ContentBlueprintContainerService.UpdateAsync(child.Key, "Child Container UPDATED", Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        EntityContainer updated = await ContentBlueprintContainerService.GetAsync(child.Key);
        Assert.That(updated, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(updated.Name, Is.EqualTo("Child Container UPDATED"));
            Assert.That(updated.ParentId, Is.EqualTo(root.Id));
        });
    }

    [Test]
    public async Task Can_Get_Container_At_Root()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null,"Root Container", null, Constants.Security.SuperUserKey)).Result;

        EntityContainer created = await ContentBlueprintContainerService.GetAsync(root.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("Root Container"));
            Assert.That(created.ParentId, Is.EqualTo(Constants.System.Root));
        });
    }

    [Test]
    public async Task Can_Get_Child_Container()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null,"Root Container", null, Constants.Security.SuperUserKey)).Result;
        EntityContainer child = (await ContentBlueprintContainerService.CreateAsync(null, "Child Container", root.Key, Constants.Security.SuperUserKey)).Result;

        EntityContainer created = await ContentBlueprintContainerService.GetAsync(child.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("Child Container"));
            Assert.That(child.ParentId, Is.EqualTo(root.Id));
        });
    }

    [Test]
    public async Task Can_Delete_Container_At_Root()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null,"Root Container", null, Constants.Security.SuperUserKey)).Result;

        var result = await ContentBlueprintContainerService.DeleteAsync(root.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        var current = await ContentBlueprintContainerService.GetAsync(root.Key);
        Assert.That(current, Is.Null);
    }

    [Test]
    public async Task Can_Delete_Child_Container()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null,"Root Container", null, Constants.Security.SuperUserKey)).Result;
        EntityContainer child = (await ContentBlueprintContainerService.CreateAsync(null, "Child Container", root.Key, Constants.Security.SuperUserKey)).Result;

        var result = await ContentBlueprintContainerService.DeleteAsync(child.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        child = await ContentBlueprintContainerService.GetAsync(child.Key);
        Assert.That(child, Is.Null);

        root = await ContentBlueprintContainerService.GetAsync(root.Key);
        Assert.That(root, Is.Not.Null);
    }

    [Test]
    public async Task Cannot_Create_Child_Container_Below_Invalid_Parent()
    {
        var key = Guid.NewGuid();
        var result = await ContentBlueprintContainerService.CreateAsync(key, "Child Container", Guid.NewGuid(), Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.ParentNotFound));
        });

        var created = await ContentBlueprintContainerService.GetAsync(key);
        Assert.That(created, Is.Null);
    }

    [Test]
    public async Task Cannot_Delete_Container_With_Child_Container()
    {
        EntityContainer root = (await ContentBlueprintContainerService.CreateAsync(null,"Root Container", null, Constants.Security.SuperUserKey)).Result;
        EntityContainer child = (await ContentBlueprintContainerService.CreateAsync(null, "Child Container", root.Key, Constants.Security.SuperUserKey)).Result;

        var result = await ContentBlueprintContainerService.DeleteAsync(root.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.NotEmpty));
        });

        var current = await ContentBlueprintContainerService.GetAsync(root.Key);
        Assert.That(current, Is.Not.Null);
    }

    [Test]
    public async Task Cannot_Delete_Container_With_Child_DataType()
    {
        EntityContainer container = (await ContentBlueprintContainerService.CreateAsync(null,"Root Container", null, Constants.Security.SuperUserKey)).Result;

        IDataType dataType =
            new DataType(new TextboxPropertyEditor(DataValueEditorFactory, IOHelper), ConfigurationEditorJsonSerializer)
            {
                Name = Guid.NewGuid().ToString(),
                DatabaseType = ValueStorageType.Nvarchar,
                ParentId = container.Id
            };
        await DataTypeService.CreateAsync(dataType, Constants.Security.SuperUserKey);

        var result = await ContentBlueprintContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.NotEmpty));
        });

        var currentContainer = await ContentBlueprintContainerService.GetAsync(container.Key);
        Assert.That(currentContainer, Is.Not.Null);

        var currentDataType = await DataTypeService.GetAsync(dataType.Key);
        Assert.That(currentDataType, Is.Not.Null);
    }

    [Test]
    public async Task Cannot_Delete_Non_Existing_Container()
    {
        var result = await ContentBlueprintContainerService.DeleteAsync(Guid.NewGuid(), Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Status, Is.EqualTo(EntityContainerOperationStatus.NotFound));
        });
    }

    /// <summary>
    ///     A blueprint has to keep its document blueprint object type through a container move, or it stops being
    ///     reachable as a blueprint.
    /// </summary>
    [Test]
    public async Task Can_Move_Container_And_Keep_Blueprints_As_Blueprints()
    {
        EntityContainer source = await CreateContainerAsync("Source Container");
        EntityContainer target = await CreateContainerAsync("Target Container");

        Guid blueprintKey = await CreateContainedEntityAsync(source);

        var result = await ContainerService.MoveAsync(source.Key, target.Key, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, $"Failed to move container: {result.Result}");

        IContent? blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.That(blueprint.Blueprint, Is.True, "The moved blueprint should still be flagged as a blueprint.");
    }

    [Test]
    public async Task Can_Delete_Container_Set_As_User_Start_Node()
    {
        var userService = GetRequiredService<IUserService>();

        EntityContainer container = (await ContentBlueprintContainerService.CreateAsync(null, "Start Node Container", null, Constants.Security.SuperUserKey)).Result;
        Assert.That(container, Is.Not.Null);

        var user = new UserBuilder()
            .WithName("StartNodeUser")
            .WithStartDocumentBlueprintId(container!.Id)
            .Build();
        userService.Save(user);

        var deleteResult = await ContentBlueprintContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(deleteResult.Success, Is.True);
            Assert.That(deleteResult.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        Assert.That(await ContentBlueprintContainerService.GetAsync(container.Key), Is.Null);

        // The user's start node reference should have been cleared.
        var updatedUser = userService.GetUserById(user.Id);
        Assert.That(updatedUser, Is.Not.Null);
        Assert.That(updatedUser!.StartDocumentBlueprintIds?.Contains(container.Id) ?? false, Is.False);
    }

    [Test]
    public async Task Can_Delete_Container_Set_As_User_Group_Start_Node()
    {
        var userGroupService = GetRequiredService<IUserGroupService>();

        EntityContainer container = (await ContentBlueprintContainerService.CreateAsync(null, "Start Node Container", null, Constants.Security.SuperUserKey)).Result;
        Assert.That(container, Is.Not.Null);

        var userGroup = new UserGroupBuilder()
            .WithAlias(Guid.NewGuid().ToString("N"))
            .WithStartDocumentBlueprintId(container!.Id)
            .Build();
        var groupResult = await userGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
        Assert.That(groupResult.Success, Is.True);

        var deleteResult = await ContentBlueprintContainerService.DeleteAsync(container.Key, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(deleteResult.Success, Is.True);
            Assert.That(deleteResult.Status, Is.EqualTo(EntityContainerOperationStatus.Success));
        });

        Assert.That(await ContentBlueprintContainerService.GetAsync(container.Key), Is.Null);

        // The user group's start node reference should have been cleared.
        var updatedGroup = await userGroupService.GetAsync(userGroup.Key);
        Assert.That(updatedGroup, Is.Not.Null);
        Assert.That(updatedGroup!.StartDocumentBlueprintId, Is.Null);
    }
}
