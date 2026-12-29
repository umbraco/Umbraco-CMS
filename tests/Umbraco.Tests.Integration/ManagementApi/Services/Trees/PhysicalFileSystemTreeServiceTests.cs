using System.IO;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Services.FileSystem;
using Umbraco.Cms.Api.Management.ViewModels.Tree;
using Umbraco.Cms.Core.IO;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Services.Trees;

public class PhysicalFileSystemTreeServiceTests : FileSystemTreeServiceTestsBase
{
    protected override string FileExtension { get; set; } = string.Empty;

    protected override string FileSystemPath => "/";

    protected override void CreateFiles()
    {
        var paths = new[]
        {
            Path.Join("App_Plugins", "test-extension", "test.js"),
            Path.Join("wwwroot", "css", "test.css"),
            Path.Join("wwwroot", "css", "test2.css"),
            Path.Join("wwwroot", "css", "test3.css"),
            Path.Join("wwwroot", "css", "test4.css"),
            Path.Join("Program.cs"),
        };
        foreach (var path in paths)
        {
            var stream = CreateStream();
            TestFileSystem.AddFile(path, stream);
        }
    }

    [Test]
    public void Can_Get_Siblings()
    {
        var service = CreateService();

        FileSystemTreeItemPresentationModel[] treeModels = service.GetSiblingsViewModels("wwwroot/css/test2.css", 1, 1, out long before, out var after);

        Assert.That(treeModels.Length, Is.EqualTo(3));
        Assert.That("test.css", Is.EqualTo(treeModels[0].Name));
        Assert.That("test2.css", Is.EqualTo(treeModels[1].Name));
        Assert.That("test3.css", Is.EqualTo(treeModels[2].Name));
        Assert.That(0, Is.EqualTo(before));
        Assert.That(1, Is.EqualTo(after));
    }

    [Test]
    public void Can_Get_Ancestors()
    {
        var service = CreateService();

        FileSystemTreeItemPresentationModel[] treeModels = service.GetAncestorModels(ToSystemPath("wwwroot", "css", "test.css"), true);

        Assert.That(treeModels.Length, Is.EqualTo(4));
        Assert.That(treeModels[0].Path, Is.EqualTo("/"));
        Assert.That(treeModels[1].Path, Is.EqualTo("/wwwroot"));
        Assert.That(treeModels[2].Path, Is.EqualTo("/wwwroot/css"));
        Assert.That(treeModels[3].Path, Is.EqualTo("/wwwroot/css/test.css"));
        Assert.That(treeModels[3].Name, Is.EqualTo("test.css"));
    }

    [Test]
    public void Can_Get_Root_PathViewModels()
    {
        var service = CreateService();

        FileSystemTreeItemPresentationModel[] treeModels = service.GetPathViewModels(string.Empty, 0, int.MaxValue, out var totalItems);

        Assert.That(treeModels, Is.Not.Empty);
        Assert.That(2, Is.EqualTo(totalItems));
        Assert.That(totalItems, Is.EqualTo(treeModels.Length));
        Assert.That("App_Plugins", Is.EqualTo(treeModels[0].Name));
        Assert.That("wwwroot", Is.EqualTo(treeModels[1].Name));
    }

    [Test]
    public void Can_Get_Child_PathViewModels()
    {
        var service = CreateService();

        FileSystemTreeItemPresentationModel[] treeModels = service.GetPathViewModels("App_Plugins/test-extension", 0, int.MaxValue, out var totalItems);

        Assert.That(treeModels, Is.Not.Empty);
        Assert.That(1, Is.EqualTo(totalItems));
        Assert.That(totalItems, Is.EqualTo(treeModels.Length));
        Assert.That("test.js", Is.EqualTo(treeModels[0].Name));
    }

    private PhysicalFileSystemTreeService CreateService()
    {
        var physicalFileSystem = new PhysicalFileSystem(IOHelper, HostingEnvironment, LoggerFactory.CreateLogger<PhysicalFileSystem>(), HostingEnvironment.MapPathWebRoot(FileSystemPath), HostingEnvironment.ToAbsolute(FileSystemPath));
        return new PhysicalFileSystemTreeService(physicalFileSystem);
    }

    private static string ToSystemPath(params string[] segments) => $"{Path.DirectorySeparatorChar}{Path.Join(segments)}";
}
