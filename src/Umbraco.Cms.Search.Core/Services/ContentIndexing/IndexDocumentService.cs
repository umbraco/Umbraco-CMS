using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Extensions;

namespace Umbraco.Cms.Search.Core.Services.ContentIndexing;

/// <summary>
/// Default implementation of <see cref="IIndexDocumentService"/>, backed by <see cref="IIndexDocumentRepository"/>.
/// </summary>
public class IndexDocumentService : IIndexDocumentService
{
    private readonly ICoreScopeProvider _scopeProvider;
    private readonly IIndexDocumentRepository _indexDocumentRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="IndexDocumentService"/> class.
    /// </summary>
    /// <param name="scopeProvider">The scope provider used to wrap repository operations in a scope.</param>
    /// <param name="indexDocumentRepository">The repository used to persist and query index document snapshots.</param>
    public IndexDocumentService(ICoreScopeProvider scopeProvider, IIndexDocumentRepository indexDocumentRepository)
    {
        _scopeProvider = scopeProvider;
        _indexDocumentRepository = indexDocumentRepository;
    }

    /// <inheritdoc />
    public async Task AddAsync(IndexDocument indexDocument, CancellationToken cancellationToken)
    {
        await using ICoreScope scope = _scopeProvider.CreateCoreScope();
        await _indexDocumentRepository.AddAsync(indexDocument, cancellationToken);
        scope.Complete();
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid[] ids, bool published, CancellationToken cancellationToken)
    {
        await using ICoreScope scope = _scopeProvider.CreateCoreScope();
        await _indexDocumentRepository.DeleteAsync(ids, published, cancellationToken);
        scope.Complete();
    }

    /// <inheritdoc />
    public async Task<IndexDocument?> GetAsync(Guid id, bool published, CancellationToken cancellationToken)
    {
        await using ICoreScope scope = _scopeProvider.CreateCoreScope();
        IndexDocument? document = await _indexDocumentRepository.GetAsync(id, published, cancellationToken);
        scope.Complete();

        return document;
    }

    /// <inheritdoc />
    public async Task DeleteAllAsync(CancellationToken cancellationToken)
    {
        await using ICoreScope scope = _scopeProvider.CreateCoreScope();
        await _indexDocumentRepository.DeleteAllAsync(cancellationToken);
        scope.Complete();
    }

    /// <inheritdoc />
    public async Task DeleteCulturesAsync(IReadOnlyCollection<string> isoCodes, CancellationToken cancellationToken)
    {
        long total;
        long currentPage = 1;
        const int pageSize = 1000;

        await using ICoreScope scope = _scopeProvider.CreateCoreScope();

        var changes = new List<(Guid Key, bool Published, IndexDocument? Updated)>();
        do
        {
            PagedModel<IndexDocument> page = await _indexDocumentRepository.GetPagedAsync(currentPage, pageSize, cancellationToken);
            total = page.Total;

            foreach (IndexDocument document in page.Items)
            {
                IndexField[] fieldsToRemove = document.Fields
                    .Where(field => field.Culture is not null && isoCodes.InvariantContains(field.Culture))
                    .ToArray();

                if (fieldsToRemove.Any() is false)
                {
                    continue;
                }

                // Queue changes - we can't perform the updates here, it will interfere with the pagination.
                changes.Add(new(
                    document.Key,
                    document.Published,
                    fieldsToRemove.Length == document.Fields.Length
                        ? null
                        : new IndexDocument
                        {
                            Key = document.Key,
                            Published = document.Published,
                            Fields = document.Fields.Except(fieldsToRemove).ToArray(),
                        }));
            }
        }
        while (currentPage++ * pageSize <= total);

        // bulk delete keys based on publish status
        await DeleteDocumentsAsync(true);
        await DeleteDocumentsAsync(false);

        // insert all updates
        foreach (IndexDocument update in changes.Select(change => change.Updated).WhereNotNull())
        {
            await _indexDocumentRepository.AddAsync(update, cancellationToken);
        }

        async Task DeleteDocumentsAsync(bool published)
        {
            Guid[] keys = changes
                .Where(change => change.Published == published)
                .Select(change => change.Key)
                .ToArray();
            if (keys.Length > 0)
            {
                await _indexDocumentRepository.DeleteAsync(keys, published, cancellationToken);
            }
        }

        scope.Complete();
    }
}
