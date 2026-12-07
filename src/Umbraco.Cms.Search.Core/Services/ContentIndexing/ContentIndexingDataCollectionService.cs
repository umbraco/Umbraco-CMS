using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;

namespace Umbraco.Cms.Search.Core.Services.ContentIndexing;

/// <summary>
/// Default implementation of <see cref="IContentIndexingDataCollectionService"/>.
/// </summary>
internal sealed class ContentIndexingDataCollectionService : IContentIndexingDataCollectionService
{
    private readonly ISet<IContentIndexer> _contentIndexers;
    private readonly ILogger<ContentIndexingDataCollectionService> _logger;
    private readonly IIndexDocumentService _indexDocumentService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentIndexingDataCollectionService"/> class.
    /// </summary>
    /// <param name="contentIndexers">The registered content indexers, each contributing a slice of the resulting index fields.</param>
    /// <param name="logger">The logger used to record duplicate field values across indexers.</param>
    /// <param name="indexDocumentService">The service used to look up and persist index document snapshots for change detection.</param>
    public ContentIndexingDataCollectionService(IEnumerable<IContentIndexer> contentIndexers, ILogger<ContentIndexingDataCollectionService> logger, IIndexDocumentService indexDocumentService)
    {
        _contentIndexers = contentIndexers.ToHashSet();
        _logger = logger;
        _indexDocumentService = indexDocumentService;
    }

    /// <inheritdoc />
    [Obsolete("Please use the overload taking fromCache. Scheduled for removal in Umbraco 21.")]
    public Task<IEnumerable<IndexField>?> CollectAsync(IContentBase content, bool published, CancellationToken cancellationToken)
        => CollectAsync(content, published, fromCache: true, cancellationToken);

    /// <inheritdoc />
    public async Task<IEnumerable<IndexField>?> CollectAsync(IContentBase content, bool published, bool fromCache, CancellationToken cancellationToken)
    {
        if (fromCache)
        {
            IndexDocument? document = await _indexDocumentService.GetAsync(content.Key, published);
            if (document is not null)
            {
                return document.Fields;
            }
        }

        ISystemFieldsContentIndexer[] systemFieldsIndexers = _contentIndexers.OfType<ISystemFieldsContentIndexer>().ToArray();
        if (systemFieldsIndexers.Length != 1)
        {
            throw new InvalidOperationException("One and only one system fields content indexer must be present.");
        }

        var cultures = published ? content.PublishedCultures() : content.AvailableCultures();
        if (cultures.Length is 0)
        {
            return null;
        }

        ISystemFieldsContentIndexer systemFieldsIndexer = systemFieldsIndexers.First();
        IEnumerable<IndexField> systemFields = await systemFieldsIndexer.GetIndexFieldsAsync(content, cultures, published, cancellationToken);

        string Identifier(IndexField field) => $"{field.FieldName}|{field.Culture}|{field.Segment}";
        var fieldsByIdentifier = systemFields.ToDictionary(Identifier);

        foreach (IContentIndexer contentIndexer in _contentIndexers.Except(systemFieldsIndexers))
        {
            IEnumerable<IndexField> fields = await contentIndexer.GetIndexFieldsAsync(content, cultures, published, cancellationToken);
            foreach (IndexField field in fields)
            {
                var identifier = Identifier(field);
                if (fieldsByIdentifier.TryGetValue(identifier, out IndexField? existingField))
                {
                    // If multiple content indexers yield the same field, merge the values.
                    _logger.LogDebug(
                        "Index field with alias {alias} (culture {culture}, segment {segment}) was contributed by more than one indexer - merging values from {indexer} while indexing content item {contentKey}",
                        field.FieldName,
                        field.Culture ?? "[null]",
                        field.Segment ?? "[null]",
                        contentIndexer.GetType().FullName,
                        content.Key);
                    fieldsByIdentifier[identifier] = existingField with { Value = existingField.Value.Merge(field.Value) };
                }
                else
                {
                    fieldsByIdentifier.Add(identifier, field);
                }
            }
        }

        IndexField[] fieldsArray = fieldsByIdentifier.Values.ToArray();

        await _indexDocumentService.AddAsync(new IndexDocument()
        {
            Key = content.Key,
            Fields = fieldsArray,
            Published = published,
        });

        return fieldsArray;
    }
}
