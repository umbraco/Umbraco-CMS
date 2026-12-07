using System.Data;
using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Services;
using Umbraco.Cms.Api.Management.Services.OperationStatus;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;
using IScopeProvider = Umbraco.Cms.Infrastructure.Scoping.IScopeProvider;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Management.Services;

/// <summary>
///     Tests how <see cref="DictionaryItemImportService" /> validates a UDT import before handing it to the package installation.
/// </summary>
[TestFixture]
public class DictionaryItemImportServiceTests
{
    private const int UserId = 42;

    private readonly Guid _fileKey = Guid.NewGuid();
    private readonly Guid _userKey = Guid.NewGuid();

    private Mock<IDictionaryItemService> _dictionaryItemService = null!;
    private Mock<IDictionaryItemContainerService> _dictionaryItemContainerService = null!;
    private Mock<IPackageDataInstallation> _packageDataInstallation = null!;
    private Mock<ITemporaryFileService> _temporaryFileService = null!;
    private Mock<IScope> _scope = null!;
    private DictionaryItemImportService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _dictionaryItemService = new Mock<IDictionaryItemService>();
        _dictionaryItemContainerService = new Mock<IDictionaryItemContainerService>();
        _packageDataInstallation = new Mock<IPackageDataInstallation>();
        _temporaryFileService = new Mock<ITemporaryFileService>();

        var userService = new Mock<IUserService>();
        userService.Setup(x => x.GetAsync(_userKey)).ReturnsAsync(Mock.Of<IUser>(x => x.Id == UserId));

        _scope = new Mock<IScope>();
        var scopeProvider = new Mock<IScopeProvider>();
        scopeProvider
            .Setup(x => x.CreateScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(_scope.Object);

        _service = new DictionaryItemImportService(
            _dictionaryItemService.Object,
            _dictionaryItemContainerService.Object,
            _packageDataInstallation.Object,
            NullLogger<DictionaryItemImportService>.Instance,
            _temporaryFileService.Object,
            userService.Object,
            scopeProvider.Object);
    }

    [Test]
    public async Task Missing_Temporary_File_Is_Reported()
    {
        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, null, _userKey);

