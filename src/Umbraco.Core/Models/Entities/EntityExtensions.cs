// Copyright (c) Umbraco.
// See LICENSE for more details.

using Umbraco.Cms.Core.Models.Entities;

namespace Umbraco.Extensions;

/// <summary>
///     Provides extension methods for <see cref="IEntity" />.
/// </summary>
public static class EntityExtensions
{
    /// <summary>
    ///     Updates the entity when it is being saved.
    /// </summary>
    public static void UpdatingEntity(this IEntity entity)
    {
        DateTime now = DateTime.UtcNow;

        if (entity.CreateDate == default)
        {
            entity.CreateDate = now;
        }

        // set the update date if not already set
        if (entity.UpdateDate == default ||
            (entity is ICanBeDirty canBeDirty && canBeDirty.IsPropertyDirty("UpdateDate") == false))
        {
            entity.UpdateDate = now;
        }
    }

    /// <summary>
    ///     Updates the entity when it is being saved for the first time.
    /// </summary>
    public static void AddingEntity(this IEntity entity)
    {
        DateTime now = DateTime.UtcNow;
        var canBeDirty = entity as ICanBeDirty;

        // set the create and update dates, if not already set
        if (entity.CreateDate == default || canBeDirty?.IsPropertyDirty("CreateDate") == false)
        {
            entity.CreateDate = now;
        }

        if (entity.UpdateDate == default || canBeDirty?.IsPropertyDirty("UpdateDate") == false)
        {
            entity.UpdateDate = now;
        }
    }

    /// <summary>
    ///     Gets a batch of entities in identifier order, starting after the entity with the given identifier.
    /// </summary>
    /// <param name="entities">The entities.</param>
    /// <param name="afterId">
    ///     The identifier of the last entity of the previous batch, or <see cref="int.MinValue" /> to start with the first entity.
    /// </param>
    /// <param name="batchSize">The maximum number of entities to get.</param>
    /// <returns>The entities of the batch, in identifier order.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="batchSize" /> is zero or negative.</exception>
    internal static IEnumerable<T> TakeBatchAfterId<T>(this IEnumerable<T> entities, int afterId, int batchSize)
        where T : IEntity
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        return entities.Where(x => x.Id > afterId).OrderBy(x => x.Id).Take(batchSize);
    }
}
