using System.Linq.Expressions;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Document.Tree;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Tree;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Membership.Permissions;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Document.Tree;

/// <summary>
/// Asserts that the bulk document tree ancestors endpoint applies the user's content start nodes, unless the
/// requesting data type ignores them, but not the user's browse permissions.
/// </summary>
public class BatchAncestorsDocumentTreeStartNodeAccessTests : StartNodeAccessTestBase<BatchAncestorsDocumentTreeController>
{
    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private PropertyEditorCollection PropertyEditorCollection => GetRequiredService<PropertyEditorCollection>();

    private IConfigurationEditorJsonSerializer ConfigurationEditorJsonSerializer => GetRequiredService<IConfigurationEditorJsonSerializer>();

    private JsonSerializerOptions BackOfficeJsonSerializerOptions => GetRequiredService<IOptionsMonitor<JsonOptions>>()
        .Get(Constants.JsonOptionsNames.BackOffice)
        .JsonSerializerOptions;

    // siteRoot > startNode > insideChild > insideGrandchild, with the user's start node at startNode.
    private IContent _siteRoot = null!;
    private IContent _startNode = null!;
    private IContent _insideChild = null!;
    private IContent _insideGrandchild = null!;

    // startNode > unbrowsable > browsable, where the user cannot browse unbrowsable but can browse browsable.
    private IContent _unbrowsable = null!;
    private IContent _browsable = null!;

    // outsideRoot > outsideChild, outside the user's start nodes.
    private IContent _outsideRoot = null!;
    private IContent _outsideChild = null!;

    protected override Expression<Func<BatchAncestorsDocumentTreeController, object>> MethodSelector { get; set; } =
        x => x.AncestorsBatch(CancellationToken.None, new HashSet<Guid>(), null);

    [SetUp]
    public async Task SetUpDocumentsAndUser()
    {
        IContentType contentType = ContentTypeBuilder.CreateBasicContentType(Guid.NewGuid().ToString(), Guid.NewGuid().ToString());
        contentType.AllowedAsRoot = true;
        contentType.AllowedContentTypes = [new ContentTypeSort(contentType.Key, 0, contentType.Alias)];
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        _siteRoot = await CreateDocumentAsync(contentType.Key, Constants.System.RootKey);
        _startNode = await CreateDocumentAsync(contentType.Key, _siteRoot.Key);
        _insideChild = await CreateDocumentAsync(contentType.Key, _startNode.Key);
        _insideGrandchild = await CreateDocumentAsync(contentType.Key, _insideChild.Key);
        _unbrowsable = await CreateDocumentAsync(contentType.Key, _startNode.Key);
        _browsable = await CreateDocumentAsync(contentType.Key, _unbrowsable.Key);

        _outsideRoot = await CreateDocumentAsync(contentType.Key, Constants.System.RootKey);
        _outsideChild = await CreateDocumentAsync(contentType.Key, _outsideRoot.Key);

        await AuthenticateRestrictedUserAsync(
            [Constants.Applications.Content],
            startContentId: _startNode.Id,
            granularPermissions:
            [
                new DocumentGranularPermission { Key = _unbrowsable.Key, Permission = ActionUpdate.ActionLetter },
                new DocumentGranularPermission { Key = _browsable.Key, Permission = ActionBrowse.ActionLetter },
            ]);
    }

    [Test]
    public async Task Returns_Ancestors_The_User_Cannot_Browse()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result = await GetAncestorsAsync([_browsable.Key]);

