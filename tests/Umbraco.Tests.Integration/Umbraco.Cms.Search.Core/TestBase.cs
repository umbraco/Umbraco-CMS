using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.HostedServices;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Configuration;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.ServerEvents;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Search.Core.DependencyInjection;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Testing.Search;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

public abstract class TestBase : UmbracoIntegrationTest
{
    // these tests all run against the test indexer, which does not care about the origin
    // of content changes, so the origin value does not matter unless explicitly stated
    // by the test case itself.
    internal const string DefaultOrigin = "does-not-matter";

    internal static class IndexAliases
    {
        public const string PublishedContent = global::Umbraco.Cms.Core.Constants.Search.IndexAliases.PublishedContent;
        public const string DraftContent = global::Umbraco.Cms.Core.Constants.Search.IndexAliases.DraftContent;
        public const string Media = global::Umbraco.Cms.Core.Constants.Search.IndexAliases.DraftMedia;
        public const string Member = global::Umbraco.Cms.Core.Constants.Search.IndexAliases.DraftMembers;
        public const string Elements = global::Umbraco.Cms.Core.Constants.Search.IndexAliases.DraftElements;
    }

    protected TestIndexerAndSearcher IndexerAndSearcher { get; } = new();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);

        builder.AddSearchCore();

        builder.Services.AddUnique<IBackgroundTaskQueue, ImmediateBackgroundTaskQueue>();
        builder.Services.AddUnique<IServerMessenger, LocalServerMessenger>();
        builder.Services.AddUnique<IServerEventRouter, NoOpServerEventRouter>();
        builder.Services.AddUnique<IIndexDocumentRepository, NoopIndexDocumentRepository>();

        builder.Services.AddTransient<IIndexer>(_ => IndexerAndSearcher);
        builder.Services.AddTransient<ISearcher>(_ => IndexerAndSearcher);

        builder.Services.Configure<IndexOptions>(options =>
        {
            options.RegisterContentIndex<IIndexer, ISearcher, IPublishedContentChangeStrategy>(IndexAliases.PublishedContent, UmbracoObjectTypes.Document);
            options.RegisterContentIndex<IIndexer, ISearcher, IDraftContentChangeStrategy>(IndexAliases.DraftContent, UmbracoObjectTypes.Document);
            options.RegisterContentIndex<IIndexer, ISearcher, IDraftContentChangeStrategy>(IndexAliases.Media, UmbracoObjectTypes.Media);
            options.RegisterContentIndex<IIndexer, ISearcher, IDraftContentChangeStrategy>(IndexAliases.Member, UmbracoObjectTypes.Member);
            options.RegisterContentIndex<IIndexer, ISearcher, IDraftContentChangeStrategy>(IndexAliases.Elements, UmbracoObjectTypes.Element);
        });

        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<MediaTreeChangeNotification, MediaTreeChangeDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<MemberSavedNotification, MemberSavedDistributedCacheNotificationHandler>();
        builder.AddNotificationHandler<MemberDeletedNotification, MemberDeletedDistributedCacheNotificationHandler>();
    }

    // these tests are not concerned with DB cached index data, so this is a no-op implementation
    // of the document repository.
    private class NoopIndexDocumentRepository : IIndexDocumentRepository
    {
        public Task AddAsync(IndexDocument indexDocument, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IndexDocument?> GetAsync(Guid id, bool published, CancellationToken cancellationToken) => Task.FromResult<IndexDocument?>(null);

        public Task DeleteAsync(Guid[] ids, bool published, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task DeleteAllAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<PagedModel<IndexDocument>> GetPagedAsync(long currentPage, int pageSize, CancellationToken cancellationToken)
            => Task.FromResult(new PagedModel<IndexDocument>());
    }
}
