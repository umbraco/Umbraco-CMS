using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
/// Provides methods for managing and persisting URLs associated with documents in the Umbraco CMS.
/// This repository handles storage, retrieval, and manipulation of document URL data in the persistence layer.
/// </summary>
public class DocumentUrlRepository : IDocumentUrlRepository
{
    private readonly IScopeAccessor _scopeAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentUrlRepository"/> class, providing access to document URL persistence operations.
    /// </summary>
    /// <param name="scopeAccessor">An accessor for the current database scope, used to manage transactional operations within the repository.</param>
    public DocumentUrlRepository(IScopeAccessor scopeAccessor) => _scopeAccessor = scopeAccessor;

    private IUmbracoDatabase Database
    {
        get
        {
            if (_scopeAccessor.AmbientScope is null)
            {
                throw new NotSupportedException("Need to be executed in a scope");
            }

            return _scopeAccessor.AmbientScope.Database;
        }
    }

    /// <summary>
    /// Saves a collection of published document URL segments to the repository, updating existing entries and removing obsolete ones as needed.
    /// </summary>
    /// <param name="publishedDocumentUrlSegments">The collection of <see cref="PublishedDocumentUrlSegment"/> instances to save.</param>

    public void Save(IEnumerable<PublishedDocumentUrlSegment> publishedDocumentUrlSegments)
    {
        // TODO: avoid this is called as first thing on first restart after install
        IEnumerable<Guid> documentKeys = publishedDocumentUrlSegments.Select(x => x.DocumentKey).Distinct();

        Dictionary<(Guid UniqueId, int? LanguageId, bool isDraft, string urlSegment), DocumentUrlDto> dtoDictionary = publishedDocumentUrlSegments
            .Select(BuildDto)
            .ToDictionary(x => (x.UniqueId, x.NullableLanguageId, x.IsDraft, x.UrlSegment));

        var toDelete = new List<int>();
        var toInsert = dtoDictionary.Values.ToDictionary(x => (x.UniqueId, x.NullableLanguageId, x.IsDraft, x.UrlSegment));

        foreach (IEnumerable<Guid> group in documentKeys.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            Sql<ISqlContext> sql = Database.SqlContext.Sql()
                .Select<DocumentUrlDto>()
                .From<DocumentUrlDto>()
                .Where<DocumentUrlDto>(x => group.Contains(x.UniqueId))
                .ForUpdate();

            List<DocumentUrlDto> existingUrlsInBatch = Database.Fetch<DocumentUrlDto>(sql);

            foreach (DocumentUrlDto existing in existingUrlsInBatch)
            {
                if (dtoDictionary.TryGetValue((existing.UniqueId, existing.NullableLanguageId, existing.IsDraft, existing.UrlSegment), out DocumentUrlDto? found))
                {
                    found.NodeId = existing.NodeId;

                    // If we found it, we know we should not insert it as a new record.
                    toInsert.Remove((found.UniqueId, found.NullableLanguageId, found.IsDraft, found.UrlSegment));
                }
                else
                {
                    toDelete.Add(existing.NodeId);
                }
            }
        }

        // do the deletes, updates and inserts
        if (toDelete.Count > 0)
        {
            foreach (IEnumerable<int> group in toDelete.InGroupsOf(Constants.Sql.MaxParameterCount))
            {
                Database.DeleteMany<DocumentUrlDto>().Where(x => group.Contains(x.NodeId)).Execute();
            }
        }

        Database.InsertRows(toInsert.Values);
    }

    /// <summary>
    /// Retrieves all published document URL segments from the database.
    /// </summary>
    /// <returns>
    /// An <see cref="IEnumerable{T}"/> of <see cref="PublishedDocumentUrlSegment"/> objects representing all published document URL segments.
    /// </returns>
    public IEnumerable<PublishedDocumentUrlSegment> GetAll()
    {
        List<DocumentUrlDto>? dtos = Database.Fetch<DocumentUrlDto>(Database.SqlContext.Sql().Select<DocumentUrlDto>().From<DocumentUrlDto>());

        return dtos.Select(BuildModel);
    }

