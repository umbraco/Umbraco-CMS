using Microsoft.Extensions.Logging;
using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Faceting;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

[UmbracoTest(Database = UmbracoTestOptions.Database.None)]
internal abstract class ResolverTestsBase<TResolver> : UmbracoIntegrationTest
{
    protected static void VerifyLogging(Mock<ILogger<TResolver>> loggerMock, LogLevel logLevel, string startOfMessage)
        => loggerMock.Verify(logger =>
            logger.Log(
                logLevel,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((value, _) => value.ToString()!.StartsWith(startOfMessage)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()));

    protected class TestContentChangeStrategy : IContentChangeStrategy
    {
        public Task HandleAsync(IEnumerable<ContentIndexInfo> indexInfos, IEnumerable<ContentChange> changes, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task RebuildAsync(ContentIndexInfo indexInfo, CancellationToken cancellationToken)
            => throw new NotImplementedException();
    }

    protected abstract class IndexerBase : IIndexer
    {
        public Task AddOrUpdateAsync(string indexAlias, Guid id, UmbracoObjectTypes objectType, IEnumerable<Variation> variations, IEnumerable<IndexField> fields, ContentProtection? protection, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task DeleteAsync(string indexAlias, IEnumerable<Guid> ids, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task ResetAsync(string indexAlias, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<IndexMetadata> GetMetadataAsync(string indexAlias, CancellationToken cancellationToken)
            => Task.FromResult(new IndexMetadata(0, HealthStatus.Healthy, "Test"));
    }

    protected abstract class SearcherBase : ISearcher
    {
        public Task<SearchResult> SearchAsync(
            string indexAlias,
            string? query = null,
            IEnumerable<Filter>? filters = null,
            IEnumerable<Facet>? facets = null,
            IEnumerable<Sorter>? sorters = null,
            string? culture = null,
            string? segment = null,
            AccessContext? accessContext = null,
            int skip = 0,
            int take = 10,
            int maxSuggestions = 0,
            CancellationToken cancellationToken = default)
            => throw new NotImplementedException();
    }
}
