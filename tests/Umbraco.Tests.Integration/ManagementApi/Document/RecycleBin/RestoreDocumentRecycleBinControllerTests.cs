using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Document.RecycleBin;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Media;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Membership.Permissions;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Document.RecycleBin;

/// <summary>
/// Asserts that restoring a document from the recycle bin requires the Create permission on the restore target.
/// </summary>
public class RestoreDocumentRecycleBinControllerTests : StartNodeAccessTestBase<RestoreDocumentRecycleBinController>
{
    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private Guid _targetWithCreateKey;

    private Guid _targetWithoutCreateKey;

    private Guid _trashedKey;

    protected override Expression<Func<RestoreDocumentRecycleBinController, object>> MethodSelector { get; set; } = null!;

    [SetUp]
    public async Task SetUpContentAndUser()
    {
        var template = TemplateBuilder.CreateTextPageTemplate(Guid.NewGuid().ToString());
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id, name: Guid.NewGuid().ToString(), alias: Guid.NewGuid().ToString());
        contentType.AllowedAsRoot = true;
        contentType.AllowedContentTypes = [new ContentTypeSort(contentType.Key, 0, contentType.Alias)];
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        _targetWithCreateKey = await CreateContentAsync(contentType, template, Constants.System.RootKey);
        _targetWithoutCreateKey = await CreateContentAsync(contentType, template, Constants.System.RootKey);
        _trashedKey = await CreateContentAsync(contentType, template, _targetWithCreateKey);

        var trashResult = await ContentEditingService.MoveToRecycleBinAsync(_trashedKey, Constants.Security.SuperUserKey);
        Assert.IsTrue(trashResult.Success, $"Could not move the document to the recycle bin: {trashResult.Status}");

        // Root access (required for the recycle bin) and Move by default, but Create only on one target.
        await AuthenticateRestrictedUserAsync(
            [Constants.Applications.Content],
            startContentId: Constants.System.Root,
            permissions: new HashSet<string> { ActionBrowse.ActionLetter, ActionMove.ActionLetter },
            granularPermissions:
            [
                new DocumentGranularPermission { Key = _targetWithCreateKey, Permission = ActionBrowse.ActionLetter },
                new DocumentGranularPermission { Key = _targetWithCreateKey, Permission = ActionMove.ActionLetter },
                new DocumentGranularPermission { Key = _targetWithCreateKey, Permission = ActionNew.ActionLetter },
            ]);
    }

    [Test]
    public async Task Restore_To_Target_Without_Create_Permission_Is_Forbidden()
    {
        HttpResponseMessage response = await RestoreAsync(_targetWithoutCreateKey);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.IsTrue(ContentService.GetById(_trashedKey)!.Trashed);
    }

    [Test]
    public async Task Restore_To_Root_Without_Create_Permission_Is_Forbidden()
    {
        HttpResponseMessage response = await RestoreAsync(null);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.IsTrue(ContentService.GetById(_trashedKey)!.Trashed);
    }

    [Test]
    public async Task Restore_To_Original_Parent_With_Create_Permission_Is_Allowed()
    {
        HttpResponseMessage response = await RestoreAsync(_targetWithCreateKey);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        IContent restored = ContentService.GetById(_trashedKey)!;
        Assert.IsFalse(restored.Trashed);
        Assert.AreEqual(ContentService.GetById(_targetWithCreateKey)!.Id, restored.ParentId);
    }

    [Test]
    public async Task Restore_As_Admin_Is_Allowed_To_Any_Target()
    {
        await AuthenticateClientAsync(Client, "restore-admin@umbraco.com", UserPassword, true);

        HttpResponseMessage response = await RestoreAsync(_targetWithoutCreateKey);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.IsFalse(ContentService.GetById(_trashedKey)!.Trashed);
    }

    private async Task<HttpResponseMessage> RestoreAsync(Guid? targetKey)
    {
        var url = GetManagementApiUrl<RestoreDocumentRecycleBinController>(x => x.Restore(CancellationToken.None, _trashedKey, null!));
        var requestModel = new MoveMediaRequestModel { Target = targetKey is null ? null : new ReferenceByIdModel(targetKey.Value) };

        return await Client.PutAsync(url, JsonContent.Create(requestModel));
    }

    private async Task<Guid> CreateContentAsync(IContentType contentType, ITemplate template, Guid? parentKey)
    {
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            TemplateKey = template.Key,
            ParentKey = parentKey,
            Variants = [new VariantModel { Name = Guid.NewGuid().ToString() }],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Could not create the document: {result.Status}");
        return result.Result.Content!.Key;
    }
}
