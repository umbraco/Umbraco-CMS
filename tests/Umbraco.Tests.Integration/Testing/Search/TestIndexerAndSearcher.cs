using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Faceting;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;

namespace Umbraco.Cms.Tests.Integration.Testing.Search;

// A minimal in-memory IIndexer/ISearcher used to give the back-office search services a working,
// synchronously-populated index within integration tests (no Examine/Lucene required).
public class TestIndexerAndSearcher : IIndexer, ISearcher
{
    private readonly Dictionary<string, Dictionary<Guid, TestIndexDocument>> _indexes = new();

    public Task AddOrUpdateAsync(string indexAlias, Guid id, UmbracoObjectTypes objectType, IEnumerable<Variation> variations, IEnumerable<IndexField> fields, ContentProtection? protection, CancellationToken cancellationToken)
    {
        GetIndex(indexAlias)[id] = new(id, objectType, variations, fields, protection);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string indexAlias, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        // index is responsible for deleting descendants
        foreach (Guid key in ids)
        {
            GetIndex(indexAlias).Remove(key);
            IEnumerable<TestIndexDocument> descendantDocuments = GetIndex(indexAlias).Values.Where(document =>
                document.Fields.Any(f => f.FieldName == Constants.Search.FieldNames.PathIds && f.Value.Keywords?.Contains($"{key:D}") is true));
            foreach (TestIndexDocument descendantDocument in descendantDocuments)
            {
                GetIndex(indexAlias).Remove(descendantDocument.Id);
            }
        }

        return Task.CompletedTask;
    }

    public Task ResetAsync(string indexAlias, CancellationToken cancellationToken)
    {
        _indexes.Remove(indexAlias);
        return Task.CompletedTask;
    }

    public Task<IndexMetadata> GetMetadataAsync(string indexAlias, CancellationToken cancellationToken) => Task.FromResult(new IndexMetadata(GetIndex(indexAlias).Count, HealthStatus.Healthy, "Test"));

    public IReadOnlyList<TestIndexDocument> Dump(string indexAlias) => GetIndex(indexAlias).Values.ToList();

    public void Reset() => _indexes.Clear();

    private Dictionary<Guid, TestIndexDocument> GetIndex(string index)
    {
        if (_indexes.ContainsKey(index) is false)
        {
            _indexes[index] = new();
        }

        return _indexes[index];
    }

    // very simplistic implementation of ISearcher to satisfy the back-office search tests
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
    {
        bool IsVarianceMatch(IndexField field)
            => (field.Culture is null || field.Culture == culture)
               && (field.Segment is null || field.Segment == culture);

        Dictionary<Guid, TestIndexDocument> index = GetIndex(indexAlias);
        TestIndexDocument[] result = index.Values.ToArray();
        if (query is not null)
        {
            result = result.Where(predicate: document =>
                document.Fields.Any(field =>
                    IsVarianceMatch(field)
                    && field.Value.AllTexts().Any(text => text.Contains(query)) is true))
                .ToArray();
        }

        foreach (Filter filter in filters ?? [])
        {
            switch (filter)
            {
                case KeywordFilter keywordFilter:
                    result = result.Where(predicate: document =>
                        document.Fields.Any(field =>
                            IsVarianceMatch(field)
                            && field.FieldName == keywordFilter.FieldName
                            && field.Value.Keywords?.ContainsAny(keywordFilter.Values) != keywordFilter.Negate))
                        .ToArray();
                    break;
                case TextFilter textFilter:
                    result = result.Where(predicate: document =>
                        document.Fields.Any(field =>
                            IsVarianceMatch(field)
                            && field.FieldName == textFilter.FieldName
                            && field.Value.AllTexts().Any(text => textFilter.Values.Any(text.InvariantContains)) != textFilter.Negate))
                        .ToArray();
                    break;
                case IntegerExactFilter integerExactFilter:
                    result = result.Where(document =>
                        document.Fields.Any(field =>
                            IsVarianceMatch(field)
                            && field.FieldName == integerExactFilter.FieldName
                            && field.Value.Integers?.ContainsAny(integerExactFilter.Values) != integerExactFilter.Negate))
                        .ToArray();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(filter), "Unsupported filter type");
            }
        }

        if (sorters is not null)
        {
            Sorter[] sortersAsArray = sorters as Sorter[] ?? sorters.ToArray();
            if (sortersAsArray.Length != 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sorters), "Only one sorter is supported (or none at all)");
            }

            result = sortersAsArray.First() switch
            {
                TextSorter textSorter => result.OrderBy(document =>
                    document.Fields.FirstOrDefault(field =>
                        IsVarianceMatch(field)
                        && field.FieldName == textSorter.FieldName)?.Value.AllTexts().FirstOrDefault()).ToArray(),
                DateTimeOffsetSorter dateTimeOffsetSorter => result.OrderBy(document =>
                    document.Fields.FirstOrDefault(field =>
                        IsVarianceMatch(field)
                        && field.FieldName == dateTimeOffsetSorter.FieldName)?.Value.DateTimeOffsets?.FirstOrDefault()).ToArray(),
                ScoreSorter when query is not null => result.OrderBy(document =>
                        document.Fields.Any(f => string.Join(" ", f.Value.TextsR1.EmptyNull()).InvariantContains(query))
                            ? 4
                            : document.Fields.Any(f => string.Join(" ", f.Value.TextsR2.EmptyNull()).InvariantContains(query))
                                ? 3
                                : document.Fields.Any(f => string.Join(" ", f.Value.TextsR3.EmptyNull()).InvariantContains(query))
                                    ? 2
                                    : 1)
                    .ToArray(),
                _ => result
            };

            if (sortersAsArray.First().Direction == Direction.Descending)
            {
                result = result.Reverse().ToArray();
            }
        }

        return Task.FromResult(
            new SearchResult(
                result.Length,
                result
                    .Skip(skip)
                    .Take(take)
                    .Select(document => new Document(document.Id, document.ObjectType))
                    .ToArray(),
                []));
    }
}
