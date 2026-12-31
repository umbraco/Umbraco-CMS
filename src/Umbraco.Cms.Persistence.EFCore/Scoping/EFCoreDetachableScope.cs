using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.DistributedLocking;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Scoping;

namespace Umbraco.Cms.Persistence.EFCore.Scoping;

/// <summary>
/// Represents a detachable EF Core scope that can be detached and reattached to the ambient scope stack.
/// </summary>
/// <typeparam name="TDbContext">The type of DbContext.</typeparam>
internal sealed class EFCoreDetachableScope<TDbContext> : EFCoreScope<TDbContext> where TDbContext : DbContext
{
    private readonly IEFCoreScopeAccessor<TDbContext> _efCoreScopeAccessor;
    private readonly EFCoreScopeProvider<TDbContext> _efCoreScopeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="EFCoreDetachableScope{TDbContext}"/> class.
    /// </summary>
    /// <param name="distributedLockingMechanismFactory">The distributed locking mechanism factory.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="efCoreScopeAccessor">The EF Core scope accessor.</param>
    /// <param name="fileSystems">The file systems.</param>
    /// <param name="efCoreScopeProvider">The EF Core scope provider.</param>
    /// <param name="scopeContext">The scope context (must be null for detachable scopes).</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="dbContextFactory">The DbContext factory.</param>
    /// <param name="shareUmbracoConnection">Whether to share the NPoco connection and transaction.</param>
    /// <param name="repositoryCacheMode">The repository cache mode.</param>
    /// <param name="scopeFileSystems">Whether to scope file systems.</param>
    public EFCoreDetachableScope(
        IDistributedLockingMechanismFactory distributedLockingMechanismFactory,
        ILoggerFactory loggerFactory,
        IEFCoreScopeAccessor<TDbContext> efCoreScopeAccessor,
        FileSystems fileSystems,
        IEFCoreScopeProvider<TDbContext> efCoreScopeProvider,
        IScopeContext? scopeContext,
        IEventAggregator eventAggregator,
        IDbContextFactory<TDbContext> dbContextFactory,
        bool shareUmbracoConnection = true,
        RepositoryCacheMode repositoryCacheMode = RepositoryCacheMode.Unspecified,
        bool? scopeFileSystems = null)
        : base(
            distributedLockingMechanismFactory,
            loggerFactory,
            efCoreScopeAccessor,
            fileSystems,
            efCoreScopeProvider,
            scopeContext,
            eventAggregator,
            dbContextFactory,
            shareUmbracoConnection,
            repositoryCacheMode,
            scopeFileSystems)
    {
        if (scopeContext is not null)
        {
            throw new ArgumentException("Cannot set context on detachable scope.", nameof(scopeContext));
        }

        _efCoreScopeAccessor = efCoreScopeAccessor;
        _efCoreScopeProvider = (EFCoreScopeProvider<TDbContext>)efCoreScopeProvider;

        Detachable = true;

        ScopeContext = new ScopeContext();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EFCoreDetachableScope{TDbContext}"/> class with a parent scope.
    /// </summary>
    /// <param name="distributedLockingMechanismFactory">The distributed locking mechanism factory.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="efCoreScopeAccessor">The EF Core scope accessor.</param>
    /// <param name="fileSystems">The file systems.</param>
    /// <param name="efCoreScopeProvider">The EF Core scope provider.</param>
    /// <param name="parentScope">The parent scope.</param>
    /// <param name="scopeContext">The scope context.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="dbContextFactory">The DbContext factory.</param>
    public EFCoreDetachableScope(
        IDistributedLockingMechanismFactory distributedLockingMechanismFactory,
        ILoggerFactory loggerFactory,
        IEFCoreScopeAccessor<TDbContext> efCoreScopeAccessor,
        FileSystems fileSystems,
        IEFCoreScopeProvider<TDbContext> efCoreScopeProvider,
        EFCoreScope<TDbContext> parentScope,
        IScopeContext? scopeContext,
        IEventAggregator eventAggregator,
        IDbContextFactory<TDbContext> dbContextFactory)
        : base(
            parentScope,
            distributedLockingMechanismFactory,
            loggerFactory,
            efCoreScopeAccessor,
            fileSystems,
            efCoreScopeProvider,
            scopeContext,
            eventAggregator,
            dbContextFactory) =>
        throw new NotImplementedException();

    /// <summary>
    /// Gets or sets the original scope that was active when this detachable scope was attached.
    /// </summary>
    public EFCoreScope<TDbContext>? OriginalScope { get; set; }

    /// <summary>
    /// Gets or sets the original scope context that was active when this detachable scope was attached.
    /// </summary>
    public IScopeContext? OriginalContext { get; set; }

    /// <summary>
    /// Gets a value indicating whether this scope is detachable.
    /// </summary>
    public bool Detachable { get; }

    /// <summary>
    /// Gets or sets a value indicating whether this scope is currently attached.
    /// </summary>
    public bool Attached { get; set; }

    /// <summary>
    /// Disposes the scope and detaches it, restoring the original ambient scope and scope context.
    /// </summary>
    public override void Dispose()
    {
        var wasAmbientScope = this == _efCoreScopeAccessor.AmbientScope;
        try
        {
            base.Dispose();
        }
        finally
        {
            DetachIfExitedAmbientScope(wasAmbientScope);
        }
    }

    /// <summary>
    /// Disposes the scope asynchronously and detaches it, restoring the original ambient scope and scope context.
    /// </summary>
    /// <returns>A task that represents the asynchronous dispose operation.</returns>
    public override async ValueTask DisposeAsync()
    {
        var wasAmbientScope = this == _efCoreScopeAccessor.AmbientScope;
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            DetachIfExitedAmbientScope(wasAmbientScope);
        }
    }

    private void DetachIfExitedAmbientScope(bool wasAmbientScope)
    {
        // Detach only once the scope has left the ambient stack, even when a later dispose step throws.
        // A dispose that fails before that point leaves the scope, and whatever is ambient, untouched.
        // The scope is detached once: an asynchronous base dispose may already have detached it through Dispose.
        var hasExitedAmbientScope = wasAmbientScope && this != _efCoreScopeAccessor.AmbientScope;
        if (hasExitedAmbientScope && Attached)
        {
            HandleDetachedScopes();
        }
    }

    private void HandleDetachedScopes()
    {
        if (Detachable)
        {
            // get out of the way, restore original

            // TODO: Difficult to know if this is correct since this is all required
            // by Deploy which I don't fully understand since there is limited tests on this in the CMS
            if (OriginalScope != _efCoreScopeAccessor.AmbientScope)
            {
                _efCoreScopeProvider.PopAmbientScope();
            }

            if (OriginalContext != _efCoreScopeProvider.AmbientScopeContext)
            {
                _efCoreScopeProvider.PopAmbientScopeContext();
            }

            Attached = false;
            OriginalScope = null;
            OriginalContext = null;
        }
    }
}
