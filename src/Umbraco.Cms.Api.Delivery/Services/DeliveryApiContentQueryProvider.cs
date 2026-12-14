using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Api.Delivery.Indexing.Selectors;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using Constants = Umbraco.Cms.Core.Constants;

namespace Umbraco.Cms.Api.Delivery.Services;

// TODO: implement IApiMediaQueryProvider when that's a thing
/// <summary>
/// Executes Delivery API content queries against the search abstractions, translating selector, filter and sort options into index queries.
/// </summary>
internal sealed class DeliveryApiContentQueryProvider : IApiContentQueryProvider
{
    private readonly ISearcher _searcher;
    private readonly IDateTimeOffsetConverter _dateTimeOffsetConverter;
    private readonly IRequestMemberAccessService _requestMemberAccessService;
    private readonly IMemberService _memberService;
    private readonly IPublishedContentTypeCache _publishedContentTypeCache;
    private readonly ILogger<DeliveryApiContentQueryProvider> _logger;
    private readonly Dictionary<string, FieldType> _fieldTypes;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeliveryApiContentQueryProvider"/> class.
    /// </summary>
    /// <param name="searcher">The searcher used to execute queries against the search index.</param>
    /// <param name="contentIndexHandlerCollection">The collection of index handlers used to resolve field types by field name.</param>
    /// <param name="requestMemberAccessService">The service used to resolve the current request's member access for protected content.</param>
    /// <param name="memberService">The service used to resolve member group keys for protected content access.</param>
    /// <param name="publishedContentTypeCache">The cache used to resolve a content type key from an alias.</param>
    /// <param name="dateTimeOffsetConverter">The converter used to normalize filter date values to <see cref="DateTimeOffset"/>.</param>
    /// <param name="logger">The logger used to record unresolved or invalid filter/sorter field values.</param>
    public DeliveryApiContentQueryProvider(
        ISearcher searcher,
        ContentIndexHandlerCollection contentIndexHandlerCollection,
        IRequestMemberAccessService requestMemberAccessService,
        IMemberService memberService,
        IPublishedContentTypeCache publishedContentTypeCache,
        IDateTimeOffsetConverter dateTimeOffsetConverter,
        ILogger<DeliveryApiContentQueryProvider> logger)
    {
        _searcher = searcher;
        _dateTimeOffsetConverter = dateTimeOffsetConverter;
        _logger = logger;
        _memberService = memberService;
        _publishedContentTypeCache = publishedContentTypeCache;
        _requestMemberAccessService = requestMemberAccessService;

        // build a look-up dictionary of field types by field name
        _fieldTypes = contentIndexHandlerCollection
            .SelectMany(handler => handler.GetFields())
            .DistinctBy(field => field.FieldName)
            .ToDictionary(field => field.FieldName, field => field.FieldType, StringComparer.InvariantCultureIgnoreCase);
    }

    /// <inheritdoc />
    public PagedModel<Guid> ExecuteQuery(
        SelectorOption selectorOption,
        IList<FilterOption> filterOptions,
        IList<SortOption> sortOptions,
        string culture,
        ProtectedAccess protectedAccess,
        bool preview,
        int skip,
        int take)
    {
        var filters = new List<Filter>();

        if (selectorOption.Values.Length > 0 && TryCreateFilter(selectorOption.FieldName, FilterOperation.Is, selectorOption.Values, out Filter? selectorOptionFilter))
        {
            filters.Add(selectorOptionFilter);

            // PathIds is ancestors-or-self; the descendants selector must exclude the start item itself.
            if (selectorOption.FieldName == DescendantsSelectorIndexer.FieldName)
            {
                filters.Add(new KeywordFilter(Constants.Search.FieldNames.Id, selectorOption.Values, true));
            }
        }

        foreach (FilterOption filterOption in filterOptions)
        {
            if (TryCreateFilter(filterOption.FieldName, filterOption.Operator, filterOption.Values, out Filter? filterOptionFilter))
            {
                filters.Add(filterOptionFilter);
            }
        }

        Sorter[]? sorters = sortOptions
            .Select(sortOption => TryCreateSorter(sortOption.FieldName, sortOption.Direction, out Sorter? sorter)
                ? sorter
                : null)
            .WhereNotNull()
            .ToArray();

        sorters = sorters.Length is 0
            ? null
            : sorters;

        AccessContext? accessContext = GetAccessContextAsync().GetAwaiter().GetResult();

        var indexAlias = preview ? Constants.Search.IndexAliases.DraftContent : Constants.Search.IndexAliases.PublishedContent;
        SearchResult result = _searcher
            .SearchAsync(indexAlias, null, filters, null, sorters, culture, null, accessContext, skip, take)
            .GetAwaiter()
            .GetResult();

        return new PagedModel<Guid>(result.Total, result.Documents.Select(document => document.Id).ToArray());
    }

