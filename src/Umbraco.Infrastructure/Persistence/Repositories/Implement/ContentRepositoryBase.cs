using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Cms.Infrastructure.Persistence.Querying;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;
using static Umbraco.Cms.Core.Persistence.SqlExtensionsStatics;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement
{
    internal sealed class ContentRepositoryBase
    {
        /// <summary>
        /// This is used for unit tests ONLY
        /// </summary>
        public static bool ThrowOnWarning { get; set; } = false;
    }

    /// <summary>
    /// Provides a base implementation for repositories that manage content entities in the database.
    /// </summary>
    /// <typeparam name="TId">The type of the unique identifier for the entity.</typeparam>
    /// <typeparam name="TEntity">The type of the content entity managed by the repository.</typeparam>
    /// <typeparam name="TRepository">The type of the concrete repository implementation.</typeparam>
    public abstract class ContentRepositoryBase<TId, TEntity, TRepository> : EntityRepositoryBase<TId, TEntity>, IContentRepository<TId, TEntity>
        where TEntity : class, IContentBase
        where TRepository : class, IRepository
    {
        private readonly DataValueReferenceFactoryCollection _dataValueReferenceFactories;
        private readonly IEventAggregator _eventAggregator;

        protected ContentRepositoryBase(
            IScopeAccessor scopeAccessor,
            AppCaches cache,
            ILogger<EntityRepositoryBase<TId, TEntity>> logger,
            ILanguageRepository languageRepository,
            IRelationRepository relationRepository,
            IRelationTypeRepository relationTypeRepository,
            PropertyEditorCollection propertyEditors,
            DataValueReferenceFactoryCollection dataValueReferenceFactories,
            IDataTypeService dataTypeService,
            IIdKeyMap idKeyMap,
            IEventAggregator eventAggregator,
            IRepositoryCacheVersionService repositoryCacheVersionService,
            ICacheSyncService cacheSyncService)
            : base(
                scopeAccessor,
                cache,
                logger,
                repositoryCacheVersionService,
                cacheSyncService)
        {
            DataTypeService = dataTypeService;
            IdKeyMap = idKeyMap;
            LanguageRepository = languageRepository;
            RelationRepository = relationRepository;
            RelationTypeRepository = relationTypeRepository;
            PropertyEditors = propertyEditors;
            _dataValueReferenceFactories = dataValueReferenceFactories;
            _eventAggregator = eventAggregator;
        }

        protected abstract TRepository This { get; }

        /// <summary>
        /// Gets the node object type for the repository's entity
        /// </summary>
        protected abstract Guid NodeObjectTypeId { get; }

        protected ILanguageRepository LanguageRepository { get; }

        protected IDataTypeService DataTypeService { get; }

        /// <summary>
        /// Gets the cached id-to-key map used to resolve int data type IDs to GUID keys.
        /// </summary>
        protected IIdKeyMap IdKeyMap { get; }

        protected IRelationRepository RelationRepository { get; }

        protected IRelationTypeRepository RelationTypeRepository { get; }

        protected PropertyEditorCollection PropertyEditors { get; }

        #region Versions

        /// <summary>
        /// Gets a specific version of the entity by its version ID.
        /// </summary>
        /// <remarks>gets a specific version</remarks>
        /// <param name="versionId">The ID of the version to retrieve.</param>
        /// <returns>The entity corresponding to the specified version ID, or null if not found.</returns>
        public abstract TEntity? GetVersion(int versionId);

        /// <summary>
        /// Retrieves all versions of the specified content item, with the current version listed first.
        /// </summary>
        /// <remarks>gets all versions, current first</remarks>
        /// <param name="nodeId">The identifier of the content node whose versions are to be retrieved.</param>
        /// <returns>An enumerable collection containing all versions of the content item.</returns>
        public abstract IEnumerable<TEntity> GetAllVersions(int nodeId);

        /// <summary>
        /// Retrieves a paged, lightweight collection of all versions for the specified content node.
        /// </summary>
        /// <remarks>gets all versions, current first</remarks>
        /// <param name="nodeId">The unique identifier of the content node whose versions are to be retrieved.</param>
        /// <param name="skip">The number of versions to skip before starting to return results (for paging).</param>
        /// <param name="take">The maximum number of versions to return.</param>
        /// <returns>An <see cref="IEnumerable{TEntity}"/> containing slim representations of the content node's versions, ordered with the most recent first.</returns>
        public virtual IEnumerable<TEntity> GetAllVersionsSlim(int nodeId, int skip, int take)
            => GetAllVersions(nodeId).Skip(skip).Take(take);

        /// <summary>
        /// Retrieves the IDs of all versions for the specified node, with the current (published or latest) version listed first, followed by previous versions in descending order by version date.
        /// </summary>
        /// <remarks>gets all version ids, current first</remarks>
        /// <param name="nodeId">The identifier of the node whose version IDs are to be retrieved.</param>
        /// <param name="maxRows">The maximum number of version IDs to return.</param>
        /// <returns>An enumerable collection of version IDs, ordered with the current version first and older versions following in descending order by date.</returns>
        public virtual IEnumerable<int> GetVersionIds(int nodeId, int maxRows)
        {
            SqlTemplate template = SqlContext.Templates.Get(Constants.SqlTemplates.VersionableRepository.GetVersionIds, tsql =>
                tsql.Select<ContentVersionDto>(x => x.Id)
                    .From<ContentVersionDto>()
                    .Where<ContentVersionDto>(x => x.NodeId == SqlTemplate.Arg<int>("nodeId"))
                    .OrderByDescending<ContentVersionDto>(x => x.Current) // current '1' comes before others '0'
                    .AndByDescending<ContentVersionDto>(x => x.VersionDate)); // most recent first

            return Database.Fetch<int>(SqlSyntax.SelectTop(template.Sql(nodeId), maxRows));
        }

        /// <summary>
        /// Deletes a specific version of the entity by its version ID.
        /// Throws an <see cref="InvalidOperationException"/> if attempting to delete the current version.
        /// </summary>
        /// <remarks>deletes a specific version</remarks>
        /// <param name="versionId">The ID of the version to delete.</param>
        public virtual void DeleteVersion(int versionId)
        {
            // TODO: test object node type?

            // get the version we want to delete
            SqlTemplate template = SqlContext.Templates.Get(Constants.SqlTemplates.VersionableRepository.GetVersion, tsql =>
                tsql.Select<ContentVersionDto>().From<ContentVersionDto>().Where<ContentVersionDto>(x => x.Id == SqlTemplate.Arg<int>("versionId")));
            ContentVersionDto? versionDto = Database.Fetch<ContentVersionDto>(template.Sql(new { versionId })).FirstOrDefault();

            // nothing to delete
            if (versionDto == null)
            {
                return;
            }

            // don't delete the current version
            if (versionDto.Current)
            {
                throw new InvalidOperationException("Cannot delete the current version.");
            }

            PerformDeleteVersion(versionDto.NodeId, versionId);
        }

        /// <summary>
        /// Deletes all non-current versions of an entity with the specified node ID that are older than the given version date.
        /// </summary>
        /// <param name="nodeId">The ID of the node whose versions are to be deleted.</param>
        /// <param name="versionDate">The cutoff date; versions older than this date will be deleted.</param>
        /// <remarks>
        /// deletes all versions of an entity, older than a date.
        /// The current version is not deleted, even if it is older than <paramref name="versionDate"/>.
        /// </remarks>
        public virtual void DeleteVersions(int nodeId, DateTime versionDate)
        {
            // TODO: test object node type?

            // get the versions we want to delete, excluding the current one
            SqlTemplate template = SqlContext.Templates.Get(
                Constants.SqlTemplates.VersionableRepository.GetVersions,
                tsql =>
                tsql.Select<ContentVersionDto>()
                    .From<ContentVersionDto>()
                    .Where<ContentVersionDto>(x =>
                        x.NodeId == SqlTemplate.Arg<int>("nodeId") &&
                        !x.Current &&
                        x.VersionDate < SqlTemplate.Arg<DateTime>("versionDate")));
            List<ContentVersionDto>? versionDtos = Database.Fetch<ContentVersionDto>(template.Sql(new { nodeId, versionDate }));
            foreach (ContentVersionDto versionDto in versionDtos)
            {
                PerformDeleteVersion(versionDto.NodeId, versionDto.Id);
            }
        }

        // actually deletes a version
        protected abstract void PerformDeleteVersion(int id, int versionId);

        #endregion

        #region Count

        /// <summary>
        /// Counts the number of descendant items for a specified parent item, optionally filtered by content type alias.
        /// </summary>
        /// <param name="parentId">The ID of the parent item whose descendants will be counted. Use -1 to count all root-level descendants.</param>
        /// <param name="contentTypeAlias">An optional content type alias to filter descendants by type. If null or empty, all descendant types are counted.</param>
        /// <returns>The number of descendant items that match the specified criteria.</returns>
        public int CountDescendants(int parentId, string? contentTypeAlias = null)
        {
            var pathMatch = parentId == -1
                ? "-1,"
                : "," + parentId + ",";

            Sql<ISqlContext> sql = SqlContext.Sql()
                .SelectCount()
                .From<NodeDto>();

            if (contentTypeAlias.IsNullOrWhiteSpace())
            {
                sql
                    .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId)
                    .Where<NodeDto>(x => x.Path.Contains(pathMatch));
            }
            else
            {
                sql
                    .InnerJoin<ContentDto>()
                    .On<NodeDto, ContentDto>(left => left.NodeId, right => right.NodeId)
                    .InnerJoin<ContentTypeDto>()
                    .On<ContentTypeDto, ContentDto>(left => left.NodeId, right => right.ContentTypeId)
                    .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId)
                    .Where<NodeDto>(x => x.Path.Contains(pathMatch))
                    .Where<ContentTypeDto>(x => x.Alias == contentTypeAlias);
            }

            return Database.ExecuteScalar<int>(sql);
        }

        /// <summary>
        /// Counts the number of child items for a specified parent item.
        /// </summary>
        /// <param name="parentId">The ID of the parent item whose children will be counted.</param>
        /// <param name="contentTypeAlias">An optional content type alias to filter the children by their type. If <c>null</c> or empty, all child items are counted.</param>
        /// <returns>The total number of child items that match the specified criteria.</returns>
        public int CountChildren(int parentId, string? contentTypeAlias = null)
        {
            Sql<ISqlContext> sql = SqlContext.Sql()
                .SelectCount()
                .From<NodeDto>();

            if (contentTypeAlias.IsNullOrWhiteSpace())
            {
                sql
                    .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId)
                    .Where<NodeDto>(x => x.ParentId == parentId);
            }
            else
            {
                sql
                    .InnerJoin<ContentDto>()
                    .On<NodeDto, ContentDto>(left => left.NodeId, right => right.NodeId)
                    .InnerJoin<ContentTypeDto>()
                    .On<ContentTypeDto, ContentDto>(left => left.NodeId, right => right.ContentTypeId)
                    .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId)
                    .Where<NodeDto>(x => x.ParentId == parentId)
                    .Where<ContentTypeDto>(x => x.Alias == contentTypeAlias);
            }

            return Database.ExecuteScalar<int>(sql);
        }

        /// <summary>
        /// Returns the number of content items, optionally filtered by content type alias.
        /// </summary>
        /// <param name="contentTypeAlias">The alias of the content type to filter by, or <c>null</c> to count all content items.</param>
        /// <returns>The number of content items matching the specified criteria.</returns>
        public int Count(string? contentTypeAlias = null)
        {
            Sql<ISqlContext> sql = SqlContext.Sql()
                .SelectCount()
                .From<NodeDto>();

            if (contentTypeAlias.IsNullOrWhiteSpace())
            {
                sql
                    .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId);
            }
            else
            {
                sql
                    .InnerJoin<ContentDto>()
                    .On<NodeDto, ContentDto>(left => left.NodeId, right => right.NodeId)
                    .InnerJoin<ContentTypeDto>()
                    .On<ContentTypeDto, ContentDto>(left => left.NodeId, right => right.ContentTypeId)
                    .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId)
                    .Where<ContentTypeDto>(x => x.Alias == contentTypeAlias);
            }

            return Database.ExecuteScalar<int>(sql);
        }

        #endregion

        #region Tags

        /// <summary>
        /// Updates tags for an item.
        /// </summary>
        protected void SetEntityTags(IContentBase entity, ITagRepository tagRepo, IJsonSerializer serializer)
        {
            foreach (IProperty property in entity.Properties)
            {
                if (PropertyEditors.TryGet(property.PropertyType.PropertyEditorAlias, out var editor) is false)
                {
                    continue;
                }

                if (editor.GetValueEditor() is not IDataValueTags tagsProvider)
                {
                    // support for legacy tag editors, everything from here down to the last continue can be removed when TagsPropertyEditorAttribute is removed
                    TagConfiguration? tagConfiguration = property.GetTagConfiguration(PropertyEditors, DataTypeService, IdKeyMap);
                    if (tagConfiguration == null)
                    {
                        continue;
                    }

                    if (property.PropertyType.VariesByCulture())
                    {
                        var tags = new List<ITag>();
                        foreach (IPropertyValue pvalue in property.Values)
                        {
                            IEnumerable<string> tagsValue = property.GetTagsValue(PropertyEditors, DataTypeService, IdKeyMap, serializer, pvalue.Culture);
                            var languageId = LanguageRepository.GetIdByIsoCode(pvalue.Culture);
                            IEnumerable<Tag> cultureTags = tagsValue.Select(x => new Tag { Group = tagConfiguration.Group, Text = x, LanguageId = languageId });
                            tags.AddRange(cultureTags);
                        }

                        tagRepo.Assign(entity.Id, property.PropertyTypeId, tags);
                    }
                    else
                    {
                        IEnumerable<string> tagsValue = property.GetTagsValue(PropertyEditors, DataTypeService, IdKeyMap, serializer); // strings
                        IEnumerable<Tag> tags = tagsValue.Select(x => new Tag { Group = tagConfiguration.Group, Text = x });
                        tagRepo.Assign(entity.Id, property.PropertyTypeId, tags);
                    }

                    continue; // not implementing IDataValueTags, continue
                }

                object? configurationObject = property.PropertyType.GetDataType(DataTypeService, IdKeyMap)?.ConfigurationObject;

                if (property.PropertyType.VariesByCulture())
                {
                    var tags = new List<ITag>();
                    foreach (IPropertyValue pvalue in property.Values)
                    {
                        var languageId = LanguageRepository.GetIdByIsoCode(pvalue.Culture);
                        tags.AddRange(tagsProvider.GetTags(pvalue.EditedValue, configurationObject, languageId));
                    }

                    tagRepo.Assign(entity.Id, property.PropertyTypeId, tags);
                }
                else
                {
                    IEnumerable<ITag> tags = tagsProvider.GetTags(property.GetValue(), configurationObject, null);
                    tagRepo.Assign(entity.Id, property.PropertyTypeId, tags);
                }
            }
        }

        // TODO: should we do it when un-publishing? or?

        /// <summary>
        /// Clears tags for an item.
        /// </summary>
        protected void ClearEntityTags(IContentBase entity, ITagRepository tagRepo)
        {
            tagRepo.RemoveAll(entity.Id);
        }

        #endregion

        #region Sortable Values

        /// <summary>
        /// Sets sortable values for property data DTOs that support custom sorting.
        /// </summary>
        /// <param name="entity">The content entity containing the properties.</param>
        /// <param name="propertyDtos">The property data DTOs to update with sortable values.</param>
        private void SetEntitySortableValues(IContentBase entity, IEnumerable<PropertyDataDto> propertyDtos)
        {
            // Create a lookup of property DTOs by property type ID for efficient matching
            var dtosByPropertyTypeId = propertyDtos
                .GroupBy(d => d.PropertyTypeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (IProperty property in entity.Properties)
            {
                if (PropertyEditors.TryGet(property.PropertyType.PropertyEditorAlias, out IDataEditor? editor) is false)
                {
                    continue;
                }

                if (editor.GetValueEditor() is not IDataValueSortable sortableProvider)
                {
                    continue;
                }

                if (dtosByPropertyTypeId.TryGetValue(property.PropertyTypeId, out List<PropertyDataDto>? dtos) is false)
                {
                    continue;
                }

                object? configurationObject = property.PropertyType.GetDataType(DataTypeService, IdKeyMap)?.ConfigurationObject;

                // Set sortable values for each matching DTO
                foreach (PropertyDataDto dto in dtos)
                {
                    // Get the stored value from the DTO
                    object? value = dto.TextValue ?? dto.VarcharValue ?? (object?)dto.DateValue ?? dto.DecimalValue ?? dto.IntegerValue;
                    dto.SortableValue = sortableProvider.GetSortableValue(value, configurationObject);
                }
            }
        }

        #endregion

        private Sql<ISqlContext> PreparePageSql(Sql<ISqlContext> sql, Sql<ISqlContext>? filterSql, Ordering ordering)
        {
            // non-filtering, non-ordering = nothing to do
            if (filterSql == null && ordering.IsEmpty)
            {
                return sql;
            }

            // preserve original
            var psql = new Sql<ISqlContext>(sql.SqlContext, sql.SQL, sql.Arguments);

            // apply filter
            if (filterSql != null)
            {
                psql.Append(filterSql);
            }

            // non-sorting, we're done
            if (ordering.IsEmpty)
            {
                return psql;
            }

            // else apply ordering
            ApplyOrdering(ref psql, ordering);

            // no matter what we always MUST order the result also by umbracoNode.id to ensure that all records being ordered by are unique.
            // if we do not do this then we end up with issues where we are ordering by a field that has duplicate values (i.e. the 'text' column
            // is empty for many nodes) - see: http://issues.umbraco.org/issue/U4-8831
            var (dbfield, _) = SqlContext.VisitDto<NodeDto>(x => x.NodeId);
            if (ordering.IsCustomField || !ordering.OrderBy.InvariantEquals("id"))
            {
                psql.OrderBy(GetAliasedField(dbfield, sql));
            }

            // create prepared sql
            // ensure it's single-line as NPoco PagingHelper has issues with multi-lines
            psql = Sql(psql.SQL.ToSingleLine(), psql.Arguments);

            // replace the magic culture parameter (see DocumentRepository.GetBaseQuery())
            if (!ordering.Culture.IsNullOrWhiteSpace())
            {
                for (var i = 0; i < psql.Arguments.Length; i++)
                {
                    if (psql.Arguments[i] is string s && s == "[[[ISOCODE]]]")
                    {
                        psql.Arguments[i] = ordering.Culture;
                    }
                }
            }

            return psql;
        }

        private void ApplyOrdering(ref Sql<ISqlContext> sql, Ordering ordering)
        {
            if (sql == null)
            {
                throw new ArgumentNullException(nameof(sql));
            }

            if (ordering == null)
            {
                throw new ArgumentNullException(nameof(ordering));
            }

            var orderBy = ordering.IsCustomField
                ? ApplyCustomOrdering(ref sql, ordering)
                : ApplySystemOrdering(ref sql, ordering);

            // beware! NPoco paging code parses the query to isolate the ORDER BY fragment,
            // using a regex that wants "([\w\.\[\]\(\)\s""`,]+)" - meaning that anything
            // else in orderBy is going to break NPoco / not be detected

            // beware! NPoco paging code (in PagingHelper) collapses everything [foo].[bar]
            // to [bar] only, so we MUST use aliases, cannot use [table].[field]

            // beware! pre-2012 SqlServer is using a convoluted syntax for paging, which
            // includes "SELECT ROW_NUMBER() OVER (ORDER BY ...) poco_rn FROM SELECT (...",
            // so anything added here MUST also be part of the inner SELECT statement, ie
            // the original statement, AND must be using the proper alias, as the inner SELECT
            // will hide the original table.field names entirely
            if (ordering.Direction == Direction.Ascending)
            {
                sql.OrderBy(orderBy);
            }
            else
            {
                sql.OrderByDescending(orderBy);
            }
        }

        protected virtual string ApplySystemOrdering(ref Sql<ISqlContext> sql, Ordering ordering)
        {
            // id is invariant
            if (ordering.OrderBy.InvariantEquals("id"))
            {
                return GetAliasedField(SqlSyntax.GetFieldName<NodeDto>(x => x.NodeId), sql);
            }

            // sort order is invariant
            if (ordering.OrderBy.InvariantEquals("sortOrder"))
            {
                return GetAliasedField(SqlSyntax.GetFieldName<NodeDto>(x => x.SortOrder), sql);
            }

            // path is invariant
            if (ordering.OrderBy.InvariantEquals("path"))
            {
                return GetAliasedField(SqlSyntax.GetFieldName<NodeDto>(x => x.Path), sql);
            }

            // note: 'owner' is the user who created the item as a whole,
            //       we don't have an 'owner' per culture (should we?)
            if (ordering.OrderBy.InvariantEquals("owner"))
            {
                Sql<ISqlContext> joins = Sql()
                    .InnerJoin<UserDto>("ownerUser").On<NodeDto, UserDto>((node, user) => node.UserId == user.Id, aliasRight: "ownerUser");

                // see notes in ApplyOrdering: the field MUST be selected + aliased
                sql = Sql(InsertBefore(sql, "FROM", ", " + SqlSyntax.GetFieldName<UserDto>(x => x.UserName, "ownerUser") + " AS ordering "), sql.Arguments);

                sql = InsertJoins(sql, joins);

                return "ordering";
            }

            // note: each version culture variation has a date too,
            //       maybe we would want to use it instead?
            if (ordering.OrderBy.InvariantEquals("versionDate") || ordering.OrderBy.InvariantEquals("updateDate"))
            {
                return GetAliasedField(SqlSyntax.GetFieldName<ContentVersionDto>(x => x.VersionDate), sql);
            }

            // create date is invariant (we don't keep each culture's creation date)
            if (ordering.OrderBy.InvariantEquals("createDate"))
            {
                return GetAliasedField(SqlSyntax.GetFieldName<NodeDto>(x => x.CreateDate), sql);
            }

            // name is variant
            if (ordering.OrderBy.InvariantEquals("name"))
            {
                // no culture = can only work on the invariant name
                // see notes in ApplyOrdering: the field MUST be aliased
                if (ordering.Culture.IsNullOrWhiteSpace())
                {
                    return GetAliasedField(SqlSyntax.GetFieldName<NodeDto>(x => x.Text!), sql);
                }

                // "variantName" alias is defined in DocumentRepository.GetBaseQuery
                // TODO: what if it is NOT a document but a ... media or whatever?
                // previously, we inserted the join+select *here* so we were sure to have it,
                // but now that's not the case anymore!
                return "variantName";
            }

            // content type alias is invariant
            if (ordering.OrderBy.InvariantEquals("contentTypeAlias"))
            {
                Sql<ISqlContext> joins = Sql()
                    .InnerJoin<ContentTypeDto>("ctype").On<ContentDto, ContentTypeDto>((content, contentType) => content.ContentTypeId == contentType.NodeId, aliasRight: "ctype");

                // see notes in ApplyOrdering: the field MUST be selected + aliased
                sql = Sql(InsertBefore(sql, "FROM", ", " + SqlSyntax.GetFieldName<ContentTypeDto>(x => x.Alias!, "ctype") + " AS ordering "), sql.Arguments);

                sql = InsertJoins(sql, joins);

                return "ordering";
            }

            // previously, we'd accept anything and just sanitize it - not anymore
            throw new NotSupportedException($"Ordering by {ordering.OrderBy} not supported.");
        }

        private string ApplyCustomOrdering(ref Sql<ISqlContext> sql, Ordering ordering)
        {
            // sorting by a custom field, so set-up sub-query for ORDER BY clause to pull through value
            // from 'current' content version for the given order by field
            var sortedInt = string.Format(SqlContext.SqlSyntax.ConvertIntegerToOrderableString, QuoteColumnName("intValue"));
            var sortedDecimal = string.Format(SqlContext.SqlSyntax.ConvertDecimalToOrderableString, QuoteColumnName("decimalValue"));
            var sortedDate = string.Format(SqlContext.SqlSyntax.ConvertDateToOrderableString, QuoteColumnName("dateValue"));
            var sortedString = $"COALESCE({QuoteColumnName("varcharValue")},'')"; // assuming COALESCE is ok for all syntaxes

            // needs to be an outer join since there's no guarantee that any of the nodes have values for this property
            // sortableValue takes precedence when populated - this allows property editors to provide a custom
            // sortable string representation for values that don't sort naturally (e.g., JSON-serialized dates)
            Sql<ISqlContext> innerSql = Sql().Select($@"CASE
                            WHEN {QuoteColumnName("sortableValue")} IS NOT NULL THEN {QuoteColumnName("sortableValue")}
                            WHEN {QuoteColumnName("intValue")} IS NOT NULL THEN {sortedInt}
                            WHEN {QuoteColumnName("decimalValue")} IS NOT NULL THEN {sortedDecimal}
                            WHEN {QuoteColumnName("dateValue")} IS NOT NULL THEN {sortedDate}
                            ELSE {sortedString}
                        END AS {SqlSyntax.GetQuotedName("customPropVal")},
                        cver.{QuoteColumnName("nodeId")} AS {SqlSyntax.GetQuotedName("customPropNodeId")}")
                .From<ContentVersionDto>("cver")
                .InnerJoin<PropertyDataDto>("opdata")
                    .On<ContentVersionDto, PropertyDataDto>((version, pdata) => version.Id == pdata.VersionId, "cver", "opdata")
                .InnerJoin<PropertyTypeDto>("optype").On<PropertyDataDto, PropertyTypeDto>((pdata, ptype) => pdata.PropertyTypeId == ptype.Id, "opdata", "optype")
                .LeftJoin<LanguageDto>().On<PropertyDataDto, LanguageDto>((pdata, lang) => pdata.LanguageId == lang.Id, "opdata")
                .Where<ContentVersionDto>(x => x.Current, "cver") // always query on current (edit) values
                .Where<PropertyTypeDto>(x => x.Alias == ordering.OrderBy, "optype")
                .Where<PropertyDataDto, LanguageDto>((opdata, lang) => opdata.LanguageId == null || lang.IsoCode == ordering.Culture, "opdata");

            // merge arguments
            var argsList = sql.Arguments.ToList();
            var innerSqlString = ParameterHelper.ProcessParams(innerSql.SQL, innerSql.Arguments, argsList);

            // create the outer join complete sql fragment
            var outerJoinTempTable = $@"LEFT OUTER JOIN ({innerSqlString}) AS {SqlSyntax.GetQuotedName("customPropData")}
                ON {SqlSyntax.GetQuotedName("customPropData")}.{QuoteColumnName("customPropNodeId")} = {QuoteTableName(NodeDto.TableName)}.id "; // trailing space is important!

            // insert this just above the first WHERE
            var newSql = InsertBefore(sql.SQL, "WHERE", outerJoinTempTable);

            // see notes in ApplyOrdering: the field MUST be selected + aliased
            newSql = InsertBefore(newSql, "FROM", $", {SqlSyntax.GetQuotedName("customPropData")}.{QuoteColumnName("customPropVal")} AS ordering "); // trailing space is important!

            // create the new sql
            sql = Sql(newSql, argsList.ToArray());

            // and order by the custom field
            // this original code means that an ascending sort would first expose all NULL values, ie items without a value
            return "ordering";

            // note: adding an extra sorting criteria on
            // "(CASE WHEN customPropData.customPropVal IS NULL THEN 1 ELSE 0 END")
            // would ensure that items without a value always come last, both in ASC and DESC-ending sorts
        }

        /// <summary>
        ///     Retrieves a page of content items, optionally filtering by parent, properties, and additional criteria.
        /// </summary>
        /// <param name="query">An optional query to filter content items by parent.</param>
        /// <param name="pageIndex">The zero-based index of the page to retrieve.</param>
        /// <param name="pageSize">The number of items per page.</param>
        /// <param name="totalRecords">When this method returns, contains the total number of records matching the query and filter.</param>
        /// <param name="propertyAliases">
        ///     The property aliases to load for each content item. If <c>null</c>, all properties are loaded. If an empty array, no custom properties are loaded.
        /// </param>
        /// <param name="filter">An optional additional query to further filter the content items.</param>
        /// <param name="ordering">Optional ordering information for the results.</param>
        /// <returns>An enumerable collection of <typeparamref name="TEntity"/> representing the content items for the specified page.</returns>
        public abstract IEnumerable<TEntity> GetPage(IQuery<TEntity>? query, long pageIndex, int pageSize, out long totalRecords, string[]? propertyAliases, IQuery<TEntity>? filter, Ordering? ordering);

        /// <summary>
        /// Checks the integrity of content nodes by validating their paths and levels, and optionally fixes detected inconsistencies.
        /// </summary>
        /// <param name="options">Specifies options for the integrity check, such as whether to automatically fix issues found.</param>
        /// <returns>
        /// A <see cref="ContentDataIntegrityReport"/> detailing any nodes with invalid paths or levels, and indicating which issues were fixed if applicable.
        /// </returns>
        public ContentDataIntegrityReport CheckDataIntegrity(ContentDataIntegrityReportOptions options)
        {
            var report = new Dictionary<int, ContentDataIntegrityReportEntry>();

            Sql<ISqlContext> sql = SqlContext.Sql()
                .Select<NodeDto>()
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId)
                .OrderBy<NodeDto>(x => x.Level, x => x.ParentId, x => x.SortOrder);

            var nodesToRebuild = new Dictionary<int, List<NodeDto>>();
            var validNodes = new Dictionary<int, NodeDto>();
            var rootIds = new[] { Constants.System.Root, Constants.System.RecycleBinContent, Constants.System.RecycleBinMedia };
            var currentParentIds = new HashSet<int>(rootIds);
            HashSet<int> prevParentIds = currentParentIds;
            var lastLevel = -1;

            // use a forward cursor (query)
            foreach (NodeDto? node in Database.Query<NodeDto>(sql))
            {
                if (node.Level != lastLevel)
                {
                    // changing levels
                    prevParentIds = currentParentIds;
                    currentParentIds = null;
                    lastLevel = node.Level;
                }

                if (currentParentIds == null)
                {
                    // we're reset
                    currentParentIds = new HashSet<int>();
                }

                currentParentIds.Add(node.NodeId);

                // paths parts without the roots
                var pathParts = node.Path.Split(Constants.CharArrays.Comma).Where(x => !rootIds.Contains(int.Parse(x, CultureInfo.InvariantCulture))).ToArray();

                if (!prevParentIds.Contains(node.ParentId))
                {
                    // invalid, this will be because the level is wrong (which prob means path is wrong too)
                    report.Add(node.NodeId, new ContentDataIntegrityReportEntry(ContentDataIntegrityReport.IssueType.InvalidPathAndLevelByParentId));
                    AppendNodeToFix(nodesToRebuild, node);
                }
                else if (pathParts.Length == 0)
                {
                    // invalid path
                    report.Add(node.NodeId, new ContentDataIntegrityReportEntry(ContentDataIntegrityReport.IssueType.InvalidPathEmpty));
                    AppendNodeToFix(nodesToRebuild, node);
                }
                else if (pathParts.Length != node.Level)
                {
                    // invalid, either path or level is wrong
                    report.Add(node.NodeId, new ContentDataIntegrityReportEntry(ContentDataIntegrityReport.IssueType.InvalidPathLevelMismatch));
                    AppendNodeToFix(nodesToRebuild, node);
                }
                else if (pathParts[pathParts.Length - 1] != node.NodeId.ToString())
                {
                    // invalid path
                    report.Add(node.NodeId, new ContentDataIntegrityReportEntry(ContentDataIntegrityReport.IssueType.InvalidPathById));
                    AppendNodeToFix(nodesToRebuild, node);
                }
                else if (!rootIds.Contains(node.ParentId) && pathParts[pathParts.Length - 2] != node.ParentId.ToString())
                {
                    // invalid path
                    report.Add(node.NodeId, new ContentDataIntegrityReportEntry(ContentDataIntegrityReport.IssueType.InvalidPathByParentId));
                    AppendNodeToFix(nodesToRebuild, node);
                }
                else
                {
                    // it's valid!

                    // don't track unless we are configured to fix
                    if (options.FixIssues)
                    {
                        validNodes.Add(node.NodeId, node);
                    }
                }
            }

            var updated = new List<NodeDto>();

            if (options.FixIssues)
            {
                // iterate all valid nodes to see if these are parents for invalid nodes
                foreach (var (nodeId, node) in validNodes)
                {
                    if (!nodesToRebuild.TryGetValue(nodeId, out List<NodeDto>? invalidNodes))
                    {
                        continue;
                    }

                    // now we can try to rebuild the invalid paths.
                    foreach (NodeDto invalidNode in invalidNodes)
                    {
                        invalidNode.Level = (short)(node.Level + 1);
                        invalidNode.Path = node.Path + "," + invalidNode.NodeId;
                        updated.Add(invalidNode);
                    }
                }

                foreach (NodeDto node in updated)
                {
                    Database.Update(node);
                    if (report.TryGetValue(node.NodeId, out ContentDataIntegrityReportEntry? entry))
                    {
                        entry.Fixed = true;
                    }
                }
            }

            return new ContentDataIntegrityReport(report);
        }

        private static void AppendNodeToFix(IDictionary<int, List<NodeDto>> nodesToRebuild, NodeDto node)
        {
            if (nodesToRebuild.TryGetValue(node.ParentId, out List<NodeDto>? childIds))
            {
                childIds.Add(node);
            }
            else
            {
                nodesToRebuild[node.ParentId] = new List<NodeDto> { node };
            }
        }

        // here, filter can be null and ordering cannot
        protected IEnumerable<TEntity> GetPage<TDto>(
            IQuery<TEntity>? query,
            long pageIndex,
            int pageSize,
            out long totalRecords,
            Func<List<TDto>, IEnumerable<TEntity>> mapDtos,
            Sql<ISqlContext>? filter,
            Ordering? ordering)
        {
            if (ordering == null)
            {
                throw new ArgumentNullException(nameof(ordering));
            }

            // start with base query, and apply the supplied IQuery
            if (query == null)
            {
                query = Query<TEntity>();
            }

            Sql<ISqlContext> sql = new SqlTranslator<TEntity>(GetBaseQuery(QueryType.Many), query).Translate();

            // sort and filter
            sql = PreparePageSql(sql, filter, ordering);

            // get a page of DTOs and the total count
            Page<TDto>? pagedResult = Database.Page<TDto>(pageIndex + 1, pageSize, sql);
            totalRecords = Convert.ToInt32(pagedResult.TotalItems);

            // map the DTOs and return
            return mapDtos(pagedResult.Items);
        }

        /// <summary>
        ///     Gets property collections for content items, loading all properties.
        /// </summary>
        protected IDictionary<int, PropertyCollection> GetPropertyCollections<T>(List<TempContent<T>> temps)
            where T : class, IContentBase
            => GetPropertyCollections(temps, propertyAliases: null);

        /// <summary>
        ///     Gets property collections for content items with optional property filtering.
        /// </summary>
        /// <param name="temps">The temporary content items.</param>
        /// <param name="propertyAliases">
        ///     The property aliases to load. If null, all properties are loaded.
        ///     If empty array, no custom properties are loaded.
        /// </param>
        protected IDictionary<int, PropertyCollection> GetPropertyCollections<T>(List<TempContent<T>> temps, string[]? propertyAliases)
            where T : class, IContentBase
        {
            var versions = new List<int>();
            foreach (TempContent<T> temp in temps)
            {
                versions.Add(temp.VersionId);
                if (temp.PublishedVersionId > 0)
                {
                    versions.Add(temp.PublishedVersionId);
                }
            }

            if (versions.Count == 0)
            {
                return new Dictionary<int, PropertyCollection>();
            }

            // If propertyAliases is an empty array, return empty property collections (no custom properties to load).
            if (propertyAliases is { Length: 0 })
            {
                return temps.ToDictionary(
                    temp => temp.VersionId,
                    _ => new PropertyCollection(new List<IProperty>()));
            }

            // TODO: This is a bugger of a query and I believe is the main issue with regards to SQL performance drain when querying content
            // which is done when rebuilding caches/indexes/etc... in bulk. We are using an "IN" query on umbracoPropertyData.VersionId
            // which then performs a Clustered Index Scan on PK_umbracoPropertyData which means it iterates the entire table which can be enormous!
            // especially if there are both a lot of content but worse if there is a lot of versions of that content.
            // So is it possible to return this property data without doing an index scan on PK_umbracoPropertyData and without iterating every row
            // in the table?

            List<PropertyDataDto> propertyDataDtos;

            // The property aliases are parameters of the same statement as each batch of version ids. If there are too many
            // to leave a useful batch size, load all properties instead, which includes the requested ones.
            if (propertyAliases is { Length: > 0 } && propertyAliases.Length <= Constants.Sql.MaxParameterCount / 2)
            {
                // Only specific properties are requested.
                // Filter by property alias at SQL level using INNER JOIN to PropertyTypeDto.
                propertyDataDtos = Database.FetchByGroups<PropertyDataDto, int>(versions, Constants.Sql.MaxParameterCount - propertyAliases.Length, batch =>
                    SqlContext.Sql()
                        .Select<PropertyDataDto>()
                        .From<PropertyDataDto>()
                        .InnerJoin<PropertyTypeDto>().On<PropertyDataDto, PropertyTypeDto>((pd, pt) => pd.PropertyTypeId == pt.Id)
                        .WhereIn<PropertyDataDto>(x => x.VersionId, batch)
                        .WhereIn<PropertyTypeDto>(x => x.Alias, propertyAliases))
                    .ToList();
            }
            else
            {
                // Get all properties (no filtering by property alias).
                // This provides the existing behavior from before property alias filtering was implemented.
                propertyDataDtos = Database.FetchByGroups<PropertyDataDto, int>(versions, Constants.Sql.MaxParameterCount, batch =>
                    SqlContext.Sql()
                        .Select<PropertyDataDto>()
                        .From<PropertyDataDto>()
                        .WhereIn<PropertyDataDto>(x => x.VersionId, batch))
                    .ToList();
            }

            // get PropertyDataDto distinct PropertyTypeDto
            var allPropertyTypeIds = propertyDataDtos.Select(x => x.PropertyTypeId).Distinct().ToList();
            IEnumerable<PropertyTypeDto> allPropertyTypeDtos = Database.FetchByGroups<PropertyTypeDto, int>(allPropertyTypeIds, Constants.Sql.MaxParameterCount, batch =>
                SqlContext.Sql()
                    .Select<PropertyTypeDto>(r => r.Select(x => x.DataTypeDto))
                    .From<PropertyTypeDto>()
                    .InnerJoin<DataTypeDto>().On<PropertyTypeDto, DataTypeDto>((left, right) => left.DataTypeId == right.NodeId)
                    .WhereIn<PropertyTypeDto>(x => x.Id, batch));

            // index the types for perfs, and assign to PropertyDataDto
            var indexedPropertyTypeDtos = allPropertyTypeDtos.ToDictionary(x => x.Id, x => x);
            foreach (PropertyDataDto a in propertyDataDtos)
            {
                a.PropertyTypeDto = indexedPropertyTypeDtos[a.PropertyTypeId];
            }

            // now we have
            // - the definitions
            // - all property data dtos
            // - tag editors (Actually ... no we don't since i removed that code, but we don't need them anyways it seems)
            // and we need to build the proper property collections
            return GetPropertyCollections(temps, propertyDataDtos);
        }

        private IDictionary<int, PropertyCollection> GetPropertyCollections<T>(List<TempContent<T>> temps, IEnumerable<PropertyDataDto> allPropertyDataDtos)
            where T : class, IContentBase
        {
            var result = new Dictionary<int, PropertyCollection>();
            var compositionPropertiesIndex = new Dictionary<int, IPropertyType[]>();

            // index PropertyDataDto per versionId for perfs
            // merge edited and published dtos
            var indexedPropertyDataDtos = new Dictionary<int, List<PropertyDataDto>>();
            foreach (PropertyDataDto dto in allPropertyDataDtos)
            {
                var versionId = dto.VersionId;
                if (indexedPropertyDataDtos.TryGetValue(versionId, out List<PropertyDataDto>? list) == false)
                {
                    indexedPropertyDataDtos[versionId] = list = new List<PropertyDataDto>();
                }

                list.Add(dto);
            }

            foreach (TempContent<T> temp in temps)
            {
                // compositionProperties is the property types for the entire composition
                // use an index for perfs
                if (temp.ContentType is null)
                {
                    continue;
                }

                if (compositionPropertiesIndex.TryGetValue(temp.ContentType.Id, out IPropertyType[]? compositionProperties) == false)
                {
                    compositionPropertiesIndex[temp.ContentType.Id] = compositionProperties = temp.ContentType.CompositionPropertyTypes.ToArray();
                }

                // map the list of PropertyDataDto to a list of Property
                var propertyDataDtos = new List<PropertyDataDto>();
                if (indexedPropertyDataDtos.TryGetValue(temp.VersionId, out List<PropertyDataDto>? propertyDataDtos1))
                {
                    propertyDataDtos.AddRange(propertyDataDtos1);

                    // dirty corner case
                    if (temp.VersionId == temp.PublishedVersionId)
                    {
                        propertyDataDtos.AddRange(propertyDataDtos1.Select(x => x.Clone(-1)));
                    }
                }

                if (temp.VersionId != temp.PublishedVersionId && indexedPropertyDataDtos.TryGetValue(temp.PublishedVersionId, out List<PropertyDataDto>? propertyDataDtos2))
                {
                    propertyDataDtos.AddRange(propertyDataDtos2);
                }

                var properties = PropertyFactory.BuildEntities(compositionProperties, propertyDataDtos, temp.PublishedVersionId, LanguageRepository).ToList();

                if (result.ContainsKey(temp.VersionId))
                {
                    if (ContentRepositoryBase.ThrowOnWarning)
                    {
                        throw new InvalidOperationException($"The query returned multiple property sets for content {temp.Id}, {temp.ContentType.Name}");
                    }

                    Logger.LogWarning("The query returned multiple property sets for content {ContentId}, {ContentTypeName}", temp.Id, temp.ContentType.Name);
                }

                result[temp.VersionId] = new PropertyCollection(properties);
            }

            return result;
        }

        protected string InsertBefore(Sql<ISqlContext> s, string atToken, string insert)
            => InsertBefore(s.SQL, atToken, insert);

        protected string InsertBefore(string s, string atToken, string insert)
        {
            var pos = s.InvariantIndexOf(atToken);
            if (pos < 0)
            {
                throw new Exception($"Could not find token \"{atToken}\".");
            }

            return s.Insert(pos, insert);
        }

        protected Sql<ISqlContext> InsertJoins(Sql<ISqlContext> sql, Sql<ISqlContext> joins)
        {
            var joinsSql = joins.SQL;
            var args = sql.Arguments;

            // merge args if any
            if (joins.Arguments.Length > 0)
            {
                var argsList = args.ToList();
                joinsSql = ParameterHelper.ProcessParams(joinsSql, joins.Arguments, argsList);
                args = argsList.ToArray();
            }

            return Sql(InsertBefore(sql.SQL, "WHERE", joinsSql), args);
        }

        private string GetAliasedField(string field, Sql sql)
        {
            // get alias, if aliased
            //
            // regex looks for pattern "([\w+].[\w+]) AS ([\w+])" ie "(field) AS (alias)"
            // and, if found & a group's field matches the field name, returns the alias
            //
            // so... if query contains "[umbracoNode].[nodeId] AS [umbracoNode__nodeId]"
            // then GetAliased for "[umbracoNode].[nodeId]" returns "[umbracoNode__nodeId]"
            MatchCollection matches = SqlContext.SqlSyntax.AliasRegex.Matches(sql.SQL);
            Match? match = matches.FirstOrDefault(m => m.Groups[1].ValueSpan.Equals(field, StringComparison.InvariantCultureIgnoreCase));
            return match == null ? field : match.Groups[2].Value;
        }

        protected string GetQuotedFieldName(string tableName, string fieldName)
        {
            return QuoteTableName(tableName) + "." + QuoteColumnName(fieldName);
        }

        #region UnitOfWork Notification

        /*
         * The reason why EntityRefreshNotification is published from the repository and not the service is because
         * the published state of the IContent must be "Publishing" when the event is raised for the cache to handle it correctly.
         * This state is changed half way through the repository method, meaning that if we publish the notification
         * after the state will be "Published" and the cache won't handle it correctly,
         * It wont call OnRepositoryRefreshed with the published flag set to true, the same is true for unpublishing
         * where it wont remove the entity from the nucache.
         * We can't publish the notification before calling Save method on the repository either,
         * because that method sets certain fields such as create date, update date, etc...
         */

        /// <summary>
        /// Publishes a notification, used to publish <see cref="EntityRefreshNotification{T}"/> for caching purposes.
        /// </summary>
#pragma warning disable CS0618 // Type or member is obsolete
        protected void OnUowRefreshedEntity(INotification notification) => _eventAggregator.Publish(notification);
#pragma warning restore CS0618 // Type or member is obsolete

#pragma warning disable CS0618 // Type or member is obsolete
        protected void OnUowRemovingEntity(IContentBase entity) => _eventAggregator.Publish(new ScopedEntityRemoveNotification(entity, new EventMessages()));
#pragma warning restore CS0618 // Type or member is obsolete
        #endregion

        #region Classes

        protected class TempContent
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="TempContent"/> class.
            /// </summary>
            /// <param name="id">The identifier of the content.</param>
            /// <param name="versionId">The version identifier of the content.</param>
            /// <param name="publishedVersionId">The published version identifier of the content.</param>
            /// <param name="contentType">The content type composition associated with the content.</param>
            public TempContent(int id, int versionId, int publishedVersionId, IContentTypeComposition? contentType)
            {
                Id = id;
                VersionId = versionId;
                PublishedVersionId = publishedVersionId;
                ContentType = contentType;
            }

            /// <summary>
            /// Gets or sets the identifier of the content.
            /// </summary>
            public int Id { get; set; }

            /// <summary>
            /// Gets or sets the version identifier of the content.
            /// </summary>
            public int VersionId { get; set; }

            /// <summary>
            /// Gets or sets the published version identifier of the content.
            /// </summary>
            public int PublishedVersionId { get; set; }

            /// <summary>
            /// Gets or sets the content type.
            /// </summary>
            public IContentTypeComposition? ContentType { get; set; }

            /// <summary>
            /// Gets or sets the identifier of the template 1 of the content.
            /// </summary>
            public int? Template1Id { get; set; }

            /// <summary>
            /// Gets or sets the identifier of the template 2 of the content.
            /// </summary>
            public int? Template2Id { get; set; }
        }

        protected class TempContent<T> : TempContent
            where T : class, IContentBase
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="TempContent{T}"/> class with the specified identifiers, content type, and content instance.
            /// </summary>
            /// <param name="id">The unique identifier of the content.</param>
            /// <param name="versionId">The unique identifier of the content version.</param>
            /// <param name="publishedVersionId">The unique identifier of the published version of the content.</param>
            /// <param name="contentType">The <see cref="IContentTypeComposition"/> associated with the content.</param>
            /// <param name="content">The content instance of type <typeparamref name="T"/>. Optional.</param>
            public TempContent(int id, int versionId, int publishedVersionId, IContentTypeComposition? contentType, T? content = null)
                : base(id, versionId, publishedVersionId, contentType)
            {
                Content = content;
            }

            /// <summary>
            /// Gets or sets the associated actual content.
            /// </summary>
            public T? Content { get; set; }
        }

        /// <summary>
        /// For Paging, repositories must support returning different query for the query type specified
        /// </summary>
        /// <param name="queryType"></param>
        /// <returns></returns>
        protected abstract Sql<ISqlContext> GetBaseQuery(QueryType queryType);

        #endregion

        #region Utilities

        protected virtual string? EnsureUniqueNodeName(int parentId, string? nodeName, int id = 0)
        {
            if (EnsureUniqueNaming is false)
            {
                return nodeName;
            }

            // Fetch only the siblings whose name can collide with nodeName (i.e. share its base
            // text), instead of every sibling under the parent. This is critical for flat trees
            // such as large media libraries, where "all siblings" could be the majority or all
            // of the entire library and the full fetch scales O(total items) on every write.
            // GetUniqueName still applies the authoritative uniqueness filter, so narrowing the
            // fetch to a superset of the names it cares about preserves behaviour.
            var prefix = SimilarNodeName.GetBaseText(nodeName);

            Sql<ISqlContext> sql = Sql()
                .Select<NodeDto>(x => Alias(x.NodeId, "id"), x => Alias(x.Text!, "name"))
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeObjectType == NodeObjectTypeId && x.ParentId == parentId)
                .Where<NodeDto>(x => x.Text!.StartsWith(prefix));

            List<SimilarNodeName> siblings = Database.Fetch<SimilarNodeName>(sql);

            return SimilarNodeName.GetUniqueName(siblings, id, nodeName);
        }

        private protected string? EnsureUniqueNodeName(int parentId, string? nodeName, int id, out List<SimilarNodeName> siblings)
        {
            SqlTemplate template = SqlContext.Templates.Get(
                Constants.SqlTemplates.VersionableRepository.EnsureUniqueNodeName,
                tsql => tsql
                    .Select<NodeDto>(x => Alias(x.NodeId, "id"), x => Alias(x.Text!, "name"))
                    .From<NodeDto>()
                    .Where<NodeDto>(x =>
                        x.NodeObjectType == SqlTemplate.Arg<Guid>("nodeObjectType") &&
                        x.ParentId == SqlTemplate.Arg<int>("parentId")));

            Sql<ISqlContext> sql = template.Sql(NodeObjectTypeId, parentId);
            siblings = Database.Fetch<SimilarNodeName>(sql);

            return SimilarNodeName.GetUniqueName(siblings, id, nodeName);
        }

        protected virtual bool SortorderExists(int parentId, int sortOrder)
        {
            SqlTemplate? template = SqlContext.Templates.Get(Constants.SqlTemplates.VersionableRepository.SortOrderExists, tsql => tsql
                .Select<NodeDto>(c => c.SortOrder)
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeObjectType == SqlTemplate.Arg<Guid>("nodeObjectType") &&
                x.ParentId == SqlTemplate.Arg<int>("parentId") &&
                x.SortOrder == SqlTemplate.Arg<int>("sortOrder")));

            Sql<ISqlContext> sql = template.Sql(NodeObjectTypeId, parentId, sortOrder);
            var result = Database.ExecuteScalar<int?>(sql);

            return result != null;
        }

        protected virtual int GetNewChildSortOrder(int parentId, int first)
        {
            SqlTemplate? template = SqlContext.Templates.Get(Constants.SqlTemplates.VersionableRepository.GetSortOrder, tsql => tsql
                .SelectMax<NodeDto>(c => c.SortOrder)
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeObjectType == SqlTemplate.Arg<Guid>("nodeObjectType") && x.ParentId == SqlTemplate.Arg<int>("parentId")));

            Sql<ISqlContext> sql = template.Sql(NodeObjectTypeId, parentId);
            var sortOrder = Database.ExecuteScalar<int?>(sql);

            return sortOrder + 1 ?? first;
        }

        protected virtual NodeDto GetParentNodeDto(int parentId)
        {
            SqlTemplate? template = SqlContext.Templates.Get(Constants.SqlTemplates.VersionableRepository.GetParentNode, tsql => tsql
                .Select<NodeDto>()
                .From<NodeDto>()
                .Where<NodeDto>(x => x.NodeId == SqlTemplate.Arg<int>("parentId")));

            Sql<ISqlContext> sql = template.Sql(parentId);
            NodeDto? nodeDto = Database.First<NodeDto>(sql);

            return nodeDto;
        }

        protected virtual int GetReservedId(Guid uniqueId)
        {
            SqlTemplate template = SqlContext.Templates.Get(Constants.SqlTemplates.VersionableRepository.GetReservedId, tsql => tsql
                .Select<NodeDto>(x => x.NodeId)
                .From<NodeDto>()
                .Where<NodeDto>(x => x.UniqueId == SqlTemplate.Arg<Guid>("uniqueId") && x.NodeObjectType == Constants.ObjectTypes.IdReservation));

            Sql<ISqlContext> sql = template.Sql(new { uniqueId });
            var id = Database.ExecuteScalar<int?>(sql);

            return id ?? 0;
        }

        #endregion

        #region Culture variations

        /// <summary>
        ///     Gets a value indicating whether the repository ensures that entities have unique names among their siblings.
        /// </summary>
        /// <remarks>
        ///     Default is to always ensure all entities have unique names.
        /// </remarks>
        protected virtual bool EnsureUniqueNaming { get; } = true;

        /// <summary>
        ///     Gets the SQL expression for the name of the current version in the culture joined by <see cref="LeftJoinCurrentVersionCultureVariation" />,
        ///     coalesced to the invariant name.
        /// </summary>
        protected string VariantNameSqlExpression
            => SqlContext.VisitDto<ContentVersionCultureVariationDto, NodeDto>((ccv, node) => ccv.Name ?? node.Text, "ccv").Sql;

        /// <summary>
        ///     Left joins the culture variation (aliased "ccv") of the current version (<see cref="ContentVersionDto" />) in the culture used for paging.
        /// </summary>
        /// <param name="sql">The SQL to add the join to.</param>
        /// <returns>The SQL with the join.</returns>
        /// <remarks>
        ///     The magic "[[[ISOCODE]]]" parameter value is replaced in <see cref="GetPage{TDto}" /> by the ordering culture.
        ///     Without an ordering culture the join matches nothing, and <see cref="VariantNameSqlExpression" /> falls back to the invariant name.
        /// </remarks>
        protected static Sql<ISqlContext> LeftJoinCurrentVersionCultureVariation(Sql<ISqlContext> sql)
            => sql
                .LeftJoin<ContentVersionCultureVariationDto>(
                    nested => nested.InnerJoin<LanguageDto>("lang")
                        .On<ContentVersionCultureVariationDto, LanguageDto>(
                            (ccv, lang) => ccv.LanguageId == lang.Id && lang.IsoCode == "[[[ISOCODE]]]",
                            "ccv",
                            "lang"),
                    "ccv")
                .On<ContentVersionDto, ContentVersionCultureVariationDto>(
                    (version, ccv) => version.Id == ccv.VersionId,
                    aliasRight: "ccv");

        /// <summary>
        ///     Maps the clauses of a paging filter to SQL, filtering on the variant name instead of the invariant name.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <returns>The filter SQL, or <c>null</c> if there is no filter.</returns>
        /// <remarks>
        ///     Requires the base query to include <see cref="LeftJoinCurrentVersionCultureVariation" />.
        /// </remarks>
        protected Sql<ISqlContext>? GetPageFilterSql(IQuery<TEntity>? filter)
        {
            if (filter is null)
            {
                return null;
            }

            // if the clause works on "name", we need to swap the field and use the variantName instead,
            // so that querying also works on variant content (for instance when searching a listview).
            var nameField = SqlContext.VisitModelField<TEntity>(x => x.Name);

            Sql<ISqlContext> filterSql = Sql();
            foreach (Tuple<string, object[]> filterClause in filter.GetWhereClauses())
            {
                // we cannot reference an aliased field in a WHERE clause, so have to repeat the expression here
                var clauseSql = filterClause.Item1.Replace(nameField, VariantNameSqlExpression);
                filterSql.Append($"AND ({clauseSql})", filterClause.Item2);
            }

            return filterSql;
        }

        /// <summary>
        ///     Retrieves the culture variations (name and date per culture) of the content versions for the specified temporary content items.
        /// </summary>
        /// <typeparam name="T">The type of content base entity.</typeparam>
        /// <param name="temps">The temporary content items whose variations should be retrieved.</param>
        /// <returns>A dictionary mapping version IDs to their list of culture variations.</returns>
        protected IDictionary<int, List<VersionCultureVariation>> GetVersionCultureVariations<T>(List<TempContent<T>> temps)
            where T : class, IContentBase
        {
            var versions = new List<int>();
            foreach (TempContent<T> temp in temps)
            {
                versions.Add(temp.VersionId);
                if (temp.PublishedVersionId > 0)
                {
                    versions.Add(temp.PublishedVersionId);
                }
            }

            if (versions.Count == 0)
            {
                return new Dictionary<int, List<VersionCultureVariation>>();
            }

            IEnumerable<ContentVersionCultureVariationDto> dtos =
                Database.FetchByGroups<ContentVersionCultureVariationDto, int>(
                    versions,
                    Constants.Sql.MaxParameterCount,
                    batch
                        => Sql()
                            .Select<ContentVersionCultureVariationDto>()
                            .From<ContentVersionCultureVariationDto>()
                            .WhereIn<ContentVersionCultureVariationDto>(x => x.VersionId, batch));

            var variations = new Dictionary<int, List<VersionCultureVariation>>();

            foreach (ContentVersionCultureVariationDto dto in dtos)
            {
                if (!variations.TryGetValue(dto.VersionId, out List<VersionCultureVariation>? variation))
                {
                    variations[dto.VersionId] = variation = new List<VersionCultureVariation>();
                }

                variation.Add(new VersionCultureVariation
                {
                    Culture = LanguageRepository.GetIsoCodeById(dto.LanguageId),
                    Name = dto.Name,
                    Date = dto.UpdateDate,
                });
            }

            return variations;
        }

        /// <summary>
        ///     Sets the culture names and dates of the current version of a content entity.
        /// </summary>
        /// <param name="content">The content entity to update.</param>
        /// <param name="variations">A dictionary mapping version IDs to their culture variations.</param>
        protected static void SetCultureInfos(IContentBase? content, IDictionary<int, List<VersionCultureVariation>> variations)
        {
            if (content is null || variations.TryGetValue(content.VersionId, out List<VersionCultureVariation>? variation) is false)
            {
                return;
            }

            foreach (VersionCultureVariation v in variation)
            {
                content.SetCultureInfo(v.Culture, v.Name, v.Date.EnsureUtc());
            }
        }

        /// <summary>
        ///     Loads the culture names and dates of the current version, for the culture variant items among the specified temporary content items.
        /// </summary>
        /// <typeparam name="T">The type of content base entity.</typeparam>
        /// <param name="temps">The temporary content items.</param>
        protected void LoadCultureInfos<T>(IEnumerable<TempContent<T>> temps)
            where T : class, IContentBase
        {
            var variantTemps = temps
                .Where(x => x.Content is not null && (x.ContentType?.VariesByCulture() ?? false))
                .ToList();
            if (variantTemps.Count == 0)
            {
                return;
            }

            IDictionary<int, List<VersionCultureVariation>> variations = GetVersionCultureVariations(variantTemps);
            foreach (TempContent<T> temp in variantTemps)
            {
                SetCultureInfos(temp.Content, variations);
            }
        }

        /// <summary>
        ///     Builds the culture variation DTOs for the current version of a content entity.
        /// </summary>
        /// <param name="content">The content entity.</param>
        /// <returns>One DTO per culture the entity has a name for.</returns>
        private protected IEnumerable<ContentVersionCultureVariationDto> GetCultureVariationDtos(TEntity content)
        {
            if (content.CultureInfos is null)
            {
                yield break;
            }

            foreach (ContentCultureInfos cultureInfo in content.CultureInfos)
            {
                yield return new ContentVersionCultureVariationDto
                {
                    VersionId = content.VersionId,
                    LanguageId =
                        LanguageRepository.GetIdByIsoCode(cultureInfo.Culture) ??
                        throw new InvalidOperationException("Not a valid culture."),
                    Culture = cultureInfo.Culture,
                    Name = cultureInfo.Name,
                    UpdateDate =
                        content.GetUpdateDate(cultureInfo.Culture) ?? DateTime.MinValue, // we *know* there is a value
                };
            }
        }

        /// <summary>
        ///     Replaces the culture variations stored for the current version of a content entity.
        /// </summary>
        /// <param name="content">The content entity.</param>
        protected void ReplaceCultureVariations(TEntity content)
        {
            Database.Execute(Sql()
                .Delete<ContentVersionCultureVariationDto>()
                .Where<ContentVersionCultureVariationDto>(x => x.VersionId == content.VersionId));

            if (content.CultureInfos?.Count > 0)
            {
                Database.BulkInsertRecords(GetCultureVariationDtos(content));
            }
        }

        /// <summary>
        ///     Ensures that a content entity has an invariant name, and that its invariant and culture names are unique among its siblings.
        /// </summary>
        /// <param name="content">The content entity.</param>
        /// <param name="cultureNameChanged">
        ///     An optional callback, invoked with the culture and the new name whenever a culture name is changed to make it unique.
        /// </param>
        protected void SanitizeNames(TEntity content, Action<string, string?>? cultureNameChanged = null)
        {
            // a content item *must* have an invariant name, else we cannot write the invariant rows (node, content version...)
            EnsureInvariantNameExists(content);

            content.Name = EnsureUniqueNodeName(content.ParentId, content.Name, content.Id);

            EnsureVariantNamesAreUnique(content, cultureNameChanged);
        }

        /// <summary>
        ///     Called during variant name uniqueness to allow subclasses to apply additional uniqueness checks
        ///     (e.g. URL segment collision detection). The default implementation returns the name unchanged.
        /// </summary>
        /// <param name="nodeName">The culture name, already unique among the sibling names.</param>
        /// <param name="nodeId">The identifier of the content item being named.</param>
        /// <param name="siblings">The names of the siblings in the culture.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The unique culture name.</returns>
        private protected virtual string? EnsureUniqueVariantName(
            string? nodeName, int nodeId, List<SimilarNodeName> siblings, string culture) => nodeName;

        private void EnsureInvariantNameExists(TEntity content)
        {
            if (content.ContentType.VariesByCulture())
            {
                // culture variant content must have at least one culture name, and the invariant name is
                // implicitly set from the default culture if it has a name, otherwise from any culture
                if (content.CultureInfos is null || content.CultureInfos.Count == 0)
                {
                    throw new InvalidOperationException("Cannot save content with an empty name.");
                }

                var defaultCulture = LanguageRepository.GetDefaultIsoCode();
                content.Name = defaultCulture != null && content.CultureInfos.TryGetValue(defaultCulture, out ContentCultureInfos cultureName)
                    ? cultureName.Name!
                    : content.CultureInfos[0].Name!;
            }
            else if (string.IsNullOrWhiteSpace(content.Name))
            {
                throw new InvalidOperationException("Cannot save content with an empty name.");
            }
        }

        private SqlTemplate SqlEnsureVariantNamesAreUnique => SqlContext.Templates.Get(
            "Umbraco.Core.DomainRepository.EnsureVariantNamesAreUnique", tsql => tsql
                .Select<ContentVersionCultureVariationDto>(x => x.Id, x => x.Name, x => x.LanguageId)
                .From<ContentVersionCultureVariationDto>()
                .InnerJoin<ContentVersionDto>()
                .On<ContentVersionDto, ContentVersionCultureVariationDto>(x => x.Id, x => x.VersionId)
                .InnerJoin<NodeDto>().On<NodeDto, ContentVersionDto>(x => x.NodeId, x => x.NodeId)
                .Where<ContentVersionDto>(x => x.Current == SqlTemplate.Arg<bool>("current"))
                .Where<NodeDto>(x => x.NodeObjectType == SqlTemplate.Arg<Guid>("nodeObjectType") &&
                                     x.ParentId == SqlTemplate.Arg<int>("parentId") &&
                                     x.NodeId != SqlTemplate.Arg<int>("id"))
                .OrderBy<ContentVersionCultureVariationDto>(x => x.LanguageId));

        private void EnsureVariantNamesAreUnique(TEntity content, Action<string, string?>? cultureNameChanged)
        {
            if (!EnsureUniqueNaming || !content.ContentType.VariesByCulture() || content.CultureInfos is null || content.CultureInfos.Count == 0)
            {
                return;
            }

            // get names per culture, at same level (ie all siblings)
            Sql<ISqlContext> sql = SqlEnsureVariantNamesAreUnique.Sql(true, NodeObjectTypeId, content.ParentId, content.Id);
            var names = Database.Fetch<CultureNodeName>(sql)
                .GroupBy(x => x.LanguageId)
                .ToDictionary(x => x.Key, x => x);

            if (names.Count == 0)
            {
                return;
            }

            // note: the code below means we are going to unique-ify every culture names, regardless
            // of whether the name has changed (ie the culture has been updated) - some saving culture
            // fr-FR could cause culture en-UK name to change - not sure that is clean
            foreach (ContentCultureInfos cultureInfo in content.CultureInfos)
            {
                var langId = LanguageRepository.GetIdByIsoCode(cultureInfo.Culture);
                if (!langId.HasValue)
                {
                    continue;
                }

                if (!names.TryGetValue(langId.Value, out IGrouping<int, CultureNodeName>? cultureNames))
                {
                    continue;
                }

                // get a unique name (literal duplicates first, then subclass-specific checks)
                List<SimilarNodeName> otherNames =
                    cultureNames.Select(x => new SimilarNodeName { Id = x.Id, Name = x.Name }).ToList();
                var uniqueName = SimilarNodeName.GetUniqueName(otherNames, content.Id, cultureInfo.Name);
                uniqueName = EnsureUniqueVariantName(uniqueName, content.Id, otherNames, cultureInfo.Culture);

                if (uniqueName == content.GetCultureName(cultureInfo.Culture))
                {
                    continue;
                }

                content.SetCultureName(uniqueName, cultureInfo.Culture);
                cultureNameChanged?.Invoke(cultureInfo.Culture, uniqueName);
            }
        }

        /// <summary>
        ///     Represents the name and date of a culture, for a content version.
        /// </summary>
        protected sealed class VersionCultureVariation
        {
            /// <summary>
            ///     Gets or sets the culture identifier (e.g., "en-US").
            /// </summary>
            public string? Culture { get; set; }

            /// <summary>
            ///     Gets or sets the name of the content in the culture.
            /// </summary>
            public string? Name { get; set; }

            /// <summary>
            ///     Gets or sets the date and time the culture was last updated.
            /// </summary>
            public DateTime Date { get; set; }
        }

        // ReSharper disable once ClassNeverInstantiated.Local
        private sealed class CultureNodeName
        {
            public int Id { get; set; }

            public string? Name { get; set; }

            public int LanguageId { get; set; }
        }

        #endregion

        #region Recycle bin

        /// <summary>
        /// Gets the unique identifier for the recycle bin associated with this repository.
        /// </summary>
        public abstract int RecycleBinId { get; }

        /// <inheritdoc />
        public void UpdateSortOrder(IReadOnlyList<int> orderedNodeIds)
        {
            if (orderedNodeIds.Count == 0)
            {
                return;
            }

            var nodeTable = SqlSyntax.GetQuotedTableName(NodeDto.TableName);
            var idColumn = SqlSyntax.GetQuotedColumnName(NodeDto.IdColumnName);
            var sortOrderColumn = SqlSyntax.GetQuotedColumnName(NodeDto.SortOrderColumnName);

            // Each node's new sort order is its position in the ordered collection.
            var ordered = orderedNodeIds
                .Select((id, sortOrder) => new KeyValuePair<int, int>(id, sortOrder))
                .ToList();

            // Two parameters per node (id + sort order), so batch to stay within the SQL Server parameter limit.
            foreach (IEnumerable<KeyValuePair<int, int>> group in ordered.InGroupsOf(Constants.Sql.MaxParameterCount / 2))
            {
                List<KeyValuePair<int, int>> groupList = group.ToList();
                var args = groupList.SelectMany(pair => new object[] { pair.Key, pair.Value }).ToArray();
                var whenClauses = string.Join(" ", groupList.Select((_, i) => $"WHEN @{i * 2} THEN @{(i * 2) + 1}"));
                var inClause = string.Join(", ", groupList.Select((_, i) => $"@{i * 2}"));

                var sql = $"UPDATE {nodeTable} SET {sortOrderColumn} = CASE {idColumn} {whenClauses} END WHERE {idColumn} IN ({inClause})";
                Database.Execute(sql, args);
            }
        }

        /// <summary>
        /// Gets all entities that are currently in the recycle bin.
        /// </summary>
        /// <returns>An enumerable collection of entities that are trashed.</returns>
        public virtual IEnumerable<TEntity> GetRecycleBin()
        {
            return Get(Query<TEntity>().Where(entity => entity.Trashed));
        }

        #endregion

        /// <summary>
        /// Inserts property values for the content entity
        /// </summary>
        /// <param name="entity"></param>
        /// <param name="publishedVersionId"></param>
        /// <param name="edited"></param>
        /// <param name="editedCultures"></param>
        /// <remarks>
        /// Used when creating a new entity
        /// </remarks>
        protected void InsertPropertyValues(TEntity entity, int publishedVersionId, out bool edited, out HashSet<string>? editedCultures)
        {
            // Persist the property data.
            var propertyDataDtos = PropertyFactory.BuildDtos(
                entity.ContentType.Variations,
                entity.VersionId,
                publishedVersionId,
                entity.Properties,
                LanguageRepository,
                PropertyEditors,
                out edited,
                out editedCultures).ToList();

            // Set sortable values for property editors that support custom sorting.
            SetEntitySortableValues(entity, propertyDataDtos);

            foreach (PropertyDataDto propertyDataDto in propertyDataDtos)
            {
                Database.Insert(propertyDataDto);
            }

            // TODO: we can speed this up: Use BulkInsert and then do one SELECT to re-retrieve the property data inserted with assigned IDs.
            // This is a perfect thing to benchmark with Benchmark.NET to compare perf between Nuget releases.
        }

        /// <summary>
        /// Used to atomically replace the property values for the entity version specified
        /// </summary>
        /// <param name="entity"></param>
        /// <param name="versionId"></param>
        /// <param name="publishedVersionId"></param>
        /// <param name="edited"></param>
        /// <param name="editedCultures"></param>

        protected void ReplacePropertyValues(TEntity entity, int versionId, int publishedVersionId, out bool edited, out HashSet<string>? editedCultures)
        {
            // Replace the property data.
            // Lookup the data to update with a UPDLOCK (using ForUpdate()) this is because we need to be atomic
            // and handle DB concurrency. Doing a clear and then re-insert is prone to concurrency issues.
            Sql<ISqlContext> propDataSql = SqlContext.Sql().Select("*").From<PropertyDataDto>().Where<PropertyDataDto>(x => x.VersionId == versionId).ForUpdate();
            List<PropertyDataDto>? existingPropData = Database.Fetch<PropertyDataDto>(propDataSql);
            var propertyTypeToPropertyData = new Dictionary<(int propertyTypeId, int versionId, int? languageId, string? segment), PropertyDataDto>();
            var existingPropDataIds = new List<int>();
            foreach (PropertyDataDto? p in existingPropData)
            {
                existingPropDataIds.Add(p.Id);
                propertyTypeToPropertyData[(p.PropertyTypeId, p.VersionId, p.LanguageId, p.Segment)] = p;
            }

            var propertyDataDtos = PropertyFactory.BuildDtos(entity.ContentType.Variations, entity.VersionId, publishedVersionId, entity.Properties, LanguageRepository, PropertyEditors, out edited, out editedCultures).ToList();

            // Set sortable values for property editors that support custom sorting.
            SetEntitySortableValues(entity, propertyDataDtos);

            var toUpdate = new List<PropertyDataDto>();
            var toInsert = new List<PropertyDataDto>();
            foreach (PropertyDataDto propertyDataDto in propertyDataDtos)
            {
                // Check if this already exists and update, else insert a new one
                if (propertyTypeToPropertyData.TryGetValue((propertyDataDto.PropertyTypeId, propertyDataDto.VersionId, propertyDataDto.LanguageId, propertyDataDto.Segment), out PropertyDataDto? propData))
                {
                    propertyDataDto.Id = propData.Id;
                    toUpdate.Add(propertyDataDto);
                }
                else
                {
                    toInsert.Add(propertyDataDto);
                }

                // track which ones have been processed
                existingPropDataIds.Remove(propertyDataDto.Id);
            }

            if (toUpdate.Count > 0)
            {
                var updateBatch = toUpdate
                    .Select(x => UpdateBatch.For(x))
                    .ToList();
                Database.UpdateBatch(updateBatch, new BatchOptions { BatchSize = 100 });
            }

            if (toInsert.Count > 0)
            {
                Database.InsertBulk(toInsert);
            }

            // For any remaining that haven't been processed they need to be deleted
            if (existingPropDataIds.Count > 0)
            {
                Database.Execute(SqlContext.Sql().Delete<PropertyDataDto>().WhereIn<PropertyDataDto>(x => x.Id, existingPropDataIds));
            }
        }
    }
}
