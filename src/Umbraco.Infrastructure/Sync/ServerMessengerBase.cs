using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Sync;

namespace Umbraco.Cms.Infrastructure.Sync;

/// <summary>
/// Provides a base class for all <see cref="IServerMessenger" /> implementations.
/// </summary>
public abstract class ServerMessengerBase : IServerMessenger
{
    private readonly IJsonSerializer _jsonSerializer;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerMessengerBase"/> class.
    /// </summary>
    /// <param name="distributedEnabled">If set to <c>true</c> makes distributed calls when messaging a cache refresher.</param>
    /// <param name="jsonSerializer"></param>
    public ServerMessengerBase(bool distributedEnabled, IJsonSerializer jsonSerializer)
    {
        DistributedEnabled = distributedEnabled;
        _jsonSerializer = jsonSerializer;
    }

    /// <summary>
    /// Gets or sets a value indicating whether distributed calls are made when messaging a cache refresher.
    /// </summary>
    /// <value>
    ///   <c>true</c> if distributed calls are required; otherwise, <c>false</c> if all we have is the local server.
    /// </value>
    protected bool DistributedEnabled { get; set; }

    /// <inheritdoc />
    public abstract void Sync();

    /// <inheritdoc />
    public abstract void SendMessages();

    /// <summary>
    /// Determines whether to make distributed calls when messaging a cache refresher.
    /// </summary>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <returns>
    ///   <c>true</c> if distributed calls are required; otherwise, <c>false</c> if all we have is the local server.
    /// </returns>
    protected virtual bool RequiresDistributed(ICacheRefresher refresher, MessageType messageType)
        => DistributedEnabled;

    // ensures that all items in the enumerable are of the same type, either int or Guid.
    protected static bool GetArrayType(IEnumerable<object>? ids, out Type? arrayType)
    {
        arrayType = null;
        if (ids == null)
        {
            return true;
        }

        foreach (var id in ids)
        {
            // only int and Guid are supported
            if (id is not int && id is not Guid)
            {
                return false;
            }

            // initialize with first item
            if (arrayType == null)
            {
                arrayType = id.GetType();
            }

            // check remaining items
            if (arrayType != id.GetType())
            {
                return false;
            }
        }

        return true;
    }

    #region IServerMessenger

    /// <inheritdoc />
    public void QueueRefresh<TPayload>(ICacheRefresher refresher, TPayload[] payload)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (payload == null || payload.Length == 0)
        {
            return;
        }

