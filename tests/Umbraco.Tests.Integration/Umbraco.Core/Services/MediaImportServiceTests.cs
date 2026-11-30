using System.Text;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MediaImportServiceTests : UmbracoIntegrationTest
{
    private IMediaImportService MediaImportService => GetRequiredService<IMediaImportService>();

    private IMediaService MediaService => GetRequiredService<IMediaService>();

    [Test]
    public async Task ImportAsync_SavesTheFileAsAMediaItem()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("imported"));

        IMedia imported = await MediaImportService.ImportAsync("imported.txt", stream, null, null, Constants.Security.SuperUserKey);

        Assert.That(imported.HasIdentity, Is.True);
        Assert.That(await MediaService.GetByIdAsync(imported.Key, CancellationToken.None), Is.Not.Null);
    }

    [Test]
    public async Task ImportAsync_Throws_WhenTheItemCannotBeSaved()
    {
        // the media name is the file name without its extension and with underscores turned into spaces, so this
        // file name yields a blank name, which the save rejects
        const string fileName = "___.txt";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("imported"));

        Assert.ThrowsAsync<InvalidOperationException>(() => MediaImportService.ImportAsync(fileName, stream, null, null, Constants.Security.SuperUserKey));
        Assert.That(await MediaService.CountAsync(null, CancellationToken.None), Is.EqualTo(0));
    }
}