        Assert.That(
            result.Items.Single().Ancestors.Select(ancestor => ancestor.Id),
            Is.EqualTo(new[] { _siteRoot.Key, _startNode.Key, _unbrowsable.Key }).AsCollection);
    }

    [Test]
    public async Task Returns_Items_The_User_Cannot_Browse()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result =
            await GetAncestorsAsync([_unbrowsable.Key, _insideChild.Key]);

        Assert.That(result.Items.Select(chain => chain.Id), Is.EqualTo(new[] { _unbrowsable.Key, _insideChild.Key }).AsCollection);
    }

    [Test]
    public async Task Returns_Ancestors_Ordered_From_The_Root_Down_Excluding_The_Item()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result = await GetAncestorsAsync([_insideGrandchild.Key]);

        DocumentTreeAncestorsResponseModel chain = result.Items.Single();
        Assert.That(chain.Id, Is.EqualTo(_insideGrandchild.Key));
        Assert.That(
            chain.Ancestors.Select(ancestor => ancestor.Id),
            Is.EqualTo(new[] { _siteRoot.Key, _startNode.Key, _insideChild.Key }).AsCollection);
    }

    [Test]
    public async Task Returns_Ancestors_Referencing_Their_Parents_For_Items_Sharing_Ancestors()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result =
            await GetAncestorsAsync([_insideGrandchild.Key, _browsable.Key]);

        DocumentTreeAncestorsResponseModel[] chains = result.Items.ToArray();
        Assert.That(chains.Length, Is.EqualTo(2));
        AssertAncestorsReferenceTheirParents(chains[0], _insideGrandchild.Key, [_siteRoot, _startNode, _insideChild]);
        AssertAncestorsReferenceTheirParents(chains[1], _browsable.Key, [_siteRoot, _startNode, _unbrowsable]);
    }

    [Test]
    public async Task Marks_Ancestors_Above_The_User_Start_Node_As_No_Access()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result = await GetAncestorsAsync([_insideGrandchild.Key]);

        Assert.That(
            result.Items.Single().Ancestors.Select(ancestor => ancestor.NoAccess),
            Is.EqualTo(new[] { true, false, false }).AsCollection);
    }

    [Test]
    public async Task Returns_No_Ancestors_For_A_Root_Level_Item()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result = await GetAncestorsAsync([_siteRoot.Key]);

        DocumentTreeAncestorsResponseModel chain = result.Items.Single();
        Assert.That(chain.Id, Is.EqualTo(_siteRoot.Key));
        Assert.That(chain.Ancestors, Is.Empty);
    }

    [Test]
    public async Task Returns_Items_In_The_Requested_Order_Omitting_Unknown_Items()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result =
            await GetAncestorsAsync([_insideGrandchild.Key, Guid.NewGuid(), _insideChild.Key]);

        Assert.That(result.Total, Is.EqualTo(2));
        Assert.That(
            result.Items.Select(chain => chain.Id),
            Is.EqualTo(new[] { _insideGrandchild.Key, _insideChild.Key }).AsCollection);
    }

    [Test]
    public async Task Omits_Items_Outside_The_User_Start_Nodes()
    {
        BatchResponseModel<DocumentTreeAncestorsResponseModel> result =
            await GetAncestorsAsync([_outsideChild.Key, _insideChild.Key]);

        Assert.That(result.Items.Select(chain => chain.Id), Is.EqualTo(new[] { _insideChild.Key }).AsCollection);
    }

    [Test]
    public async Task Returns_Ancestors_Outside_The_User_Start_Nodes_For_A_Data_Type_Ignoring_Start_Nodes()
    {
        IDataType dataType = await CreatePickerDataTypeAsync(ignoreUserStartNodes: true);

        BatchResponseModel<DocumentTreeAncestorsResponseModel> result =
            await GetAncestorsAsync([_outsideChild.Key], dataType.Key);

        DocumentTreeAncestorsResponseModel chain = result.Items.Single();
        Assert.That(chain.Id, Is.EqualTo(_outsideChild.Key));
        DocumentTreeItemResponseModel ancestor = chain.Ancestors.Single();
        Assert.That(ancestor.Id, Is.EqualTo(_outsideRoot.Key));
        Assert.That(ancestor.NoAccess, Is.False);
    }

    [Test]
    public async Task Applies_The_User_Start_Nodes_For_A_Data_Type_Not_Ignoring_Start_Nodes()
    {
        IDataType dataType = await CreatePickerDataTypeAsync(ignoreUserStartNodes: false);

        BatchResponseModel<DocumentTreeAncestorsResponseModel> result =
            await GetAncestorsAsync([_outsideChild.Key], dataType.Key);

        Assert.That(result.Items, Is.Empty);
    }

    private static void AssertAncestorsReferenceTheirParents(
        DocumentTreeAncestorsResponseModel chain,
        Guid expectedId,
        IContent[] expectedAncestors)
    {
        Assert.That(chain.Id, Is.EqualTo(expectedId));
        DocumentTreeItemResponseModel[] ancestors = chain.Ancestors.ToArray();
        Assert.That(ancestors.Select(ancestor => ancestor.Id), Is.EqualTo(expectedAncestors.Select(ancestor => ancestor.Key)).AsCollection);
        Assert.That(ancestors[0].Parent, Is.Null);
        for (var i = 1; i < ancestors.Length; i++)
        {
            Assert.That(ancestors[i].Parent?.Id, Is.EqualTo(expectedAncestors[i - 1].Key));
        }
    }

    private async Task<BatchResponseModel<DocumentTreeAncestorsResponseModel>> GetAncestorsAsync(
        IEnumerable<Guid> keys,
        Guid? dataTypeKey = null)
    {
        var url = WithIds(Url, keys);
        if (dataTypeKey is not null)
        {
            url += $"&dataTypeId={dataTypeKey}";
        }

        HttpResponseMessage response = await Client.GetAsync(url);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());

        BatchResponseModel<DocumentTreeAncestorsResponseModel>? result =
            await response.Content.ReadFromJsonAsync<BatchResponseModel<DocumentTreeAncestorsResponseModel>>(BackOfficeJsonSerializerOptions);
        Assert.That(result, Is.Not.Null);
        return result!;
    }

    private async Task<IDataType> CreatePickerDataTypeAsync(bool ignoreUserStartNodes)
    {
        IDataEditor editor = PropertyEditorCollection[Constants.PropertyEditors.Aliases.MultipleDocumentPicker]
                             ?? throw new InvalidOperationException("The multiple document picker property editor was not registered.");

        var dataType = new Core.Models.DataType(editor, ConfigurationEditorJsonSerializer)
        {
            ConfigurationData = new Dictionary<string, object>
            {
                { Constants.DataTypes.ReservedPreValueKeys.IgnoreUserStartNodes, ignoreUserStartNodes },
            },
            Name = Guid.NewGuid().ToString(),
            DatabaseType = ValueStorageType.Ntext,
            ParentId = Constants.System.Root,
            CreateDate = DateTime.UtcNow,
        };

        Attempt<IDataType, DataTypeOperationStatus> attempt =
            await DataTypeService.CreateAsync(dataType, Constants.Security.SuperUserKey);
        Assert.That(attempt.Success, Is.True, $"Could not create the data type: {attempt.Status}");

        return attempt.Result;
    }

    private async Task<IContent> CreateDocumentAsync(Guid contentTypeKey, Guid? parentKey)
    {
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentTypeKey,
            ParentKey = parentKey,
            Variants = [new VariantModel { Name = Guid.NewGuid().ToString() }],
        };

        Attempt<ContentCreateResult, ContentEditingOperationStatus> attempt =
            await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.That(attempt.Success, Is.True, $"Could not create the document: {attempt.Status}");

        return attempt.Result.Content!;
    }
}
