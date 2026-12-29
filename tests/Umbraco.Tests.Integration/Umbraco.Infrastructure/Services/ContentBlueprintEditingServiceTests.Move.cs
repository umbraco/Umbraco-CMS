using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

public partial class ContentBlueprintEditingServiceTests
{
    [Test]
    public async Task Can_Move_Blueprint_From_Root_To_A_Folder()
    {
        var containerKey = Guid.NewGuid();
        var container = (await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey)).Result;
        Assert.That(GetBlueprintChildren(containerKey), Is.Empty);

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, null), Constants.Security.SuperUserKey);

        await ContentBlueprintEditingService.MoveAsync(blueprintKey, containerKey, Constants.Security.SuperUserKey);

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(container.Id));
            Assert.That(blueprint.Path, Is.EqualTo($"{container.Path},{blueprint.Id}"));
        });

        var result = GetBlueprintChildren(containerKey);
        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Length.EqualTo(1));
            Assert.That(result.First().Key, Is.EqualTo(blueprintKey));
        });

        var auditLog = (await AuditService.GetItemsByEntityAsync(blueprint!.Id, 0, 1)).Items.First();
        Assert.That(auditLog.AuditType, Is.EqualTo(AuditType.Move));
    }

    [Test]
    public async Task Can_Move_Blueprint_From_A_Folder_To_Root()
    {
        var containerKey = Guid.NewGuid();
        await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey);

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, containerKey), Constants.Security.SuperUserKey);
        Assert.That(GetBlueprintChildren(containerKey), Has.Length.EqualTo(1));

        await ContentBlueprintEditingService.MoveAsync(blueprintKey, null, Constants.Security.SuperUserKey);
        Assert.That(GetBlueprintChildren(containerKey), Is.Empty);

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(Constants.System.Root));
            Assert.That(blueprint.Path, Is.EqualTo($"{Constants.System.Root},{blueprint.Id}"));
        });

        var result = GetBlueprintChildren(null);
        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Length.EqualTo(1));
            Assert.That(result.First().Key, Is.EqualTo(blueprintKey));
        });

        var auditLog = (await AuditService.GetItemsByEntityAsync(blueprint!.Id, 0, 1)).Items.First();
        Assert.That(auditLog.AuditType, Is.EqualTo(AuditType.Move));
    }

    [Test]
    public async Task Can_Move_Blueprint_Between_Folders()
    {
        var containerKey1 = Guid.NewGuid();
        await ContentBlueprintContainerService.CreateAsync(containerKey1, "Container #1", null, Constants.Security.SuperUserKey);
        var containerKey2 = Guid.NewGuid();
        var container2 = (await ContentBlueprintContainerService.CreateAsync(containerKey2, "Container #2", null, Constants.Security.SuperUserKey)).Result;

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, containerKey1), Constants.Security.SuperUserKey);

        await ContentBlueprintEditingService.MoveAsync(blueprintKey, containerKey2, Constants.Security.SuperUserKey);

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(container2.Id));
            Assert.That(blueprint.Path, Is.EqualTo($"{container2.Path},{blueprint.Id}"));
        });

        var result = GetBlueprintChildren(containerKey2);
        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Length.EqualTo(1));
            Assert.That(result.First().Key, Is.EqualTo(blueprintKey));
        });

        var auditLog = (await AuditService.GetItemsByEntityAsync(blueprint!.Id, 0, 1)).Items.First();
        Assert.That(auditLog.AuditType, Is.EqualTo(AuditType.Move));
    }

    [Test]
    public async Task Cannot_Move_Blueprint_To_A_Folder_The_Content_Type_Is_Not_Allowed_In_By_Content_Type_Filters()
    {
        var allowedContainerKey = Guid.NewGuid();
        var allowedContainer = (await ContentBlueprintContainerService.CreateAsync(allowedContainerKey, "Allowed Container", null, Constants.Security.SuperUserKey)).Result;
        var disallowedContainerKey = Guid.NewGuid();
        await ContentBlueprintContainerService.CreateAsync(disallowedContainerKey, "Disallowed Container", null, Constants.Security.SuperUserKey);

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, null), Constants.Security.SuperUserKey);

        ExcludingContentTypeFilter.ExcludedContentTypeKey = ContentType.Key;
        ExcludingContentTypeFilter.ExcludedForParentKey = disallowedContainerKey;

        var allowedResult = await ContentBlueprintEditingService.MoveAsync(blueprintKey, allowedContainerKey, Constants.Security.SuperUserKey);
        Assert.That(allowedResult.Success, Is.True);

        var result = await ContentBlueprintEditingService.MoveAsync(blueprintKey, disallowedContainerKey, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentEditingOperationStatus.NotAllowed));
        });

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(allowedContainer!.Id));
            Assert.That(blueprint.Path, Is.EqualTo($"{allowedContainer.Path},{blueprint.Id}"));
            Assert.That(GetBlueprintChildren(allowedContainerKey).Length, Is.EqualTo(1));
            Assert.That(GetBlueprintChildren(disallowedContainerKey), Is.Empty);
        });
    }

    [Test]
    public async Task Cannot_Move_Blueprint_Of_An_Element_Type()
    {
        var containerKey = Guid.NewGuid();
        await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey);

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, null), Constants.Security.SuperUserKey);

        // Blueprints of element types can no longer be created, so convert the type after the fact.
        ContentType.IsElement = true;
        await ContentTypeService.UpdateAsync(ContentType, Constants.Security.SuperUserKey);

        var result = await ContentBlueprintEditingService.MoveAsync(blueprintKey, containerKey, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentEditingOperationStatus.NotAllowed));
        });

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.That(blueprint.ParentId, Is.EqualTo(Constants.System.Root));
    }

    [Test]
    public async Task Cannot_Move_Blueprint_To_Root_When_The_Content_Type_Is_Not_Allowed_There_By_Content_Type_Filters()
    {
        var containerKey = Guid.NewGuid();
        var container = (await ContentBlueprintContainerService.CreateAsync(containerKey, "Root Container", null, Constants.Security.SuperUserKey)).Result;

        var blueprintKey = Guid.NewGuid();
        await ContentBlueprintEditingService.CreateAsync(SimpleContentBlueprintCreateModel(blueprintKey, containerKey), Constants.Security.SuperUserKey);

        ExcludingContentTypeFilter.ExcludedContentTypeKey = ContentType.Key;

        var result = await ContentBlueprintEditingService.MoveAsync(blueprintKey, null, Constants.Security.SuperUserKey);
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentEditingOperationStatus.NotAllowed));
        });

        var blueprint = await ContentBlueprintEditingService.GetAsync(blueprintKey);
        Assert.That(blueprint, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(blueprint.ParentId, Is.EqualTo(container!.Id));
            Assert.That(blueprint.Path, Is.EqualTo($"{container.Path},{blueprint.Id}"));
            Assert.That(GetBlueprintChildren(containerKey).Length, Is.EqualTo(1));
            Assert.That(GetBlueprintChildren(null), Is.Empty);
        });
    }
}
