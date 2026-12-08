using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

/// <summary>
///     Provides a base class for async repositories of a content kind that keeps a row of its own per content
///     version, persisting that row alongside the shared content version row on
///     <see cref="AsyncContentRepositoryBase{TEntity,TRepository,TContentType,TJoinRow,TRow}" />.
/// </summary>
/// <typeparam name="TEntity">The content entity type.</typeparam>
/// <typeparam name="TRepository">The concrete repository type (self-referential, used for cache policy resolution).</typeparam>
/// <typeparam name="TContentType">The content type the entities are built against.</typeparam>
/// <typeparam name="TVersionDto">The EF Core DTO type for the entity-specific version rows.</typeparam>
/// <typeparam name="TJoinRow">The join shape the read queries are built on.</typeparam>
/// <typeparam name="TRow">The row shape entity assembly consumes.</typeparam>
internal abstract class AsyncVersionedContentRepositoryBase<TEntity, TRepository, TContentType, TVersionDto, TJoinRow, TRow>
    : AsyncContentRepositoryBase<TEntity, TRepository, TContentType, TJoinRow, TRow>
    where TEntity : class, IContentBase
    where TRepository : class, IRepository
    where TContentType : class, IContentTypeComposition
    where TVersionDto : class, IEntityVersionDto
    where TJoinRow : ContentJoinRow<TVersionDto>
    where TRow : ContentRow<TVersionDto>
{
    /// <summary>
    ///     Initializes a new instance of the
    ///     <see cref="AsyncVersionedContentRepositoryBase{TEntity,TRepository,TContentType,TVersionDto,TJoinRow,TRow}" />
    ///     class.
    /// </summary>
    /// <param name="scopeAccessor">The EF Core scope accessor.</param>
    /// <param name="appCaches">The application caches.</param>
    /// <param name="loggerFactory">
    ///     The logger factory used to create a logger for the correct closed generic type at runtime.
    /// </param>
    /// <param name="languageRepository">The language repository.</param>
    /// <param name="relationRepository">The relation repository.</param>
    /// <param name="relationTypeRepository">The relation type repository.</param>
    /// <param name="propertyEditors">The property editor collection.</param>
    /// <param name="dataValueReferenceFactories">The data value reference factory collection.</param>
    /// <param name="dataTypeService">The data type service.</param>
    /// <param name="eventAggregator">The event aggregator for unit-of-work notifications.</param>
    /// <param name="repositoryCacheVersionService">The repository cache version service.</param>
    /// <param name="cacheSyncService">The cache synchronization service.</param>
    /// <param name="contentTypeRepository">The content type repository used to resolve content types by ID.</param>
    /// <param name="idKeyMap">The id/key map, used to resolve data types for tag and sortable-value handling.</param>
    /// <param name="tagRepository">The tag repository, used to persist tag values for tag-enabled properties on save.</param>
    /// <param name="jsonSerializer">The JSON serializer, used to parse legacy JSON-stored tag values.</param>
    protected AsyncVersionedContentRepositoryBase(
        IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor,
        AppCaches appCaches,
        ILoggerFactory loggerFactory,
        ILanguageRepository languageRepository,
        IRelationRepository relationRepository,
        IRelationTypeRepository relationTypeRepository,
        PropertyEditorCollection propertyEditors,
        DataValueReferenceFactoryCollection dataValueReferenceFactories,
        IDataTypeService dataTypeService,
        IEventAggregator eventAggregator,
        IRepositoryCacheVersionService repositoryCacheVersionService,
        ICacheSyncService cacheSyncService,
        IAsyncContentTypeRepositoryBase<TContentType> contentTypeRepository,
        IIdKeyMap idKeyMap,
        ITagRepository tagRepository,
        IJsonSerializer jsonSerializer)
        : base(
            scopeAccessor,
            appCaches,
            loggerFactory,
            languageRepository,
            relationRepository,
            relationTypeRepository,
            propertyEditors,
            dataValueReferenceFactories,
            dataTypeService,
            eventAggregator,
            repositoryCacheVersionService,
            cacheSyncService,
            contentTypeRepository,
            idKeyMap,
            tagRepository,
            jsonSerializer)
    {
    }

    /// <summary>
    ///     Builds the entity-specific version row (<typeparamref name="TVersionDto" />) for the entity's current
    ///     version, from <see cref="IContentBase.VersionId" />. Called once the version id is assigned.
    /// </summary>
    /// <param name="entity">The domain entity whose current version is being persisted.</param>
    /// <param name="publishing">
    ///     Whether that version is being published as part of the same save; a kind without a published flag on its
    ///     version row ignores it.
    /// </param>
    /// <returns>The version row ready to be saved.</returns>
    protected abstract TVersionDto BuildEntityVersionRow(TEntity entity, bool publishing);

    /// <summary>
    ///     Writes every column of the entity-specific version row with the given id, from a row built by
    ///     <see cref="BuildEntityVersionRow" />. Issued as an update statement rather than a tracked save because the
    ///     same context may still track the instance the row was inserted from.
    /// </summary>
    /// <param name="db">The database context of the ambient scope.</param>
    /// <param name="entityVersion">The row carrying the id and the values to write.</param>
    protected abstract Task UpdateEntityVersionRowAsync(UmbracoDbContext db, TVersionDto entityVersion);

    /// <summary>
    ///     Inserts the row <see cref="BuildEntityVersionRow" /> builds for the version just inserted.
    /// </summary>
    /// <inheritdoc />
    protected sealed override async Task PersistNewEntityVersionAsync(UmbracoDbContext db, TEntity item, bool publishing)
    {
        db.Set<TVersionDto>().Add(BuildEntityVersionRow(item, publishing));
        await db.SaveChangesAsync();
    }

    /// <summary>
    ///     Writes the row <see cref="BuildEntityVersionRow" /> builds for the current version, through
    ///     <see cref="UpdateEntityVersionRowAsync" />.
    /// </summary>
    /// <inheritdoc />
    protected sealed override Task PersistUpdatedEntityVersionAsync(UmbracoDbContext db, TEntity item, bool publishing) =>
        UpdateEntityVersionRowAsync(db, BuildEntityVersionRow(item, publishing));

    /// <summary>
    ///     Deletes this kind's rows of the given versions.
    /// </summary>
    /// <inheritdoc />
    protected sealed override Task PersistDeletedEntityVersionsAsync(UmbracoDbContext db, IQueryable<int> versionIds) =>
        db.Set<TVersionDto>().Where(entityVersion => versionIds.Contains(entityVersion.Id)).ExecuteDeleteAsync();
}