    /// <inheritdoc />
    public SelectorOption AllContentSelectorOption()
        => new() { FieldName = string.Empty, Values = [] };

    private bool TryCreateFilter(string fieldName, FilterOperation filterOperation, string[] values, [NotNullWhen(true)] out Filter? filter)
    {
        if (values.Length is 0)
        {
            filter = null;
            return false;
        }

        if (_fieldTypes.TryGetValue(fieldName, out FieldType fieldType) is false)
        {
            _logger.LogWarning(
                "Filter implementation for field name {FieldName} does not match an index handler implementation, cannot resolve field type.",
                fieldName);
            filter = null;
            return false;
        }

        fieldName = MapSystemFieldName(fieldName);
        values = MapSystemFieldValues(fieldName, values);

        switch (fieldType)
        {
            case FieldType.StringRaw:
                filter = filterOperation switch
                {
                    FilterOperation.Is or FilterOperation.IsNot => new KeywordFilter(fieldName, values, filterOperation is FilterOperation.IsNot),
                    _ => null
                };
                break;
            case FieldType.StringAnalyzed:
            case FieldType.StringSortable:
                filter = filterOperation switch
                {
                    FilterOperation.Is or FilterOperation.IsNot => new KeywordFilter(fieldName, values, filterOperation is FilterOperation.IsNot),
                    FilterOperation.Contains or FilterOperation.DoesNotContain => new TextFilter(fieldName, values, filterOperation is FilterOperation.DoesNotContain),
                    _ => null
                };
                break;
            case FieldType.Number:
                var decimalValues = values
                    .Select(v => decimal.TryParse(v, CultureInfo.InvariantCulture, out var d) ? d : decimal.MinValue)
                    .Where(d => d > decimal.MinValue)
                    .ToArray();
                if (decimalValues.Length is 0)
                {
                    _logger.LogWarning("Numeric filter for field name {FieldName} did not yield any numeric values.", fieldName);
                    filter = null;
                    return false;
                }
                filter = filterOperation switch
                {
                    FilterOperation.Is or FilterOperation.IsNot => new DecimalExactFilter(fieldName, decimalValues, filterOperation is FilterOperation.IsNot),
                    FilterOperation.LessThan => DecimalRangeFilter.Single(fieldName, null, decimalValues[0] - 0.001m, false),
                    FilterOperation.LessThanOrEqual => DecimalRangeFilter.Single(fieldName, null, decimalValues[0], false),
                    FilterOperation.GreaterThan => DecimalRangeFilter.Single(fieldName, decimalValues[0] + 0.001m, null, false),
                    FilterOperation.GreaterThanOrEqual => DecimalRangeFilter.Single(fieldName, decimalValues[0], null, false),
                    _ => null
                };
                break;
            case FieldType.Date:
                DateTimeOffset[] dateTimeOffsetValues = values
                    .Select(v => DateTime.TryParse(v, CultureInfo.InvariantCulture, out DateTime d) ? d : DateTime.MinValue)
                    .Where(d => d > DateTime.MinValue)
                    .Select(_dateTimeOffsetConverter.ToDateTimeOffset)
                    .ToArray();
                if (dateTimeOffsetValues.Length is 0)
                {
                    _logger.LogWarning("Date filter for field name {FieldName} did not yield any DateTimeOffset values.", fieldName);
                    filter = null;
                    return false;
                }
                filter = filterOperation switch
                {
                    FilterOperation.Is or FilterOperation.IsNot => new DateTimeOffsetExactFilter(fieldName, dateTimeOffsetValues, filterOperation is FilterOperation.IsNot),
                    FilterOperation.LessThan => DateTimeOffsetRangeFilter.Single(fieldName, null, dateTimeOffsetValues[0].AddMilliseconds(-1), false),
                    FilterOperation.LessThanOrEqual => DateTimeOffsetRangeFilter.Single(fieldName, null, dateTimeOffsetValues[0], false),
                    FilterOperation.GreaterThan => DateTimeOffsetRangeFilter.Single(fieldName, dateTimeOffsetValues[0].AddMilliseconds(1), null, false),
                    FilterOperation.GreaterThanOrEqual => DateTimeOffsetRangeFilter.Single(fieldName, dateTimeOffsetValues[0], null, false),
                    _ => null
                };
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(fieldName), fieldType, "Unsupported field type");
        }

