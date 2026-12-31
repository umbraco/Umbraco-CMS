using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.DistributedLocking;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Persistence.EFCore.Scoping;

/// <summary>
/// Represents an EF Core scope that provides database context access and transaction management.
/// </summary>
/// <typeparam name="TDbContext">The type of DbContext.</typeparam>
internal class EFCoreScope<TDbContext> : CoreScope, IEfCoreScope<TDbContext>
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
        EnsureIsAmbientScope();

        if (ParentScope is null)
        {
            DisposeEfCoreDatabase();
        }

        ExitAmbientScope();
        base.Dispose();

        _disposed = true;
        CompleteOwnedInnerScope()?.Dispose();
    }

    /// <summary>
    /// Disposes the scope asynchronously, publishing its pending scoped notifications asynchronously.
    /// </summary>
    /// <remarks>
    /// Runs the same steps in the same order as <see cref="Dispose"/>, awaiting the database transaction, the scoped
    /// notifications and the inner scope.
    /// </remarks>
    /// <returns>A task that represents the asynchronous dispose operation.</returns>
    public override async ValueTask DisposeAsync()
    {
        EnsureIsAmbientScope();

        if (ParentScope is null)
        {
            await DisposeEfCoreDatabaseAsync();
        }

        ExitAmbientScope();
        await DisposeCoreScopeAsync();

        _disposed = true;
        if (CompleteOwnedInnerScope() is { } innerScope)
        {
            await innerScope.DisposeAsync();
        }
    }

    /// <summary>
    /// Completes the inner scope owned by this outermost scope when this scope completed.
    /// </summary>
    /// <returns>The inner scope for the caller to dispose, or <c>null</c> when this scope owns none.</returns>
    private IScope? CompleteOwnedInnerScope()
    {
        if (ParentScope is not null || _innerScope is null)
        {
            return null;
        }

        if (Completed.HasValue && Completed.Value)
        {
            _innerScope.Complete();
        }

        return _innerScope;
    }

    private void EnsureIsAmbientScope()
    {
        if (this != _efCoreScopeAccessor.AmbientScope)
        {
            var failedMessage =
                $"The {nameof(EFCoreScope<TDbContext>)} {InstanceId} being disposed is not the Ambient {nameof(EFCoreScope<TDbContext>)} {_efCoreScopeAccessor.AmbientScope?.InstanceId.ToString() ?? "NULL"}. This typically indicates that a child {nameof(EFCoreScope<TDbContext>)} was not disposed, or flowed to a child thread that was not awaited, or concurrent threads are accessing the same {nameof(EFCoreScope<TDbContext>)} (Ambient context) which is not supported. If using Task.Run (or similar) as a fire and forget tasks or to run threads in parallel you must suppress execution context flow with ExecutionContext.SuppressFlow() and ExecutionContext.RestoreFlow().";
            throw new InvalidOperationException(failedMessage);
        }
    }

    private void ExitAmbientScope()
    {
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
                DbTransaction? transaction = _innerScope?.Database.Transaction;
                _dbContext.Database.SetDbConnection(transaction?.Connection);
                if (transaction?.Connection is not null)
                {
                    _efCoreScopeProvider.InitializeSharedConnection(_dbContext, transaction.Connection);
                }

                Locks.EnsureLocks(InstanceId);

                if (transaction is null)
                {
                    _dbContext.Database.BeginTransaction();
                }
                else
                {
                    _dbContext.Database.UseTransaction(transaction);
                }
            }
            else
            {
                // Separate database — use the DbContext's own configured connection.
                Locks.EnsureLocks(InstanceId);
                _dbContext.Database.BeginTransaction();
            }
        }
    }

    private TDbContext FindDbContext()
    {
        if (ParentScope is not null)
        {
            return ParentScope.FindDbContext();
        }

        return _dbContext ??= _dbContextFactory.CreateDbContext();
    }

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

    private void DisposeEfCoreDatabase()
    {
        try
        {
            if (ShouldEndTransaction())
            {
                if (Completed.HasValue && Completed.Value)
                {
                    _dbContext.Database.CommitTransaction();
                }
                else
                {
                    _dbContext.Database.RollbackTransaction();
                }
            }
        }
        finally
        {
            ReleaseDbContext()?.Dispose();
        }
    }

    private async ValueTask DisposeEfCoreDatabaseAsync()
    {
        try
        {
            if (ShouldEndTransaction())
            {
                await (Completed.HasValue && Completed.Value
                    ? _dbContext.Database.CommitTransactionAsync()
                    : _dbContext.Database.RollbackTransactionAsync());
            }
        }
        finally
        {
            if (ReleaseDbContext() is { } dbContext)
            {
                await dbContext.DisposeAsync();
            }
        }
    }

    [MemberNotNullWhen(true, nameof(_dbContext))]
    private bool ShouldEndTransaction()
    {
        if (_dbContext is null)
        {
            return false;
        }

        // When sharing the Umbraco connection, the NPoco inner scope owns the transaction —
        // skip commit/rollback here (the inner scope handles it).
        if (_innerScope is not null && _shareUmbracoConnection)
        {
            return false;
        }

        // Transaction connection can be null here if we get chosen as the deadlock victim.
        return _dbContext.Database.CurrentTransaction?.GetDbTransaction().Connection is not null;
    }

    /// <summary>
    /// Detaches the DbContext from this scope and from its connection.
    /// </summary>
    /// <returns>The DbContext for the caller to dispose, or <c>null</c> when this scope has none.</returns>
    private TDbContext? ReleaseDbContext()
    {
        TDbContext? dbContext = _dbContext;
        _dbContext = null;

        try
        {
            if (dbContext is not null)
            {
                dbContext.Database.SetDbConnection(null);

                // SetDbConnection(null) clears EF Core's internal _connectionString field,
                // which is not restored from options. For pooled contexts, we must restore
                // the original connection string so the context is usable when returned
                // from the pool. See https://github.com/umbraco/Umbraco-CMS/issues/22211
                if (_originalConnectionString is not null)
                {
                    dbContext.Database.SetConnectionString(_originalConnectionString);
                }
            }
        }
        catch
        {
            // Best-effort cleanup — ensure context is still disposed by the caller.
        }

        return dbContext;
    }
}
