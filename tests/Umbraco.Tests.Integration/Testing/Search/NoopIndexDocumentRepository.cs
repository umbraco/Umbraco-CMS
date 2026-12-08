using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;

namespace Umbraco.Cms.Tests.Integration.Testing.Search;

// These tests are not concerned with DB-cached index data, so this is a no-op implementation
// of the document repository.
internal class NoopIndexDocumentRepository : IIndexDocumentRepository
{
    public Task AddAsync(IndexDocument indexDocument, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IndexDocument?> GetAsync(Guid id, bool published, CancellationToken cancellationToken) => Task.FromResult<IndexDocument?>(null);

    public Task DeleteAsync(Guid[] ids, bool published, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteAllAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<PagedModel<IndexDocument>> GetPagedAsync(long currentPage, int pageSize, CancellationToken cancellationToken)
        => Task.FromResult(new PagedModel<IndexDocument>());
}
