using System.Collections.Concurrent;
using System.Data;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Navigation;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class ContentNavigationServiceBaseTests
{
    private TestContentNavigationService _navigationService;

    private Mock<INavigationRepository> _navigationRepository = new();

    private Guid ContentType { get; set; }

    private Guid Root { get; set; }

    private Guid Child1 { get; set; }

    private Guid Grandchild1 { get; set; }

    private Guid Grandchild2 { get; set; }

    private Guid Child2 { get; set; }

    private Guid Grandchild3 { get; set; }

    private Guid GreatGrandchild1 { get; set; }

    private Guid Child3 { get; set; }

    private Guid Grandchild4 { get; set; }

    [SetUp]
    public void Setup()
    {
        _navigationRepository = new Mock<INavigationRepository>();
        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            Mock.Of<IContentTypeService>());

        // Root - E48DD82A-7059-418E-9B82-CDD5205796CF
        //    - Child 1 - C6173927-0C59-4778-825D-D7B9F45D8DDE
        //      - Grandchild 1 - E856AC03-C23E-4F63-9AA9-681B42A58573
        //      - Grandchild 2 - A1B1B217-B02F-4307-862C-A5E22DB729EB
        //    - Child 2 - 60E0E5C4-084E-4144-A560-7393BEAD2E96
        //      - Grandchild 3 - D63C1621-C74A-4106-8587-817DEE5FB732
        //        - Great-grandchild 1 - 56E29EA9-E224-4210-A59F-7C2C5C0C5CC7
        //    - Child 3 - B606E3FF-E070-4D46-8CB9-D31352029FDF
        //      - Grandchild 4 - F381906C-223C-4466-80F7-B63B4EE073F8
        CreateTestData();
    }

    [Test]
    public void Cannot_Get_Parent_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.TryGetParentKey(nonExistingKey, out Guid? parentKey);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(parentKey, Is.Null);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", null)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", "C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", "C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", "60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", "D63C1621-C74A-4106-8587-817DEE5FB732")] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", "B606E3FF-E070-4D46-8CB9-D31352029FDF")] // Grandchild 4
    public void Can_Get_Parent_From_Existing_Content_Key(Guid childKey, Guid? expectedParentKey)
    {
        // Act
        var result = _navigationService.TryGetParentKey(childKey, out Guid? parentKey);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);

            if (expectedParentKey is null)
            {
                Assert.That(parentKey, Is.Null);
            }
            else
            {
                Assert.That(parentKey, Is.Not.Null);
                Assert.That(parentKey, Is.EqualTo(expectedParentKey));
            }
        });
    }

    [Test]
    public void Cannot_Get_Root_Items_When_Empty_Tree()
    {
        // Arrange
        var emptyNavigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            Mock.Of<IContentTypeService>());

        // Act
        emptyNavigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
        List<Guid> rootsList = rootKeys.ToList();

        // Assert
        Assert.That(rootsList, Is.Empty);
    }

    [Test]
    public void Can_Get_Single_Root_Item()
    {
        // Act
        var result = _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
        List<Guid> rootsList = rootKeys.ToList();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(rootsList, Is.Not.Empty);
            Assert.That(rootsList, Has.Count.EqualTo(1));
            Assert.That(rootsList, Does.Contain(Root));
        });
    }

    [Test]
    public void Can_Get_Root_Item_In_Correct_Order()
    {
        // Arrange
        Guid anotherRoot = Guid.NewGuid();
        _navigationService.Add(anotherRoot, ContentType);

        // Act
        var result = _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
        List<Guid> rootsList = rootKeys.ToList();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(rootsList, Has.Count.EqualTo(2));
            Assert.That(rootsList, Is.EqualTo(new[] { Root, anotherRoot }).AsCollection); // Root and Another root in order
        });
    }

    [Test]
    public void Cannot_Get_Root_Items_Of_Type_From_Non_Existing_Content_Type_Alias()
    {
        // Arrange
        var nonExistingContentTypeAlias = string.Empty;

        // Act
        var result = _navigationService.TryGetRootKeysOfType(nonExistingContentTypeAlias, out IEnumerable<Guid> rootKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(rootKeys, Is.Empty);
        });
    }

    [Test]
    public void Can_Get_Root_Items_Of_Type()
    {
        // Arrange
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        Guid anotherRoot = Guid.NewGuid();
        _navigationService.Add(anotherRoot, ContentType);

        // Act
        var result = _navigationService.TryGetRootKeysOfType(contentTypeAlias, out IEnumerable<Guid> rootKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(rootKeys.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public void Can_Get_Root_Items_Of_Type_Filters_Result()
    {
        // Arrange
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new root items with different content type
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey);
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey);

        // Act
        _navigationService.TryGetRootKeysOfType(anotherContentTypeAlias, out IEnumerable<Guid> rootKeysOfType);
        var rootsOfTypeCount = rootKeysOfType.Count();

        // Assert
        // Retrieve all root items without filtering to compare
        _navigationService.TryGetRootKeys(out IEnumerable<Guid> allRootKeys);
        var allRootsCount = allRootKeys.Count();

        Assert.Multiple(() =>
        {
            Assert.That(allRootsCount, Is.GreaterThan(rootsOfTypeCount));
            Assert.That(allRootsCount, Is.EqualTo(3));
            Assert.That(rootsOfTypeCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void Can_Get_Root_Items_Of_Type_Filters_Result_And_Maintains_Their_Order_Of_Creation()
    {
        // Arrange
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new root items with different content type
        Guid root2 = Guid.NewGuid();
        Guid root3 = Guid.NewGuid();
        _navigationService.Add(root2, anotherContentTypeKey);
        _navigationService.Add(root3, anotherContentTypeKey);

        var expectedRootsOrder = new List<Guid> { root2, root3 };

        // Act
        _navigationService.TryGetRootKeysOfType(anotherContentTypeAlias, out IEnumerable<Guid> rootKeysOfType);

        // Assert
        // Check that the order matches what is expected
        Assert.That(expectedRootsOrder.SequenceEqual(rootKeysOfType), Is.True);
    }

    [Test]
    public void Can_Get_Root_Items_Of_Type_Even_When_Content_Type_Was_Not_Initially_Loaded()
    {
        // Arrange
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x
            .Get(It.Is<string>(alias => alias == contentTypeAlias)))
            .Returns(contentTypeMock.Object);

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Act
        _navigationService.TryGetRootKeysOfType(contentTypeAlias, out IEnumerable<Guid> rootKeys);

        // Assert
        Assert.That(rootKeys.Count(), Is.EqualTo(1));
    }

    [Test]
    public void Cannot_Get_Children_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.TryGetChildrenKeys(nonExistingKey, out IEnumerable<Guid> childrenKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(childrenKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 3)] // Root - Child 1, Child 2, Child 3
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1 - Grandchild 1, Grandchild 2
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 0)] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 0)] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 1)] // Child 2 - Grandchild 3
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 1)] // Grandchild 3 - Great-grandchild 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 0)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 3 - Grandchild 4
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 0)] // Grandchild 4
    public void Can_Get_Children_From_Existing_Content_Key(Guid parentKey, int childrenCount)
    {
        // Act
        var result = _navigationService.TryGetChildrenKeys(parentKey, out IEnumerable<Guid> childrenKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(childrenKeys.Count(), Is.EqualTo(childrenCount));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", new[] { "C6173927-0C59-4778-825D-D7B9F45D8DDE", "60E0E5C4-084E-4144-A560-7393BEAD2E96", "B606E3FF-E070-4D46-8CB9-D31352029FDF", })] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", new[] { "E856AC03-C23E-4F63-9AA9-681B42A58573", "A1B1B217-B02F-4307-862C-A5E22DB729EB" })] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", new string[0])] // Grandchild 1
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", new[] { "D63C1621-C74A-4106-8587-817DEE5FB732" })] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", new[] { "56E29EA9-E224-4210-A59F-7C2C5C0C5CC7" })] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", new string[0])] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", new[] { "F381906C-223C-4466-80F7-B63B4EE073F8" })] // Child 3
    public void Can_Get_Children_From_Existing_Content_Key_In_Their_Order_Of_Creation(Guid parentKey, string[] children)
    {
        // Arrange
        Guid[] expectedChildren = Array.ConvertAll(children, Guid.Parse);

        // Act
        _navigationService.TryGetChildrenKeys(parentKey, out IEnumerable<Guid> childrenKeys);
        List<Guid> childrenList = childrenKeys.ToList();

        // Assert
        for (var i = 0; i < expectedChildren.Length; i++)
        {
            Assert.That(childrenList.ElementAt(i), Is.EqualTo(expectedChildren[i]));
        }
    }

    [Test]
    public void Cannot_Get_Children_Of_Type_From_Non_Existing_Content_Type_Alias()
    {
        // Arrange
        Guid parentKey = Root;
        var nonExistingContentTypeAlias = string.Empty;

        // Act
        var result = _navigationService.TryGetChildrenKeysOfType(parentKey, nonExistingContentTypeAlias, out IEnumerable<Guid> childrenKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(childrenKeys, Is.Empty);
        });
    }

    [Test]
    public void Cannot_Get_Children_Of_Type_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // Act
        var result = _navigationService.TryGetChildrenKeysOfType(nonExistingKey, contentTypeAlias, out IEnumerable<Guid> childrenKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(childrenKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 3)] // Root - Child 1, Child 2, Child 3
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1 - Grandchild 1, Grandchild 2
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 0)] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 0)] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 1)] // Child 2 - Grandchild 3
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 1)] // Grandchild 3 - Great-grandchild 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 0)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 3 - Grandchild 4
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 0)] // Grandchild 4
    public void Can_Get_Children_Of_Type(Guid parentKey, int childrenCount)
    {
        // Arrange
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Act
        var result = _navigationService.TryGetChildrenKeysOfType(parentKey, contentTypeAlias, out IEnumerable<Guid> childrenKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(childrenKeys.Count(), Is.EqualTo(childrenCount));
        });
    }

    [Test]
    public void Can_Get_Children_Of_Type_Filters_Result()
    {
        // Arrange
        Guid parentKey = Root;
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new children with different content type under Root
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey, Root);
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey, Root);

        // Act
        _navigationService.TryGetChildrenKeysOfType(parentKey, anotherContentTypeAlias, out IEnumerable<Guid> childrenKeysOfType);
        var childrenOfTypeCount = childrenKeysOfType.Count();

        // Assert
        // Retrieve all children without filtering to compare
        _navigationService.TryGetChildrenKeys(parentKey, out IEnumerable<Guid> allChildrenKeys);
        var allChildrenCount = allChildrenKeys.Count();

        Assert.Multiple(() =>
        {
            Assert.That(allChildrenCount, Is.GreaterThan(childrenOfTypeCount));
            Assert.That(allChildrenCount, Is.EqualTo(5));
            Assert.That(childrenOfTypeCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void Can_Get_Children_Of_Type_Filters_Result_And_Maintains_Their_Order_Of_Creation()
    {
        // Arrange
        Guid parentKey = Root;
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new children with different content type under Root
        Guid child4 = Guid.NewGuid();
        Guid child5 = Guid.NewGuid();
        _navigationService.Add(child4, anotherContentTypeKey, Root);
        _navigationService.Add(child5, anotherContentTypeKey, Root);

        var expectedChildrenOrder = new List<Guid> { child4, child5 };

        // Act
        _navigationService.TryGetChildrenKeysOfType(parentKey, anotherContentTypeAlias, out IEnumerable<Guid> childrenKeysOfType);

        // Assert
        // Check that the order matches what is expected
        Assert.That(expectedChildrenOrder.SequenceEqual(childrenKeysOfType), Is.True);
    }

    [Test]
    public void Can_Get_Children_Of_Type_Even_When_Content_Type_Was_Not_Initially_Loaded()
    {
        // Arrange
        Guid parentKey = Child1;
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x
            .Get(It.Is<string>(alias => alias == contentTypeAlias)))
            .Returns(contentTypeMock.Object);

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Act
        _navigationService.TryGetChildrenKeysOfType(parentKey, contentTypeAlias, out IEnumerable<Guid> childrenKeys);

        // Assert
        Assert.That(childrenKeys.Count(), Is.EqualTo(2));
    }

    [Test]
    public void Cannot_Get_Descendants_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.TryGetDescendantsKeys(nonExistingKey, out IEnumerable<Guid> descendantsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(descendantsKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 8)] // Root - Child 1, Grandchild 1, Grandchild 2, Child 2, Grandchild 3, Great-grandchild 1, Child 3, Grandchild 4
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1 - Grandchild 1, Grandchild 2
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 0)] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 0)] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 2)] // Child 2 - Grandchild 3, Great-grandchild 1
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 1)] // Grandchild 3 - Great-grandchild 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 0)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 3 - Grandchild 4
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 0)] // Grandchild 4
    public void Can_Get_Descendants_From_Existing_Content_Key(Guid parentKey, int descendantsCount)
    {
        // Act
        var result = _navigationService.TryGetDescendantsKeys(parentKey, out IEnumerable<Guid> descendantsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(descendantsKeys.Count(), Is.EqualTo(descendantsCount));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", new[] { "C6173927-0C59-4778-825D-D7B9F45D8DDE", "E856AC03-C23E-4F63-9AA9-681B42A58573", "A1B1B217-B02F-4307-862C-A5E22DB729EB", "60E0E5C4-084E-4144-A560-7393BEAD2E96", "D63C1621-C74A-4106-8587-817DEE5FB732", "56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", "B606E3FF-E070-4D46-8CB9-D31352029FDF", "F381906C-223C-4466-80F7-B63B4EE073F8", })] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", new[] { "E856AC03-C23E-4F63-9AA9-681B42A58573", "A1B1B217-B02F-4307-862C-A5E22DB729EB" })] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", new string[0])] // Grandchild 1
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", new[] { "D63C1621-C74A-4106-8587-817DEE5FB732", "56E29EA9-E224-4210-A59F-7C2C5C0C5CC7" })] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", new[] { "56E29EA9-E224-4210-A59F-7C2C5C0C5CC7" })] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", new string[0])] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", new[] { "F381906C-223C-4466-80F7-B63B4EE073F8" })] // Child 3
    public void Can_Get_Descendants_From_Existing_Content_Key_In_Their_Order_Of_Creation(Guid parentKey, string[] descendants)
    {
        // Arrange
        Guid[] expectedDescendants = Array.ConvertAll(descendants, Guid.Parse);

        // Act
        _navigationService.TryGetDescendantsKeys(parentKey, out IEnumerable<Guid> descendantsKeys);
        List<Guid> descendantsList = descendantsKeys.ToList();

        // Assert
        for (var i = 0; i < expectedDescendants.Length; i++)
        {
            Assert.That(descendantsList.ElementAt(i), Is.EqualTo(expectedDescendants[i]));
        }
    }

    [Test]
    public void Cannot_Get_Descendants_Of_Type_From_Non_Existing_Content_Type_Alias()
    {
        // Arrange
        Guid parentKey = Root;
        var nonExistingContentTypeAlias = string.Empty;

        // Act
        var result = _navigationService.TryGetDescendantsKeysOfType(parentKey, nonExistingContentTypeAlias, out IEnumerable<Guid> descendantsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(descendantsKeys, Is.Empty);
        });
    }

    [Test]
    public void Cannot_Get_Descendants_Of_Type_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // Act
        var result = _navigationService.TryGetDescendantsKeysOfType(nonExistingKey, contentTypeAlias, out IEnumerable<Guid> descendantsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(descendantsKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase(
        "E48DD82A-7059-418E-9B82-CDD5205796CF",
        8)] // Root - Child 1, Grandchild 1, Grandchild 2, Child 2, Grandchild 3, Great-grandchild 1, Child 3, Grandchild 4
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1 - Grandchild 1, Grandchild 2
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 0)] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 0)] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 2)] // Child 2 - Grandchild 3, Great-grandchild 1
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 1)] // Grandchild 3 - Great-grandchild 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 0)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 3 - Grandchild 4
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 0)] // Grandchild 4
    public void Can_Get_Descendants_Of_Type(Guid parentKey, int descendantsCount)
    {
        // Arrange
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Act
        var result = _navigationService.TryGetDescendantsKeysOfType(parentKey, contentTypeAlias, out IEnumerable<Guid> descendantsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(descendantsKeys.Count(), Is.EqualTo(descendantsCount));
        });
    }

    [Test]
    public void Can_Get_Descendants_Of_Type_Filters_Result()
    {
        // Arrange
        Guid parentKey = Child2;
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new descendants with different content type under Child2
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey, Grandchild3);
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey, GreatGrandchild1);

        // Act
        _navigationService.TryGetDescendantsKeysOfType(parentKey, anotherContentTypeAlias, out IEnumerable<Guid> descendantsKeysOfType);
        var descendantsOfTypeCount = descendantsKeysOfType.Count();

        // Assert
        // Retrieve descendants without filtering to compare
        _navigationService.TryGetDescendantsKeys(parentKey, out IEnumerable<Guid> allDescendantsKeys);
        var allDescendantsCount = allDescendantsKeys.Count();

        Assert.Multiple(() =>
        {
            Assert.That(allDescendantsCount, Is.GreaterThan(descendantsOfTypeCount));
            Assert.That(allDescendantsCount, Is.EqualTo(4));
            Assert.That(descendantsOfTypeCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void Can_Get_Descendants_Of_Type_Filters_Result_And_Maintains_Their_Order_Of_Creation()
    {
        // Arrange
        Guid parentKey = Child2;
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new descendants with different content type under Child2
        Guid greatGreatGrandchild2 = Guid.NewGuid();
        Guid greatGreatGrandchild3 = Guid.NewGuid();
        _navigationService.Add(greatGreatGrandchild2, anotherContentTypeKey, Grandchild3);
        _navigationService.Add(greatGreatGrandchild3, anotherContentTypeKey, Grandchild3);

        var expectedDescendantsOrder = new List<Guid> { greatGreatGrandchild2, greatGreatGrandchild3 };

        // Act
        _navigationService.TryGetDescendantsKeysOfType(parentKey, anotherContentTypeAlias, out IEnumerable<Guid> descendantsOfType);

        // Assert
        // Check that the order matches what is expected
        Assert.That(expectedDescendantsOrder.SequenceEqual(descendantsOfType), Is.True);
    }

    [Test]
    public void Cannot_Get_Ancestors_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.TryGetAncestorsKeys(nonExistingKey, out IEnumerable<Guid> ancestorsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(ancestorsKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 0)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 1)] // Child 1 - Root
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 2)] // Grandchild 1 - Child 1, Root
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 2)] // Grandchild 2 - Child 1, Root
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 1)] // Child 2 - Root
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 2)] // Grandchild 3 - Child 2, Root
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 3)] // Great-grandchild 1 - Grandchild 3, Child 2, Root
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 3 - Root
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 2)] // Grandchild 4 - Child 3, Root
    public void Can_Get_Ancestors_From_Existing_Content_Key(Guid childKey, int ancestorsCount)
    {
        // Act
        var result = _navigationService.TryGetAncestorsKeys(childKey, out IEnumerable<Guid> ancestorsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(ancestorsKeys.Count(), Is.EqualTo(ancestorsCount));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", new string[0])] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", new[] { "E48DD82A-7059-418E-9B82-CDD5205796CF" })] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", new[] { "C6173927-0C59-4778-825D-D7B9F45D8DDE", "E48DD82A-7059-418E-9B82-CDD5205796CF" })] // Grandchild 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", new[] { "D63C1621-C74A-4106-8587-817DEE5FB732", "60E0E5C4-084E-4144-A560-7393BEAD2E96", "E48DD82A-7059-418E-9B82-CDD5205796CF" })] // Great-grandchild 1
    public void Can_Get_Ancestors_From_Existing_Content_Key_In_Correct_Order_Of_Creation(Guid childKey, string[] ancestors)
    {
        // Arrange
        Guid[] expectedAncestors = Array.ConvertAll(ancestors, Guid.Parse);

        // Act
        _navigationService.TryGetAncestorsKeys(childKey, out IEnumerable<Guid> ancestorsKeys);
        List<Guid> ancestorsList = ancestorsKeys.ToList();

        // Assert
        for (var i = 0; i < expectedAncestors.Length; i++)
        {
            Assert.That(ancestorsList.ElementAt(i), Is.EqualTo(expectedAncestors[i]));
        }
    }

    [Test]
    public void Cannot_Get_Ancestors_Or_Self_From_Non_Existing_Content_Key()
    {
        // Act
        var result = _navigationService.TryGetAncestorsOrSelfKeys(Guid.NewGuid(), out IEnumerable<Guid> ancestorsOrSelfKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(ancestorsOrSelfKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", new string[0])] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", new[] { "E48DD82A-7059-418E-9B82-CDD5205796CF" })] // Child 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", new[] { "D63C1621-C74A-4106-8587-817DEE5FB732", "60E0E5C4-084E-4144-A560-7393BEAD2E96", "E48DD82A-7059-418E-9B82-CDD5205796CF" })] // Great-grandchild 1
    public void Can_Get_Ancestors_Or_Self_From_Existing_Content_Key_With_The_Content_Key_First(Guid childKey, string[] ancestors)
    {
        // Arrange
        Guid[] expectedAncestorsOrSelf = [childKey, .. Array.ConvertAll(ancestors, Guid.Parse)];

        // Act
        var result = _navigationService.TryGetAncestorsOrSelfKeys(childKey, out IEnumerable<Guid> ancestorsOrSelfKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(ancestorsOrSelfKeys, Is.EqualTo(expectedAncestorsOrSelf));
        });
    }

    [Test]
    [TestCase(1)]
    [TestCase(4)]
    [TestCase(16)] // as many ancestors as the stack buffer used to collect the keys holds, minus the leaf itself
    [TestCase(17)] // exactly fills the buffer with ancestors; with the content itself, one over
    [TestCase(18)]
    [TestCase(40)]
    public void Can_Get_Ancestors_And_Ancestors_Or_Self_In_Bottom_Up_Order_At_Any_Depth(int depth)
    {
        // Arrange
        var navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            Mock.Of<IContentTypeService>());
        Guid[] chain = Enumerable.Range(0, depth).Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < depth; i++)
        {
            navigationService.Add(chain[i], ContentType, i == 0 ? null : chain[i - 1]);
        }

        Guid leaf = chain[^1];
        Guid[] expectedAncestors = chain[..^1].Reverse().ToArray();

        // Act
        var ancestorsResult = navigationService.TryGetAncestorsKeys(leaf, out IEnumerable<Guid> ancestorsKeys);
        var ancestorsOrSelfResult = navigationService.TryGetAncestorsOrSelfKeys(leaf, out IEnumerable<Guid> ancestorsOrSelfKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(ancestorsResult, Is.True);
            Assert.That(ancestorsOrSelfResult, Is.True);
            Assert.That(ancestorsKeys, Is.EqualTo(expectedAncestors));
            Assert.That(ancestorsOrSelfKeys, Is.EqualTo(new[] { leaf }.Concat(expectedAncestors)));
        });
    }

    [Test]
    public void Ancestors_Or_Self_Of_Type_Only_Include_Self_When_It_Is_Of_The_Type()
    {
        // Arrange
        var matchingType = Guid.NewGuid();
        var otherType = Guid.NewGuid();
        var root = new NavigationNode(Guid.NewGuid(), matchingType);
        var middle = new NavigationNode(Guid.NewGuid(), otherType);
        var leaf = new NavigationNode(Guid.NewGuid(), otherType);
        var structure = new ConcurrentDictionary<Guid, NavigationNode>();
        foreach (NavigationNode node in new[] { root, middle, leaf })
        {
            structure[node.Key] = node;
        }

        root.AddChild(structure, middle.Key);
        middle.AddChild(structure, leaf.Key);

        // Act
        ContentNavigationServiceBase<IContentType, IContentTypeService>.TryGetAncestorsKeysFromStructure(
            structure, leaf.Key, out IEnumerable<Guid> ofMatchingType, matchingType, includeSelf: true);
        ContentNavigationServiceBase<IContentType, IContentTypeService>.TryGetAncestorsKeysFromStructure(
            structure, leaf.Key, out IEnumerable<Guid> ofOtherType, otherType, includeSelf: true);
        ContentNavigationServiceBase<IContentType, IContentTypeService>.TryGetAncestorsKeysFromStructure(
            structure, leaf.Key, out IEnumerable<Guid> ofAnyType, includeSelf: true);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(ofMatchingType, Is.EqualTo(new[] { root.Key }));
            Assert.That(ofOtherType, Is.EqualTo(new[] { leaf.Key, middle.Key }));
            Assert.That(ofAnyType, Is.EqualTo(new[] { leaf.Key, middle.Key, root.Key }));
        });
    }

    [Test]
    [TestCase(20)] // more ancestors than the stack buffer holds, but fewer of them match
    [TestCase(34)] // the matching ancestors alone overflow the stack buffer by one
    public void Can_Get_Ancestors_Of_Type_In_Bottom_Up_Order_At_Any_Depth(int depth)
    {
        // Arrange
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        var navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // Alternate the content types down the chain, so the matching ancestors are interleaved with ones to skip.
        Guid[] chain = Enumerable.Range(0, depth).Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < depth; i++)
        {
            navigationService.Add(chain[i], i % 2 == 0 ? ContentType : anotherContentTypeKey, i == 0 ? null : chain[i - 1]);
        }

        Guid leaf = chain[^1];
        Guid[] expectedAncestors = chain[..^1].Where((_, i) => i % 2 == 0).Reverse().ToArray();

        // Act
        var result = navigationService.TryGetAncestorsKeysOfType(leaf, contentTypeAlias, out IEnumerable<Guid> ancestorsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(ancestorsKeys, Is.EqualTo(expectedAncestors));
        });
    }

    [Test]
    public void Cannot_Get_Ancestors_Of_Type_From_Non_Existing_Content_Type_Alias()
    {
        // Arrange
        Guid childKey = GreatGrandchild1;
        var nonExistingContentTypeAlias = string.Empty;

        // Act
        var result = _navigationService.TryGetAncestorsKeysOfType(childKey, nonExistingContentTypeAlias, out IEnumerable<Guid> ancestorsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(ancestorsKeys, Is.Empty);
        });
    }

    [Test]
    public void Cannot_Get_Ancestors_Of_Type_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // Act
        var result = _navigationService.TryGetAncestorsKeysOfType(nonExistingKey, contentTypeAlias, out IEnumerable<Guid> ancestorsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(ancestorsKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 0)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 1)] // Child 1 - Root
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 2)] // Grandchild 1 - Child 1, Root
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 2)] // Grandchild 2 - Child 1, Root
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 1)] // Child 2 - Root
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 2)] // Grandchild 3 - Child 2, Root
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 3)] // Great-grandchild 1 - Grandchild 3, Child 2, Root
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 3 - Root
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 2)] // Grandchild 4 - Child 3, Root
    public void Can_Get_Ancestors_Of_Type(Guid childKey, int ancestorsCount)
    {
        // Arrange
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Act
        var result = _navigationService.TryGetAncestorsKeysOfType(childKey, contentTypeAlias, out IEnumerable<Guid> ancestorsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(ancestorsKeys.Count(), Is.EqualTo(ancestorsCount));
        });
    }

    [Test]
    public void Can_Get_Ancestors_Of_Type_Filters_Result()
    {
        // Arrange
        Guid childKey = Guid.NewGuid();
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new items with different content type under Grandchild 1
        var greatGrandchild2 = Guid.NewGuid();
        _navigationService.Add(greatGrandchild2, anotherContentTypeKey, Grandchild1);
        _navigationService.Add(childKey, anotherContentTypeKey, greatGrandchild2);

        // Act
        _navigationService.TryGetAncestorsKeysOfType(childKey, anotherContentTypeAlias, out IEnumerable<Guid> ancestorsKeysOfType);
        var ancestorsOfTypeCount = ancestorsKeysOfType.Count();

        // Assert
        // Retrieve all ancestors without filtering to compare
        _navigationService.TryGetAncestorsKeys(childKey, out IEnumerable<Guid> allAncestorsKeys);
        var allAncestorsCount = allAncestorsKeys.Count();

        Assert.Multiple(() =>
        {
            Assert.That(allAncestorsCount, Is.GreaterThan(ancestorsOfTypeCount));
            Assert.That(allAncestorsCount, Is.EqualTo(4));
            Assert.That(ancestorsOfTypeCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void Cannot_Get_Siblings_Of_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.TryGetSiblingsKeys(nonExistingKey, out IEnumerable<Guid> siblingsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(siblingsKeys, Is.Empty);
        });
    }

    [Test]
    public void Can_Get_Siblings_Of_Existing_Content_Key_Without_Self()
    {
        // Arrange
        Guid nodeKey = Child1;

        // Act
        var result = _navigationService.TryGetSiblingsKeys(nodeKey, out IEnumerable<Guid> siblingsKeys);
        List<Guid> siblingsList = siblingsKeys.ToList();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(siblingsList, Is.Not.Empty);
            Assert.That(siblingsList, Does.Not.Contain(nodeKey));
        });
    }

    [Test]
    public void Can_Get_Siblings_Of_Existing_Content_Key_At_Content_Root()
    {
        // Arrange
        Guid anotherRoot = Guid.NewGuid();
        _navigationService.Add(anotherRoot, ContentType);

        // Act
        _navigationService.TryGetSiblingsKeys(anotherRoot, out IEnumerable<Guid> siblingsKeys);
        List<Guid> siblingsList = siblingsKeys.ToList();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(siblingsList, Is.Not.Empty);
            Assert.That(siblingsList, Has.Count.EqualTo(1));
            Assert.That(siblingsList.First(), Is.EqualTo(Root));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 0)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1 - Child 2, Child 3
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 1)] // Grandchild 1 - Grandchild 2
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 1)] // Grandchild 2 - Grandchild 1
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 2)] // Child 2 - Child 1, Child 3
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 0)] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 0)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 2)] // Child 3 - Child 1, Child 2
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 0)] // Grandchild 4
    public void Can_Get_Siblings_Of_Existing_Content_Key(Guid key, int siblingsCount)
    {
        // Act
        var result = _navigationService.TryGetSiblingsKeys(key, out IEnumerable<Guid> siblingsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(siblingsKeys.Count(), Is.EqualTo(siblingsCount));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", new string[0])] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", new[] { "60E0E5C4-084E-4144-A560-7393BEAD2E96", "B606E3FF-E070-4D46-8CB9-D31352029FDF" })] // Child 1 - Child 2, Child 3
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", new[] { "A1B1B217-B02F-4307-862C-A5E22DB729EB" })] // Grandchild 1 - Grandchild 2
    public void Can_Get_Siblings_Of_Existing_Content_Key_In_Their_Order_Of_Creation(Guid childKey, string[] siblings)
    {
        // Arrange
        Guid[] expectedSiblings = Array.ConvertAll(siblings, Guid.Parse);

        // Act
        _navigationService.TryGetSiblingsKeys(childKey, out IEnumerable<Guid> siblingsKeys);
        List<Guid> siblingsList = siblingsKeys.ToList();

        // Assert
        for (var i = 0; i < expectedSiblings.Length; i++)
        {
            Assert.That(siblingsList.ElementAt(i), Is.EqualTo(expectedSiblings[i]));
        }
    }

    [Test]
    public void Cannot_Get_Siblings_Of_Type_From_Non_Existing_Content_Type_Alias()
    {
        // Arrange
        Guid nodeKey = Child1;
        var nonExistingContentTypeAlias = string.Empty;

        // Act
        var result = _navigationService.TryGetSiblingsKeysOfType(nodeKey, nonExistingContentTypeAlias, out IEnumerable<Guid> siblingsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(siblingsKeys, Is.Empty);
        });
    }

    [Test]
    public void Cannot_Get_Siblings_Of_Type_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // Act
        var result = _navigationService.TryGetSiblingsKeysOfType(nonExistingKey, contentTypeAlias, out IEnumerable<Guid> siblingsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(siblingsKeys, Is.Empty);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 0)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1 - Child 2, Child 3
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 1)] // Grandchild 1 - Grandchild 2
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 1)] // Grandchild 2 - Grandchild 1
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 2)] // Child 2 - Child 1, Child 3
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 0)] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 0)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 2)] // Child 3 - Child 1, Child 2
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 0)] // Grandchild 4
    public void Can_Get_Siblings_Of_Type(Guid key, int siblingsCount)
    {
        // Arrange
        const string contentTypeAlias = "contentPage";

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Act
        var result = _navigationService.TryGetSiblingsKeysOfType(key, contentTypeAlias, out IEnumerable<Guid> siblingsKeys);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(siblingsKeys.Count(), Is.EqualTo(siblingsCount));
        });
    }

    [Test]
    public void Can_Get_Siblings_Of_Type_Filters_Result()
    {
        // Arrange
        Guid nodeKey = Child1;
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new children with different content type under Root
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey, Root);
        _navigationService.Add(Guid.NewGuid(), anotherContentTypeKey, Root);

        // Act
        _navigationService.TryGetSiblingsKeysOfType(nodeKey, anotherContentTypeAlias, out IEnumerable<Guid> siblingsKeysOfType);
        var siblingsOfTypeCount = siblingsKeysOfType.Count();

        // Assert
        // Retrieve all siblings without filtering to compare
        _navigationService.TryGetSiblingsKeys(nodeKey, out IEnumerable<Guid> allSiblingsKeys);
        var allSiblingsCount = allSiblingsKeys.Count();

        Assert.Multiple(() =>
        {
            Assert.That(allSiblingsCount, Is.GreaterThan(siblingsOfTypeCount));
            Assert.That(allSiblingsCount, Is.EqualTo(4));
            Assert.That(siblingsOfTypeCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void Can_Get_Siblings_Of_Type_Filters_Result_And_Maintains_Their_Order_Of_Creation()
    {
        // Arrange
        Guid nodeKey = Child1;
        const string contentTypeAlias = "contentPage";
        const string anotherContentTypeAlias = "anotherContentPage";
        Guid anotherContentTypeKey = Guid.NewGuid();

        var contentTypeMock = new Mock<IContentType>();
        contentTypeMock.SetupGet(x => x.Alias).Returns(contentTypeAlias);
        contentTypeMock.SetupGet(x => x.Key).Returns(ContentType);

        var anotherContentTypeMock = new Mock<IContentType>();
        anotherContentTypeMock.SetupGet(x => x.Alias).Returns(anotherContentTypeAlias);
        anotherContentTypeMock.SetupGet(x => x.Key).Returns(anotherContentTypeKey);

        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns(new[] { contentTypeMock.Object, anotherContentTypeMock.Object });

        _navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        // We need to re-create the test data since we use new mock
        CreateTestData();

        // Adding 2 new children with different content type under Root
        Guid child4 = Guid.NewGuid();
        Guid child5 = Guid.NewGuid();
        _navigationService.Add(child4, anotherContentTypeKey, Root);
        _navigationService.Add(child5, anotherContentTypeKey, Root);

        var expectedSiblingsOrder = new List<Guid> { child4, child5 };

        // Act
        _navigationService.TryGetSiblingsKeysOfType(nodeKey, anotherContentTypeAlias, out IEnumerable<Guid> siblingsKeysOfType);

        // Assert
        // Check that the order matches what is expected
        Assert.That(expectedSiblingsOrder.SequenceEqual(siblingsKeysOfType), Is.True);
    }

    [Test]
    public void Cannot_Get_Level_From_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.TryGetLevel(nonExistingKey, out var level);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(level, Is.Null);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", 1)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 3)] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", 3)] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 2)] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", 3)] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 4)] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 2)] // Child 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", 3)] // Grandchild 4
    public void Can_Get_Level_From_Existing_Content_Key(Guid key, int expectedLevel)
    {
        // Act
        var result = _navigationService.TryGetLevel(key, out var level);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(level, Is.Not.Null);
            Assert.That(level, Is.EqualTo(expectedLevel));
        });
    }

    [Test]
    public void Cannot_Move_Node_To_Bin_When_Non_Existing_Content_Key()
    {
        // Arrange
        var nonExistingKey = Guid.NewGuid();

        // Act
        var result = _navigationService.MoveToBin(nonExistingKey);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573")] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF")] // Child 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8")] // Grandchild 4
    public void Can_Move_Node_To_Bin(Guid keyOfNodeToRemove)
    {
        // Act
        var result = _navigationService.MoveToBin(keyOfNodeToRemove);

        // Assert
        Assert.That(result, Is.True);

        var nodeExists = _navigationService.TryGetParentKey(keyOfNodeToRemove, out Guid? parentKey);

        Assert.Multiple(() =>
        {
            Assert.That(nodeExists, Is.False);
            Assert.That(parentKey, Is.Null);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8")] // Grandchild 4
    public void Moving_Node_To_Bin_Removes_Its_Descendants_As_Well(Guid keyOfNodeToRemove)
    {
        // Arrange
        _navigationService.TryGetDescendantsKeys(keyOfNodeToRemove, out IEnumerable<Guid> initialDescendantsKeys);

        // Act
        var result = _navigationService.MoveToBin(keyOfNodeToRemove);

        // Assert
        Assert.That(result, Is.True);

        _navigationService.TryGetDescendantsKeys(keyOfNodeToRemove, out IEnumerable<Guid> descendantsKeys);

        Assert.Multiple(() =>
        {
            Assert.That(descendantsKeys.Count(), Is.EqualTo(0));

            foreach (Guid descendant in initialDescendantsKeys)
            {
                var descendantExists = _navigationService.TryGetParentKey(descendant, out _);
                Assert.That(descendantExists, Is.False);
            }
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573")] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF")] // Child 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8")] // Grandchild 4
    public void Moving_Node_To_Bin_Adds_It_To_Recycle_Bin_Root(Guid keyOfNodeToRemove)
    {
        // Act
        _navigationService.MoveToBin(keyOfNodeToRemove);

        // Assert
        var nodeExistsInBin = _navigationService.TryGetParentKeyInBin(keyOfNodeToRemove, out Guid? parentKeyInBin);

        Assert.Multiple(() =>
        {
            Assert.That(nodeExistsInBin, Is.True);
            Assert.That(parentKeyInBin, Is.Null);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    public void Moving_Node_To_Bin_Adds_It_To_Recycle_Bin_Root_As_The_Last_Item(Guid keyOfNodeToRemove)
    {
        // Arrange
        Guid nodeInRecycleBin1 = Grandchild1;
        Guid nodeInRecycleBin2 = Child3;
        _navigationService.MoveToBin(nodeInRecycleBin1);
        _navigationService.MoveToBin(nodeInRecycleBin2);

        // Act
        _navigationService.MoveToBin(keyOfNodeToRemove);

        // Assert
        _navigationService.TryGetSiblingsKeysInBin(nodeInRecycleBin1, out IEnumerable<Guid> siblingsInBin);

        Assert.That(keyOfNodeToRemove, Is.EqualTo(siblingsInBin.Last()));
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF")] // Child 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    public void Moving_Node_To_Bin_Adds_Its_Descendants_To_Recycle_Bin_As_Well(Guid keyOfNodeToRemove)
    {
        // Arrange
        _navigationService.TryGetDescendantsKeys(keyOfNodeToRemove, out IEnumerable<Guid> initialDescendantsKeys);
        List<Guid> initialDescendantsList = initialDescendantsKeys.ToList();

        // Act
        _navigationService.MoveToBin(keyOfNodeToRemove);

        // Assert
        var nodeExistsInBin = _navigationService.TryGetDescendantsKeysInBin(keyOfNodeToRemove, out IEnumerable<Guid> descendantsKeysInBin);

        Assert.Multiple(() =>
        {
            Assert.That(nodeExistsInBin, Is.True);
            Assert.That(descendantsKeysInBin, Is.EqualTo(initialDescendantsList).AsCollection);

            foreach (Guid descendant in initialDescendantsList)
            {
                _navigationService.TryGetParentKeyInBin(descendant, out Guid? parentKeyInBin);
                Assert.That(parentKeyInBin, Is.Not.Null); // The descendant kept its initial parent
            }
        });
    }

    [Test]
    public void Cannot_Add_Node_When_Parent_Does_Not_Exist()
    {
        // Arrange
        var newNodeKey = Guid.NewGuid();
        var nonExistentParentKey = Guid.NewGuid();

        // Act
        var result = _navigationService.Add(newNodeKey, ContentType, nonExistentParentKey);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void Cannot_Add_When_Node_With_The_Same_Key_Already_Exists()
    {
        // Act
        var result = _navigationService.Add(Child1, ContentType);

        // Assert
        Assert.That(result, Is.False);

        // The rejected key keeps the place it already had. No parent was passed above, so the add asked
        // for the node at root level, yet the roots set is left as it was and the node stays under Root.
        _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
        var nodeExists = _navigationService.TryGetParentKey(Child1, out Guid? existingParentKey);

        Assert.Multiple(() =>
        {
            Assert.That(rootKeys, Is.EquivalentTo(new[] { Root }));
            Assert.That(nodeExists, Is.True);
            Assert.That(existingParentKey, Is.EqualTo(Root));
        });
    }

    [Test]
    public void Can_Add_Node_To_Content_Root()
    {
        // Arrange
        var newNodeKey = Guid.NewGuid();

        // Act
        var result = _navigationService.Add(newNodeKey, ContentType); // parentKey is null

        // Assert
        Assert.That(result, Is.True);

        var nodeExists = _navigationService.TryGetParentKey(newNodeKey, out Guid? parentKey);

        Assert.Multiple(() =>
        {
            Assert.That(nodeExists, Is.True);
            Assert.That(parentKey, Is.Null);
        });
    }

    [Test]
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8")] // Grandchild 4
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    public void Can_Add_Node_To_Parent(Guid parentKey)
    {
        // Arrange
        var newNodeKey = Guid.NewGuid();
        _navigationService.TryGetChildrenKeys(parentKey, out IEnumerable<Guid> currentChildrenKeys);
        var currentChildrenCount = currentChildrenKeys.Count();

        // Act
        var result = _navigationService.Add(newNodeKey, ContentType, parentKey);

        // Assert
        Assert.That(result, Is.True);

        _navigationService.TryGetChildrenKeys(parentKey, out IEnumerable<Guid> newChildrenKeys);
        var newChildrenList = newChildrenKeys.ToList();

        Assert.Multiple(() =>
        {
            Assert.That(newChildrenList, Has.Count.EqualTo(currentChildrenCount + 1));
            Assert.That(newChildrenList.Any(childKey => childKey == newNodeKey), Is.True);
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573")] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF")] // Child 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8")] // Grandchild 4
    public void Adding_Node_To_Parent_Adds_It_As_The_Last_Child(Guid parentKey)
    {
        // Arrange
        var newNodeKey = Guid.NewGuid();

        // Act
        _navigationService.Add(newNodeKey, ContentType, parentKey);

        // Assert
        _navigationService.TryGetChildrenKeys(parentKey, out IEnumerable<Guid> childrenKeys);

        Assert.That(childrenKeys.Last(), Is.EqualTo(newNodeKey));
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    public void Cannot_Move_Node_When_Target_Parent_Does_Not_Exist(Guid nodeToMove)
    {
        // Arrange
        var nonExistentTargetParentKey = Guid.NewGuid();

        // Act
        var result = _navigationService.Move(nodeToMove, nonExistentTargetParentKey);

        // Assert
        Assert.That(result, Is.False);

        // A node that fails to move keeps the place it already had, so a root asked to move under a
        // parent that turns out not to exist is still a root afterwards.
        _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
        Assert.That(rootKeys, Is.EquivalentTo(new[] { Root }));
    }

    [Test]
    public void Cannot_Move_Node_That_Does_Not_Exist()
    {
        // Arrange
        var nonExistentNodeKey = Guid.NewGuid();
        Guid targetParentKey = Child1;

        // Act
        var result = _navigationService.Move(nonExistentNodeKey, targetParentKey);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void Cannot_Move_Node_To_Itself()
    {
        // Arrange
        Guid nodeToMove = Child1;

        // Act
        var result = _navigationService.Move(nodeToMove, nodeToMove);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void Can_Move_Node_To_Content_Root()
    {
        // Arrange
        Guid nodeToMove = Child1;

        // Act
        var result = _navigationService.Move(nodeToMove); // parentKey is null

        // Assert
        Assert.That(result, Is.True);

        // Verify the node's new parent is null (moved to content root)
        _navigationService.TryGetParentKey(nodeToMove, out Guid? newParentKey);

        Assert.That(newParentKey, Is.Null);
    }

    [Test]
    public void Can_Move_Node_To_Existing_Target_Parent()
    {
        // Arrange
        Guid nodeToMove = Grandchild4;
        Guid targetParentKey = Child1;

        // Act
        var result = _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify the node's new parent is updated
        _navigationService.TryGetParentKey(nodeToMove, out Guid? newParentKey);

        Assert.Multiple(() =>
        {
            Assert.That(newParentKey, Is.Not.Null);
            Assert.That(newParentKey, Is.EqualTo(targetParentKey));
        });
    }

    [Test]
    public void Moved_Node_Has_Updated_Parent()
    {
        // Arrange
        Guid nodeToMove = Grandchild1;
        Guid targetParentKey = Child2;
        _navigationService.TryGetParentKey(nodeToMove, out Guid? oldParentKey);

        // Act
        var result = _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify the node's new parent is updated
        _navigationService.TryGetParentKey(nodeToMove, out Guid? newParentKey);

        Assert.Multiple(() =>
        {
            Assert.That(newParentKey, Is.Not.Null);
            Assert.That(newParentKey, Is.EqualTo(targetParentKey));

            // Verify that the new parent is different from the old one
            Assert.That(targetParentKey, Is.Not.EqualTo(oldParentKey));
        });
    }

    [Test]
    public void Moved_Node_Is_Removed_From_Its_Current_Parent()
    {
        // Arrange
        Guid nodeToMove = Grandchild3;
        Guid targetParentKey = Child3;
        _navigationService.TryGetParentKey(nodeToMove, out Guid? oldParentKey);
        _navigationService.TryGetChildrenKeys(oldParentKey!.Value, out IEnumerable<Guid> oldParentChildrenKeys);
        var oldParentChildrenCount = oldParentChildrenKeys.Count();

        // Act
        var result = _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify the node is removed from its old parent's children list
        _navigationService.TryGetChildrenKeys(oldParentKey.Value, out IEnumerable<Guid> childrenKeys);
        List<Guid> childrenList = childrenKeys.ToList();

        Assert.Multiple(() =>
        {
            Assert.That(childrenList, Has.No.Member(nodeToMove));
            Assert.That(childrenList, Has.Count.EqualTo(oldParentChildrenCount - 1));
        });
    }

    [Test]
    public void Moved_Node_Is_Added_To_Its_New_Parent()
    {
        // Arrange
        Guid nodeToMove = Grandchild2;
        Guid targetParentKey = Child2;
        _navigationService.TryGetChildrenKeys(targetParentKey, out IEnumerable<Guid> targetParentChildrenKeys);
        var targetParentChildrenCount = targetParentChildrenKeys.Count();

        // Act
        var result = _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify the node is added to its new parent's children list
        _navigationService.TryGetChildrenKeys(targetParentKey, out IEnumerable<Guid> childrenKeys);
        List<Guid> childrenList = childrenKeys.ToList();

        Assert.Multiple(() =>
        {
            Assert.That(childrenList, Has.Member(nodeToMove));
            Assert.That(childrenList, Has.Count.EqualTo(targetParentChildrenCount + 1));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573")] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7")] // Great-grandchild 1
    public void Moving_Node_To_Parent_Adds_It_As_The_Last_Child(Guid targetParentKey)
    {
        // Arrange
        Guid nodeToMove = Grandchild4;

        // Act
        _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        _navigationService.TryGetChildrenKeys(targetParentKey, out IEnumerable<Guid> childrenKeys);

        Assert.That(childrenKeys.Last(), Is.EqualTo(nodeToMove));
    }

    [Test]
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 1, "60E0E5C4-084E-4144-A560-7393BEAD2E96", 0)] // Grandchild 1 to Child 2
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 1, null, 1)] // Child 3 to content root
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 2, "C6173927-0C59-4778-825D-D7B9F45D8DDE", 2)] // Child 2 to Child 1
    public void Moved_Node_Has_The_Same_Amount_Of_Descendants(Guid nodeToMove, int sortOrder, Guid? targetParentKey, int initialDescendantsCount)
    {
        // Act
        var result = _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify that the number of descendants remain the same after moving the node
        _navigationService.TryGetDescendantsKeys(nodeToMove, out IEnumerable<Guid> descendantsKeys);
        var descendantsCountAfterMove = descendantsKeys.Count();

        Assert.That(descendantsCountAfterMove, Is.EqualTo(initialDescendantsCount));
    }

    [Test]
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", 0, "A1B1B217-B02F-4307-862C-A5E22DB729EB", 0)] // Child 3 to Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", 1, "B606E3FF-E070-4D46-8CB9-D31352029FDF", 1)] // Child 2 to Child 3
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", 1, "60E0E5C4-084E-4144-A560-7393BEAD2E96", 2)] // Grandchild 1 to Child 2
    public void Number_Of_Target_Parent_Descendants_Updates_When_Moving_Node_With_Descendants(Guid nodeToMove, int sortOrder, Guid targetParentKey, int initialDescendantsCountOfTargetParent)
    {
        // Arrange
        // Get the number of descendants of the node to move
        _navigationService.TryGetDescendantsKeys(nodeToMove, out IEnumerable<Guid> descendantsKeys);
        var descendantsCountOfNodeToMove = descendantsKeys.Count();

        // Act
        var result = _navigationService.Move(nodeToMove, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        _navigationService.TryGetDescendantsKeys(targetParentKey, out IEnumerable<Guid> updatedTargetParentDescendantsKeys);
        var updatedDescendantsCountOfTargetParent = updatedTargetParentDescendantsKeys.Count();

        // Verify the number of descendants of the target parent has increased by the number of descendants of the moved node plus the node itself
        Assert.That(updatedDescendantsCountOfTargetParent, Is.EqualTo(initialDescendantsCountOfTargetParent + descendantsCountOfNodeToMove + 1));
    }

    [Test]
    public void Cannot_Restore_Node_When_Target_Parent_Does_Not_Exist()
    {
        // Arrange
        Guid nodeToRestore = Grandchild1;
        var nonExistentTargetParentKey = Guid.NewGuid();
        _navigationService.MoveToBin(nodeToRestore);

        // Act
        var result = _navigationService.RestoreFromBin(nodeToRestore, nonExistentTargetParentKey);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public void Cannot_Restore_Node_That_Does_Not_Exist()
    {
        // Arrange
        Guid notDeletedNodeKey = Grandchild4;
        Guid targetParentKey = Child3;

        // Act
        var result = _navigationService.RestoreFromBin(notDeletedNodeKey, targetParentKey);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", null)] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 1
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", "C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Grandchild 1
    [TestCase("A1B1B217-B02F-4307-862C-A5E22DB729EB", "C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Grandchild 2
    [TestCase("60E0E5C4-084E-4144-A560-7393BEAD2E96", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 2
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732", "60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Grandchild 3
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", "D63C1621-C74A-4106-8587-817DEE5FB732")] // Great-grandchild 1
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", "B606E3FF-E070-4D46-8CB9-D31352029FDF")] // Grandchild 4
    public void Can_Restore_Node_To_Existing_Target_Parent(Guid nodeToRestore, Guid? targetParentKey)
    {
        // Arrange
        _navigationService.MoveToBin(nodeToRestore);

        // Act
        var result = _navigationService.RestoreFromBin(nodeToRestore, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify the node's new parent is updated
        _navigationService.TryGetParentKey(nodeToRestore, out Guid? parentKeyAfterRestore);

        Assert.Multiple(() =>
        {
            if (targetParentKey is null)
            {
                Assert.That(parentKeyAfterRestore, Is.Null);
            }
            else
            {
                Assert.That(parentKeyAfterRestore, Is.Not.Null);
            }

            Assert.That(parentKeyAfterRestore, Is.EqualTo(targetParentKey));
        });
    }

    [Test]
    [TestCase("E856AC03-C23E-4F63-9AA9-681B42A58573", "C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Grandchild 1 to Child 1
    [TestCase("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", "60E0E5C4-084E-4144-A560-7393BEAD2E96")] // Great-grandchild 1 to Child 2
    [TestCase("B606E3FF-E070-4D46-8CB9-D31352029FDF", "E48DD82A-7059-418E-9B82-CDD5205796CF")] // Child 3 to Root
    public void Restored_Node_Is_Added_To_Its_Target_Parent(Guid nodeToRestore, Guid targetParentKey)
    {
        // Arrange
        _navigationService.MoveToBin(nodeToRestore);
        _navigationService.TryGetChildrenKeys(targetParentKey, out IEnumerable<Guid> targetParentChildrenKeys);
        var targetParentChildrenCount = targetParentChildrenKeys.Count();

        // Act
        var result = _navigationService.RestoreFromBin(nodeToRestore, targetParentKey);

        // Assert
        Assert.That(result, Is.True);

        // Verify the node is added to its target parent's children list
        _navigationService.TryGetChildrenKeys(targetParentKey, out IEnumerable<Guid> childrenKeys);
        List<Guid> childrenList = childrenKeys.ToList();

        Assert.Multiple(() =>
        {
            Assert.That(childrenList, Has.Member(nodeToRestore));
            Assert.That(childrenList, Has.Count.EqualTo(targetParentChildrenCount + 1));
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF")] // Root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE")] // Child 1
    [TestCase("D63C1621-C74A-4106-8587-817DEE5FB732")] // Grandchild 3
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8")] // Grandchild 4
    public void Restored_Node_And_Its_Descendants_Are_Removed_From_Bin(Guid nodeToRestore)
    {
        // Arrange
        _navigationService.MoveToBin(nodeToRestore);
        _navigationService.TryGetDescendantsKeysInBin(nodeToRestore, out IEnumerable<Guid> descendantsKeysInBin);

        // Act
        _navigationService.RestoreFromBin(nodeToRestore);

        // Assert
        var nodeExistsInBin = _navigationService.TryGetParentKeyInBin(nodeToRestore, out Guid? parentKeyInBinAfterRestore);

        Assert.Multiple(() =>
        {
            Assert.That(nodeExistsInBin, Is.False);
            Assert.That(parentKeyInBinAfterRestore, Is.Null);

            foreach (Guid descendant in descendantsKeysInBin)
            {
                var descendantExistsInBin = _navigationService.TryGetParentKeyInBin(descendant, out _);
                Assert.That(descendantExistsInBin, Is.False);
            }
        });
    }

    [Test]
    [TestCase("E48DD82A-7059-418E-9B82-CDD5205796CF", null, 8)] // Root to content root
    [TestCase("C6173927-0C59-4778-825D-D7B9F45D8DDE", "56E29EA9-E224-4210-A59F-7C2C5C0C5CC7", 2)] // Child 1 to Great-grandchild 1
    [TestCase("F381906C-223C-4466-80F7-B63B4EE073F8", "60E0E5C4-084E-4144-A560-7393BEAD2E96", 0)] // Grandchild 4 to Child 2
    public void Restored_Node_Has_The_Same_Amount_Of_Descendants(Guid nodeToRestore, Guid? targetParentKey, int initialDescendantsCount)
    {
        // Arrange
        _navigationService.MoveToBin(nodeToRestore);

        // Act
        _navigationService.RestoreFromBin(nodeToRestore, targetParentKey);

        // Assert
        // Verify that the number of descendants remain the same after restoring the node
        _navigationService.TryGetDescendantsKeys(nodeToRestore, out IEnumerable<Guid> restoredDescendantsKeys);
        var descendantsCountAfterRestore = restoredDescendantsKeys.Count();

        Assert.That(descendantsCountAfterRestore, Is.EqualTo(initialDescendantsCount));
    }

    [Test]
    public async Task Concurrent_Queries_By_Unmapped_Aliases_Do_Not_Corrupt_The_Alias_Map()
    {
        // Arrange
        // The alias-to-key map is seeded from GetAll(); returning nothing here sends the first
        // lookup per alias through the miss path, which resolves the type individually and writes
        // it back to the map (later lookups of the same alias read the cached entry). Concurrent
        // writes to a non-thread-safe map corrupt its internal state, after which every navigation
        // query by alias throws (or livelocks) until the process is restarted.
        const int AliasCount = 512;
        const int ThreadCount = 8;

        // Built up front so the worker threads run nothing but the lookup under test: anything else
        // running there can fail for its own reasons and read as a corrupted map.
        var contentTypes = Enumerable.Range(0, AliasCount).ToDictionary(
            i => $"alias{i}",
            _ =>
            {
                var key = Guid.NewGuid();
                return Mock.Of<IContentType>(x => x.Key == key);
            });

        var resolvedAliases = new ConcurrentDictionary<string, int>();
        var contentTypeServiceMock = new Mock<IContentTypeService>();
        contentTypeServiceMock.Setup(x => x.GetAll()).Returns([]);
        contentTypeServiceMock
            .Setup(x => x.Get(It.IsAny<string>()))
            .Returns((string alias) =>
            {
                resolvedAliases.AddOrUpdate(alias, 1, (_, count) => count + 1);
                return contentTypes[alias];
            });

        var navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            contentTypeServiceMock.Object);

        var exceptions = new ConcurrentQueue<Exception>();

        // All workers start their lookups together to maximise concurrent misses on the map, on
        // dedicated threads so releasing the gate never waits on thread pool growth.
        var startGate = new Barrier(ThreadCount);

        // Act
        Task workers = Task.WhenAll(Enumerable.Range(0, ThreadCount).Select(thread => Task.Factory.StartNew(
            () =>
            {
                startGate.SignalAndWait();
                for (var i = 0; i < AliasCount; i++)
                {
                    try
                    {
                        navigationService.TryGetRootKeysOfType($"alias{i}", out _);
                    }
                    catch (Exception exception)
                    {
                        exceptions.Enqueue(exception);
                    }
                }
            },
            TaskCreationOptions.LongRunning)));

        // A corrupted dictionary can also livelock readers in an infinite bucket cycle, so a hang
        // here is a failure mode of its own, not just slowness.
        Task completed = await Task.WhenAny(workers, Task.Delay(TimeSpan.FromSeconds(30)));

        // Assert
        // The gate is disposed only once the workers are done, never with `using`: on the livelock
        // path they are still blocked on it.
        Assert.Multiple(() =>
        {
            Assert.That(completed, Is.SameAs(workers), "Concurrent alias lookups did not finish; the alias map has likely livelocked.");
            Assert.That(exceptions, Is.Empty, $"Concurrent alias lookups threw: {exceptions.FirstOrDefault()}");
        });

        // Observe any worker fault raised outside the per-lookup try (e.g. from the start gate).
        await workers;
        startGate.Dispose();

        Assert.That(resolvedAliases, Has.Count.EqualTo(AliasCount), "Not every alias was resolved through the miss path, so the concurrent map writes under test never ran.");

        // Every alias must now be served from the map, and resolve to its own key: one root node per
        // content type makes a crossed entry visible as the wrong node rather than just a true result.
        resolvedAliases.Clear();
        for (var i = 0; i < AliasCount; i++)
        {
            var alias = $"alias{i}";
            var rootKey = Guid.NewGuid();
            navigationService.Add(rootKey, contentTypes[alias].Key);

            Assert.That(navigationService.TryGetRootKeysOfType(alias, out IEnumerable<Guid> rootKeys), Is.True);
            Assert.That(rootKeys, Is.EqualTo(new[] { rootKey }).AsCollection, $"Alias '{alias}' did not resolve to its own content type key.");
        }

        Assert.That(resolvedAliases, Is.Empty, "Aliases were resolved through the content type service again, so not every concurrent write reached the alias map.");
    }

    [Test]
    public async Task Concurrent_Root_Mutations_Do_Not_Corrupt_The_Roots_Set()
    {
        // Arrange
        // Content operations write the roots sets from live request threads: trashing a root removes it
        // from the main set and adds it to the bin's, emptying the bin removes it from the bin's, and
        // moving a node to root adds it to the main set. Run in parallel, every one of those operations
        // succeeds and every write lands, leaving the roots sets holding exactly the nodes that are
        // roots. See #23577.
        const int KeysPerThread = 256;
        const int ThreadCount = 8;

        var navigationService = new TestContentNavigationService(
            CreateScopeProvider(),
            _navigationRepository.Object,
            Mock.Of<IContentTypeService>());

        var contentTypeKey = Guid.NewGuid();

        // Two disjoint workloads, so the roots sets are the only state shared between threads and the
        // assertions speak only to them: one set of keys starts at root and is trashed then permanently
        // deleted, the other starts under a parent and is promoted to root.
        var keysToTrash = new Guid[ThreadCount][];
        var keysToPromote = new Guid[ThreadCount][];
        var untouchedRootKeys = new List<Guid>(ThreadCount * KeysPerThread);
        for (var thread = 0; thread < ThreadCount; thread++)
        {
            keysToTrash[thread] = new Guid[KeysPerThread];
            keysToPromote[thread] = new Guid[KeysPerThread];
            for (var i = 0; i < KeysPerThread; i++)
            {
                var keyToTrash = Guid.NewGuid();
                navigationService.Add(keyToTrash, contentTypeKey);
                keysToTrash[thread][i] = keyToTrash;

                // Each promoted key gets a parent of its own, so Move never mutates a NavigationNode
                // shared with another thread and the roots set stays the only contended collection.
                var parentKey = Guid.NewGuid();
                navigationService.Add(parentKey, contentTypeKey);
                untouchedRootKeys.Add(parentKey);

                var keyToPromote = Guid.NewGuid();
                navigationService.Add(keyToPromote, contentTypeKey, parentKey);
                keysToPromote[thread][i] = keyToPromote;
            }
        }

        var exceptions = new ConcurrentQueue<Exception>();
        var failedOperations = new ConcurrentQueue<string>();

        // All workers start together to maximise overlap on the roots sets, on dedicated threads so
        // releasing the gate never waits on thread pool growth.
        var startGate = new Barrier(ThreadCount);

        // Act
        Task workers = Task.WhenAll(Enumerable.Range(0, ThreadCount).Select(thread => Task.Factory.StartNew(
            () =>
            {
                startGate.SignalAndWait();
                for (var i = 0; i < KeysPerThread; i++)
                {
                    try
                    {
                        Guid keyToTrash = keysToTrash[thread][i];
                        if (navigationService.MoveToBin(keyToTrash) is false)
                        {
                            failedOperations.Enqueue($"MoveToBin('{keyToTrash}')");
                        }

                        if (navigationService.RemoveFromBin(keyToTrash) is false)
                        {
                            failedOperations.Enqueue($"RemoveFromBin('{keyToTrash}')");
                        }

                        Guid keyToPromote = keysToPromote[thread][i];
                        if (navigationService.Move(keyToPromote) is false)
                        {
                            failedOperations.Enqueue($"Move('{keyToPromote}')");
                        }
                    }
                    catch (Exception exception)
                    {
                        exceptions.Enqueue(exception);
                    }
                }
            },
            TaskCreationOptions.LongRunning)));

        // Finishing inside this window is part of what is asserted, not just a guard against slowness:
        // the writers are expected to keep making progress throughout, never to stall on each other.
        Task completed = await Task.WhenAny(workers, Task.Delay(TimeSpan.FromSeconds(30)));

        // Assert
        // The gate is disposed once the workers are done rather than with `using`, so that it stays
        // valid for as long as a worker could still be waiting on it.
        Assert.Multiple(() =>
        {
            Assert.That(completed, Is.SameAs(workers), "Concurrent root mutations did not finish; the roots set has likely livelocked.");
            Assert.That(exceptions, Is.Empty, $"Concurrent root mutations threw: {exceptions.FirstOrDefault()}");
            Assert.That(failedOperations, Is.Empty, $"Navigation operations reported failure: {failedOperations.FirstOrDefault()}");
        });

        // Surfaces any worker fault raised outside the per-iteration try (e.g. from the start gate).
        await workers;
        startGate.Dispose();

        // The roots set now holds every promoted key, alongside the parents they were promoted away
        // from, and none of the trashed keys — so each concurrent add and remove is accounted for,
        // which holds whether or not any thread threw.
        Assert.That(navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys), Is.True);

        Guid[] expectedRootKeys = [.. untouchedRootKeys, .. keysToPromote.SelectMany(keys => keys)];
        Assert.That(rootKeys, Is.EquivalentTo(expectedRootKeys), "The roots set does not hold exactly the expected roots, so a concurrent write was lost.");
    }

    [Test]
    public void Can_Add_Node_When_Missing_Parent_Chain_Exists_In_Repository()
    {
        // Arrange
        var grandparent = Guid.NewGuid();
        var parent = Guid.NewGuid();
        var newNodeKey = Guid.NewGuid();
        SetupAncestorChain(parent, Node(1000, grandparent, parentId: -1, sortOrder: 5), Node(1001, parent, parentId: 1000, sortOrder: 0));

        // Act
        var result = _navigationService.Add(newNodeKey, ContentType, parent);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(_navigationService.TryGetParentKey(newNodeKey, out Guid? parentKey), Is.True);
            Assert.That(parentKey, Is.EqualTo(parent));
            Assert.That(_navigationService.TryGetParentKey(parent, out Guid? grandparentKey), Is.True);
            Assert.That(grandparentKey, Is.EqualTo(grandparent));
            Assert.That(_navigationService.TryGetParentKey(grandparent, out Guid? rootParentKey), Is.True);
            Assert.That(rootParentKey, Is.Null);
            _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
            Assert.That(rootKeys, Is.EquivalentTo(new[] { Root, grandparent }));
            _navigationService.TryGetChildrenKeys(grandparent, out IEnumerable<Guid> grandparentChildren);
            Assert.That(grandparentChildren, Is.EqualTo(new[] { parent }).AsCollection);
            _navigationService.TryGetChildrenKeys(parent, out IEnumerable<Guid> parentChildren);
            Assert.That(parentChildren, Is.EqualTo(new[] { newNodeKey }).AsCollection);
        });
        _navigationRepository.Verify(x => x.GetContentNodeWithAncestors(parent, Constants.ObjectTypes.Document), Times.Once);
    }

    [Test]
    public void Can_Move_Node_When_Missing_Target_Parent_Chain_Exists_In_Repository()
    {
        // Arrange
        var newRoot = Guid.NewGuid();
        var target = Guid.NewGuid();
        SetupAncestorChain(target, Node(1000, newRoot, parentId: -1, sortOrder: 0), Node(1001, target, parentId: 1000, sortOrder: 0));

        // Act
        var result = _navigationService.Move(Grandchild1, target);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(_navigationService.TryGetParentKey(Grandchild1, out Guid? parentKey), Is.True);
            Assert.That(parentKey, Is.EqualTo(target));
            _navigationService.TryGetChildrenKeys(Child1, out IEnumerable<Guid> child1Children);
            Assert.That(child1Children, Is.EquivalentTo(new[] { Grandchild2 }));
            _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
            Assert.That(rootKeys, Is.EquivalentTo(new[] { Root, newRoot }));
        });
    }

    [Test]
    public void Can_Restore_Node_When_Missing_Target_Parent_Chain_Exists_In_Repository()
    {
        // Arrange
        var newRoot = Guid.NewGuid();
        var target = Guid.NewGuid();
        SetupAncestorChain(target, Node(1000, newRoot, parentId: -1, sortOrder: 0), Node(1001, target, parentId: 1000, sortOrder: 0));
        _navigationService.MoveToBin(Grandchild1);

        // Act
        var result = _navigationService.RestoreFromBin(Grandchild1, target);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(_navigationService.TryGetParentKey(Grandchild1, out Guid? parentKey), Is.True);
            Assert.That(parentKey, Is.EqualTo(target));
            Assert.That(_navigationService.TryGetParentKeyInBin(Grandchild1, out _), Is.False);
        });
    }

    [Test]
    public void Restoring_Under_A_Target_That_Is_Itself_In_The_Bin_Restores_Both()
    {
        // Arrange: Child 2 and its descendants are in this structure's bin, while another server has already restored Child 2 under Root.
        _navigationService.MoveToBin(Child2);
        SetupAncestorChain(Child2, Node(1000, Root, parentId: -1, sortOrder: 0), Node(1001, Child2, parentId: 1000, sortOrder: 1));

        // Act
        var result = _navigationService.RestoreFromBin(Grandchild3, Child2);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(_navigationService.TryGetParentKey(Child2, out Guid? child2Parent), Is.True);
            Assert.That(child2Parent, Is.EqualTo(Root));
            Assert.That(_navigationService.TryGetParentKey(Grandchild3, out Guid? grandchild3Parent), Is.True);
            Assert.That(grandchild3Parent, Is.EqualTo(Child2));
            Assert.That(_navigationService.TryGetParentKey(GreatGrandchild1, out Guid? greatGrandchild1Parent), Is.True);
            Assert.That(greatGrandchild1Parent, Is.EqualTo(Grandchild3));
            Assert.That(_navigationService.TryGetParentKeyInBin(Child2, out _), Is.False);
            Assert.That(_navigationService.TryGetParentKeyInBin(Grandchild3, out _), Is.False);
            Assert.That(_navigationService.TryGetParentKeyInBin(GreatGrandchild1, out _), Is.False);
        });
    }

    [Test]
    public void Cannot_Add_Node_When_Missing_Parent_Chain_Is_Trashed()
    {
        // Arrange
        var parent = Guid.NewGuid();
        var newNodeKey = Guid.NewGuid();
        SetupAncestorChain(parent, Node(1000, parent, parentId: Constants.System.RecycleBinContent, sortOrder: 0, trashed: true));

        // Act
        var result = _navigationService.Add(newNodeKey, ContentType, parent);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(_navigationService.TryGetParentKey(parent, out _), Is.False);
            Assert.That(_navigationService.TryGetParentKey(newNodeKey, out _), Is.False);
        });
    }

    [Test]
    public void Materialised_Parent_From_The_Bin_Keeps_Its_Persisted_Sort_Order()
    {
        // Arrange: Child 3 is in this structure's bin; another server restored it under Root as the first child.
        _navigationService.MoveToBin(Child3);
        SetupAncestorChain(Child3, Node(1000, Root, parentId: -1, sortOrder: 0), Node(1001, Child3, parentId: 1000, sortOrder: -1));
        var newNodeKey = Guid.NewGuid();

        // Act
        var result = _navigationService.Add(newNodeKey, ContentType, Child3);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            _navigationService.TryGetChildrenKeys(Root, out IEnumerable<Guid> rootChildren);
            Assert.That(rootChildren, Is.EqualTo(new[] { Child3, Child1, Child2 }).AsCollection);
        });
    }

    [Test]
    public void Concurrent_Adds_Under_The_Same_Missing_Parent_Link_Every_Child()
    {
        // Arrange
        var parent = Guid.NewGuid();
        SetupAncestorChain(parent, Node(1000, parent, parentId: -1, sortOrder: 0));
        Guid[] children = Enumerable.Range(0, 16).Select(_ => Guid.NewGuid()).ToArray();
        var results = new ConcurrentBag<bool>();

        // Act
        Parallel.ForEach(children, child => results.Add(_navigationService.Add(child, ContentType, parent)));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(results, Is.All.True);
            _navigationService.TryGetChildrenKeys(parent, out IEnumerable<Guid> parentChildren);
            Assert.That(parentChildren, Is.EquivalentTo(children));
            foreach (Guid child in children)
            {
                Assert.That(_navigationService.TryGetParentKey(child, out Guid? parentKey), Is.True);
                Assert.That(parentKey, Is.EqualTo(parent));
            }

            _navigationService.TryGetRootKeys(out IEnumerable<Guid> rootKeys);
            Assert.That(rootKeys.Count(x => x == parent), Is.EqualTo(1));
        });
    }

    [Test]
    public void Repository_Is_Not_Queried_When_The_Parent_Exists()
    {
        // Act
        _navigationService.Add(Guid.NewGuid(), ContentType, Child1);

        // Assert
        _navigationRepository.Verify(x => x.GetContentNodeWithAncestors(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    private void SetupAncestorChain(Guid key, params INavigationModel[] chain)
        => _navigationRepository
            .Setup(x => x.GetContentNodeWithAncestors(key, Constants.ObjectTypes.Document))
            .Returns(chain);

    private INavigationModel Node(int id, Guid key, int parentId, int sortOrder, bool trashed = false)
        => new TestNavigationModel
        {
            Id = id,
            Key = key,
            ContentTypeKey = ContentType,
            ParentId = parentId,
            SortOrder = sortOrder,
            Trashed = trashed,
        };

    private static ICoreScopeProvider CreateScopeProvider()
    {
        var scopeProvider = new Mock<ICoreScopeProvider>();
        scopeProvider
            .Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher>(),
                It.IsAny<IScopedNotificationPublisher>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(Mock.Of<ICoreScope>());
        return scopeProvider.Object;
    }

    private sealed class TestNavigationModel : INavigationModel
    {
        public int Id { get; set; }

        public Guid Key { get; set; }

        public Guid ContentTypeKey { get; set; }

        public int ParentId { get; set; }

        public int SortOrder { get; set; }

        public bool Trashed { get; set; }
    }

    private void CreateTestData()
    {
        ContentType = new Guid("217C492D-0067-478C-BEA8-D0CE2DECBEB9");

        Root = new Guid("E48DD82A-7059-418E-9B82-CDD5205796CF");
        _navigationService.Add(Root, ContentType);

        Child1 = new Guid("C6173927-0C59-4778-825D-D7B9F45D8DDE");
        _navigationService.Add(Child1, ContentType, Root);

        Grandchild1 = new Guid("E856AC03-C23E-4F63-9AA9-681B42A58573");
        _navigationService.Add(Grandchild1, ContentType, Child1);

        Grandchild2 = new Guid("A1B1B217-B02F-4307-862C-A5E22DB729EB");
        _navigationService.Add(Grandchild2, ContentType, Child1);

        Child2 = new Guid("60E0E5C4-084E-4144-A560-7393BEAD2E96");
        _navigationService.Add(Child2, ContentType, Root);

        Grandchild3 = new Guid("D63C1621-C74A-4106-8587-817DEE5FB732");
        _navigationService.Add(Grandchild3, ContentType, Child2);

        GreatGrandchild1 = new Guid("56E29EA9-E224-4210-A59F-7C2C5C0C5CC7");
        _navigationService.Add(GreatGrandchild1, ContentType, Grandchild3);

        Child3 = new Guid("B606E3FF-E070-4D46-8CB9-D31352029FDF");
        _navigationService.Add(Child3, ContentType, Root);

        Grandchild4 = new Guid("F381906C-223C-4466-80F7-B63B4EE073F8");
        _navigationService.Add(Grandchild4, ContentType, Child3);
    }
}

internal class TestContentNavigationService : ContentNavigationServiceBase<IContentType, IContentTypeService>
{
    public TestContentNavigationService(
        ICoreScopeProvider coreScopeProvider,
        INavigationRepository navigationRepository,
        IContentTypeService contentTypeService)
        : base(coreScopeProvider, navigationRepository, contentTypeService)
    {
    }

    // Not needed for testing here
    public override Task RebuildAsync() => Task.CompletedTask;

    // Not needed for testing here
    public override Task RebuildBinAsync() => Task.CompletedTask;

    protected override int TreeLockId => Constants.Locks.ContentTree;

    protected override Guid ObjectTypeKey => Constants.ObjectTypes.Document;
}