    /// <summary>
    /// Deletes all document URLs associated with the specified document keys.
    /// </summary>
    /// <param name="documentKeys">A collection of document keys whose URLs should be deleted.</param>
    public void DeleteByDocumentKey(IEnumerable<Guid> documentKeys)
    {
        foreach (IEnumerable<Guid> group in documentKeys.InGroupsOf(Constants.Sql.MaxParameterCount))
        {
            Database.Execute(Database.SqlContext.Sql().Delete<DocumentUrlDto>().WhereIn<DocumentUrlDto>(x => x.UniqueId, group));
        }
    }

    /// <inheritdoc/>
    public IEnumerable<Guid> GetDocumentKeysWithMissingUrlSegments()
    {
        ISqlSyntaxProvider syntax = Database.SqlContext.SqlSyntax;
        string Table(string name) => syntax.GetQuotedTableName(name);
        string Column(string name) => syntax.GetQuotedColumnName(name);

        var nodeKey = $"n.{Column(NodeDto.KeyColumnName)}";
        var urlRows = $"SELECT 1 FROM {Table(DocumentUrlDto.TableName)} u WHERE u.{Column(DocumentUrlDto.UniqueIdColumnName)} = {nodeKey}";
        var publishedUrlRows = $"{urlRows} AND u.{Column(DocumentUrlDto.IsDraftColumnName)} = 0";

        Sql<ISqlContext> sql = Database.SqlContext.Sql(
            $"""
             SELECT {nodeKey}
             FROM {Table(NodeDto.TableName)} n
             INNER JOIN {Table(DocumentDto.TableName)} d ON d.{Column(DocumentDto.PrimaryKeyColumnName)} = n.{Column(NodeDto.IdColumnName)}
             INNER JOIN {Table(ContentDto.TableName)} c ON c.{Column(ContentDto.PrimaryKeyColumnName)} = n.{Column(NodeDto.IdColumnName)}
             INNER JOIN {Table(ContentTypeDto.TableName)} ct ON ct.{Column(ContentTypeDto.NodeIdColumnName)} = c.{Column(ContentDto.ContentTypeIdColumnName)}
             WHERE n.{Column(NodeDto.NodeObjectTypeColumnName)} = @0
             AND n.{Column(NodeDto.TrashedColumnName)} = 0
             AND (
                 NOT EXISTS ({urlRows} AND u.{Column(DocumentUrlDto.IsDraftColumnName)} = 1)
                 OR ((ct.{Column(ContentTypeDto.VariationsColumnName)} & @1) = 0
                     AND d.{Column(DocumentDto.PublishedColumnName)} = 1
                     AND NOT EXISTS ({publishedUrlRows}))
                 OR ((ct.{Column(ContentTypeDto.VariationsColumnName)} & @1) <> 0
                     AND (EXISTS ({urlRows} AND u.{Column(DocumentUrlDto.LanguageIdColumnName)} IS NULL)
                          OR EXISTS (
                             SELECT 1 FROM {Table(DocumentCultureVariationDto.TableName)} v
                             WHERE v.{Column(Constants.DatabaseSchema.Columns.NodeIdName)} = n.{Column(NodeDto.IdColumnName)}
                             AND v.{Column(DocumentCultureVariationDto.PublishedColumnName)} = 1
                             AND NOT EXISTS ({publishedUrlRows}
                                 AND u.{Column(DocumentUrlDto.LanguageIdColumnName)} = v.{Column("languageId")})))))
             """,
            Constants.ObjectTypes.Document,
            (int)ContentVariation.Culture);

        return Database.Fetch<Guid>(sql);
    }

    private PublishedDocumentUrlSegment BuildModel(DocumentUrlDto dto) =>
        new()
        {
            UrlSegment = dto.UrlSegment,
            DocumentKey = dto.UniqueId,
            NullableLanguageId = dto.NullableLanguageId,
            IsDraft = dto.IsDraft,
            IsPrimary = dto.IsPrimary
        };

    private DocumentUrlDto BuildDto(PublishedDocumentUrlSegment model)
    {
        return new DocumentUrlDto()
        {
            UrlSegment = model.UrlSegment,
            UniqueId = model.DocumentKey,
            NullableLanguageId = model.NullableLanguageId,
            IsDraft = model.IsDraft,
            IsPrimary = model.IsPrimary,
        };
    }
}