        return filter != null;
    }

    private bool TryCreateSorter(string fieldName, Direction direction, [NotNullWhen(true)] out Sorter? sorter)
    {
        if (_fieldTypes.TryGetValue(fieldName, out FieldType fieldType) is false)
        {
            _logger.LogWarning(
                "Sorter implementation for field name {FieldName} does not match an index handler implementation, cannot resolve field type.",
                fieldName);
            sorter = null;
            return false;
        }

        fieldName = MapSystemFieldName(fieldName);

        if (fieldName is Constants.Search.FieldNames.Level or Constants.Search.FieldNames.SortOrder)
        {
            sorter = new IntegerSorter(fieldName, direction);
            return true;
        }

        sorter = fieldType switch
        {
            FieldType.StringRaw => new KeywordSorter(fieldName, direction),
            FieldType.StringAnalyzed or FieldType.StringSortable => new TextSorter(fieldName, direction),
            FieldType.Number => new DecimalSorter(fieldName, direction),
            FieldType.Date => new DateTimeOffsetSorter(fieldName, direction),
            _ => throw new ArgumentOutOfRangeException(nameof(fieldName), fieldType, "Unsupported field type")
        };

        return true;
    }

    // hardcoded mapping from the old Delivery API fields to the search abstraction ones
    private static string MapSystemFieldName(string fieldName)
        => fieldName switch
        {
            // AncestorsSelectorIndexer:
            "itemId" => Constants.Search.FieldNames.Id,
            // ChildrenSelectorIndexer:
            "parentId" => Constants.Search.FieldNames.ParentId,
            // DescendantsSelectorIndexer:
            "ancestorIds" => Constants.Search.FieldNames.PathIds,
            // ContentTypeFilterIndexer:
            "contentType" => Constants.Search.FieldNames.ContentTypeId,
            // NameFilterIndexer or NameSortIndexer:
            "name" or "sortName" => Constants.Search.FieldNames.Name,
            // CreateDateSortIndexer
            "createDate" => Constants.Search.FieldNames.CreateDate,
            // UpdateDateSortIndexer
            "updateDate" => Constants.Search.FieldNames.UpdateDate,
            // LevelSortIndexer
            "level" => Constants.Search.FieldNames.Level,
            // SortOrderSortIndexer
            "sortOrder" => Constants.Search.FieldNames.SortOrder,
            _ => fieldName
        };

    private async Task<AccessContext?> GetAccessContextAsync()
    {
        ProtectedAccess memberAccess = await _requestMemberAccessService.MemberAccessAsync();
        if (memberAccess.MemberKey.HasValue is false)
        {
            return null;
        }

        Guid[]? memberGroupKeys = memberAccess.MemberRoles is { Length: > 0 }
            ? (await _memberService.GetAllRolesAsync(CancellationToken.None))
                .Where(group => memberAccess.MemberRoles!.InvariantContains(group.Name ?? string.Empty))
                .Select(group => group.Key)
                .ToArray()
            : null;

        return new AccessContext(memberAccess.MemberKey.Value, memberGroupKeys);
    }

    private string[] MapSystemFieldValues(string fieldName, string[] values)
    {
        if (fieldName is not Constants.Search.FieldNames.ContentTypeId)
        {
            return values;
        }

        if (values.Length is 0)
        {
            return values;
        }

        if (Guid.TryParse(values[0], out _))
        {
            // assume it's an array of keyword representations of content type keys
            return values;
        }

        // assume it's an array of content type aliases
        return values.Select(alias =>
            {
                // the published content type cache throws an exception if no content type is found by alias
                try
                {
                    return _publishedContentTypeCache.Get(PublishedItemType.Content, alias).Key.AsKeyword();
                }
                catch
                {
                    return null;
                }
            })
            .WhereNotNull()
            .ToArray();
    }
}
