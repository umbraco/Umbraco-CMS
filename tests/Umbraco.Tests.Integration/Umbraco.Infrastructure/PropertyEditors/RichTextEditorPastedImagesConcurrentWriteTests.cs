using HtmlAgilityPack;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Models.TemporaryFile;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

/// <summary>
/// Verifies that pasted images are persisted when another connection commits a write while they are imported.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, Logger = UmbracoTestOptions.Logger.Mock)]
internal sealed class RichTextEditorPastedImagesConcurrentWriteTests : UmbracoIntegrationTest
{
    private static readonly Guid GifFileKey = Guid.Parse("E625C7FA-6CA7-4A01-92CD-FB5C6F89973D");

    private static readonly ConcurrentWriter _concurrentWriter = new();

    private IKeyValueService KeyValueService => GetRequiredService<IKeyValueService>();

    [SetUp]
    public void SkipUnlessSqlite()
    {
        if (BaseTestDatabase.IsSqlite() is false)
        {
            Assert.Ignore("The conflict under test is specific to SQLite's WAL snapshot isolation.");
        }
    }

    [TearDown]
    public void ResetConcurrentWriter() => _concurrentWriter.Reset();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton(_concurrentWriter);
        builder.Services.AddUnique<IUmbracoDatabaseFactory>(services =>
            new SqliteWalFileDatabaseFactory(services.GetRequiredService<TestUmbracoDatabaseFactoryProvider>().Create()));
        builder.AddNotificationHandler<MediaSavingNotification, WriteOnMediaSavingNotificationHandler>();
    }

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        var temporaryFileServiceMock = new Mock<ITemporaryFileService>();
        temporaryFileServiceMock
            .Setup(t => t.GetAsync(GifFileKey))
            .Returns(Task.FromResult(new TemporaryFileModel
            {
                AvailableUntil = DateTime.UtcNow.AddDays(1),
                FileName = "the-pixel.gif",
                Key = GifFileKey,
                OpenReadStream = () => new MemoryStream(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")),
            }));
        services.AddUnique<ITemporaryFileService>(temporaryFileServiceMock.Object);

        var publishedMediaTypeMock = new Mock<IPublishedContentType>();
        publishedMediaTypeMock.SetupGet(c => c.ItemType).Returns(PublishedItemType.Media);
        var publishedMediaMock = new Mock<IPublishedContent>();
        publishedMediaMock.SetupGet(m => m.ContentType).Returns(publishedMediaTypeMock.Object);
        var publishedMediaCacheMock = new Mock<IPublishedMediaCache>();
        publishedMediaCacheMock.Setup(mc => mc.GetById(It.IsAny<Guid>())).Returns(publishedMediaMock.Object);
        var umbracoContextMock = new Mock<IUmbracoContext>();
        umbracoContextMock.SetupGet(c => c.Media).Returns(publishedMediaCacheMock.Object);
        IUmbracoContext umbracoContext = umbracoContextMock.Object;
        var umbracoContextAccessor = new Mock<IUmbracoContextAccessor>();
        umbracoContextAccessor.Setup(ca => ca.TryGetUmbracoContext(out umbracoContext)).Returns(true);
        services.AddUnique<IUmbracoContextAccessor>(umbracoContextAccessor.Object);

        var publishedUrlProviderMock = new Mock<IPublishedUrlProvider>();
        publishedUrlProviderMock
            .Setup(pu => pu.GetMediaUrl(It.IsAny<IPublishedContent>(), It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<Uri?>()))
            .Returns("the-media-url");
        services.AddUnique<IPublishedUrlProvider>(publishedUrlProviderMock.Object);
    }

    [Test]
    public async Task Pasted_Image_Is_Persisted_When_Another_Connection_Commits_A_Write_During_The_Import()
    {
        _concurrentWriter.Arm(KeyValueService);
        var html = $"<p><img data-tmpimg=\"{GifFileKey:D}\"></p>";
        var subject = Services.GetRequiredService<RichTextEditorPastedImages>();

        var result = await subject.FindAndPersistPastedTempImagesAsync(html, Guid.Empty, Constants.Security.SuperUserKey, culture: null);

        Assert.IsNotNull(_concurrentWriter.Write, "The concurrent write was not triggered, so the test proves nothing.");
        await _concurrentWriter.Write!;
        Assert.AreEqual(_concurrentWriter.WrittenValue, KeyValueService.GetValue(ConcurrentWriter.Key));

        var htmlDoc = new HtmlDocument();
        htmlDoc.LoadHtml(result);
        var udi = (GuidUdi)UdiParser.Parse(htmlDoc.DocumentNode.SelectSingleNode("//img").Attributes["data-udi"].Value);
        Assert.IsNotNull(Services.GetRequiredService<IMediaService>().GetById(udi.Guid));
    }

    /// <summary>
    /// Commits a write on another connection, simulating a background writer such as the search indexer.
    /// </summary>
    internal sealed class ConcurrentWriter
    {
        public const string Key = "RichTextEditorPastedImagesConcurrentWriteTests";

        // Long enough for an unblocked write to commit; short enough that a write blocked behind the import's write
        // lock gives up waiting well within the lock timeout, letting the import finish and release the lock.
        private static readonly TimeSpan _waitForCommit = TimeSpan.FromMilliseconds(500);

        private IKeyValueService? _keyValueService;

        public Task? Write { get; private set; }

        public string? WrittenValue { get; private set; }

        public void Arm(IKeyValueService keyValueService) => _keyValueService = keyValueService;

        public void Reset()
        {
            _keyValueService = null;
            Write = null;
            WrittenValue = null;
        }

        public void CommitFromAnotherConnection()
        {
            if (_keyValueService is not { } keyValueService)
            {
                return;
            }

            _keyValueService = null;
            var value = Guid.NewGuid().ToString();
            WrittenValue = value;

            // Don't flow the ambient scope: the write must run in its own scope, on its own connection.
            using (ExecutionContext.SuppressFlow())
            {
                Write = Task.Run(() => keyValueService.SetValue(Key, value));
            }

            Write.Wait(_waitForCommit);
        }
    }

    /// <summary>
    /// Commits the concurrent write when the imported media is about to be saved, after the import has read from the
    /// database and before the media is written.
    /// </summary>
    private sealed class WriteOnMediaSavingNotificationHandler : INotificationHandler<MediaSavingNotification>
    {
        private readonly ConcurrentWriter _concurrentWriter;

        public WriteOnMediaSavingNotificationHandler(ConcurrentWriter concurrentWriter) => _concurrentWriter = concurrentWriter;

        public void Handle(MediaSavingNotification notification) => _concurrentWriter.CommitFromAnotherConnection();
    }
}