        AssertFailed(result, DictionaryImportOperationStatus.TemporaryFileNotFound);
    }

    [Test]
    public async Task File_Without_The_Udt_Extension_Is_Rejected()
    {
        SetupFile(ItemXml().ToString(), "import.xml");

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, null, _userKey);

        AssertFailed(result, DictionaryImportOperationStatus.InvalidFileType);
    }

    [Test]
    public async Task Parent_That_Is_Neither_A_Folder_Nor_An_Item_Is_Reported()
    {
        SetupFile(ItemXml().ToString());

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, Guid.NewGuid(), _userKey);

        AssertFailed(result, DictionaryImportOperationStatus.ParentNotFound);
    }

    [Test]
    public async Task File_That_Is_Not_Xml_Is_Rejected()
    {
        SetupFile("this is not xml");

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, null, _userKey);

        AssertFailed(result, DictionaryImportOperationStatus.InvalidFileContent);
    }

    [Test]
    public async Task Folder_File_Is_Rejected_By_The_Item_Only_Import()
    {
        SetupFile(FolderXml().ToString());

        Attempt<IDictionaryItem?, DictionaryImportOperationStatus> result = await _service.ImportDictionaryItemFromUdtFileAsync(_fileKey, null, _userKey);

        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(DictionaryImportOperationStatus.InvalidFileContent, result.Status);
        });
        VerifyNothingImported();
    }

    [Test]
    public async Task Folder_Cannot_Be_Imported_Below_A_Dictionary_Item()
    {
        Guid parentKey = SetupParentItem();
        SetupFile(FolderXml().ToString());

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, parentKey, _userKey);

        AssertFailed(result, DictionaryImportOperationStatus.InvalidParent);
        VerifyNothingImported();
    }

    [Test]
    public async Task Folder_Is_Imported_At_The_Root()
    {
        var folder = new EntityContainer(Constants.ObjectTypes.DictionaryItem);
        _packageDataInstallation
            .Setup(x => x.ImportDictionaryFolder(It.Is<XElement>(e => e.Name.LocalName == "DictionaryFolder"), UserId, null))
            .Returns(folder);
        SetupFile(FolderXml().ToString());

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, null, _userKey);

        AssertSucceeded(result, folder);
    }

    [Test]
    public async Task Folder_Is_Imported_Into_A_Folder()
    {
        Guid parentKey = SetupParentFolder();
        var folder = new EntityContainer(Constants.ObjectTypes.DictionaryItem);
        _packageDataInstallation
            .Setup(x => x.ImportDictionaryFolder(It.IsAny<XElement>(), UserId, parentKey))
            .Returns(folder);
        SetupFile(FolderXml().ToString());

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, parentKey, _userKey);

        AssertSucceeded(result, folder);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Item_Is_Imported_Into_A_Folder_Or_Below_An_Item(bool parentIsFolder)
    {
        Guid parentKey = parentIsFolder ? SetupParentFolder() : SetupParentItem();
        var item = new DictionaryItem("Item");
        _packageDataInstallation
            .Setup(x => x.ImportDictionaryItem(It.Is<XElement>(e => e.Name.LocalName == "DictionaryItem"), UserId, parentKey))
            .Returns([item]);
        SetupFile(ItemXml().ToString());

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, parentKey, _userKey);

        AssertSucceeded(result, item);
    }

    [Test]
    public async Task Item_Only_Import_Returns_The_Imported_Item()
    {
        var item = new DictionaryItem("Item");
        _packageDataInstallation
            .Setup(x => x.ImportDictionaryItem(It.IsAny<XElement>(), UserId, null))
            .Returns([item]);
        SetupFile(ItemXml().ToString());

        Attempt<IDictionaryItem?, DictionaryImportOperationStatus> result = await _service.ImportDictionaryItemFromUdtFileAsync(_fileKey, null, _userKey);

        Assert.Multiple(() =>
        {
            Assert.IsTrue(result.Success);
            Assert.AreSame(item, result.Result);
        });
    }

    [Test]
    public async Task Import_That_Produces_Nothing_Is_Reported_As_Invalid_Content()
    {
        _packageDataInstallation
            .Setup(x => x.ImportDictionaryFolder(It.IsAny<XElement>(), It.IsAny<int>(), It.IsAny<Guid?>()))
            .Returns((EntityContainer?)null);
        SetupFile(FolderXml().ToString());

        Attempt<ITreeEntity?, DictionaryImportOperationStatus> result = await _service.ImportFromUdtFileAsync(_fileKey, null, _userKey);

        // an attempted import completes the scope whatever its outcome, as it always has
        AssertFailed(result, DictionaryImportOperationStatus.InvalidFileContent, scopeCompleted: true);
    }

    private void AssertFailed(Attempt<ITreeEntity?, DictionaryImportOperationStatus> result, DictionaryImportOperationStatus expectedStatus, bool scopeCompleted = false)
    {
        Assert.Multiple(() =>
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(expectedStatus, result.Status);
            Assert.IsNull(result.Result);
        });
        _scope.Verify(x => x.Complete(), scopeCompleted ? Times.Once() : Times.Never());
    }

    private void AssertSucceeded(Attempt<ITreeEntity?, DictionaryImportOperationStatus> result, ITreeEntity expected)
    {
        Assert.Multiple(() =>
        {
            Assert.IsTrue(result.Success);
            Assert.AreEqual(DictionaryImportOperationStatus.Success, result.Status);
            Assert.AreSame(expected, result.Result);
        });
        _scope.Verify(x => x.Complete(), Times.Once);
    }

    private void VerifyNothingImported()
    {
        _packageDataInstallation.Verify(x => x.ImportDictionaryFolder(It.IsAny<XElement>(), It.IsAny<int>(), It.IsAny<Guid?>()), Times.Never);
        _packageDataInstallation.Verify(x => x.ImportDictionaryItem(It.IsAny<XElement>(), It.IsAny<int>(), It.IsAny<Guid?>()), Times.Never);
    }

    private void SetupFile(string content, string fileName = "import.udt")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        _temporaryFileService
            .Setup(x => x.GetAsync(_fileKey))
            .ReturnsAsync(new TemporaryFileModel
            {
                Key = _fileKey,
                FileName = fileName,
                AvailableUntil = DateTime.Now.AddDays(1),
                OpenReadStream = () => new MemoryStream(bytes),
            });
    }

    private Guid SetupParentFolder()
    {
        var key = Guid.NewGuid();
        _dictionaryItemContainerService
            .Setup(x => x.GetAsync(key))
            .ReturnsAsync(new EntityContainer(Constants.ObjectTypes.DictionaryItem) { Key = key });
        return key;
    }

    private Guid SetupParentItem()
    {
        var key = Guid.NewGuid();
        _dictionaryItemService
            .Setup(x => x.GetAsync(key))
            .ReturnsAsync(new DictionaryItem("Parent") { Key = key });
        return key;
    }

    private static XElement FolderXml()
        => new("DictionaryFolder", new XAttribute("Key", Guid.NewGuid()), new XAttribute("Name", "Folder"), ItemXml());

    private static XElement ItemXml()
        => new("DictionaryItem", new XAttribute("Key", Guid.NewGuid()), new XAttribute("Name", "Item"));
}