        Deliver(refresher, payload);
    }

    /// <inheritdoc />
    public void QueueRefresh<T>(ICacheRefresher refresher, Func<T, int> getNumericId, params T[] instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        ArgumentNullException.ThrowIfNull(getNumericId);

        if (instances == null || instances.Length == 0)
        {
            return;
        }

        Func<T, object> getId = x => getNumericId(x);
        Deliver(refresher, MessageType.RefreshByInstance, getId, instances);
    }

    /// <inheritdoc />
    public void QueueRefresh<T>(ICacheRefresher refresher, Func<T, Guid> getGuidId, params T[] instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        ArgumentNullException.ThrowIfNull(getGuidId);

        if (instances == null || instances.Length == 0)
        {
            return;
        }

        Func<T, object> getId = x => getGuidId(x);
        Deliver(refresher, MessageType.RefreshByInstance, getId, instances);
    }

    /// <inheritdoc />
    public void QueueRemove<T>(ICacheRefresher refresher, Func<T, int> getNumericId, params T[] instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        ArgumentNullException.ThrowIfNull(getNumericId);

        if (instances == null || instances.Length == 0)
        {
            return;
        }

        Func<T, object> getId = x => getNumericId(x);
        Deliver(refresher, MessageType.RemoveByInstance, getId, instances);
    }

    /// <inheritdoc />
    public void QueueRemove(ICacheRefresher refresher, params int[] numericIds)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (numericIds == null || numericIds.Length == 0)
        {
            return;
        }

        Deliver(refresher, MessageType.RemoveById, numericIds.Cast<object>());
    }

    /// <inheritdoc />
    public void QueueRefresh(ICacheRefresher refresher, params int[] numericIds)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (numericIds == null || numericIds.Length == 0)
        {
            return;
        }

        Deliver(refresher, MessageType.RefreshById, numericIds.Cast<object>());
    }

    /// <inheritdoc />
    public void QueueRefresh(ICacheRefresher refresher, params Guid[] guidIds)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (guidIds == null || guidIds.Length == 0)
        {
            return;
        }

        Deliver(refresher, MessageType.RefreshById, guidIds.Cast<object>());
    }

    /// <inheritdoc />
    public void QueueRefreshAll(ICacheRefresher refresher)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        Deliver(refresher, MessageType.RefreshAll);
    }

    /// <inheritdoc />
    public Task QueueRefreshAsync<TPayload>(ICacheRefresher refresher, TPayload[] payload)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (payload == null || payload.Length == 0)
        {
            return Task.CompletedTask;
        }

        return DeliverAsync(refresher, payload);
    }

    /// <inheritdoc />
    public Task QueueRefreshAsync<T>(ICacheRefresher refresher, Func<T, int> getNumericId, params T[] instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        ArgumentNullException.ThrowIfNull(getNumericId);

        if (instances == null || instances.Length == 0)
        {
            return Task.CompletedTask;
        }

        Func<T, object> getId = x => getNumericId(x);
        return DeliverAsync(refresher, MessageType.RefreshByInstance, getId, instances);
    }

    /// <inheritdoc />
    public Task QueueRefreshAsync<T>(ICacheRefresher refresher, Func<T, Guid> getGuidId, params T[] instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        ArgumentNullException.ThrowIfNull(getGuidId);

        if (instances == null || instances.Length == 0)
        {
            return Task.CompletedTask;
        }

        Func<T, object> getId = x => getGuidId(x);
        return DeliverAsync(refresher, MessageType.RefreshByInstance, getId, instances);
    }

    /// <inheritdoc />
    public Task QueueRemoveAsync<T>(ICacheRefresher refresher, Func<T, int> getNumericId, params T[] instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        ArgumentNullException.ThrowIfNull(getNumericId);

        if (instances == null || instances.Length == 0)
        {
            return Task.CompletedTask;
        }

        Func<T, object> getId = x => getNumericId(x);
        return DeliverAsync(refresher, MessageType.RemoveByInstance, getId, instances);
    }

    /// <inheritdoc />
    public Task QueueRemoveAsync(ICacheRefresher refresher, params int[] numericIds)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (numericIds == null || numericIds.Length == 0)
        {
            return Task.CompletedTask;
        }

        return DeliverAsync(refresher, MessageType.RemoveById, numericIds.Cast<object>());
    }

    /// <inheritdoc />
    public Task QueueRefreshAsync(ICacheRefresher refresher, params int[] numericIds)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (numericIds == null || numericIds.Length == 0)
        {
            return Task.CompletedTask;
        }

        return DeliverAsync(refresher, MessageType.RefreshById, numericIds.Cast<object>());
    }

    /// <inheritdoc />
    public Task QueueRefreshAsync(ICacheRefresher refresher, params Guid[] guidIds)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (guidIds == null || guidIds.Length == 0)
        {
            return Task.CompletedTask;
        }

        return DeliverAsync(refresher, MessageType.RefreshById, guidIds.Cast<object>());
    }

    /// <inheritdoc />
    public Task QueueRefreshAllAsync(ICacheRefresher refresher)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        return DeliverAsync(refresher, MessageType.RefreshAll);
    }

    #endregion

    #region Deliver

    protected void DeliverLocal<TPayload>(ICacheRefresher refresher, TPayload[] payload)
        => DeliverLocalAsync(refresher, payload, useAsync: false).GetAwaiter().GetResult();

    /// <summary>
    /// Asynchronously executes the <see cref="IPayloadCacheRefresher{TPayload}" /> on the local/current server.
    /// </summary>
    /// <typeparam name="TPayload">The type of the payload.</typeparam>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="payload">The payload.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected Task DeliverLocalAsync<TPayload>(ICacheRefresher refresher, TPayload[] payload)
        => DeliverLocalAsync(refresher, payload, useAsync: true);

    // The synchronous and asynchronous paths share one implementation. Without useAsync, only the synchronous members
    // of the refresher are called and the returned task has always completed.
    private static async Task DeliverLocalAsync<TPayload>(ICacheRefresher refresher, TPayload[] payload, bool useAsync)
    {
        ArgumentNullException.ThrowIfNull(refresher);
        if (StaticApplicationLogging.Logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            StaticApplicationLogging.Logger.LogDebug("Invoking refresher {RefresherType} on local server for message type RefreshByPayload", refresher.GetType());
        }

        if (refresher is not IPayloadCacheRefresher<TPayload> payloadRefresher)
        {
            throw new InvalidOperationException("The cache refresher " + refresher.GetType() + " is not of type " + typeof(IPayloadCacheRefresher<TPayload>));
        }

        payloadRefresher.RefreshInternal(payload);

        if (useAsync)
        {
            await payloadRefresher.RefreshAsync(payload).ConfigureAwait(false);
        }
        else
        {
            payloadRefresher.Refresh(payload);
        }
    }

    /// <summary>
    /// Executes the non-strongly typed <see cref="ICacheRefresher" /> on the local/current server.
    /// </summary>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <param name="ids">The IDs.</param>
    /// <param name="json">The JSON.</param>
    /// <remarks>
    /// Since this is only for non strongly typed <see cref="ICacheRefresher" />, it will throw for message types that are by instance.
    /// </remarks>
    protected void DeliverLocal(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
        => DeliverLocalAsync(refresher, messageType, ids, json, useAsync: false).GetAwaiter().GetResult();

    /// <summary>
    /// Asynchronously executes the non-strongly typed <see cref="ICacheRefresher" /> on the local/current server.
    /// </summary>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <param name="ids">The IDs.</param>
    /// <param name="json">The JSON.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// Since this is only for non strongly typed <see cref="ICacheRefresher" />, it will throw for message types that are by instance.
    /// </remarks>
    protected Task DeliverLocalAsync(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
        => DeliverLocalAsync(refresher, messageType, ids, json, useAsync: true);

    private static async Task DeliverLocalAsync(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids, string? json, bool useAsync)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (StaticApplicationLogging.Logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            StaticApplicationLogging.Logger.LogDebug(
            "Invoking refresher {RefresherType} on local server for message type {MessageType}", refresher.GetType(), messageType);
        }

        switch (messageType)
        {
            case MessageType.RefreshAll:
                if (useAsync)
                {
                    await refresher.RefreshAllAsync().ConfigureAwait(false);
                }
                else
                {
                    refresher.RefreshAll();
                }

                break;

            case MessageType.RefreshById:
                if (ids != null)
                {
                    foreach (var id in ids)
                    {
                        if (id is int intId)
                        {
                            if (useAsync)
                            {
                                await refresher.RefreshAsync(intId).ConfigureAwait(false);
                            }
                            else
                            {
                                refresher.Refresh(intId);
                            }
                        }
                        else if (id is Guid guidId)
                        {
                            if (useAsync)
                            {
                                await refresher.RefreshAsync(guidId).ConfigureAwait(false);
                            }
                            else
                            {
                                refresher.Refresh(guidId);
                            }
                        }
                        else
                        {
                            throw new InvalidOperationException("The id must be either an int or a Guid.");
                        }
                    }
                }

                break;

            case MessageType.RefreshByJson:
                if (refresher is not IJsonCacheRefresher jsonRefresher)
                {
                    throw new InvalidOperationException("The cache refresher " + refresher.GetType() + " is not of type " + typeof(IJsonCacheRefresher));
                }

                if (json is not null)
                {
                    jsonRefresher.RefreshInternal(json);

                    if (useAsync)
                    {
                        await jsonRefresher.RefreshAsync(json).ConfigureAwait(false);
                    }
                    else
                    {
                        jsonRefresher.Refresh(json);
                    }
                }

                break;

            case MessageType.RemoveById:
                if (ids != null)
                {
                    foreach (var id in ids)
                    {
                        if (id is int intId)
                        {
                            if (useAsync)
                            {
                                await refresher.RemoveAsync(intId).ConfigureAwait(false);
                            }
                            else
                            {
                                refresher.Remove(intId);
                            }
                        }
                        else
                        {
                            throw new InvalidOperationException("The id must be an int.");
                        }
                    }
                }

                break;

            default:
                // Case MessageType.RefreshByInstance:
                // Case MessageType.RemoveByInstance:
                throw new NotSupportedException("Invalid message type " + messageType);
        }
    }

    /// <summary>
    /// Executes the strongly typed <see cref="ICacheRefresher{T}" /> on the local/current server.
    /// </summary>
    /// <typeparam name="T">The cache refresher instance type.</typeparam>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <param name="getId">The function that gets the IDs from the instance.</param>
    /// <param name="instances">The instances.</param>
    /// <remarks>
    /// Since this is only for strongly typed <see cref="ICacheRefresher{T}" />, it will throw for message types that are not by instance.
    /// </remarks>
    protected void DeliverLocal<T>(ICacheRefresher refresher, MessageType messageType, Func<T, object> getId, IEnumerable<T> instances)
        => DeliverLocalAsync(refresher, messageType, instances, useAsync: false).GetAwaiter().GetResult();

    /// <summary>
    /// Asynchronously executes the strongly typed <see cref="ICacheRefresher{T}" /> on the local/current server.
    /// </summary>
    /// <typeparam name="T">The cache refresher instance type.</typeparam>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <param name="getId">The function that gets the IDs from the instance.</param>
    /// <param name="instances">The instances.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// Since this is only for strongly typed <see cref="ICacheRefresher{T}" />, it will throw for message types that are not by instance.
    /// </remarks>
    protected Task DeliverLocalAsync<T>(ICacheRefresher refresher, MessageType messageType, Func<T, object> getId, IEnumerable<T> instances)
        => DeliverLocalAsync(refresher, messageType, instances, useAsync: true);

    private static async Task DeliverLocalAsync<T>(ICacheRefresher refresher, MessageType messageType, IEnumerable<T> instances, bool useAsync)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        if (StaticApplicationLogging.Logger.IsEnabled(Microsoft.Extensions.Logging.LogLevel.Debug))
        {
            StaticApplicationLogging.Logger.LogDebug(
            "Invoking refresher {RefresherType} on local server for message type {MessageType}", refresher.GetType(), messageType);
        }

        var typedRefresher = refresher as ICacheRefresher<T>;

        switch (messageType)
        {
            case MessageType.RefreshAll:
                if (useAsync)
                {
                    await refresher.RefreshAllAsync().ConfigureAwait(false);
                }
                else
                {
                    refresher.RefreshAll();
                }

                break;

            case MessageType.RefreshByInstance:
                if (typedRefresher == null)
                {
                    throw new InvalidOperationException("The refresher must be a typed refresher.");
                }

                foreach (T instance in instances)
                {
                    if (useAsync)
                    {
                        await typedRefresher.RefreshAsync(instance).ConfigureAwait(false);
                    }
                    else
                    {
                        typedRefresher.Refresh(instance);
                    }
                }

                break;

            case MessageType.RemoveByInstance:
                if (typedRefresher == null)
                {
                    throw new InvalidOperationException("The cache refresher " + refresher.GetType() + " is not a typed refresher.");
                }

                foreach (T instance in instances)
                {
                    if (useAsync)
                    {
                        await typedRefresher.RemoveAsync(instance).ConfigureAwait(false);
                    }
                    else
                    {
                        typedRefresher.Remove(instance);
                    }
                }

                break;

            default:
                // Case MessageType.RefreshById:
                // Case MessageType.RemoveById:
                // Case MessageType.RefreshByJson:
                throw new NotSupportedException("Invalid message type " + messageType);
        }
    }

    protected abstract void DeliverRemote(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null);

    protected virtual void Deliver<TPayload>(ICacheRefresher refresher, TPayload[] payload)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        // deliver local
        DeliverLocal(refresher, payload);

        DistributePayload(refresher, payload);
    }

    protected virtual void Deliver(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        var idsA = ids?.ToArray();

        // deliver local
        DeliverLocal(refresher, messageType, idsA, json);

        DistributeIds(refresher, messageType, idsA, json);
    }

    protected virtual void Deliver<T>(ICacheRefresher refresher, MessageType messageType, Func<T, object> getId, IEnumerable<T> instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        T[] instancesA = instances.ToArray();

        // deliver local
        DeliverLocal(refresher, messageType, getId, instancesA);

        DistributeInstances(refresher, messageType, getId, instancesA);
    }

    /// <summary>
    /// Asynchronously delivers a payload to the local server and, when required, to the other servers.
    /// </summary>
    /// <typeparam name="TPayload">The type of the payload.</typeparam>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="payload">The payload.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// When a subclass overrides the synchronous method but not this one, the default implementation calls that override,
    /// so the customization is kept. Override both methods to customize the delivery and keep it asynchronous.
    /// </remarks>
    protected virtual async Task DeliverAsync<TPayload>(ICacheRefresher refresher, TPayload[] payload)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        Action<ICacheRefresher, TPayload[]> synchronous = Deliver<TPayload>;
        Func<ICacheRefresher, TPayload[], Task> asynchronous = DeliverAsync<TPayload>;
        if (OverridesOnlySynchronous(synchronous, asynchronous))
        {
            Deliver(refresher, payload);
            return;
        }

        // deliver local
        await DeliverLocalAsync(refresher, payload).ConfigureAwait(false);

        DistributePayload(refresher, payload);
    }

    /// <summary>
    /// Asynchronously delivers a message to the local server and, when required, to the other servers.
    /// </summary>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <param name="ids">The IDs.</param>
    /// <param name="json">The JSON.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// When a subclass overrides the synchronous method but not this one, the default implementation calls that override,
    /// so the customization is kept. Override both methods to customize the delivery and keep it asynchronous.
    /// </remarks>
    protected virtual async Task DeliverAsync(ICacheRefresher refresher, MessageType messageType, IEnumerable<object>? ids = null, string? json = null)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        Action<ICacheRefresher, MessageType, IEnumerable<object>?, string?> synchronous = Deliver;
        Func<ICacheRefresher, MessageType, IEnumerable<object>?, string?, Task> asynchronous = DeliverAsync;
        if (OverridesOnlySynchronous(synchronous, asynchronous))
        {
            Deliver(refresher, messageType, ids, json);
            return;
        }

        var idsA = ids?.ToArray();

        // deliver local
        await DeliverLocalAsync(refresher, messageType, idsA, json).ConfigureAwait(false);

        DistributeIds(refresher, messageType, idsA, json);
    }

    /// <summary>
    /// Asynchronously delivers a message about instances to the local server and, when required, to the other servers.
    /// </summary>
    /// <typeparam name="T">The type of the instances.</typeparam>
    /// <param name="refresher">The cache refresher.</param>
    /// <param name="messageType">The message type.</param>
    /// <param name="getId">The function that gets the IDs from the instance.</param>
    /// <param name="instances">The instances.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// When a subclass overrides the synchronous method but not this one, the default implementation calls that override,
    /// so the customization is kept. Override both methods to customize the delivery and keep it asynchronous.
    /// </remarks>
    protected virtual async Task DeliverAsync<T>(ICacheRefresher refresher, MessageType messageType, Func<T, object> getId, IEnumerable<T> instances)
    {
        ArgumentNullException.ThrowIfNull(refresher);

        Action<ICacheRefresher, MessageType, Func<T, object>, IEnumerable<T>> synchronous = Deliver<T>;
        Func<ICacheRefresher, MessageType, Func<T, object>, IEnumerable<T>, Task> asynchronous = DeliverAsync<T>;
        if (OverridesOnlySynchronous(synchronous, asynchronous))
        {
            Deliver(refresher, messageType, getId, instances);
            return;
        }

        T[] instancesA = instances.ToArray();

        // deliver local
        await DeliverLocalAsync(refresher, messageType, getId, instancesA).ConfigureAwait(false);

        DistributeInstances(refresher, messageType, getId, instancesA);
    }

    private void DistributePayload<TPayload>(ICacheRefresher refresher, TPayload[] payload)
    {
        // distribute?
        if (RequiresDistributed(refresher, MessageType.RefreshByJson) == false)
        {
            return;
        }

        // deliver remote
        var json = _jsonSerializer.Serialize(payload);
        DeliverRemote(refresher, MessageType.RefreshByJson, null, json);
    }

    private void DistributeIds(ICacheRefresher refresher, MessageType messageType, object[]? idsA, string? json)
    {
        // distribute?
        if (RequiresDistributed(refresher, messageType) == false)
        {
            return;
        }

        // deliver remote
        DeliverRemote(refresher, messageType, idsA, json);
    }

    private void DistributeInstances<T>(ICacheRefresher refresher, MessageType messageType, Func<T, object> getId, T[] instancesA)
    {
        // distribute?
        if (RequiresDistributed(refresher, messageType) == false)
        {
            return;
        }

        // deliver remote

        // map ByInstance to ById as there's no remote instances
        if (messageType == MessageType.RefreshByInstance)
        {
            messageType = MessageType.RefreshById;
        }

        if (messageType == MessageType.RemoveByInstance)
        {
            messageType = MessageType.RemoveById;
        }

        // convert instances to identifiers
        var idsA = instancesA.Select(getId).ToArray();

        DeliverRemote(refresher, messageType, idsA);
    }

    // The method of a delegate created from a virtual method is the most derived override. When the asynchronous method
    // is overridden too, that override is what called the base implementation, so calling the synchronous one would
    // deliver twice.
    private static bool OverridesOnlySynchronous(Delegate synchronous, Delegate asynchronous)
        => synchronous.Method.DeclaringType != typeof(ServerMessengerBase)
           && asynchronous.Method.DeclaringType == typeof(ServerMessengerBase);

    #endregion
}
