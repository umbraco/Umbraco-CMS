using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DistributedLocking;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;

/// <summary>
/// Represents an EF Core scope that provides database context access and transaction management.
/// </summary>
/// <typeparam name="TDbContext">The type of DbContext.</typeparam>
internal class EFCoreScope<TDbContext> : CoreScope, IEFCoreScope<TDbContext>, IRepositoryCacheScope
    where TDbContext : DbContext
{
    private readonly IEFCoreScopeAccessor<TDbContext> _efCoreScopeAccessor;
    private readonly EFCoreScopeProvider<TDbContext> _efCoreScopeProvider;
    private readonly IScope? _innerScope;
    private readonly bool _shareUmbracoConnection;
    private bool _disposed;
    private TDbContext? _dbContext;
    private readonly IDbContextFactory<TDbContext> _dbContextFactory;
    private string? _originalConnectionString;
    private bool _connectionOverridden;

    /// <summary>
    /// Gets or sets. This indicates if the scope is bridged.
    /// </summary>
    internal bool IsBridgeScope { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EFCoreScope{TDbContext}"/> class.
    /// </summary>
    /// <param name="distributedLockingMechanismFactory">The distributed locking mechanism factory.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="efCoreScopeAccessor">The EF Core scope accessor.</param>
    /// <param name="scopedFileSystem">The scoped file system.</param>
    /// <param name="iefCoreScopeProvider">The EF Core scope provider.</param>
    /// <param name="scopeContext">The scope context.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="dbContextFactory">The DbContext factory.</param>
    /// <param name="shareUmbracoConnection">Whether to share the NPoco connection and transaction.</param>
    /// <param name="repositoryCacheMode">The repository cache mode.</param>
    /// <param name="scopeFileSystems">Whether to scope file systems.</param>
    protected EFCoreScope(
        IDistributedLockingMechanismFactory distributedLockingMechanismFactory,
        ILoggerFactory loggerFactory,
        IEFCoreScopeAccessor<TDbContext> efCoreScopeAccessor,
        FileSystems scopedFileSystem,
        IEFCoreScopeProvider<TDbContext> iefCoreScopeProvider,
        IScopeContext? scopeContext,
        IEventAggregator eventAggregator,
        IDbContextFactory<TDbContext> dbContextFactory,
        bool shareUmbracoConnection = true,
        RepositoryCacheMode repositoryCacheMode = RepositoryCacheMode.Unspecified,
        bool? scopeFileSystems = null)
        : base(distributedLockingMechanismFactory, loggerFactory, scopedFileSystem, eventAggregator, repositoryCacheMode, scopeFileSystems)
    {
        _efCoreScopeAccessor = efCoreScopeAccessor;
        _efCoreScopeProvider = (EFCoreScopeProvider<TDbContext>)iefCoreScopeProvider;
        ScopeContext = scopeContext;
        _dbContextFactory = dbContextFactory;
        _shareUmbracoConnection = shareUmbracoConnection;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EFCoreScope{TDbContext}"/> class with an IScope parent.
    /// </summary>
    /// <param name="parentScope">The parent scope.</param>
    /// <param name="distributedLockingMechanismFactory">The distributed locking mechanism factory.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="efCoreScopeAccessor">The EF Core scope accessor.</param>
    /// <param name="scopedFileSystem">The scoped file system.</param>
    /// <param name="iefCoreScopeProvider">The EF Core scope provider.</param>
    /// <param name="scopeContext">The scope context.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="dbContextFactory">The DbContext factory.</param>
    /// <param name="shareUmbracoConnection">Whether to share the NPoco connection and transaction.</param>
    /// <param name="repositoryCacheMode">The repository cache mode.</param>
    /// <param name="scopeFileSystems">Whether to scope file systems.</param>
    public EFCoreScope(
        IScope parentScope,
        IDistributedLockingMechanismFactory distributedLockingMechanismFactory,
        ILoggerFactory loggerFactory,
        IEFCoreScopeAccessor<TDbContext> efCoreScopeAccessor,
        FileSystems scopedFileSystem,
        IEFCoreScopeProvider<TDbContext> iefCoreScopeProvider,
        IScopeContext? scopeContext,
        IEventAggregator eventAggregator,
        IDbContextFactory<TDbContext> dbContextFactory,
        bool shareUmbracoConnection = true,
        RepositoryCacheMode repositoryCacheMode = RepositoryCacheMode.Unspecified,
        bool? scopeFileSystems = null)
        : base(parentScope, distributedLockingMechanismFactory, loggerFactory, scopedFileSystem, eventAggregator, repositoryCacheMode, scopeFileSystems)
    {
        _efCoreScopeAccessor = efCoreScopeAccessor;
        _efCoreScopeProvider = (EFCoreScopeProvider<TDbContext>)iefCoreScopeProvider;
        ScopeContext = scopeContext;
        _innerScope = parentScope;
        _dbContextFactory = dbContextFactory;
        _shareUmbracoConnection = shareUmbracoConnection;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EFCoreScope{TDbContext}"/> class with an EFCoreScope parent.
    /// </summary>
    /// <param name="parentScope">The parent EF Core scope.</param>
    /// <param name="distributedLockingMechanismFactory">The distributed locking mechanism factory.</param>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="efCoreScopeAccessor">The EF Core scope accessor.</param>
    /// <param name="scopedFileSystem">The scoped file system.</param>
    /// <param name="iefCoreScopeProvider">The EF Core scope provider.</param>
    /// <param name="scopeContext">The scope context.</param>
    /// <param name="eventAggregator">The event aggregator.</param>
    /// <param name="dbContextFactory">The DbContext factory.</param>
    /// <param name="shareUmbracoConnection">Whether to share the NPoco connection and transaction.</param>
    /// <param name="repositoryCacheMode">The repository cache mode.</param>
    /// <param name="scopeFileSystems">Whether to scope file systems.</param>
    public EFCoreScope(
        EFCoreScope<TDbContext> parentScope,
        IDistributedLockingMechanismFactory distributedLockingMechanismFactory,
        ILoggerFactory loggerFactory,
        IEFCoreScopeAccessor<TDbContext> efCoreScopeAccessor,
        FileSystems scopedFileSystem,
        IEFCoreScopeProvider<TDbContext> iefCoreScopeProvider,
        IScopeContext? scopeContext,
        IEventAggregator eventAggregator,
        IDbContextFactory<TDbContext> dbContextFactory,
        bool shareUmbracoConnection = true,
        RepositoryCacheMode repositoryCacheMode = RepositoryCacheMode.Unspecified,
        bool? scopeFileSystems = null)
        : base(parentScope, distributedLockingMechanismFactory, loggerFactory, scopedFileSystem, eventAggregator, repositoryCacheMode, scopeFileSystems)
    {
        _efCoreScopeAccessor = efCoreScopeAccessor;
        _efCoreScopeProvider = (EFCoreScopeProvider<TDbContext>)iefCoreScopeProvider;
        ScopeContext = scopeContext;
        ParentScope = parentScope;
        _dbContextFactory = dbContextFactory;
        _shareUmbracoConnection = shareUmbracoConnection;
    }


    /// <summary>
    /// Gets the parent EF Core scope, if any.
    /// </summary>
    public EFCoreScope<TDbContext>? ParentScope { get; }

    /// <inheritdoc />
    public IScopeContext? ScopeContext { get; set; }

    /// <inheritdoc />
    public async Task<T> ExecuteWithContextAsync<T>(Func<TDbContext, Task<T>> method)
    {
        if (_disposed)
        {
            throw new InvalidOperationException(
                "The scope has been disposed, therefore the database is not available.");
        }

        if (_dbContext is null)
        {
            InitializeDatabase();
        }

        return await method(_dbContext!);
    }

    /// <inheritdoc />
    public async Task ExecuteWithContextAsync<T>(Func<TDbContext, Task> method) =>
        await ExecuteWithContextAsync(async db =>
        {
            await method(db);
            return true; // Do nothing
        });

    /// <summary>
    /// Resets the scope's completion state.
    /// </summary>
    public void Reset() => Completed = null;

    /// <inheritdoc />
    public override void Dispose()
    {
        if (IsBridgeScope)
        {
            // Bridge scopes are the EF Core "child" of NPoco scopes so just pop from the EF Core stack
            // and clean up. Don't check ambient scope, don't touch the inner NPoco scope.
            // The pop may fail if the bridge scope was created inside an async state.
            // In that case the scope was never visible on the stack, so there is nothing to pop.
            try
            {
                _efCoreScopeProvider.PopAmbientScope();
            }
            catch (InvalidOperationException)
            {
                // Stack was empty the push was reverted by async execution context restoration.
            }

            DisposeEFCoreDatabase();
            _disposed = true;
            return;
        }

        if (this != _efCoreScopeAccessor.AmbientScope)
        {
            var failedMessage =
                $"The {nameof(EFCoreScope<TDbContext>)} {InstanceId} being disposed is not the Ambient {nameof(EFCoreScope<TDbContext>)} {_efCoreScopeAccessor.AmbientScope?.InstanceId.ToString() ?? "NULL"}. This typically indicates that a child {nameof(EFCoreScope<TDbContext>)} was not disposed, or flowed to a child thread that was not awaited, or concurrent threads are accessing the same {nameof(EFCoreScope<TDbContext>)} (Ambient context) which is not supported. If using Task.Run (or similar) as a fire and forget tasks or to run threads in parallel you must suppress execution context flow with ExecutionContext.SuppressFlow() and ExecutionContext.RestoreFlow().";
            throw new InvalidOperationException(failedMessage);
        }

        if (ParentScope is null)
        {
            DisposeEFCoreDatabase();
        }

        Locks.ClearLocks(InstanceId);

        // Since we can nest EFCoreScopes in other scopes derived from CoreScope, we should check whether our ParentScope OR the base ParentScope exists.
        // Only if neither do do we take responsibility for ensuring the locks are cleared.
        // Eventually the highest parent will clear the locks.
        // Further, these locks are a reference to the locks of the highest parent anyway (see the constructor of CoreScope).
#pragma warning disable SA1100 // Do not prefix calls with base unless local implementation exists (justification: provides additional clarify here that this is defined on the base class).
        if (ParentScope is null && base.HasParentScope is false)
        {
            Locks.EnsureLocksCleared(InstanceId);
        }
#pragma warning restore SA1100 // Do not prefix calls with base unless local implementation exists

        _efCoreScopeProvider.PopAmbientScope();
        HandleScopeContext();
        base.Dispose();

        _disposed = true;
        if (ParentScope is null)
        {
            if (Completed.HasValue && Completed.Value)
            {
                _innerScope?.Complete();
            }

            _innerScope?.Dispose();
        }
    }

    private void InitializeDatabase()
    {
        _dbContext ??= FindDbContext();

        _originalConnectionString ??= _dbContext.Database.GetConnectionString();

        // Check if we are already in a transaction before starting one.
        if (_dbContext.Database.CurrentTransaction is null)
        {
            if (_shareUmbracoConnection)
            {
                // Walk up to the root scope to find the NPoco inner scope's transaction.
                // Child scopes have _innerScope = null (only the root has it), but we need
                // to share the NPoco connection so both ORMs participate in the same transaction.
                DbTransaction? transaction = FindInnerScopeTransaction();

                if (transaction is not null)
                {
                    // Share the parent NPoco scope's connection so both ORMs participate
                    // in the same transaction. Note: SetDbConnection always nulls EF Core's
                    // internal _connectionString field, which we must restore before pool return
                    // (see DisposeEFCoreDatabase).
                    _dbContext.Database.SetDbConnection(transaction.Connection);
                    _dbContext.Database.UseTransaction(transaction);
                }
                else
                {
                    _dbContext.Database.BeginTransaction();
                }
            }
            else
            {
                // Separate database — use the DbContext's own configured connection.
                _dbContext.Database.BeginTransaction();
            }

            Locks.EnsureLocks(InstanceId);
        }
    }

    /// <summary>
    /// Walks up to the root scope to find the NPoco inner scope's transaction.
    /// Also marks the root scope's <c>_connectionOverridden</c> flag so that
    /// <see cref="DisposeEfCoreDatabase"/> restores the connection string on cleanup.
    /// </summary>
    private DbTransaction? FindInnerScopeTransaction()
    {
        if (ParentScope is not null)
        {
            return ParentScope.FindInnerScopeTransaction();
        }

        DbTransaction? transaction = _innerScope?.Database.Transaction;
        if (transaction is not null)
        {
            _connectionOverridden = true;
        }

        return transaction;
    }

    private TDbContext FindDbContext()
    {
        if (ParentScope is not null)
        {
            return ParentScope.FindDbContext();
        }

        return _dbContext ??= _dbContextFactory.CreateDbContext();
    }

    /// <inheritdoc />
    void IRepositoryCacheScope.MarkRepositoryCacheWritten<TEntity>()
        => FindInnerScope()?.MarkRepositoryCacheWritten<TEntity>();

    /// <inheritdoc />
    IAppPolicyCache IRepositoryCacheScope.GetRepositoryCache<TEntity>(IAppPolicyCache globalCache)
        => FindInnerScope()?.GetRepositoryCache<TEntity>(globalCache) ?? globalCache;

    /// <inheritdoc />
    void IRepositoryCacheScope.EnlistScopeExit(string key, Action<bool> action)
    {
        Scope? outermostScope = FindInnerScope();
        while (outermostScope?.ParentScope is not null)
        {
            outermostScope = outermostScope.ParentScope;
        }

        // The outermost NPoco scope exits its own context once its transaction is committed or rolled back. A scope
        // that shares no NPoco scope has the ambient context only.
        IScopeContext? scopeContext = outermostScope?.Context ?? _efCoreScopeProvider.AmbientScopeContext;
        scopeContext?.Enlist(key, action);
    }

    // The scope-local repository caches are kept by the NPoco scope this scope shares its transaction with, so the
    // repositories of both ORMs switch to the same caches. Only the root scope holds that scope.
    // TODO (EF Core): keep the scope-local repository caches on this scope once the NPoco scope is retired.
    private Scope? FindInnerScope()
        => ParentScope is not null ? ParentScope.FindInnerScope() : _innerScope as Scope;

    private void HandleScopeContext()
    {
        // if *we* created it, then get rid of it
        if (_efCoreScopeProvider.AmbientScopeContext == ScopeContext)
        {
            try
            {
                _efCoreScopeProvider.AmbientScopeContext?.ScopeExit(Completed.HasValue && Completed.Value);
            }
            finally
            {
                // removes the ambient context (ambient scope already gone)
                _efCoreScopeProvider.PopAmbientScopeContext();
            }
        }
    }

    private void DisposeEFCoreDatabase()
    {
        var completed = Completed.HasValue && Completed.Value;
        {
            try
            {
                if (_dbContext is null)
                {
                    return;
                }

                // When sharing the Umbraco connection, the NPoco inner scope owns the transaction —
                // skip commit/rollback here (the inner scope handles it).
                if (_innerScope is not null && _shareUmbracoConnection)
                {
                    return;
                }

                // Transaction connection can be null here if we get chosen as the deadlock victim.
                if (_dbContext.Database.CurrentTransaction?.GetDbTransaction().Connection is null)
                {
                    return;
                }

                if (completed)
                {
                    _dbContext.Database.CommitTransaction();
                }
                else
                {
                    _dbContext.Database.RollbackTransaction();
                }
            }
            finally
            {
                try
                {
                    // Restore connection state before returning context to the pool.
                    // SetDbConnection nulls EF Core's internal _connectionString, and the pool's
                    // ResetState never restores it (because _connectionOwned is false after
                    // SetDbConnection). Read the original connection string from the immutable
                    // DbContextOptions — the same source EF Core's RelationalConnection
                    // constructor uses — and write it back.
                    if (_dbContext is not null && _connectionOverridden)
                    {
                        _dbContext.Database.SetDbConnection(null);

                        IDbContextOptions options = _dbContext.GetInfrastructure().GetRequiredService<IDbContextOptions>();
                        var connectionString = RelationalOptionsExtension.Extract(options).ConnectionString;
                        _dbContext.Database.SetConnectionString(connectionString);
                    }
                }
                catch
                {
                    // Best-effort cleanup — ensure context is still disposed below.
                }


                _dbContext?.Dispose();
                _dbContext = null;
            }
        }
    }
}
