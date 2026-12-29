using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Exceptions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Generic base class for content type services that provides CRUD operations, validation,
/// composition handling, and container management for content types.
/// </summary>
/// <typeparam name="TRepository">The type of the content type repository.</typeparam>
/// <typeparam name="TItem">The type of content type.</typeparam>
public abstract class ContentTypeServiceBase<TRepository, TItem> : ContentTypeServiceBase, IContentTypeBaseService<TItem>
    where TRepository : IContentTypeRepositoryBase<TItem>
    where TItem : class, IContentTypeComposition
{
    private readonly IAuditService _auditService;
    private readonly IEntityContainerRepository _containerRepository;
    private readonly IEntityRepository _entityRepository;
    private readonly IEventAggregator _eventAggregator;
    private readonly IUserIdKeyResolver _userIdKeyResolver;
    private readonly ContentTypeFilterCollection _contentTypeFilters;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentTypeServiceBase{TRepository, TItem}"/> class.
    /// </summary>
    /// <param name="provider">The core scope provider.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="eventMessagesFactory">The event messages factory.</param>
    /// <param name="repository">The content type repository.</param>
    /// <param name="auditService">The audit service.</param>
    /// <param name="containerRepository">The entity container repository.</param>
    /// <param name="entityRepository">The entity repository.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    /// <param name="contentTypeFilters">The content type filter collection.</param>
    protected ContentTypeServiceBase(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        TRepository repository,
        IAuditService auditService,
        IEntityContainerRepository containerRepository,
        IEntityRepository entityRepository,
        IEventAggregator eventAggregator,
        IUserIdKeyResolver userIdKeyResolver,
        ContentTypeFilterCollection contentTypeFilters)
        : base(provider, loggerFactory, eventMessagesFactory)
    {
        Repository = repository;
        _auditService = auditService;
        _containerRepository = containerRepository;
        _entityRepository = entityRepository;
        _eventAggregator = eventAggregator;
        _userIdKeyResolver = userIdKeyResolver;
        _contentTypeFilters = contentTypeFilters;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ContentTypeServiceBase{TRepository, TItem}"/> class.
    /// </summary>
    /// <param name="provider">The core scope provider.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="eventMessagesFactory">The event messages factory.</param>
    /// <param name="repository">The content type repository.</param>
    /// <param name="auditRepository">The audit repository.</param>
    /// <param name="containerRepository">The entity container repository.</param>
    /// <param name="entityRepository">The entity repository.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="userIdKeyResolver">The user ID key resolver.</param>
    /// <param name="contentTypeFilters">The content type filter collection.</param>
    [Obsolete("Use the non-obsolete constructor instead. Scheduled for removal in Umbraco 19.")]
    protected ContentTypeServiceBase(
        ICoreScopeProvider provider,
        ILoggerFactory loggerFactory,
        IEventMessagesFactory eventMessagesFactory,
        TRepository repository,
        IAuditRepository auditRepository,
        IEntityContainerRepository containerRepository,
        IEntityRepository entityRepository,
        IEventAggregator eventAggregator,
        IUserIdKeyResolver userIdKeyResolver,
        ContentTypeFilterCollection contentTypeFilters)
        : this(
            provider,
            loggerFactory,
            eventMessagesFactory,
            repository,
            StaticServiceProvider.Instance.GetRequiredService<IAuditService>(),
            containerRepository,
            entityRepository,
            eventAggregator,
            userIdKeyResolver,
            contentTypeFilters)
    {
    }

    /// <summary>
    /// Gets the content type repository.
    /// </summary>
    protected TRepository Repository { get; }

    /// <summary>
    /// Gets the write lock IDs for this content type.
    /// </summary>
    protected abstract int[] WriteLockIds { get; }

    /// <summary>
    /// Gets the read lock IDs for this content type.
    /// </summary>
    protected abstract int[] ReadLockIds { get; }

    #region Notifications

    /// <summary>
    /// Gets a saving notification for a single content type item.
    /// </summary>
    /// <param name="item">The content type item being saved.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The saving notification.</returns>
    protected abstract SavingNotification<TItem> GetSavingNotification(TItem item, EventMessages eventMessages);

    /// <summary>
    /// Gets a saving notification for multiple content type items.
    /// </summary>
    /// <param name="items">The content type items being saved.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The saving notification.</returns>
    protected abstract SavingNotification<TItem> GetSavingNotification(IEnumerable<TItem> items, EventMessages eventMessages);

    /// <summary>
    /// Gets a saved notification for a single content type item.
    /// </summary>
    /// <param name="item">The content type item that was saved.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The saved notification.</returns>
    protected abstract SavedNotification<TItem> GetSavedNotification(TItem item, EventMessages eventMessages);

    /// <summary>
    /// Gets a saved notification for multiple content type items.
    /// </summary>
    /// <param name="items">The content type items that were saved.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The saved notification.</returns>
    protected abstract SavedNotification<TItem> GetSavedNotification(IEnumerable<TItem> items, EventMessages eventMessages);

    /// <summary>
    /// Gets a deleting notification for a single content type item.
    /// </summary>
    /// <param name="item">The content type item being deleted.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The deleting notification.</returns>
    protected abstract DeletingNotification<TItem> GetDeletingNotification(TItem item, EventMessages eventMessages);

    /// <summary>
    /// Gets a deleting notification for multiple content type items.
    /// </summary>
    /// <param name="items">The content type items being deleted.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The deleting notification.</returns>
    protected abstract DeletingNotification<TItem> GetDeletingNotification(IEnumerable<TItem> items, EventMessages eventMessages);

    /// <summary>
    /// Gets a deleted notification for multiple content type items.
    /// </summary>
    /// <param name="items">The content type items that were deleted.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The deleted notification.</returns>
    protected abstract DeletedNotification<TItem> GetDeletedNotification(IEnumerable<TItem> items, EventMessages eventMessages);

    /// <summary>
    /// Gets a moving notification for a content type item.
    /// </summary>
    /// <param name="moveInfo">The move event information.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The moving notification.</returns>
    protected abstract MovingNotification<TItem> GetMovingNotification(MoveEventInfo<TItem> moveInfo, EventMessages eventMessages);

    /// <summary>
    /// Gets a moved notification for multiple content type items.
    /// </summary>
    /// <param name="moveInfo">The collection of move event information.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The moved notification.</returns>
    protected abstract MovedNotification<TItem> GetMovedNotification(IEnumerable<MoveEventInfo<TItem>> moveInfo, EventMessages eventMessages);

    /// <summary>
    /// Gets a content type changed notification.
    /// </summary>
    /// <param name="changes">The collection of content type changes.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The content type changed notification.</returns>
    protected abstract ContentTypeChangeNotification<TItem> GetContentTypeChangedNotification(IEnumerable<ContentTypeChange<TItem>> changes, EventMessages eventMessages);

    /// <summary>
    /// Gets a content type refreshed notification that is published within the transaction.
    /// </summary>
    /// <param name="changes">The collection of content type changes.</param>
    /// <param name="eventMessages">The event messages.</param>
    /// <returns>The content type refreshed notification.</returns>
    /// <remarks>
    /// This notification is identical to GetContentTypeChangedNotification, however it needs to be a different notification type
    /// because it's published within the transaction. The purpose of this notification being published within the transaction
    /// is so that listeners can perform database operations from within the same transaction and guarantee data consistency
    /// so that if anything goes wrong the entire transaction can be rolled back. This is used by Nucache.
    /// </remarks>
    protected abstract ContentTypeRefreshNotification<TItem> GetContentTypeRefreshedNotification(IEnumerable<ContentTypeChange<TItem>> changes, EventMessages eventMessages);

    #endregion

    #region Validation

    /// <inheritdoc />
    public Attempt<string[]?> ValidateComposition(TItem? compo)
    {
        try
        {
            using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
            {
                scope.ReadLock(ReadLockIds);
                ValidateLocked(compo!);
            }

            return Attempt<string[]?>.Succeed();
        }
        catch (InvalidCompositionException ex)
        {
            return Attempt.Fail(ex.PropertyTypeAliases, ex);
        }
    }

    /// <summary>
    /// Validates a content type composition for conflicts within a lock context.
    /// </summary>
    /// <param name="compositionContentType">The content type to validate.</param>
    /// <exception cref="InvalidCompositionException">Thrown when the composition is invalid.</exception>
    /// <remarks>
    /// Performs business-level validation of the composition, to ensure it is safe to save. For example, a property
    /// may have been added with an alias that doesn't conflict with the type's compositions but does conflict with a
    /// type that composes it, or a composition may have been added whose properties conflict with a type that composes
    /// this one.
    /// </remarks>
    protected void ValidateLocked(TItem compositionContentType)
    {
        // Load every stored type of this kind, to find the types related to the saved one.
        IContentTypeComposition[] allContentTypes = Repository.GetMany(Array.Empty<int>()).Cast<IContentTypeComposition>().ToArray();

        // Find the types the saved type composes, directly or through another composition.
        IEnumerable<string> compositionAliases = compositionContentType.CompositionAliases();
        IEnumerable<IContentTypeComposition> compositions = allContentTypes.Where(x => compositionAliases.Any(y => x.Alias.Equals(y)));

        // Gather the aliases of the saved type's own properties.
        var propertyTypeAliases = compositionContentType.PropertyTypes.Select(x => x.Alias).ToArray();

        // Map each of the saved type's own group aliases to its kind of container (a tab or a group).
        var propertyGroupAliases = compositionContentType.PropertyGroups.ToDictionary(x => x.Alias, x => x.Type, StringComparer.InvariantCultureIgnoreCase);

        // Find the types that compose the saved type directly.
        IEnumerable<IContentTypeComposition> composingTypes = allContentTypes.Where(x => x.ContentTypeComposition.Any(y => y.Id == compositionContentType.Id));

        // Store the types the saved type composes, the types that compose it, and those types' other compositions.
        // Use a comparer that compares types by ID, so a type reached through more than one route is only stored once.
        var dependencies = new HashSet<IContentTypeComposition>(
            compositions,
            new DelegateEqualityComparer<IContentTypeComposition>((x, y) => x?.Id == y?.Id, x => x.Id));

        // Start from the types that compose the saved type directly. A stack is used, rather than recursion, so the types
        // that compose those can be added as they are found.
        var stack = new Stack<IContentTypeComposition>();
        foreach (IContentTypeComposition composingType in composingTypes)
        {
            stack.Push(composingType);
        }

        // Walk up through every type that composes the saved type, directly or through another type, adding each one to
        // the dependencies along with its other compositions and everything they compose. Those types end up with the
        // saved type's properties alongside their own and their other compositions', so any of those could conflict with the
        // saved type's.
        while (stack.Count > 0)
        {
            IContentTypeComposition composingType = stack.Pop();
            dependencies.Add(composingType);

            foreach (IContentTypeComposition otherComposition in composingType.ContentTypeComposition)
            {
                if (otherComposition.Id == compositionContentType.Id || otherComposition.Alias.Equals(compositionContentType.Alias))
                {
                    continue;
                }

                dependencies.Add(otherComposition);

                // The other composition's own compositions end up on the composing type too.
                IEnumerable<string> otherCompositionGraph = otherComposition.CompositionAliases();
                foreach (IContentTypeComposition c in allContentTypes.Where(x => otherCompositionGraph.Any(y => x.Alias.Equals(y, StringComparison.InvariantCultureIgnoreCase))))
                {
                    dependencies.Add(c);
                }
            }

            // Queue the types that compose this one, so their compositions are added too.
            foreach (IContentTypeComposition c in allContentTypes.Where(x => x.ContentTypeComposition.Any(y => y.Id == composingType.Id)))
            {
                stack.Push(c);
            }
        }

        // Gather the aliases of all the properties the saved type has, its own and those from its compositions.
        var compositionPropertyTypeAliases = compositionContentType.CompositionPropertyTypes.Select(x => x.Alias).ToArray();

        // Gather the aliases of every type the saved type composes, directly or through another composition.
        var compositionAliasSet = new HashSet<string>(compositionAliases, StringComparer.InvariantCultureIgnoreCase);

        var duplicatePropertyTypeAliases = new List<string>();
        var invalidPropertyGroupAliases = new List<string>();

        // Each dependency's properties and groups end up on a content type together with the saved type's: on the saved
        // type itself, or on a type that composes it. Collect every property alias that would then appear twice, and
        // every group alias that is used for a different kind of container (a tab and a group), so the save can be
        // rejected with all the conflicts before anything is written.
        foreach (IContentTypeComposition dependency in dependencies)
        {
            if (dependency.Id == compositionContentType.Id)
            {
                continue;
            }

            IContentTypeComposition? contentTypeDependency = allContentTypes.FirstOrDefault(x => x.Alias.Equals(dependency.Alias, StringComparison.InvariantCultureIgnoreCase));
            if (contentTypeDependency == null)
            {
                continue;
            }

            // A dependency that the saved type composes is checked against the saved type's own properties only. The full set
            // of the saved type's properties already includes this dependency's properties, so checking against it would
            // report every one of them as a duplicate.
            // Any other dependency is a type that composes the saved type, or another composition of such a type. That
            // type ends up with all of the saved type's properties, so the dependency is checked against all of them.
            string[] aliasesToCheck = compositionAliasSet.Contains(contentTypeDependency.Alias) ? propertyTypeAliases : compositionPropertyTypeAliases;
            duplicatePropertyTypeAliases.AddRange(contentTypeDependency.PropertyTypes.Select(x => x.Alias).Intersect(aliasesToCheck, StringComparer.InvariantCultureIgnoreCase));
            invalidPropertyGroupAliases.AddRange(contentTypeDependency.PropertyGroups.Where(x => propertyGroupAliases.TryGetValue(x.Alias, out PropertyGroupType type) && type != x.Type).Select(x => x.Alias));
        }

        // If any conflicts were found, throw an exception with all the conflicting aliases.
        if (duplicatePropertyTypeAliases.Count > 0 || invalidPropertyGroupAliases.Count > 0)
        {
            throw new InvalidCompositionException(compositionContentType.Alias, null, duplicatePropertyTypeAliases.Distinct().ToArray(), invalidPropertyGroupAliases.Distinct().ToArray());
        }
    }

    #endregion

    #region Composition

    /// <summary>
    /// Composes the content type changes for the specified content types by analyzing what properties
    /// have changed and determining the impact on related content types.
    /// </summary>
    /// <param name="contentTypes">The content types to analyze for changes.</param>
    /// <returns>A collection of content type changes indicating which types were affected and how.</returns>
    internal IEnumerable<ContentTypeChange<TItem>> ComposeContentTypeChanges(params TItem[] contentTypes)
    {
        // find all content types impacted by the changes,
        // - content type alias changed
        // - content type property removed, added, or alias changed
        // - content type composition removed or added (not testing if composition had properties...)
        // - content type variation changed
        // - property type variation changed
        //
        // because these are the changes that alter the set of property types a content type exposes,
        // and so the set exposed by every content type that derives from it

        // note
        // this is meant to run *after* uow.Commit() so must use WasPropertyDirty() everywhere
        // instead of IsPropertyDirty() since dirty properties have been reset already

        var changes = new List<ContentTypeChange<TItem>>();

        // Shared by every content type in the batch, so a deriving type reached from more than one of them is
        // the same instance each time, and AddChange merges its changes into a single entry.
        ILookup<int, TItem>? directReferencingTypes = null;

        // Track which types genuinely need a raw cmsContentNu rebuild vs. which only had a property removed.
        // A type can appear via more than one path (e.g. a batch save touching a composition, where the same
        // type is both saved directly and returned by the composition traversal as a different instance), so we
        // key these by Id — not entity reference — and resolve the RawDataUnaffected flag once at the end: it is only
        // safe when *nothing* required a rebuild for that Id.
        var rebuildRequiredIds = new HashSet<int>();
        var rawDataUnaffectedCandidateIds = new HashSet<int>();

        foreach (TItem contentType in contentTypes)
        {
            var dirty = (IRememberBeingDirty)contentType;

            // skip new content types
            // TODO: This used to be WasPropertyDirty("HasIdentity") but i don't think that actually worked for detecting new entities this does seem to work properly
            var isNewContentType = dirty.WasPropertyDirty("Id");
            if (isNewContentType)
            {
                AddChange(changes, contentType, ContentTypeChangeTypes.Create);
                continue;
            }

            // alias change?
            var hasAliasChanged = dirty.WasPropertyDirty("Alias");

            // existing property alias change?
            var hasAnyPropertyChangedAlias = contentType.PropertyTypes.Any(propertyType =>
            {
                // skip new properties
                // TODO: This used to be WasPropertyDirty("HasIdentity") but i don't think that actually worked for detecting new entities this does seem to work properly
                var isNewProperty = propertyType.WasPropertyDirty("Id");
                if (isNewProperty)
                {
                    return false;
                }

                // alias change?
                return propertyType.WasPropertyDirty("Alias");
            });

            // removed properties?
            var hasAnyPropertyBeenRemoved = dirty.WasPropertyDirty("HasPropertyTypeBeenRemoved");

            // removed compositions?
            var hasAnyCompositionBeenRemoved = dirty.WasPropertyDirty("HasCompositionTypeBeenRemoved");

            // variation changed?
            var hasContentTypeVariationChanged = dirty.WasPropertyDirty("Variations");

            // property variation change?
            var hasAnyPropertyVariationChanged = contentType.WasPropertyTypeVariationChanged();

            // A composition change dirties the composition collection (add or remove). Both directions change the
            // set of properties this content type - and every type composed of or inheriting from it - exposes, so
            // it is a main-impact change that must refresh this type and its descendants. Whether it also needs a
            // raw cmsContentNu rebuild is decided separately below: an addition on its own does not (its aliases
            // have no stored values yet), but a removal - or an addition that reintroduces a just-removed alias -
            // does. See the rawDataAffected calculation.
            var hasCompositionChanged = dirty.WasPropertyDirty("ContentTypeComposition");

            // added properties?
            var hasAnyPropertyBeenAdded = contentType.PropertyTypes.Any(propertyType => propertyType.WasPropertyDirty("Id"));

            // main impact on properties?
            var hasPropertyMainImpact = hasContentTypeVariationChanged || hasAnyPropertyVariationChanged
                                                                       || hasAnyCompositionBeenRemoved || hasAnyPropertyBeenRemoved || hasAnyPropertyChangedAlias
                                                                       || hasCompositionChanged;

            // The raw cmsContentNu blob is keyed by property alias, so a structural change only requires a
            // rebuild when it re-keys existing stored values or lets a stale value resolve to a different
            // property. It does NOT when the only structural change is:
            //  - a property removal - the orphaned value simply stops resolving and is never read again, or
            //  - a composition being added - its new aliases have no stored value yet.
            // In those cases clearing the converted content cache is enough (the content type cache is
            // refreshed regardless). An alias or variation change, a composition removal, or a property
            // removal combined with a composition change (which can reintroduce the removed alias behind a
            // different property type) all re-key or revive stored values and therefore need a rebuild.
            var rawDataAffected =
                hasAliasChanged ||
                hasAnyPropertyChangedAlias ||
                hasContentTypeVariationChanged ||
                hasAnyPropertyVariationChanged ||
                hasAnyCompositionBeenRemoved ||
                (hasAnyPropertyBeenRemoved && hasCompositionChanged);
            var rawDataUnaffected = rawDataAffected is false;

            if (hasAliasChanged || hasPropertyMainImpact)
            {
                // add that one, as a main change
                AddChange(changes, contentType, ContentTypeChangeTypes.RefreshMain);
                (rawDataUnaffected ? rawDataUnaffectedCandidateIds : rebuildRequiredIds).Add(contentType.Id);

                // Add VariationChanged flag if content type variation changed.
                // This is used by DocumentUrlService to rebuild URL cache with correct languageId.
                if (hasContentTypeVariationChanged)
                {
                    AddChange(changes, contentType, ContentTypeChangeTypes.VariationChanged);
                }
            }
            else
            {
                // add that one, as an other change
                AddChange(changes, contentType, ContentTypeChangeTypes.RefreshOther);
            }

            // A content type that derives from this one - through composition or inheritance, at any depth -
            // resolves its published content type from this one's alias and property types, so any change to
            // either has to refresh the whole closure beneath it. Left stale, a deriving type keeps projecting
            // content through a property set the content type no longer has, and keeps reporting the old alias
            // from its composition aliases (which IPublishedContent.IsComposedOf reads).
            if (hasPropertyMainImpact || hasAnyPropertyBeenAdded || hasAliasChanged)
            {
                directReferencingTypes ??= GetDirectReferencingTypes();
                foreach (TItem c in GetComposedOfTransitive(contentType.Id, directReferencingTypes))
                {
                    if (hasPropertyMainImpact)
                    {
                        // Deriving types inherit the same property change, so they share its rebuild requirement.
                        AddChange(changes, c, ContentTypeChangeTypes.RefreshMain);
                        (rawDataUnaffected ? rawDataUnaffectedCandidateIds : rebuildRequiredIds).Add(c.Id);
                    }
                    else
                    {
                        // Neither a property addition nor a content type alias change re-keys anything the
                        // deriving types have stored - the added alias has no value yet, and the stored blob is
                        // keyed by property alias, not content type alias. They only need their content type and
                        // converted content caches cleared, not a rebuild.
                        AddChange(changes, c, ContentTypeChangeTypes.RefreshOther);
                    }
                }
            }
        }

        // Flag the raw data as unaffected only for types that were never independently marked as needing a
        // rebuild. RawDataUnaffected supplements RefreshMain, so only apply it to entries that already carry
        // RefreshMain — a batch save can emit a separate RefreshOther-only entry for the same Id, which must
        // not be flagged.
        foreach (ContentTypeChange<TItem> change in changes)
        {
            if (change.ChangeTypes.HasType(ContentTypeChangeTypes.RefreshMain)
                && rawDataUnaffectedCandidateIds.Contains(change.Item.Id)
                && rebuildRequiredIds.Contains(change.Item.Id) is false)
            {
                change.ChangeTypes |= ContentTypeChangeTypes.RawDataUnaffected;
            }
        }

        return changes;
    }

    /// <summary>
    /// Adds a content type change to the collection, merging change types if the content type already exists in the collection.
    /// </summary>
    /// <param name="changes">The collection of changes to add to.</param>
    /// <param name="contentType">The content type that changed.</param>
    /// <param name="changeTypes">The types of changes that occurred.</param>
    /// <remarks>Ensures the changes collection contains no duplicates by merging change types.</remarks>
    private static void AddChange(ICollection<ContentTypeChange<TItem>> changes, TItem contentType, ContentTypeChangeTypes changeTypes)
    {
        ContentTypeChange<TItem>? change = changes.FirstOrDefault(x => x.Item == contentType);
        if (change == null)
        {
            changes.Add(new ContentTypeChange<TItem>(contentType, changeTypes));
            return;
        }

        change.ChangeTypes |= changeTypes;
    }

    #endregion

    #region Get, Has, Is, Count

    /// <inheritdoc />
    IContentTypeComposition? IContentTypeBaseService.Get(int id)
    {
        return Get(id);
    }

    /// <inheritdoc />
    public TItem? Get(int id)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.Get(id);
    }

    /// <inheritdoc />
    public TItem? Get(string alias)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.Get(alias);
    }

    /// <inheritdoc />
    public TItem? Get(Guid id)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.Get(id);
    }

    /// <inheritdoc />
    public Task<TItem?> GetAsync(Guid guid) => Task.FromResult(Get(guid));

    /// <inheritdoc />
    public IEnumerable<TItem> GetAll()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.GetMany(Array.Empty<Guid>());
    }

    /// <inheritdoc />
    public IEnumerable<TItem> GetMany(params int[] ids)
    {
        if (ids.Any() is false)
        {
            return Enumerable.Empty<TItem>();
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.GetMany(ids);
    }

    /// <inheritdoc />
    public IEnumerable<TItem> GetMany(IEnumerable<Guid>? ids)
    {
        if (ids is null || ids.Any() is false)
        {
            return Enumerable.Empty<TItem>();
        }

        using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
        {
            scope.ReadLock(ReadLockIds);
            return Repository.GetMany(ids.ToArray());
        }
    }

    /// <inheritdoc />
    public IEnumerable<TItem> GetChildren(int id)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        IQuery<TItem> query = Query<TItem>().Where(x => x.ParentId == id);
        return Repository.Get(query);
    }

    /// <inheritdoc />
    public IEnumerable<TItem> GetChildren(Guid id)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        TItem? found = Get(id);
        if (found == null)
        {
            return Enumerable.Empty<TItem>();
        }

        IQuery<TItem> query = Query<TItem>().Where(x => x.ParentId == found.Id);
        return Repository.Get(query);
    }

    /// <inheritdoc />
    public bool HasChildren(int id)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        IQuery<TItem> query = Query<TItem>().Where(x => x.ParentId == id);
        var count = Repository.Count(query);
        return count > 0;
    }

    /// <inheritdoc />
    public bool HasChildren(Guid id)
    {
        using (ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true))
        {
            scope.ReadLock(ReadLockIds);
            TItem? found = Get(id);
            if (found == null)
            {
                return false;
            }

            IQuery<TItem> query = Query<TItem>().Where(x => x.ParentId == found.Id);
            var count = Repository.Count(query);
            return count > 0;
        }
    }

    /// <summary>
    /// Determines whether the content item with the specified path exists underneath a list view content item.
    /// </summary>
    /// <param name="contentPath">The path of the content item to check.</param>
    /// <returns><c>true</c> if the content item exists underneath a list view; otherwise, <c>false</c>.</returns>
    public bool HasContainerInPath(string contentPath)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        // can use same repo for both content and media
        return Repository.HasContainerInPath(contentPath);
    }

    /// <summary>
    /// Checks whether any of the specified content items exist underneath a list view content item.
    /// </summary>
    /// <param name="ids">The IDs of the content items to check.</param>
    /// <returns><c>true</c> if any of the content items exist underneath a list view; otherwise, <c>false</c>.</returns>
    public bool HasContainerInPath(params int[] ids)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        // can use same repo for both content and media
        return Repository.HasContainerInPath(ids);
    }

    /// <inheritdoc />
    public IEnumerable<TItem> GetDescendants(int id, bool andSelf)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);

        var descendants = new List<TItem>();
        if (andSelf)
        {
            TItem? self = Repository.Get(id);
            if (self is not null)
            {
                descendants.Add(self);
            }
        }

        var ids = new Stack<int>();
        ids.Push(id);

        while (ids.Count > 0)
        {
            var i = ids.Pop();
            IQuery<TItem> query = Query<TItem>().Where(x => x.ParentId == i);
            TItem[]? result = Repository.Get(query).ToArray();

            if (result is not null)
            {
                foreach (TItem c in result)
                {
                    descendants.Add(c);
                    ids.Push(c.Id);
                }
            }
        }

        return descendants.ToArray();
    }

    /// <inheritdoc />
    public IEnumerable<TItem> GetComposedOf(int id, IEnumerable<TItem> all) =>
        all.Where(x => x.ContentTypeComposition.Any(y => y.Id == id));

    /// <inheritdoc />
    public IEnumerable<TItem> GetComposedOf(int id)
    {
        // GetAll is cheap, repository has a full dataset cache policy
        // TODO: still, because it uses the cache, race conditions!
        IEnumerable<TItem> allContentTypes = GetAll();
        return GetComposedOf(id, allContentTypes);
    }

    /// <summary>
    /// Builds a lookup from each content type id to the content types that directly reference it as a composition
    /// (or as the content type they inherit from).
    /// </summary>
    /// <returns>The lookup of directly referencing content types, keyed by referenced content type id.</returns>
    /// <remarks>
    /// Every call takes a fresh snapshot of all content types, and the full dataset cache policy deep clones each
    /// of them, so build this once per unit of work and share it.
    /// </remarks>
    private ILookup<int, TItem> GetDirectReferencingTypes() =>
        GetAll()
            .SelectMany(
                contentType => contentType.ContentTypeComposition,
                (contentType, referenced) => (ReferencedId: referenced.Id, ContentType: contentType))
            .ToLookup(x => x.ReferencedId, x => x.ContentType);

    /// <summary>
    /// Gets every content type whose effective property set derives from the specified content type, directly
    /// or indirectly.
    /// </summary>
    /// <param name="id">The identifier of the content type.</param>
    /// <param name="directReferencingTypes">
    /// The content types that directly reference each content type, as built by
    /// <see cref="GetDirectReferencingTypes" />.
    /// </param>
    /// <returns>The content types deriving from the specified content type.</returns>
    /// <remarks>
    /// Inheritance is stored as composition, so a single traversal of the composition graph covers both axes.
    /// It has to be transitive because a content type resolves both its property types and its composition
    /// aliases recursively through its compositions (see
    /// <see cref="IContentTypeComposition.CompositionPropertyTypes" /> and
    /// <see cref="IContentTypeComposition.CompositionAliases()" />), so a change to one content type is a change
    /// to everything deriving from it, not just to its direct consumers.
    /// </remarks>
    private static TItem[] GetComposedOfTransitive(int id, ILookup<int, TItem> directReferencingTypes)
    {
        var composedOf = new Dictionary<int, TItem>();
        var remaining = new Stack<int>();
        remaining.Push(id);

        while (remaining.Count > 0)
        {
            foreach (TItem contentType in directReferencingTypes[remaining.Pop()])
            {
                // TryAdd doubles as the guard against cycles in the composition graph
                if (composedOf.TryAdd(contentType.Id, contentType) is false)
                {
                    continue;
                }

                remaining.Push(contentType.Id);
            }
        }

        return [.. composedOf.Values];
    }

    /// <inheritdoc />
    public int Count()
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.Count(Query<TItem>());
    }

    /// <inheritdoc />
    public bool HasContentNodes(int id)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds);
        return Repository.HasContentNodes(id);
    }

    #endregion

    #region Save

    /// <inheritdoc />
    public async Task SaveAsync(TItem item, Guid performingUserKey)
    {
        var userId = await _userIdKeyResolver.GetAsync(performingUserKey);
        Save(item, userId);
    }

    /// <inheritdoc />
    public void Save(TItem? item, int userId = Constants.Security.SuperUserId)
    {
        if (item is null)
        {
            return;
        }

        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        EventMessages eventMessages = EventMessagesFactory.Get();
        SavingNotification<TItem> savingNotification = GetSavingNotification(item, eventMessages);
#pragma warning disable CS0618 // Type or member is obsolete
        if (scope.Notifications.PublishCancelable(savingNotification))
#pragma warning restore CS0618 // Type or member is obsolete
        {
            scope.Complete();
            return;
        }

        if (string.IsNullOrWhiteSpace(item.Name))
        {
            throw new ArgumentException("Cannot save item with empty name.");
        }

        if (item.Name != null && item.Name.Length > Constants.Validation.MaxNameLength)
        {
            throw new InvalidOperationException($"Name cannot be more than {Constants.Validation.MaxNameLength} characters in length.");
        }

        scope.WriteLock(WriteLockIds);

        // validate the DAG transform, within the lock
        ValidateLocked(item); // throws if invalid

        item.CreatorId = userId;
        if (item.Description == string.Empty)
        {
            item.Description = null;
        }

        Repository.Save(item); // also updates content/media/member items

        // figure out impacted content types
        ContentTypeChange<TItem>[] changes = ComposeContentTypeChanges(item).ToArray();

        // Publish this in scope, see comment at GetContentTypeRefreshedNotification for more info.
#pragma warning disable CS0618 // Type or member is obsolete
        _eventAggregator.Publish(GetContentTypeRefreshedNotification(changes, eventMessages));
#pragma warning restore CS0618 // Type or member is obsolete

        scope.Notifications.Publish(GetContentTypeChangedNotification(changes, eventMessages));

        SavedNotification<TItem> savedNotification = GetSavedNotification(item, eventMessages);
        savedNotification.WithStateFrom(savingNotification);
        scope.Notifications.Publish(savedNotification);

        Audit(AuditType.Save, userId, item.Id);
        scope.Complete();
    }

    /// <inheritdoc />
    public void Save(IEnumerable<TItem> items, int userId = Constants.Security.SuperUserId)
    {
        TItem[] itemsA = items.ToArray();

        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            EventMessages eventMessages = EventMessagesFactory.Get();
            SavingNotification<TItem> savingNotification = GetSavingNotification(itemsA, eventMessages);
#pragma warning disable CS0618 // Type or member is obsolete
            if (scope.Notifications.PublishCancelable(savingNotification))
#pragma warning restore CS0618 // Type or member is obsolete
            {
                scope.Complete();
                return;
            }

            scope.WriteLock(WriteLockIds);

            // all-or-nothing, validate them all first
            foreach (TItem contentType in itemsA)
            {
                ValidateLocked(contentType); // throws if invalid
            }
            foreach (TItem contentType in itemsA)
            {
                contentType.CreatorId = userId;
                if (contentType.Description == string.Empty)
                {
                    contentType.Description = null;
                }

                Repository.Save(contentType);
            }

            // figure out impacted content types
            ContentTypeChange<TItem>[] changes = ComposeContentTypeChanges(itemsA).ToArray();

            // Publish this in scope, see comment at GetContentTypeRefreshedNotification for more info.
#pragma warning disable CS0618 // Type or member is obsolete
            _eventAggregator.Publish(GetContentTypeRefreshedNotification(changes, eventMessages));
#pragma warning restore CS0618 // Type or member is obsolete

            scope.Notifications.Publish(GetContentTypeChangedNotification(changes, eventMessages));

            SavedNotification<TItem> savedNotification = GetSavedNotification(itemsA, eventMessages);
            savedNotification.WithStateFrom(savingNotification);
            scope.Notifications.Publish(savedNotification);

            Audit(AuditType.Save, userId, -1);
            scope.Complete();
        }
    }

    /// <inheritdoc />
    public async Task<Attempt<ContentTypeOperationStatus>> CreateAsync(TItem item, Guid performingUserKey) => await InternalSaveAsync(item, performingUserKey);

    /// <inheritdoc />
    public async Task<Attempt<ContentTypeOperationStatus>> UpdateAsync(TItem item, Guid performingUserKey) => await InternalSaveAsync(item, performingUserKey);

    /// <summary>
    /// Internal implementation of the save operation with validation and notifications.
    /// </summary>
    /// <param name="item">The content type to save.</param>
    /// <param name="performingUserKey">The unique identifier of the user performing the operation.</param>
    /// <returns>An attempt indicating the operation status.</returns>
    private async Task<Attempt<ContentTypeOperationStatus>> InternalSaveAsync(TItem item, Guid performingUserKey)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();
        EventMessages eventMessages = EventMessagesFactory.Get();

        Attempt<ContentTypeOperationStatus> validationAttempt = ValidateCommon(item);
        if (validationAttempt.Success is false)
        {
            scope.Complete();
            return Attempt.Fail(validationAttempt.Result);
        }

        SavingNotification<TItem> savingNotification = GetSavingNotification(item, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(savingNotification))
        {
            scope.Complete();
            return Attempt.Fail(ContentTypeOperationStatus.CancelledByNotification);
        }

        scope.WriteLock(WriteLockIds);

        // validate the DAG transform, within the lock
        ValidateLocked(item); // throws if invalid

        int userId = await _userIdKeyResolver.GetAsync(performingUserKey);
        item.CreatorId = userId;
        if (item.Description == string.Empty)
        {
            item.Description = null;
        }

        Repository.Save(item); // also updates content/media/member items

        // figure out impacted content types
        ContentTypeChange<TItem>[] changes = ComposeContentTypeChanges(item).ToArray();

        // Publish this in scope, see comment at GetContentTypeRefreshedNotification for more info.
        await _eventAggregator.PublishAsync(GetContentTypeRefreshedNotification(changes, eventMessages));

        scope.Notifications.Publish(GetContentTypeChangedNotification(changes, eventMessages));

        SavedNotification<TItem> savedNotification = GetSavedNotification(item, eventMessages);
        savedNotification.WithStateFrom(savingNotification);
        scope.Notifications.Publish(savedNotification);

        Audit(AuditType.Save, userId, item.Id);
        scope.Complete();

        return Attempt.Succeed(ContentTypeOperationStatus.Success);
    }

    /// <summary>
    /// Validates common properties of a content type.
    /// </summary>
    /// <param name="item">The content type to validate.</param>
    /// <returns>An attempt indicating the validation result.</returns>
    private Attempt<ContentTypeOperationStatus> ValidateCommon(TItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Name))
        {
            return Attempt.Fail(ContentTypeOperationStatus.NameCannotBeEmpty);
        }

        if (item.Name.Length > Constants.Validation.MaxNameLength)
        {
            return Attempt.Fail(ContentTypeOperationStatus.NameTooLong);
        }

        return Attempt.Succeed(ContentTypeOperationStatus.Success);
    }

    #endregion

    #region Delete

    /// <inheritdoc />
    public async Task<ContentTypeOperationStatus> DeleteAsync(Guid key, Guid performingUserKey)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope();

        int performingUserId = await _userIdKeyResolver.GetAsync(performingUserKey);

        TItem? item = await GetAsync(key);

        if (item is null)
        {
            scope.Complete();
            return ContentTypeOperationStatus.NotFound;
        }

        if (CanDelete(item) is false)
        {
            scope.Complete();
            return ContentTypeOperationStatus.NotAllowed;
        }

        EventMessages eventMessages = EventMessagesFactory.Get();
        DeletingNotification<TItem> deletingNotification = GetDeletingNotification(item, eventMessages);
        if (await scope.Notifications.PublishCancelableAsync(deletingNotification))
        {
            scope.Complete();
            return ContentTypeOperationStatus.CancelledByNotification;
        }

        await PerformDeleteAsync(scope, item, deletingNotification, eventMessages, performingUserId);

        scope.Complete();
        return ContentTypeOperationStatus.Success;
    }

    /// <inheritdoc />
    public void Delete(TItem item, int userId = Constants.Security.SuperUserId)
    {
        if (CanDelete(item) is false)
        {
            throw new InvalidOperationException("The item was not allowed to be deleted");
        }

        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            EventMessages eventMessages = EventMessagesFactory.Get();
            DeletingNotification<TItem> deletingNotification = GetDeletingNotification(item, eventMessages);
#pragma warning disable CS0618 // Type or member is obsolete
            if (scope.Notifications.PublishCancelable(deletingNotification))
#pragma warning restore CS0618 // Type or member is obsolete
            {
                scope.Complete();
                return;
            }

            PerformDelete(scope, item, deletingNotification, eventMessages, userId);

            scope.Complete();
        }
    }

    private void PerformDelete(ICoreScope scope, TItem item, DeletingNotification<TItem> deletingNotification, EventMessages eventMessages, int userId)
    {
        (TItem[] descendantsAndSelf, ContentTypeChange<TItem>[] changes) = DeleteLocked(scope, item, eventMessages);

        // Publish this in scope, see comment at GetContentTypeRefreshedNotification for more info.
#pragma warning disable CS0618 // Type or member is obsolete
        _eventAggregator.Publish(GetContentTypeRefreshedNotification(changes, eventMessages));
#pragma warning restore CS0618 // Type or member is obsolete

        PublishDeleted(scope, item, descendantsAndSelf, changes, deletingNotification, eventMessages, userId);
    }

    private async Task PerformDeleteAsync(ICoreScope scope, TItem item, DeletingNotification<TItem> deletingNotification, EventMessages eventMessages, int userId)
    {
        (TItem[] descendantsAndSelf, ContentTypeChange<TItem>[] changes) = DeleteLocked(scope, item, eventMessages);

        // Publish this in scope, see comment at GetContentTypeRefreshedNotification for more info.
        await _eventAggregator.PublishAsync(GetContentTypeRefreshedNotification(changes, eventMessages));

        PublishDeleted(scope, item, descendantsAndSelf, changes, deletingNotification, eventMessages, userId);
    }

    private (TItem[] DescendantsAndSelf, ContentTypeChange<TItem>[] Changes) DeleteLocked(ICoreScope scope, TItem item, EventMessages eventMessages)
    {
        scope.WriteLock(WriteLockIds);

        TItem[] descendantsAndSelf = GetDescendants(item.Id, true).ToArray();

        // all impacted (through composition) probably lose some properties
        // don't try to be too clever here, just report them all
        // do this before anything is deleted
        TItem[] changed = descendantsAndSelf.SelectMany(xx => GetComposedOf(xx.Id))
            .Distinct()
            .Except(descendantsAndSelf)
            .ToArray();

        DeleteItemsOfTypes(descendantsAndSelf.Select(x => x.Id));

        // remove references to this content type from other content types
        IEnumerable<TItem> referenceToAllowedContentTypes = GetAll().Where(q => q.AllowedContentTypes?.Any(p => p.Key == item.Key) ?? false);
        foreach (TItem reference in referenceToAllowedContentTypes)
        {
            reference.AllowedContentTypes = reference.AllowedContentTypes?.Where(p => p.Key != item.Key);
            var changedRef = new List<ContentTypeChange<TItem>>() { new ContentTypeChange<TItem>(reference, ContentTypeChangeTypes.RefreshMain) };
            scope.Notifications.Publish(GetContentTypeChangedNotification(changedRef, eventMessages));
        }

        // finally delete the content type
        // - recursively deletes all descendants
        // - deletes all associated property data
        //  (contents of any descendant type have been deleted but
        //   contents of any composed (impacted) type remain but
        //   need to have their property data cleared)
        Repository.Delete(item);

        ContentTypeChange<TItem>[] changes = descendantsAndSelf.Select(x => new ContentTypeChange<TItem>(x, ContentTypeChangeTypes.Remove))
            .Concat(changed.Select(x => new ContentTypeChange<TItem>(x, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RefreshOther)))
            .ToArray();

        return (descendantsAndSelf, changes);
    }

    private void PublishDeleted(ICoreScope scope, TItem item, TItem[] descendantsAndSelf, ContentTypeChange<TItem>[] changes, DeletingNotification<TItem> deletingNotification, EventMessages eventMessages, int userId)
    {
        scope.Notifications.Publish(GetContentTypeChangedNotification(changes, eventMessages));

        DeletedNotification<TItem> deletedNotification = GetDeletedNotification(descendantsAndSelf.DistinctBy(x => x.Id), eventMessages);
        deletedNotification.WithStateFrom(deletingNotification);
        scope.Notifications.Publish(deletedNotification);

        Audit(AuditType.Delete, userId, item.Id);
    }

    /// <inheritdoc />
    public void Delete(IEnumerable<TItem> items, int userId = Constants.Security.SuperUserId)
    {
        TItem[] itemsA = items.ToArray();
        if (itemsA.All(CanDelete) is false)
        {
            throw new InvalidOperationException("One or more items were not allowed to be deleted");
        }

        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            EventMessages eventMessages = EventMessagesFactory.Get();
            DeletingNotification<TItem> deletingNotification = GetDeletingNotification(itemsA, eventMessages);
#pragma warning disable CS0618 // Type or member is obsolete
            if (scope.Notifications.PublishCancelable(deletingNotification))
#pragma warning restore CS0618 // Type or member is obsolete
            {
                scope.Complete();
                return;
            }

            scope.WriteLock(WriteLockIds);

            // all descendants are going to be deleted
            TItem[] allDescendantsAndSelf = itemsA.SelectMany(xx => GetDescendants(xx.Id, true)).DistinctBy(x => x.Id).ToArray();
            TItem[] deleted = allDescendantsAndSelf;

            // all impacted (through composition) probably lose some properties
            // don't try to be too clever here, just report them all
            // do this before anything is deleted
            TItem[] changed = allDescendantsAndSelf.SelectMany(x => GetComposedOf(x.Id))
                .Distinct()
                .Except(allDescendantsAndSelf)
                .ToArray();

            // delete content
            DeleteItemsOfTypes(allDescendantsAndSelf.Select(x => x.Id));

            // finally delete the content types
            // (see notes in overload)
            foreach (TItem item in itemsA)
            {
                Repository.Delete(item);
            }

            ContentTypeChange<TItem>[] changes = allDescendantsAndSelf.Select(x => new ContentTypeChange<TItem>(x, ContentTypeChangeTypes.Remove))
                .Concat(changed.Select(x => new ContentTypeChange<TItem>(x, ContentTypeChangeTypes.RefreshMain | ContentTypeChangeTypes.RefreshOther)))
                .ToArray();

            // Publish this in scope, see comment at GetContentTypeRefreshedNotification for more info.
#pragma warning disable CS0618 // Type or member is obsolete
            _eventAggregator.Publish(GetContentTypeRefreshedNotification(changes, eventMessages));
#pragma warning restore CS0618 // Type or member is obsolete

            scope.Notifications.Publish(GetContentTypeChangedNotification(changes, eventMessages));

            DeletedNotification<TItem> deletedNotification = GetDeletedNotification(deleted.DistinctBy(x => x.Id), eventMessages);
            deletedNotification.WithStateFrom(deletingNotification);
            scope.Notifications.Publish(deletedNotification);

            Audit(AuditType.Delete, userId, -1);
            scope.Complete();
        }
    }

    /// <summary>
    /// Deletes content items of the specified types.
    /// </summary>
    /// <param name="typeIds">The type IDs whose content should be deleted.</param>
    protected abstract void DeleteItemsOfTypes(IEnumerable<int> typeIds);

    /// <summary>
    /// Determines whether the specified content type can be deleted.
    /// </summary>
    /// <param name="item">The content type to check.</param>
    /// <returns><c>true</c> if the content type can be deleted; otherwise, <c>false</c>.</returns>
    protected virtual bool CanDelete(TItem item) => true;

    #endregion

    #region Copy

    /// <summary>
    /// Copies the specified content type to a new content type with the specified alias and name.
    /// </summary>
    /// <param name="original">The original content type to copy.</param>
    /// <param name="alias">The alias for the new content type.</param>
    /// <param name="name">The name for the new content type.</param>
    /// <param name="parentId">The parent identifier for the new content type. Use -1 for root.</param>
    /// <returns>The newly created content type copy.</returns>
    [Obsolete("Please use CopyAsync. Scheduled for removal in Umbraco 18.")]
    public TItem Copy(TItem original, string alias, string name, int parentId = -1)
    {
        TItem? parent = null;
        if (parentId > 0)
        {
            parent = Get(parentId);
            if (parent == null)
            {
                throw new InvalidOperationException("Could not find parent with id " + parentId);
            }
        }
        return Copy(original, alias, name, parent);
    }

    /// <summary>
    /// Copies the specified content type to a new content type with the specified alias, name, and parent.
    /// </summary>
    /// <param name="original">The original content type to copy.</param>
    /// <param name="alias">The alias for the new content type.</param>
    /// <param name="name">The name for the new content type.</param>
    /// <param name="parent">The parent content type for the new content type. Use null for root.</param>
    /// <returns>The newly created content type copy.</returns>
    [Obsolete("Please use CopyAsync. Scheduled for removal in Umbraco 18.")]
    public TItem Copy(TItem original, string alias, string name, TItem? parent)
    {
        if (original == null)
        {
            throw new ArgumentNullException(nameof(original));
        }

        if (alias == null)
        {
            throw new ArgumentNullException(nameof(alias));
        }

        if (string.IsNullOrWhiteSpace(alias))
        {
            throw new ArgumentException("Value can't be empty or consist only of white-space characters.", nameof(alias));
        }

        if (parent != null && parent.HasIdentity == false)
        {
            throw new InvalidOperationException("Parent must have an identity.");
        }

        // this is illegal
        //var originalb = (ContentTypeCompositionBase)original;
        // but we *know* it has to be a ContentTypeCompositionBase anyways
        var originalb = (ContentTypeCompositionBase) (object) original;
        var clone = (TItem) (object) originalb.DeepCloneWithResetIdentities(alias);

        clone.Name = name;

        //remove all composition that is not it's current alias
        var compositionAliases = clone.CompositionAliases().Except(new[] { alias }).ToList();
        foreach (var a in CollectionsMarshal.AsSpan(compositionAliases))
        {
            clone.RemoveContentType(a);
        }

        //if a parent is specified set it's composition and parent
        if (parent != null)
        {
            //add a new parent composition
            clone.AddContentType(parent);
            clone.ParentId = parent.Id;
        }
        else
        {
            //set to root
            clone.ParentId = -1;
        }

        Save(clone);
        return clone;
    }

    /// <summary>
    /// Copies a content type to a specified container.
    /// </summary>
    /// <param name="copying">The content type to copy.</param>
    /// <param name="containerId">The identifier of the target container. Use -1 for root.</param>
    /// <returns>An attempt result containing the operation status and the copied content type.</returns>
    [Obsolete("Please use CopyAsync. Scheduled for removal in Umbraco 18.")]
    public Attempt<OperationResult<MoveOperationStatusType, TItem>?> Copy(TItem copying, int containerId)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();

        TItem copy;
        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            scope.WriteLock(WriteLockIds);

            try
            {
                if (containerId > 0)
                {
                    EntityContainer? container = _containerRepository?.Get(containerId);
                    if (container == null)
                    {
                        throw new DataOperationException<MoveOperationStatusType>(MoveOperationStatusType.FailedParentNotFound); // causes rollback
                    }
                }

                var alias = Repository.GetUniqueAlias(copying.Alias);

                // this is illegal
                //var copyingb = (ContentTypeCompositionBase) copying;
                // but we *know* it has to be a ContentTypeCompositionBase anyways

                var copyingb = copying;
                copy = (TItem)copyingb.DeepCloneWithResetIdentities(alias);

                copy.Name = copy.Name + " (copy)"; // might not be unique

                // if it has a parent, and the parent is a content type, unplug composition
                // all other compositions remain in place in the copied content type
                if (copy.ParentId > 0)
                {
                    TItem? parent = Repository.Get(copy.ParentId);
                    if (parent != null)
                    {
                        copy.RemoveContentType(parent.Alias);
                    }
                }

                copy.ParentId = containerId;

                SavingNotification<TItem> savingNotification = GetSavingNotification(copy, eventMessages);
                if (scope.Notifications.PublishCancelable(savingNotification))
                {
                    scope.Complete();
                    return OperationResult.Attempt.Fail(MoveOperationStatusType.FailedCancelledByEvent, eventMessages, copy);
                }

                Repository.Save(copy);

                ContentTypeChange<TItem>[] changes = ComposeContentTypeChanges(copy).ToArray();

                _eventAggregator.Publish(GetContentTypeRefreshedNotification(changes, eventMessages));
                scope.Notifications.Publish(GetContentTypeChangedNotification(changes, eventMessages));

                SavedNotification<TItem> savedNotification = GetSavedNotification(copy, eventMessages);
                savedNotification.WithStateFrom(savingNotification);
                scope.Notifications.Publish(savedNotification);

                scope.Complete();
            }
            catch (DataOperationException<MoveOperationStatusType> ex)
            {
                return OperationResult.Attempt.Fail<MoveOperationStatusType, TItem>(ex.Operation, eventMessages); // causes rollback
            }
        }

        return OperationResult.Attempt.Succeed(MoveOperationStatusType.Success, eventMessages, copy);
    }

    /// <inheritdoc />
    public async Task<Attempt<TItem?, ContentTypeStructureOperationStatus>> CopyAsync(Guid key, Guid? containerKey)
    {
        TItem? toCopy = await GetAsync(key);
        if (toCopy is null)
        {
            return Attempt.FailWithStatus(ContentTypeStructureOperationStatus.NotFound, toCopy);
        }

        var containerId = GetContainerOrRootId(containerKey);

        if (containerId is null)
        {
            return Attempt.FailWithStatus<TItem?, ContentTypeStructureOperationStatus>(ContentTypeStructureOperationStatus.ContainerNotFound, toCopy);
        }

        // using obsolete method for version control while it still exists
        Attempt<OperationResult<MoveOperationStatusType, TItem>?> result = Copy(toCopy, containerId.Value);

        return MapStatusTypeToAttempt(result.Result?.Entity, result.Result?.Result);
    }

    /// <summary>
    /// Gets the container ID from a container key, or returns the root ID if no key is specified.
    /// </summary>
    /// <param name="containerKey">The container key, or <c>null</c> for root.</param>
    /// <returns>The container ID, or <c>null</c> if the container was not found.</returns>
    private int? GetContainerOrRootId(Guid? containerKey)
    {
        if (containerKey is null)
        {
            return Constants.System.Root;
        }

        EntityContainer? container = GetContainer(containerKey.Value);
        return container?.Id;
    }

    /// <summary>
    /// Maps a move operation status type to a content type structure operation status attempt.
    /// </summary>
    /// <param name="item">The content type item.</param>
    /// <param name="resultStatus">The move operation result status.</param>
    /// <returns>An attempt with the mapped status.</returns>
    private Attempt<TItem?, ContentTypeStructureOperationStatus> MapStatusTypeToAttempt(TItem? item, MoveOperationStatusType? resultStatus) =>
        resultStatus switch
        {
            MoveOperationStatusType.Success => Attempt.SucceedWithStatus(ContentTypeStructureOperationStatus.Success, item),
            MoveOperationStatusType.FailedParentNotFound => Attempt.FailWithStatus(ContentTypeStructureOperationStatus.ContainerNotFound, item),
            MoveOperationStatusType.FailedCancelledByEvent => Attempt.FailWithStatus(ContentTypeStructureOperationStatus.CancelledByNotification, item),
            MoveOperationStatusType.FailedNotAllowedByPath => Attempt.FailWithStatus(ContentTypeStructureOperationStatus.NotAllowedByPath, item),
            _ => throw new NotImplementedException($"{nameof(ContentTypeStructureOperationStatus)} does not map to a corresponding {nameof(MoveOperationStatusType)}")
        };

    #endregion

    #region Move

    /// <summary>
    /// Moves a content type to a specified container.
    /// </summary>
    /// <param name="moving">The content type to move.</param>
    /// <param name="containerId">The identifier of the target container. Use -1 for root.</param>
    /// <returns>An attempt result containing the operation status.</returns>
    [Obsolete("Please use MoveAsync. Scheduled for removal in Umbraco 18.")]
    public Attempt<OperationResult<MoveOperationStatusType>?> Move(TItem moving, int containerId)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();
        if (moving.ParentId == containerId)
        {
            return OperationResult.Attempt.Succeed(MoveOperationStatusType.Success, eventMessages);
        }

        var moveInfo = new List<MoveEventInfo<TItem>>();
        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            var moveEventInfo = new MoveEventInfo<TItem>(moving, moving.Path, containerId);
            MovingNotification<TItem> movingNotification = GetMovingNotification(moveEventInfo, eventMessages);
            if (scope.Notifications.PublishCancelable(movingNotification))
            {
                scope.Complete();
                return OperationResult.Attempt.Fail(MoveOperationStatusType.FailedCancelledByEvent, eventMessages);
            }

            scope.WriteLock(WriteLockIds); // also for containers

            try
            {
                EntityContainer? container = null;
                if (containerId > 0)
                {
                    container = _containerRepository?.Get(containerId);
                    if (container == null)
                    {
                        throw new DataOperationException<MoveOperationStatusType>(MoveOperationStatusType.FailedParentNotFound); // causes rollback
                    }
                }
                moveInfo.AddRange(Repository.Move(moving, container!));
                scope.Complete();
            }
            catch (DataOperationException<MoveOperationStatusType> ex)
            {
                scope.Complete();
                return OperationResult.Attempt.Fail(ex.Operation, eventMessages);
            }

            // note: not raising any Changed event here because moving a content type under another container
            // has no impact on the published content types - would be entirely different if we were to support
            // moving a content type under another content type.
            MovedNotification<TItem> movedNotification = GetMovedNotification(moveInfo, eventMessages);
            movedNotification.WithStateFrom(movingNotification);
            scope.Notifications.Publish(movedNotification);
        }

        return OperationResult.Attempt.Succeed(MoveOperationStatusType.Success, eventMessages);
    }

    /// <inheritdoc />
    public async Task<Attempt<TItem?, ContentTypeStructureOperationStatus>> MoveAsync(Guid key, Guid? containerKey)
    {
        TItem? toMove = await GetAsync(key);
        if (toMove is null)
        {
            return Attempt.FailWithStatus(ContentTypeStructureOperationStatus.NotFound, toMove);
        }

        var containerId = GetContainerOrRootId(containerKey);

        if (containerId is null)
        {
            return Attempt.FailWithStatus<TItem?, ContentTypeStructureOperationStatus>(ContentTypeStructureOperationStatus.ContainerNotFound, toMove);
        }

        // using obsolete method for version control while it still exists
        Attempt<OperationResult<MoveOperationStatusType>?> result = Move(toMove, containerId.Value);

        return MapStatusTypeToAttempt(toMove, result.Result?.Result);
    }

    #endregion

    #region Allowed types

    /// <summary>
    /// Gets the content types that are candidates for being allowed at root.
    /// </summary>
    /// <remarks>
    /// Override this in derived classes to change the filtering behavior. For example,
    /// member types override this to return all member types, since members are a flat list.
    /// </remarks>
    /// <returns>The content types allowed at root before additional filtering.</returns>
    protected virtual IEnumerable<TItem> GetAllowedAtRootCandidates()
    {
        IQuery<TItem> query = ScopeProvider.CreateQuery<TItem>().Where(x => x.AllowedAsRoot);
        return Repository.Get(query).ToArray();
    }

    /// <inheritdoc />
    public async Task<PagedModel<TItem>> GetAllAllowedAsRootAsync(int skip, int take)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);

        // that one is special because it works across content, media and member types
        scope.ReadLock(Constants.Locks.ContentTypes, Constants.Locks.MediaTypes, Constants.Locks.MemberTypes);

        IEnumerable<TItem> contentTypes = GetAllowedAtRootCandidates().Where(candidate => candidate.IsElement is false);

        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            contentTypes = await filter.FilterAllowedAtRootAsync(contentTypes);
        }

        TItem[] materialized = contentTypes.ToArray();

        var pagedModel = new PagedModel<TItem>
        {
            Total = materialized.Length,
            Items = materialized.Skip(skip).Take(take)
        };

        return pagedModel;
    }


    /// <inheritdoc />
    public async Task<Attempt<PagedModel<TItem>?, ContentTypeOperationStatus>> GetAllowedChildrenAsync(Guid key, int skip, int take)
        => await GetAllowedChildrenAsync(key, null, skip, take);

    /// <inheritdoc />
    public async Task<Attempt<PagedModel<TItem>?, ContentTypeOperationStatus>> GetAllowedChildrenAsync(Guid key, Guid? parentContentKey, int skip, int take)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        TItem? parent = Get(key);

        if (parent?.AllowedContentTypes is null)
        {
            return Attempt.FailWithStatus<PagedModel<TItem>?, ContentTypeOperationStatus>(ContentTypeOperationStatus.NotFound, null);
        }

        IEnumerable<ContentTypeSort> allowedContentTypes = parent.AllowedContentTypes;
        foreach (IContentTypeFilter filter in _contentTypeFilters)
        {
            allowedContentTypes = await filter.FilterAllowedChildrenAsync(allowedContentTypes, key, parentContentKey);
        }

        PagedModel<TItem> result;
        if (allowedContentTypes.Any() is false)
        {
            // no content types allowed under parent
            result = new PagedModel<TItem>
            {
                Items = Array.Empty<TItem>(),
                Total = 0,
            };
        }
        else
        {
            // Get the sorted keys. Whilst we can't guarantee the order that comes back from GetMany, we can use
            // this to sort the resulting list of allowed children.
            Guid[] sortedKeys = allowedContentTypes.OrderBy(x => x.SortOrder).Select(x => x.Key).ToArray();

            TItem[] allowedChildren = GetMany(sortedKeys).Where(candiate => candiate.IsElement is false).ToArray();
            result = new PagedModel<TItem>
            {
                Items = allowedChildren.OrderBy(x => sortedKeys.IndexOf(x.Key)).Skip(skip).Take(take),
                Total = allowedChildren.Length,
            };
        }

        return Attempt.SucceedWithStatus<PagedModel<TItem>?, ContentTypeOperationStatus>(ContentTypeOperationStatus.Success, result);
    }

    /// <inheritdoc/>
    public async Task<Attempt<IEnumerable<Guid>, ContentTypeOperationStatus>> GetAllowedParentKeysAsync(Guid key)
    {
        await using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);

        TItem? content = Get(key);
        if (content is null)
        {
            return Attempt.FailWithStatus<IEnumerable<Guid>, ContentTypeOperationStatus>(ContentTypeOperationStatus.NotFound, []);
        }

        IEnumerable<Guid> allowedParentKeys = await PerformGetAllowedParentKeysAsync(key);

        return Attempt.SucceedWithStatus(ContentTypeOperationStatus.Success, allowedParentKeys);
    }

    /// <summary>
    /// Retrieves a collection of allowed parent keys for the specified key.
    /// </summary>
    /// <param name="key">The unique identifier of the key for which to retrieve allowed parent keys.</param>
    protected virtual Task<IEnumerable<Guid>> PerformGetAllowedParentKeysAsync(Guid key) => Task.FromResult(Repository.GetAllowedParentKeys(key));

    #endregion

    #region Containers

    /// <summary>
    /// Gets the object type GUID for content types contained by this service.
    /// </summary>
    protected abstract Guid ContainedObjectType { get; }

    /// <summary>
    /// Gets the container object type GUID.
    /// </summary>
    protected Guid ContainerObjectType => EntityContainer.GetContainerObjectType(ContainedObjectType);

    /// <summary>
    /// Creates a new entity container for organizing content types.
    /// </summary>
    /// <param name="parentId">The parent container identifier. Use -1 for root.</param>
    /// <param name="key">The unique key for the container.</param>
    /// <param name="name">The name of the container.</param>
    /// <param name="userId">The identifier of the user creating the container.</param>
    /// <returns>An attempt result containing the operation status and the created container.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public Attempt<OperationResult<OperationResultType, EntityContainer>?> CreateContainer(int parentId, Guid key, string name, int userId = Constants.Security.SuperUserId)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(WriteLockIds); // also for containers

        try
        {
            var container = new EntityContainer(ContainedObjectType)
            {
                Name = name,
                ParentId = parentId,
                CreatorId = userId,
                Key = key
            };

            var savingNotification = new EntityContainerSavingNotification(container, eventMessages);
            if (scope.Notifications.PublishCancelable(savingNotification))
            {
                scope.Complete();
                return OperationResult.Attempt.Cancel(eventMessages, container);
            }

            _containerRepository?.Save(container);
            scope.Complete();

            var savedNotification = new EntityContainerSavedNotification(container, eventMessages);
            savedNotification.WithStateFrom(savingNotification);
            scope.Notifications.Publish(savedNotification);
            // TODO: Audit trail ?

            return OperationResult.Attempt.Succeed(eventMessages, container);
        }
        catch (Exception ex)
        {
            scope.Complete();
            return OperationResult.Attempt.Fail<OperationResultType, EntityContainer>(OperationResultType.FailedCancelledByEvent, eventMessages, ex);
        }
    }

    /// <summary>
    /// Saves an entity container.
    /// </summary>
    /// <param name="container">The container to save.</param>
    /// <param name="userId">The identifier of the user saving the container.</param>
    /// <returns>An attempt result containing the operation status.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public Attempt<OperationResult?> SaveContainer(EntityContainer container, int userId = Constants.Security.SuperUserId)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();

        Guid containerObjectType = ContainerObjectType;
        if (container.ContainerObjectType != containerObjectType)
        {
            var ex = new InvalidOperationException("Not a container of the proper type.");
            return OperationResult.Attempt.Fail(eventMessages, ex);
        }

        if (container.HasIdentity && container.IsPropertyDirty("ParentId"))
        {
            var ex = new InvalidOperationException("Cannot save a container with a modified parent, move the container instead.");
            return OperationResult.Attempt.Fail(eventMessages, ex);
        }

        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            var savingNotification = new EntityContainerSavingNotification(container, eventMessages);
            if (scope.Notifications.PublishCancelable(savingNotification))
            {
                scope.Complete();
                return OperationResult.Attempt.Cancel(eventMessages);
            }

            scope.WriteLock(WriteLockIds); // also for containers

            _containerRepository?.Save(container);
            scope.Complete();

            var savedNotification = new EntityContainerSavedNotification(container, eventMessages);
            savedNotification.WithStateFrom(savingNotification);
            scope.Notifications.Publish(savedNotification);
        }

        // TODO: Audit trail ?

        return OperationResult.Attempt.Succeed(eventMessages);
    }

    /// <summary>
    /// Gets an entity container by its integer identifier.
    /// </summary>
    /// <param name="containerId">The integer identifier of the container.</param>
    /// <returns>The entity container if found; otherwise, null.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public EntityContainer? GetContainer(int containerId)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds); // also for containers

        return _containerRepository.Get(containerId);
    }

    /// <summary>
    /// Gets an entity container by its GUID identifier.
    /// </summary>
    /// <param name="containerId">The GUID identifier of the container.</param>
    /// <returns>The entity container if found; otherwise, null.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public EntityContainer? GetContainer(Guid containerId)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds); // also for containers

        return _containerRepository.Get(containerId);
    }

    /// <summary>
    /// Gets entity containers by their integer identifiers.
    /// </summary>
    /// <param name="containerIds">The array of container identifiers.</param>
    /// <returns>A collection of entity containers.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public IEnumerable<EntityContainer> GetContainers(int[] containerIds)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds); // also for containers

        return _containerRepository.GetMany(containerIds);
    }

    /// <summary>
    /// Gets the ancestor containers of the specified content type item.
    /// </summary>
    /// <param name="item">The content type item to get ancestor containers for.</param>
    /// <returns>A collection of ancestor entity containers.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public IEnumerable<EntityContainer> GetContainers(TItem item)
    {
        var ancestorIds = item.Path.Split(Constants.CharArrays.Comma, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out var asInt) ? asInt : int.MinValue)
            .Where(x => x != int.MinValue && x != item.Id)
            .ToArray();

        return GetContainers(ancestorIds);
    }

    /// <summary>
    /// Gets entity containers by name and level.
    /// </summary>
    /// <param name="name">The name of the containers to find.</param>
    /// <param name="level">The level of the containers in the hierarchy.</param>
    /// <returns>A collection of entity containers matching the criteria.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public IEnumerable<EntityContainer> GetContainers(string name, int level)
    {
        using ICoreScope scope = ScopeProvider.CreateCoreScope(autoComplete: true);
        scope.ReadLock(ReadLockIds); // also for containers

        return _containerRepository.Get(name, level);
    }

    /// <summary>
    /// Deletes an entity container.
    /// </summary>
    /// <param name="containerId">The identifier of the container to delete.</param>
    /// <param name="userId">The identifier of the user deleting the container.</param>
    /// <returns>An attempt result containing the operation status.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public Attempt<OperationResult?> DeleteContainer(int containerId, int userId = Constants.Security.SuperUserId)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();
        using ICoreScope scope = ScopeProvider.CreateCoreScope();
        scope.WriteLock(WriteLockIds); // also for containers

        EntityContainer? container = _containerRepository?.Get(containerId);
        if (container == null)
        {
            scope.Complete();
            return OperationResult.Attempt.NoOperation(eventMessages);
        }

        // 'container' here does not know about its children, so we need
        // to get it again from the entity repository, as a light entity
        IEntitySlim? entity = _entityRepository.Get(container.Id);
        if (entity?.HasChildren ?? false)
        {
            scope.Complete();
            return Attempt.Fail(new OperationResult(OperationResultType.FailedCannot, eventMessages));
        }

        var deletingNotification = new EntityContainerDeletingNotification(container, eventMessages);
        if (scope.Notifications.PublishCancelable(deletingNotification))
        {
            scope.Complete();
            return Attempt.Fail(new OperationResult(OperationResultType.FailedCancelledByEvent, eventMessages));
        }

        _containerRepository?.Delete(container);
        scope.Complete();

        var deletedNotification = new EntityContainerDeletedNotification(container, eventMessages);
        deletedNotification.WithStateFrom(deletingNotification);
        scope.Notifications.Publish(deletedNotification);

        return OperationResult.Attempt.Succeed(eventMessages);
        // TODO: Audit trail ?
    }

    /// <summary>
    /// Renames an entity container.
    /// </summary>
    /// <param name="id">The identifier of the container to rename.</param>
    /// <param name="name">The new name for the container.</param>
    /// <param name="userId">The identifier of the user renaming the container.</param>
    /// <returns>An attempt result containing the operation status and the renamed container.</returns>
    [Obsolete($"Please use {nameof(IContentTypeContainerService)} or {nameof(IMediaTypeContainerService)} for all content or media type container operations. Scheduled for removal in Umbraco 18.")]
    public Attempt<OperationResult<OperationResultType, EntityContainer>?> RenameContainer(int id, string name, int userId = Constants.Security.SuperUserId)
    {
        EventMessages eventMessages = EventMessagesFactory.Get();
        using (ICoreScope scope = ScopeProvider.CreateCoreScope())
        {
            scope.WriteLock(WriteLockIds); // also for containers

            try
            {
                EntityContainer? container = _containerRepository?.Get(id);

                //throw if null, this will be caught by the catch and a failed returned
                if (container == null)
                {
                    throw new InvalidOperationException("No container found with id " + id);
                }

                container.Name = name;

                var renamingNotification = new EntityContainerRenamingNotification(container, eventMessages);
                if (scope.Notifications.PublishCancelable(renamingNotification))
                {
                    scope.Complete();
                    return OperationResult.Attempt.Cancel<EntityContainer>(eventMessages);
                }

                _containerRepository?.Save(container);
                scope.Complete();

                var renamedNotification = new EntityContainerRenamedNotification(container, eventMessages);
                renamedNotification.WithStateFrom(renamingNotification);
                scope.Notifications.Publish(renamedNotification);

                return OperationResult.Attempt.Succeed(OperationResultType.Success, eventMessages, container);
            }
            catch (Exception ex)
            {
                return OperationResult.Attempt.Fail<EntityContainer>(eventMessages, ex);
            }
        }
    }

    #endregion

    #region Audit

    /// <summary>
    /// Creates an audit entry synchronously.
    /// </summary>
    /// <param name="type">The type of audit entry.</param>
    /// <param name="userId">The ID of the user performing the action.</param>
    /// <param name="objectId">The ID of the object being audited.</param>
    private void Audit(AuditType type, int userId, int objectId) =>
        AuditAsync(type, userId, objectId).GetAwaiter().GetResult();

    /// <summary>
    /// Creates an audit entry asynchronously.
    /// </summary>
    /// <param name="type">The type of audit entry.</param>
    /// <param name="userId">The ID of the user performing the action.</param>
    /// <param name="objectId">The ID of the object being audited.</param>
    private async Task AuditAsync(AuditType type, int userId, int objectId)
    {
        Guid userKey = await _userIdKeyResolver.GetAsync(userId);

        await _auditService.AddAsync(
            type,
            userKey,
            objectId,
            ObjectTypes.GetUmbracoObjectType(ContainedObjectType).GetName());
    }

    #endregion
}
