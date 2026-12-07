using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Dictionary;
using Umbraco.Cms.Api.Management.Services;
using Umbraco.Cms.Api.Management.Services.OperationStatus;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Management.Controllers.Dictionary;

/// <summary>
///     Tests how <see cref="ImportDictionaryController" /> translates the import result into an HTTP response.
/// </summary>
[TestFixture]
public class ImportDictionaryControllerTests
{
    private readonly Guid _userKey = Guid.NewGuid();

    private Mock<IDictionaryItemImportService> _importService = null!;
    private ImportDictionaryController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _importService = new Mock<IDictionaryItemImportService>();

        var backOfficeSecurity = new Mock<IBackOfficeSecurity>();
        backOfficeSecurity.Setup(x => x.CurrentUser).Returns(Mock.Of<IUser>(x => x.Key == _userKey));
        var backOfficeSecurityAccessor = Mock.Of<IBackOfficeSecurityAccessor>(x => x.BackOfficeSecurity == backOfficeSecurity.Object);

        _controller = new ImportDictionaryController(_importService.Object, backOfficeSecurityAccessor);
    }

    [TestCase(DictionaryImportOperationStatus.ParentNotFound, StatusCodes.Status404NotFound)]
    [TestCase(DictionaryImportOperationStatus.TemporaryFileNotFound, StatusCodes.Status404NotFound)]
    [TestCase(DictionaryImportOperationStatus.InvalidParent, StatusCodes.Status400BadRequest)]
    [TestCase(DictionaryImportOperationStatus.InvalidFileType, StatusCodes.Status400BadRequest)]
    [TestCase(DictionaryImportOperationStatus.InvalidFileContent, StatusCodes.Status400BadRequest)]
    public async Task Failed_Import_Is_Reported_With_The_Matching_Status_Code(DictionaryImportOperationStatus status, int expectedStatusCode)
    {
        SetupImportResult(Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(status, null));

        IActionResult result = await ImportAsync(null);

        var objectResult = result as ObjectResult;
        Assert.IsNotNull(objectResult, $"Expected an object result, got {result.GetType().Name}.");
        Assert.Multiple(() =>
        {
            Assert.AreEqual(expectedStatusCode, objectResult!.StatusCode);
            Assert.IsInstanceOf<ProblemDetails>(objectResult.Value);
        });
    }

    [Test]
    public async Task Imported_Folder_Points_To_The_Folder_Resource()
    {
        var folder = new EntityContainer(Constants.ObjectTypes.DictionaryItem) { Key = Guid.NewGuid() };
        SetupImportResult(Attempt.SucceedWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.Success, folder));

        IActionResult result = await ImportAsync(null);

        (string? Controller, int StatusCode, string? Resource) created = ExecuteCreated(result);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
            Assert.AreEqual("ByKeyDictionaryFolder", created.Controller);
            Assert.AreEqual(folder.Key.ToString(), created.Resource);
        });
    }

    [Test]
    public async Task Imported_Item_Points_To_The_Dictionary_Item_Resource()
    {
        var item = new DictionaryItem("Item") { Key = Guid.NewGuid() };
        SetupImportResult(Attempt.SucceedWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.Success, item));

        IActionResult result = await ImportAsync(null);

        (string? Controller, int StatusCode, string? Resource) created = ExecuteCreated(result);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
            Assert.AreEqual("ByKeyDictionary", created.Controller);
            Assert.AreEqual(item.Key.ToString(), created.Resource);
        });
    }

    [Test]
    public async Task Parent_And_Current_User_Are_Passed_To_The_Import()
    {
        var parentKey = Guid.NewGuid();
        SetupImportResult(Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(DictionaryImportOperationStatus.InvalidFileContent, null));

        await ImportAsync(parentKey);

        _importService.Verify(x => x.ImportFromUdtFileAsync(It.IsAny<Guid>(), parentKey, _userKey), Times.Once);
    }

    private void SetupImportResult(Attempt<ITreeEntity?, DictionaryImportOperationStatus> result)
        => _importService
            .Setup(x => x.ImportFromUdtFileAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid>()))
            .ReturnsAsync(result);

    private Task<IActionResult> ImportAsync(Guid? parentKey)
        => _controller.Import(
            CancellationToken.None,
            new ImportDictionaryRequestModel
            {
                TemporaryFile = new ReferenceByIdModel(Guid.NewGuid()),
                Parent = parentKey.HasValue ? new ReferenceByIdModel(parentKey.Value) : null,
            });

    private static (string? Controller, int StatusCode, string? Resource) ExecuteCreated(IActionResult result)
    {
        string? controller = null;
        var urlHelper = new Mock<IUrlHelper>();
        urlHelper
            .Setup(x => x.Action(It.IsAny<UrlActionContext>()))
            .Callback<UrlActionContext>(context => controller = context.Controller)
            .Returns("https://localhost/created");

        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton(Mock.Of<IUrlHelperFactory>(x => x.GetUrlHelper(It.IsAny<ActionContext>()) == urlHelper.Object))
                .BuildServiceProvider(),
        };

        ((ActionResult)result).ExecuteResult(new ActionContext { HttpContext = httpContext });

        return (controller, httpContext.Response.StatusCode, httpContext.Response.Headers[Constants.Headers.GeneratedResource]);
    }
}
