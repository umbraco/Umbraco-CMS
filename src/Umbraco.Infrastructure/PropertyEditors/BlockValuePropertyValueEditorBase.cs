using System.Text.Json;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Extensions;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
/// Serves as the base class for property value editors that process block-based property values, parameterized by specific value (<typeparamref name="TValue"/>) and layout (<typeparamref name="TLayout"/>) types.
/// </summary>
public abstract class BlockValuePropertyValueEditorBase<TValue, TLayout> : DataValueEditor, IDataValueReference, IDataValueTags
    where TValue : BlockValue<TLayout>, new()
    where TLayout : class, IBlockLayoutItem, new()
{
    private readonly IDataTypeConfigurationCache _dataTypeConfigurationCache;
    private readonly PropertyEditorCollection _propertyEditors;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly DataValueReferenceFactoryCollection _dataValueReferenceFactoryCollection;
    private readonly BlockEditorVarianceHandler _blockEditorVarianceHandler;
    private readonly ILanguageService _languageService;

    protected BlockValuePropertyValueEditorBase(
        PropertyEditorCollection propertyEditors,
        IDataTypeConfigurationCache dataTypeConfigurationCache,
        IShortStringHelper shortStringHelper,
        IJsonSerializer jsonSerializer,
        DataValueReferenceFactoryCollection dataValueReferenceFactoryCollection,
        BlockEditorVarianceHandler blockEditorVarianceHandler,
        ILanguageService languageService,
        IIOHelper ioHelper,
        DataEditorAttribute attribute)
        : base(shortStringHelper, jsonSerializer, ioHelper, attribute)
    {
        _propertyEditors = propertyEditors;
        _dataTypeConfigurationCache = dataTypeConfigurationCache;
        _jsonSerializer = jsonSerializer;
        _dataValueReferenceFactoryCollection = dataValueReferenceFactoryCollection;
        _blockEditorVarianceHandler = blockEditorVarianceHandler;
        _languageService = languageService;
    }

    /// <summary>
    /// Caches referenced entities for all property values with supporting property editors within the specified block editor data
    /// optimising subsequent retrieval of entities when parsing and converting property values.
    /// </summary>
    /// <remarks>
    /// This method iterates through all property values associated with data editors in the provided
    /// block editor data and invokes caching for referenced entities where supported by the property editor.
    /// </remarks>
    /// <param name="blockEditorData">The block editor data containing content and settings property values to analyze for referenced entities.</param>
    [Obsolete("This method is available for support of request caching retrieved entities in derived property value editors. " +
              "The intention is to supersede this with lazy loaded read locks, which will make this unnecessary. " +
              "Scheduled for removal in Umbraco 19.")]
    protected void CacheReferencedEntities(BlockEditorData<TValue, TLayout>? blockEditorData)
    {
        if (CacheReferencedEntitiesSuppression.IsSuppressed)
        {
            return;
        }

        // Group property values by their associated data editor alias.
        IEnumerable<IGrouping<string, BlockPropertyValue>> valuesByDataEditors = (blockEditorData?.BlockValue.ContentData ?? []).Union(blockEditorData?.BlockValue.SettingsData ?? [])
            .SelectMany(x => x.Values)
            .Where(x => x.EditorAlias is not null && x.Value is not null)
            .GroupBy(x => x.EditorAlias!);

        // Iterate through each group and cache referenced entities if supported by the data editor.
        foreach (IGrouping<string, BlockPropertyValue> valueByDataEditor in valuesByDataEditors)
        {
            IDataEditor? dataEditor = _propertyEditors[valueByDataEditor.Key];
            if (dataEditor is null)
            {
                continue;
            }

            IDataValueEditor valueEditor = dataEditor.GetValueEditor();

            if (valueEditor is ICacheReferencedEntities valueEditorWithPrecaching)
            {
                valueEditorWithPrecaching.CacheReferencedEntities(valueByDataEditor.Select(x => x.Value!));
            }
        }
    }


    /// <inheritdoc />
    public abstract IEnumerable<UmbracoEntityReference> GetReferences(object? value);

    protected abstract TValue CreateWithLayout(IEnumerable<TLayout> layout);

    protected BlockEditorValues<TValue, TLayout> BlockEditorValues
    {
        get => field ?? throw new NullReferenceException($"The property {nameof(BlockEditorValues)} must be initialized at value editor construction");
        set;
    }

    protected IEnumerable<UmbracoEntityReference> GetBlockValueReferences(TValue blockValue)
    {
        var result = new HashSet<UmbracoEntityReference>();
        BlockPropertyValue[] blockPropertyValues = blockValue.ContentData.Concat(blockValue.SettingsData)
            .SelectMany(x => x.Values).ToArray();
        if (blockPropertyValues.Any(p => p.PropertyType is null))
        {
            throw new ArgumentException("One or more block properties did not have a resolved property type. Block editor values must be resolved before attempting to find references within them.", nameof(blockValue));
        }

        foreach (IGrouping<string, object?> valuesByPropertyEditorAlias in blockPropertyValues.GroupBy(x => x.PropertyType!.PropertyEditorAlias, x => x.Value))
        {
            if (!_propertyEditors.TryGet(valuesByPropertyEditorAlias.Key, out IDataEditor? dataEditor))
            {
                continue;
            }

            var distinctValues = valuesByPropertyEditorAlias.Distinct().ToArray();

            if (dataEditor.GetValueEditor() is IDataValueReference reference)
            {
                foreach (UmbracoEntityReference value in distinctValues.SelectMany(reference.GetReferences))
                {
                    result.Add(value);
                }
            }

            IEnumerable<UmbracoEntityReference> references = _dataValueReferenceFactoryCollection.GetReferences(dataEditor, distinctValues);

            foreach (UmbracoEntityReference value in references)
            {
                result.Add(value);
            }
        }

        IEnumerable<IBlockLayoutItem> allExternalLayoutItems = blockValue.Layout.Values
            .SelectMany(layouts => layouts)
            .FlattenLayoutItems()
            .Where(l => l.IsExternalContent);

        foreach (IBlockLayoutItem layout in allExternalLayoutItems)
        {
            result.Add(new UmbracoEntityReference(
                new GuidUdi(Constants.UdiEntityType.Element, layout.ContentKey),
                Constants.Conventions.RelationTypes.RelatedExternalBlockElementAlias));
        }

        return result;
    }

    /// <inheritdoc />
    public abstract IEnumerable<ITag> GetTags(object? value, object? dataTypeConfiguration, int? languageId);

    protected IEnumerable<ITag> GetBlockValueTags(TValue blockValue, int? languageId)
    {
        var result = new List<ITag>();

        // loop through all content and settings data
        foreach (BlockItemData row in blockValue.ContentData.Concat(blockValue.SettingsData))
        {
            foreach (BlockPropertyValue blockPropertyValue in row.Values)
            {
                if (blockPropertyValue.PropertyType is null)
                {
                    throw new ArgumentException("One or more block properties did not have a resolved property type. Block editor values must be resolved before attempting to find tags within them.", nameof(blockValue));
                }

                IDataEditor? propEditor = _propertyEditors[blockPropertyValue.PropertyType.PropertyEditorAlias];

                IDataValueEditor? valueEditor = propEditor?.GetValueEditor();
                if (valueEditor is not IDataValueTags tagsProvider)
                {
                    continue;
                }

                object? configuration = _dataTypeConfigurationCache.GetConfiguration(blockPropertyValue.PropertyType.DataTypeKey);

                var tagLanguageId = blockPropertyValue.Culture is not null
                    ? _languageService.GetAsync(blockPropertyValue.Culture).GetAwaiter().GetResult()?.Id
                    : languageId;
                result.AddRange(tagsProvider.GetTags(blockPropertyValue.Value, configuration, tagLanguageId));
            }
        }

        return result;
    }

    protected void MapBlockValueFromEditor(TValue? editedBlockValue, TValue? currentBlockValue, Guid contentKey)
    {
        // Read fills missing layout keys. Save has to do the same, or a value written without
        // keys (Management API, import, data from before the key existed) is stored as Guid.Empty.
        if (editedBlockValue is not null)
        {
            EnsureLayoutItemKeys(editedBlockValue);
        }

        MapBlockItemDataFromEditor(
            editedBlockValue?.ContentData ?? [],
            currentBlockValue?.ContentData ?? [],
            contentKey);

        MapBlockItemDataFromEditor(
            editedBlockValue?.SettingsData ?? [],
            currentBlockValue?.SettingsData ?? [],
            contentKey);
    }

    private void MapBlockItemDataFromEditor(List<BlockItemData> editedItems, List<BlockItemData> currentItems, Guid contentKey)
    {
        // Create mapping between edited and current block items.
        IEnumerable<BlockStateMapping<BlockItemData>> itemsMapping = GetBlockStatesMapping(editedItems, currentItems, (mapping, current) => mapping.Edited?.Key == current.Key);

        foreach (BlockStateMapping<BlockItemData> itemMapping in itemsMapping)
        {
            // Create mapping between edited and current block item values.
            IEnumerable<BlockStateMapping<BlockPropertyValue>> valuesMapping = GetBlockStatesMapping(itemMapping.Edited?.Values, itemMapping.Current?.Values, (mapping, current) => mapping.Edited?.Alias == current.Alias);

            foreach (BlockStateMapping<BlockPropertyValue> valueMapping in valuesMapping)
            {
                BlockPropertyValue? editedValue = valueMapping.Edited;
                BlockPropertyValue? currentValue = valueMapping.Current;

                IPropertyType propertyType = editedValue?.PropertyType
                    ?? currentValue?.PropertyType
                    ?? throw new ArgumentException("One or more block properties did not have a resolved property type. Block editor values must be resolved before attempting to map them from editor.", nameof(editedItems));

                // Lookup the property editor.
                //
                // While the single block list migration runs, converted values reach here before their data types have
                // been switched over, so the alias still names the Block List editor - which yields null for a value
                // that is already in single block shape, silently replacing the content. The override routes those
                // values to the single block editor instead (https://github.com/umbraco/Umbraco-CMS/issues/23596).
                // TODO (V20): Remove the override along with the obsolete MigrateSingleBlockList it exists for.
                IDataEditor? propertyEditor = _propertyEditors[
                    SingleBlockMigrationEditorAliasOverride.Resolve(
                        propertyType.DataTypeKey,
                        propertyType.PropertyEditorAlias)];
                if (propertyEditor is null)
                {
                    continue;
                }

                // Fetch the property types prevalue.
                var configuration = _dataTypeConfigurationCache.GetConfiguration(propertyType.DataTypeKey);

                // Create a real content property data object.
                var propertyData = new ContentPropertyData(editedValue?.Value, configuration)
                {
                    ContentKey = contentKey,
                    PropertyTypeKey = propertyType.Key,
                };

                // Get the property editor to do it's conversion.
                IDataValueEditor valueEditor = propertyEditor.GetValueEditor();
                var newValue = valueEditor.FromEditor(propertyData, currentValue?.Value);

                // Update the raw value since this is what will get serialized out.
                editedValue?.Value = newValue;
            }
        }
    }

    private sealed class BlockStateMapping<T>
    {
        /// <summary>
        /// Gets or sets the edited value for the block, or <c>null</c> if no edited value is present.
        /// </summary>
        public T? Edited { get; set; }

        /// <summary>
        /// Gets or sets the current mapped block state value of type <typeparamref name="T"/>.
        /// </summary>
        public T? Current { get; set; }
    }

    private static IEnumerable<BlockStateMapping<T>> GetBlockStatesMapping<T>(IList<T>? editedItems, IList<T>? currentItems, Func<BlockStateMapping<T>, T, bool> condition)
    {
        // filling with edited items first
        List<BlockStateMapping<T>> mapping = editedItems?
            .Select(editedItem => new BlockStateMapping<T>
            {
                Current = default,
                Edited = editedItem,
            })
            .ToList()
            ?? [];

        if (currentItems is null)
        {
            return mapping;
        }

        // then adding current items
        foreach (T currentItem in currentItems)
        {
            BlockStateMapping<T>? mappingItem = mapping.FirstOrDefault(x => condition(x, currentItem));

            if (mappingItem == null) // if there is no edited item, then adding just current
            {
                mapping.Add(new BlockStateMapping<T>
                {
                    Current = currentItem,
                    Edited = default,
                });
            }
            else
            {
                mappingItem.Current = currentItem;
            }
        }

        return mapping;
    }

    protected void MapBlockValueToEditor(IProperty property, TValue blockValue, string? culture, string? segment)
    {
        EnsureLayoutItemKeys(blockValue);

        MapBlockItemDataToEditor(property, blockValue.ContentData, culture, segment);
        MapBlockItemDataToEditor(property, blockValue.SettingsData, culture, segment);
        _blockEditorVarianceHandler.AlignExposeVariance(blockValue, culture);
        blockValue.Expose = blockValue.Expose
            .OrderBy(variation => variation.Culture, StringComparer.Ordinal)
            .ThenBy(variation => variation.ContentKey)
            .ToList();
    }

    // Ensures that all layout items, at every depth, have a key (for backwards data format compatibility).
    // A missing key deserializes to Guid.Empty. The fallback must give the same result every time it runs, as
    // values are filled on read without being persisted, and it must keep keys unique within the value. The
    // content key is used unless another layout item already has it as its key (the same content can be placed
    // more than once), in which case a key is derived from the content key and the occurrence.
    private static void EnsureLayoutItemKeys(TValue blockValue)
    {
        if (!blockValue.Layout.TryGetValue(blockValue.PropertyEditorAlias, out IEnumerable<IBlockLayoutItem>? layout))
        {
            return;
        }

        var layoutItems = new List<IBlockLayoutItem>();
        foreach (IBlockLayoutItem layoutItem in layout)
        {
            CollectLayoutItems(layoutItem, layoutItems);
        }

        var usedKeys = layoutItems
            .Where(layoutItem => layoutItem.Key != Guid.Empty)
            .Select(layoutItem => layoutItem.Key)
            .ToHashSet();

        foreach (IBlockLayoutItem layoutItem in layoutItems.Where(layoutItem => layoutItem.Key == Guid.Empty && layoutItem.ContentKey != Guid.Empty).ToList())
        {
            Guid key = layoutItem.ContentKey;
            for (var occurrence = 1; usedKeys.Contains(key); occurrence++)
            {
                key = BlockLayoutItemKeyGenerator.CreateKey(layoutItem.ContentKey, occurrence);
            }

            layoutItem.Key = key;
            usedKeys.Add(key);
        }
    }

    private static void CollectLayoutItems(IBlockLayoutItem layoutItem, List<IBlockLayoutItem> layoutItems)
    {
        layoutItems.Add(layoutItem);
        foreach (IBlockLayoutItem containedLayout in layoutItem.GetContainedLayouts())
        {
            CollectLayoutItems(containedLayout, layoutItems);
        }
    }

    protected IEnumerable<Guid> ConfiguredElementTypeKeys(IBlockConfiguration configuration)
    {
        yield return configuration.ContentElementTypeKey;
        if (configuration.SettingsElementTypeKey is not null)
        {
            yield return configuration.SettingsElementTypeKey.Value;
        }
    }

    private void MapBlockItemDataToEditor(IProperty property, List<BlockItemData> items, string? culture, string? segment)
    {
        var valueEditorsByKey = new Dictionary<Guid, IDataValueEditor>();

        foreach (BlockItemData item in items)
        {
            // if changes were made to the element type variations, we need those changes reflected in the block property values.
            // for regular content this happens when a content type is saved (copies of property values are created in the DB),
            // but for local block level properties we don't have that kind of handling, so we to do it manually.
            // to be friendly we'll map the values onto the culture being aligned - falling back to the default language -
            // instead of performing a hard reset of the property values (which would likely be the most correct thing to
            // do from a data point of view).
            item.Values = _blockEditorVarianceHandler.AlignPropertyVarianceAsync(item.Values, culture).GetAwaiter().GetResult()
                .OrderBy(value => value.Culture, StringComparer.Ordinal)
                .ThenBy(value => value.Segment, StringComparer.Ordinal)
                .ThenBy(value => value.Alias, StringComparer.Ordinal)
                .ToList();
            foreach (BlockPropertyValue blockPropertyValue in item.Values)
            {
                IPropertyType? propertyType = blockPropertyValue.PropertyType ?? throw new ArgumentException("One or more block properties did not have a resolved property type. Block editor values must be resolved before attempting to map them to editor.", nameof(items));

                IDataEditor? propertyEditor = _propertyEditors[propertyType.PropertyEditorAlias];
                if (propertyEditor is null)
                {
                    // leave the current block property value as-is - will be used to render a fallback output in the client
                    continue;
                }

                if (!valueEditorsByKey.TryGetValue(propertyType.DataTypeKey, out IDataValueEditor? valueEditor))
                {
                    var configuration = _dataTypeConfigurationCache.GetConfiguration(propertyType.DataTypeKey);
                    valueEditor = propertyEditor.GetValueEditor(configuration);

                    valueEditorsByKey.Add(propertyType.DataTypeKey, valueEditor);
                }

                var tempProp = new Property(propertyType);
                tempProp.SetValue(blockPropertyValue.Value, blockPropertyValue.Culture, blockPropertyValue.Segment);

                var editorValue = valueEditor.ToEditor(tempProp, blockPropertyValue.Culture, blockPropertyValue.Segment);

                // update the raw value since this is what will get serialized out
                blockPropertyValue.Value = editorValue;
            }
        }
    }

    /// <summary>
    /// Updates the invariant data in the source with the invariant data in the value if allowed
    /// </summary>
    /// <param name="source">The source block editor data.</param>
    /// <param name="target">The target block editor data.</param>
    /// <param name="canUpdateInvariantData">Whether invariant data can be updated.</param>
    /// <returns>The merged block editor data, or null.</returns>
    internal virtual BlockEditorData<TValue, TLayout>? UpdateSourceInvariantData(BlockEditorData<TValue, TLayout>? source, BlockEditorData<TValue, TLayout>? target, bool canUpdateInvariantData)
    {
        if (source is null && target is null)
        {
            return null;
        }

        if (source is null)
        {
            return MergeNewInvariant(target!, canUpdateInvariantData);
        }

        if (target is null)
        {
            return MergeRemovalInvariant(source, canUpdateInvariantData);
        }

        return MergeInvariant(source, target, canUpdateInvariantData);
    }

    internal virtual object? MergeVariantInvariantPropertyValue(
        object? sourceValue,
        object? targetValue,
        bool canUpdateInvariantData,
        HashSet<string> allowedCultures)
    {
        if (canUpdateInvariantData is false && targetValue is null)
        {
            return sourceValue;
        }

        BlockEditorData<TValue, TLayout>? source = BlockEditorValues.DeserializeAndClean(sourceValue);
        BlockEditorData<TValue, TLayout>? target = BlockEditorValues.DeserializeAndClean(targetValue);

        TValue? mergedBlockValue =
            MergeVariantInvariantPropertyValueTyped(source, target, canUpdateInvariantData, allowedCultures);
        if (mergedBlockValue is null)
        {
            return null;
        }

        return _jsonSerializer.Serialize(mergedBlockValue);
    }

    internal virtual TValue? MergeVariantInvariantPropertyValueTyped(
        BlockEditorData<TValue, TLayout>? source,
        BlockEditorData<TValue, TLayout>? target,
        bool canUpdateInvariantData,
        HashSet<string> allowedCultures)
    {
        BlockEditorData<TValue, TLayout>? mergedInvariant = UpdateSourceInvariantData(source, target, canUpdateInvariantData);

        // if the structure (invariant) is not defined after merger, the target content does not matter
        if (mergedInvariant?.Layout is null)
        {
            return null;
        }

        // since we merged the invariant data (layout) before we get to this point
        // we just need an empty valid object to run comparisons at this point
        source ??= new BlockEditorData<TValue, TLayout>([], new TValue());

        // update the target with the merged invariant
        target!.BlockValue.Layout = mergedInvariant.BlockValue.Layout;

        // remove all the blocks that are no longer part of the layout
        target.BlockValue.ContentData.RemoveAll(contentBlock =>
            target.Layout!.Any(layoutItem => layoutItem.ReferencesContent(contentBlock.Key)) is false);
        // remove any exposes that no longer have content assigned to them
        target.BlockValue.Expose.RemoveAll(expose => target.BlockValue.ContentData.Any(data => data.Key == expose.ContentKey) is false);

        target.BlockValue.SettingsData.RemoveAll(settingsBlock =>
            target.Layout!.Any(layoutItem => layoutItem.ReferencesSetting(settingsBlock.Key)) is false);

        CleanupVariantValues(source.BlockValue.ContentData, target.BlockValue.ContentData, canUpdateInvariantData, allowedCultures);
        CleanupVariantValues(source.BlockValue.SettingsData, target.BlockValue.SettingsData, canUpdateInvariantData, allowedCultures);

        // every source block value for a culture that is not allowed to be edited should be present on the target
        RestoreMissingValues(
            source.BlockValue.ContentData,
            target.BlockValue.ContentData,
            mergedInvariant.Layout,
            (layoutItem, itemData) => layoutItem.ContentKey == itemData.Key,
            canUpdateInvariantData,
            allowedCultures);
        RestoreMissingValues(
            source.BlockValue.SettingsData,
            target.BlockValue.SettingsData,
            mergedInvariant.Layout,
            (layoutItem, itemData) => layoutItem.SettingsKey == itemData.Key,
            canUpdateInvariantData,
            allowedCultures);

        // update the expose list from source for any blocks that were restored
        var missingSourceExposes =
            source.BlockValue.Expose.Where(sourceExpose =>
                target.BlockValue.Expose.Any(targetExpose => targetExpose.ContentKey == sourceExpose.ContentKey) is false
                && target.BlockValue.ContentData.Any(data => data.Key == sourceExpose.ContentKey)).ToList();
        foreach (BlockItemVariation missingSourceExpose in missingSourceExposes)
        {
            target.BlockValue.Expose.Add(missingSourceExpose);
        }

        return target.BlockValue;
    }

    private void RestoreMissingValues(
        List<BlockItemData> sourceBlockItemData,
        List<BlockItemData> targetBlockItemData,
        IEnumerable<TLayout> mergedLayout,
        Func<TLayout, BlockItemData, bool> relevantBlockItemMatcher,
        bool canUpdateInvariantData,
        HashSet<string> allowedCultures)
    {
        IEnumerable<BlockItemData> blockItemsToCheck = sourceBlockItemData.Where(itemData =>
            mergedLayout.Any(layoutItem => relevantBlockItemMatcher(layoutItem, itemData)));
        foreach (BlockItemData blockItemData in blockItemsToCheck)
        {
            var relevantValues = blockItemData.Values.Where(value =>
                (value.Culture is null && canUpdateInvariantData is false)
                || (value.Culture is not null && allowedCultures.Contains(value.Culture) is false)).ToList();
            if (relevantValues.Count < 1)
            {
                continue;
            }

            BlockItemData targetBlockData =
                targetBlockItemData.FirstOrDefault(itemData => itemData.Key == blockItemData.Key)
                ?? new BlockItemData(blockItemData.Key, blockItemData.ContentTypeKey, blockItemData.ContentTypeAlias);
            foreach (BlockPropertyValue missingValue in relevantValues.Where(value => targetBlockData.Values.Any(targetValue =>
                         targetValue.Alias == value.Alias
                         && targetValue.Culture == value.Culture
                         && targetValue.Segment == value.Segment) is false))
            {
                targetBlockData.Values.Add(missingValue);
            }

            if (targetBlockItemData.Any(existingBlockItemData => existingBlockItemData.Key == targetBlockData.Key) is false)
            {
                targetBlockItemData.Add(blockItemData);
            }
        }
    }

    private void CleanupVariantValues(
        List<BlockItemData> sourceBlockItems,
        List<BlockItemData> targetBlockItems,
        bool canUpdateInvariantData,
        HashSet<string> allowedCultures)
    {
        // merge the source values into the target values per culture
        foreach (BlockItemData targetBlockItem in targetBlockItems)
        {
            BlockItemData? sourceBlockItem = sourceBlockItems.FirstOrDefault(i => i.Key == targetBlockItem.Key);

            var valuesToRemove = new List<BlockPropertyValue>();

            foreach (BlockPropertyValue targetBlockPropertyValue in targetBlockItem.Values)
            {
                // The segment has to take part in the match, or a segment variant value would be restored from
                // another segment of the same culture.
                BlockPropertyValue? sourceBlockPropertyValue = sourceBlockItem?.Values.FirstOrDefault(v
                    => v.Alias == targetBlockPropertyValue.Alias
                       && v.Culture == targetBlockPropertyValue.Culture
                       && v.Segment == targetBlockPropertyValue.Segment);

                // todo double check if this path can have an invariant value, but it shouldn't right???
                // => it can be a null culture, but we shouldn't do anything? as the invariant section should have done it already
                if ((targetBlockPropertyValue.Culture is null && canUpdateInvariantData == false)
                    || (targetBlockPropertyValue.Culture is not null && allowedCultures.Contains(targetBlockPropertyValue.Culture) is false))
                {
                    // not allowed to update this culture, set the value back to the source
                    if (sourceBlockPropertyValue is null)
                    {
                        valuesToRemove.Add(targetBlockPropertyValue);
                    }
                    else
                    {
                        targetBlockPropertyValue.Value = sourceBlockPropertyValue.Value;
                    }

                    continue;
                }

                // is this another editor that supports partial merging? i.e. blocks within blocks.
                IDataEditor? mergingDataEditor = null;
                var shouldPerformPartialMerge = targetBlockPropertyValue.PropertyType is not null
                                  && _propertyEditors.TryGet(targetBlockPropertyValue.PropertyType.PropertyEditorAlias, out mergingDataEditor)
                                  && mergingDataEditor.CanMergePartialPropertyValues(targetBlockPropertyValue.PropertyType);

                if (shouldPerformPartialMerge is false)
                {
                    continue;
                }

                // marge subdata
                targetBlockPropertyValue.Value = mergingDataEditor!.MergeVariantInvariantPropertyValue(
                    sourceBlockPropertyValue?.Value,
                    targetBlockPropertyValue.Value,
                    canUpdateInvariantData,
                    allowedCultures);
            }

            foreach (BlockPropertyValue value in valuesToRemove)
            {
                targetBlockItem.Values.Remove(value);
            }
        }
    }

    private BlockEditorData<TValue, TLayout>? MergeNewInvariant(BlockEditorData<TValue, TLayout> target, bool canUpdateInvariantData)
    {
        if (canUpdateInvariantData is false)
        {
            // source value was null and not allowed to update the structure which is invariant => nothing remains
            return null;
        }

        // create a new source object based on the target value that only has the invariant data (structure)
        return target.Layout is not null
            ? new BlockEditorData<TValue, TLayout>([], CreateWithLayout(target.Layout))
            : null;
    }

    private BlockEditorData<TValue, TLayout>? MergeRemovalInvariant(BlockEditorData<TValue, TLayout> source, bool canUpdateInvariantData)
    {
        if (canUpdateInvariantData)
        {
            // if the structure is removed, everything is gone anyway
            return null;
        }

        // create a new target object based on the source value that only has the invariant data (structure)
        return source.Layout is not null
            ? new BlockEditorData<TValue, TLayout>([], CreateWithLayout(source.Layout))
            : null;
    }

    private BlockEditorData<TValue, TLayout> MergeInvariant(BlockEditorData<TValue, TLayout> source, BlockEditorData<TValue, TLayout> target, bool canUpdateInvariantData)
    {
        if (canUpdateInvariantData)
        {
            source.BlockValue.Layout = target.BlockValue.Layout;
            source.BlockValue.Expose = target.BlockValue.Expose;
        }

        return source;
    }

    internal virtual object? MergePartialPropertyValueForCulture(object? sourceValue, object? targetValue, string? culture)
    {
        if (sourceValue is null)
        {
            return null;
        }

        // parse the source value as block editor data
        BlockEditorData<TValue, TLayout>? sourceBlockEditorValues = BlockEditorValues.DeserializeAndClean(sourceValue);
        if (sourceBlockEditorValues?.Layout is null)
        {
            return null;
        }

        // parse the target value as block editor data (fallback to an empty set of block editor data)
        BlockEditorData<TValue, TLayout> targetBlockEditorValues =
            (targetValue is not null ? BlockEditorValues.DeserializeAndClean(targetValue) : null)
            ?? new BlockEditorData<TValue, TLayout>([], CreateWithLayout(sourceBlockEditorValues.Layout));

        TValue mergeResult = MergeBlockEditorDataForCulture(sourceBlockEditorValues.BlockValue, targetBlockEditorValues.BlockValue, culture);
        SortBlockItemValuesByCulture(mergeResult);
        return _jsonSerializer.Serialize(mergeResult);
    }

    /// <summary>
    /// Determines the specific cultures that contain an actual content, settings, or exposure change within an
    /// otherwise culture-invariant block property value, by deserializing and comparing <paramref name="sourceValue"/>
    /// (edited) against <paramref name="targetValue"/> (published).
    /// </summary>
    /// <param name="sourceValue">The source (edited) property value.</param>
    /// <param name="targetValue">The target (published) property value.</param>
    /// <param name="defaultCulture">
    /// The default culture to attribute a change to when it cannot be tied to one specific culture (e.g. a
    /// genuinely invariant nested value, or a purely structural change).
    /// </param>
    /// <returns>
    /// The set of cultures containing an actual edit, or an empty collection if neither value can be
    /// resolved as block editor data - callers should treat an empty collection as "unable to narrow down the
    /// affected culture(s)" and fall back to flagging <paramref name="defaultCulture"/> as edited.
    /// </returns>
    internal virtual IEnumerable<string> GetChangedCulturesForPartialPropertyValues(object? sourceValue, object? targetValue, string defaultCulture)
    {
        BlockEditorData<TValue, TLayout>? sourceBlockEditorData = sourceValue is not null ? BlockEditorValues.DeserializeAndClean(sourceValue) : null;
        BlockEditorData<TValue, TLayout>? targetBlockEditorData = targetValue is not null ? BlockEditorValues.DeserializeAndClean(targetValue) : null;

        if (sourceBlockEditorData is null && targetBlockEditorData is null)
        {
            // nothing resolvable on either side - let the caller fall back to the default culture.
            return [];
        }

        return GetChangedCulturesForBlockValue(sourceBlockEditorData?.BlockValue, targetBlockEditorData?.BlockValue, defaultCulture);
    }

    /// <summary>
    /// Compares two block values and returns the set of cultures for which a nested, culture-variant block
    /// property value or block exposure differs (added, removed, or changed) between
    /// <paramref name="sourceBlockValue"/> (edited) and <paramref name="targetBlockValue"/> (published). Block
    /// layout is not compared, as it is invariant and shared between all cultures.
    /// </summary>
    /// <param name="sourceBlockValue">The source (edited) block value, or <c>null</c> if none exists.</param>
    /// <param name="targetBlockValue">The target (published) block value, or <c>null</c> if none has been published yet.</param>
    /// <param name="defaultCulture">The culture to attribute a changed, genuinely invariant value or exposure entry to.</param>
    /// <returns>
    /// The set of cultures for which a content, settings, or exposure change was detected. A changed
    /// value or exposure entry that is itself culture-invariant is attributed to <paramref name="defaultCulture"/>.
    /// </returns>
    protected HashSet<string> GetChangedCulturesForBlockValue(TValue? sourceBlockValue, TValue? targetBlockValue, string defaultCulture)
    {
        var changedCultures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        IList<BlockItemVariation> sourceExpose = sourceBlockValue?.Expose ?? [];
        IList<BlockItemVariation> targetExpose = targetBlockValue?.Expose ?? [];

        CollectChangedCultures(sourceBlockValue?.ContentData ?? [], targetBlockValue?.ContentData ?? [], sourceExpose, targetExpose, defaultCulture, changedCultures);
        CollectChangedCultures(sourceBlockValue?.SettingsData ?? [], targetBlockValue?.SettingsData ?? [], sourceExpose, targetExpose, defaultCulture, changedCultures);
        CollectChangedExposureCultures(sourceExpose, targetExpose, defaultCulture, changedCultures);

        return changedCultures;
    }

    /// <summary>
    /// Compares the exposure of two block values and returns the set of cultures for which a block's exposure
    /// was toggled (added or removed) between <paramref name="sourceExpose"/> (edited) and
    /// <paramref name="targetExpose"/> (published). Unlike layout, which is invariant/shared between all
    /// cultures, exposure is culture-specific - a block can be exposed for one culture and hidden for another.
    /// </summary>
    /// <param name="sourceExpose">The source (edited) exposure entries.</param>
    /// <param name="targetExpose">The target (published) exposure entries.</param>
    /// <param name="defaultCulture">The culture to attribute a toggled, genuinely invariant exposure entry to.</param>
    /// <param name="changedCultures">The set that any changed cultures are added to.</param>
    private static void CollectChangedExposureCultures(
        IList<BlockItemVariation> sourceExpose,
        IList<BlockItemVariation> targetExpose,
        string defaultCulture,
        HashSet<string> changedCultures)
    {
        var sourceKeys = sourceExpose.Select(ToKey).ToHashSet();
        var targetKeys = targetExpose.Select(ToKey).ToHashSet();

        foreach (BlockItemVariation sourceVariation in sourceExpose)
        {
            if (targetKeys.Contains(ToKey(sourceVariation)) is false)
            {
                changedCultures.Add(sourceVariation.Culture ?? defaultCulture);
            }
        }

        foreach (BlockItemVariation targetVariation in targetExpose)
        {
            if (sourceKeys.Contains(ToKey(targetVariation)) is false)
            {
                changedCultures.Add(targetVariation.Culture ?? defaultCulture);
            }
        }

        static (Guid ContentKey, string? Culture) ToKey(BlockItemVariation variation) =>
            (variation.ContentKey, variation.Culture);
    }

    private void CollectChangedCultures(
        List<BlockItemData> sourceBlockItems,
        List<BlockItemData> targetBlockItems,
        IList<BlockItemVariation> sourceExpose,
        IList<BlockItemVariation> targetExpose,
        string defaultCulture,
        HashSet<string> changedCultures)
    {
        Dictionary<Guid, BlockItemData> sourceBlockItemsByKey = ToBlockItemsByKey(sourceBlockItems);
        Dictionary<Guid, BlockItemData> targetBlockItemsByKey = ToBlockItemsByKey(targetBlockItems);

        // blocks removed entirely (present in published, gone from edited): every value they held is an edit
        // for its own culture. A value that is itself culture-invariant is only ever rendered for the
        // cultures the block was exposed to - not to every culture - so it's attributed to those instead of
        // the default culture.
        foreach (BlockItemData targetBlockItem in targetBlockItems)
        {
            if (sourceBlockItemsByKey.ContainsKey(targetBlockItem.Key))
            {
                continue;
            }

            foreach (BlockPropertyValue targetBlockPropertyValue in targetBlockItem.Values)
            {
                AddCultureForRemovedOrAddedBlockValue(targetBlockPropertyValue.Culture, targetBlockItem.Key, targetExpose, defaultCulture, changedCultures);
            }
        }

        foreach (BlockItemData sourceBlockItem in sourceBlockItems)
        {
            if (targetBlockItemsByKey.TryGetValue(sourceBlockItem.Key, out BlockItemData? targetBlockItem) is false)
            {
                // block newly added in the edited value: every value it holds is an edit for its own culture,
                // with culture-invariant values attributed to the block's exposed cultures (see above).
                foreach (BlockPropertyValue sourceBlockPropertyValue in sourceBlockItem.Values)
                {
                    AddCultureForRemovedOrAddedBlockValue(sourceBlockPropertyValue.Culture, sourceBlockItem.Key, sourceExpose, defaultCulture, changedCultures);
                }

                continue;
            }

            Dictionary<(string Alias, string? Culture, string? Segment), BlockPropertyValue> sourceValuesByKey = ToBlockPropertyValuesByKey(sourceBlockItem.Values);
            Dictionary<(string Alias, string? Culture, string? Segment), BlockPropertyValue> targetValuesByKey = ToBlockPropertyValuesByKey(targetBlockItem.Values);

            // values removed from an existing block also count as edits for their own culture.
            foreach (BlockPropertyValue targetBlockPropertyValue in targetBlockItem.Values)
            {
                if (sourceValuesByKey.ContainsKey(ToKey(targetBlockPropertyValue)) is false)
                {
                    changedCultures.Add(targetBlockPropertyValue.Culture ?? defaultCulture);
                }
            }

            foreach (BlockPropertyValue sourceBlockPropertyValue in sourceBlockItem.Values)
            {
                targetValuesByKey.TryGetValue(ToKey(sourceBlockPropertyValue), out BlockPropertyValue? targetBlockPropertyValue);

                // short-circuit for identical block values.
                if (targetBlockPropertyValue is not null
                    && BlockPropertyValuesAreEqual(sourceBlockPropertyValue.Value, targetBlockPropertyValue.Value))
                {
                    continue;
                }

                // is this another editor that supports partial merging? i.e. blocks within blocks - recurse,
                // mirroring the recursion performed by MergePartialPropertyValueForCulture.
                IDataEditor? nestedDataEditor = null;
                var isNestedPartialMergeEditor = sourceBlockPropertyValue.PropertyType is not null
                    && _propertyEditors.TryGet(sourceBlockPropertyValue.PropertyType.PropertyEditorAlias, out nestedDataEditor)
                    && nestedDataEditor.CanMergePartialPropertyValues(sourceBlockPropertyValue.PropertyType);

                if (isNestedPartialMergeEditor)
                {
                    var nestedChangedCultures = nestedDataEditor!.GetChangedCulturesForPartialPropertyValues(
                        sourceBlockPropertyValue.Value,
                        targetBlockPropertyValue?.Value,
                        defaultCulture)
                        .ToArray();

                    if (nestedChangedCultures.Length is 0)
                    {
                        // nested editor couldn't determine specifics - be conservative.
                        changedCultures.Add(sourceBlockPropertyValue.Culture ?? defaultCulture);
                    }
                    else
                    {
                        changedCultures.UnionWith(nestedChangedCultures);
                    }

                    continue;
                }

                if (targetBlockPropertyValue is null)
                {
                    changedCultures.Add(sourceBlockPropertyValue.Culture ?? defaultCulture);
                    continue;
                }

                if (!BlockPropertyValuesAreEqual(sourceBlockPropertyValue.Value, targetBlockPropertyValue.Value))
                {
                    changedCultures.Add(sourceBlockPropertyValue.Culture ?? defaultCulture);
                }
            }
        }

        static Dictionary<Guid, BlockItemData> ToBlockItemsByKey(List<BlockItemData> blockItems)
        {
            var result = new Dictionary<Guid, BlockItemData>(blockItems.Count);
            foreach (BlockItemData blockItem in blockItems)
            {
                result.TryAdd(blockItem.Key, blockItem);
            }

            return result;
        }

        static Dictionary<(string Alias, string? Culture, string? Segment), BlockPropertyValue> ToBlockPropertyValuesByKey(IList<BlockPropertyValue> values)
        {
            var result = new Dictionary<(string Alias, string? Culture, string? Segment), BlockPropertyValue>(values.Count);
            foreach (BlockPropertyValue value in values)
            {
                result.TryAdd(ToKey(value), value);
            }

            return result;
        }

        static (string Alias, string? Culture, string? Segment) ToKey(BlockPropertyValue value) =>
            (value.Alias, value.Culture, value.Segment);
    }

    /// <summary>
    /// Determines whether two stored block property values represent the same content. Block item values and
    /// exposures are compared regardless of their order, while the layout is compared exactly, as it defines the
    /// order of the blocks. An empty layout key is compared as the key the fallback assigns to it, so persisting that
    /// fallback is not a difference.
    /// </summary>
    /// <param name="editedValue">The edited property value.</param>
    /// <param name="publishedValue">The published property value.</param>
    /// <returns><c>true</c> if the values represent the same content; otherwise, <c>false</c>.</returns>
    internal virtual bool ArePropertyValuesEquivalent(object? editedValue, object? publishedValue)
    {
        if (Equals(editedValue, publishedValue))
        {
            return true;
        }

        BlockEditorData<TValue, TLayout>? editedBlockEditorData;
        BlockEditorData<TValue, TLayout>? publishedBlockEditorData;
        try
        {
            editedBlockEditorData = BlockEditorValues.DeserializeAndClean(editedValue);
            publishedBlockEditorData = BlockEditorValues.DeserializeAndClean(publishedValue);
        }
        catch (JsonException)
        {
            return false;
        }

        return BlockValuesAreEquivalent(editedBlockEditorData?.BlockValue, publishedBlockEditorData?.BlockValue);
    }

    /// <summary>
    /// Determines whether two block values represent the same content. Block item values and exposures are compared
    /// regardless of their order, while the layout is compared exactly, as it defines the order of the blocks.
    /// An empty layout key, at any depth, is compared as the key the fallback assigns to it.
    /// </summary>
    /// <param name="editedBlockValue">The edited block value, or <c>null</c> if it has no blocks.</param>
    /// <param name="publishedBlockValue">The published block value, or <c>null</c> if it has no blocks.</param>
    /// <returns><c>true</c> if the block values represent the same content; otherwise, <c>false</c>.</returns>
    protected bool BlockValuesAreEquivalent(TValue? editedBlockValue, TValue? publishedBlockValue)
    {
        if (editedBlockValue is null || publishedBlockValue is null)
        {
            return editedBlockValue is null && publishedBlockValue is null;
        }

        // A missing key deserializes to Guid.Empty and is filled by the same fallback on read and on save.
        // Writing that fallback, at every depth, is not a content edit.
        EnsureLayoutItemKeys(editedBlockValue);
        EnsureLayoutItemKeys(publishedBlockValue);

        return _jsonSerializer.Serialize(editedBlockValue.GetLayouts()?.ToArray()) == _jsonSerializer.Serialize(publishedBlockValue.GetLayouts()?.ToArray())
               && BlockItemDataAreEquivalent(editedBlockValue.ContentData, publishedBlockValue.ContentData)
               && BlockItemDataAreEquivalent(editedBlockValue.SettingsData, publishedBlockValue.SettingsData)
               && editedBlockValue.Expose.Select(ToExposeKey).ToHashSet().SetEquals(publishedBlockValue.Expose.Select(ToExposeKey));

        static (Guid ContentKey, string? Culture) ToExposeKey(BlockItemVariation variation) =>
            (variation.ContentKey, variation.Culture);
    }

    private bool BlockItemDataAreEquivalent(List<BlockItemData> editedBlockItems, List<BlockItemData> publishedBlockItems)
    {
        Dictionary<Guid, BlockItemData>? editedBlockItemsByKey = ToUniqueDictionary(editedBlockItems, blockItem => blockItem.Key);
        Dictionary<Guid, BlockItemData>? publishedBlockItemsByKey = ToUniqueDictionary(publishedBlockItems, blockItem => blockItem.Key);
        if (editedBlockItemsByKey is null || publishedBlockItemsByKey is null || editedBlockItemsByKey.Count != publishedBlockItemsByKey.Count)
        {
            return false;
        }

        foreach (BlockItemData editedBlockItem in editedBlockItems)
        {
            if (publishedBlockItemsByKey.TryGetValue(editedBlockItem.Key, out BlockItemData? publishedBlockItem) is false
                || editedBlockItem.ContentTypeKey != publishedBlockItem.ContentTypeKey
                || BlockItemValuesAreEquivalent(editedBlockItem.Values, publishedBlockItem.Values) is false)
            {
                return false;
            }
        }

        return true;
    }

    private bool BlockItemValuesAreEquivalent(IList<BlockPropertyValue> editedValues, IList<BlockPropertyValue> publishedValues)
    {
        Dictionary<(string Alias, string? Culture, string? Segment), BlockPropertyValue>? editedValuesByKey = ToUniqueDictionary(editedValues, ToKey);
        Dictionary<(string Alias, string? Culture, string? Segment), BlockPropertyValue>? publishedValuesByKey = ToUniqueDictionary(publishedValues, ToKey);
        if (editedValuesByKey is null || publishedValuesByKey is null || editedValuesByKey.Count != publishedValuesByKey.Count)
        {
            return false;
        }

        foreach (BlockPropertyValue editedBlockPropertyValue in editedValues)
        {
            if (publishedValuesByKey.TryGetValue(ToKey(editedBlockPropertyValue), out BlockPropertyValue? publishedBlockPropertyValue) is false)
            {
                return false;
            }

            if (BlockPropertyValuesAreEqual(editedBlockPropertyValue.Value, publishedBlockPropertyValue.Value))
            {
                continue;
            }

            // values of nested editors (i.e. blocks within blocks) may represent the same content in a different order.
            var isEquivalentNestedValue = editedBlockPropertyValue.PropertyType is not null
                && _propertyEditors.TryGet(editedBlockPropertyValue.PropertyType.PropertyEditorAlias, out IDataEditor? nestedDataEditor)
                && nestedDataEditor.ArePropertyValuesEquivalent(editedBlockPropertyValue.Value, publishedBlockPropertyValue.Value);
            if (isEquivalentNestedValue is false)
            {
                return false;
            }
        }

        return true;

        static (string Alias, string? Culture, string? Segment) ToKey(BlockPropertyValue value) =>
            (value.Alias, value.Culture, value.Segment);
    }

    private static Dictionary<TKey, TItem>? ToUniqueDictionary<TKey, TItem>(IEnumerable<TItem> items, Func<TItem, TKey> keySelector)
        where TKey : notnull
    {
        var result = new Dictionary<TKey, TItem>();
        foreach (TItem item in items)
        {
            if (result.TryAdd(keySelector(item), item) is false)
            {
                return null;
            }
        }

        return result;
    }

    /// <summary>
    /// Attributes a value belonging to a wholly added or removed block to a culture. A culture-variant value is
    /// attributed to its own culture directly. A culture-invariant value is attributed to whichever culture(s)
    /// the block itself was exposed to - since a block only ever renders for its exposed cultures, an invariant
    /// value inside it is never actually "visible" for anything else - falling back to
    /// <paramref name="defaultCulture"/> only when the block carries no culture-specific exposure at all.
    /// </summary>
    private static void AddCultureForRemovedOrAddedBlockValue(
        string? valueCulture,
        Guid blockKey,
        IList<BlockItemVariation> expose,
        string defaultCulture,
        HashSet<string> changedCultures)
    {
        if (valueCulture is not null)
        {
            changedCultures.Add(valueCulture);
            return;
        }

        var exposedCultures = expose
            .Where(variation => variation.ContentKey == blockKey && variation.Culture is not null)
            .Select(variation => variation.Culture!)
            .ToArray();

        if (exposedCultures.Length > 0)
        {
            changedCultures.UnionWith(exposedCultures);
        }
        else
        {
            changedCultures.Add(defaultCulture);
        }
    }

    private bool BlockPropertyValuesAreEqual(object? sourceValue, object? targetValue)
    {
        if (sourceValue is null && targetValue is null)
        {
            return true;
        }

        if (sourceValue is null || targetValue is null)
        {
            return false;
        }

        // Do NOT use object.Equals() here: block property values are populated by generic JSON
        // deserialization, so for non-primitive values they are typically boxed JsonElements - a struct
        // whose default equality is not a structural comparison. Round-trip through the serializer instead.
        return _jsonSerializer.Serialize(sourceValue) == _jsonSerializer.Serialize(targetValue);
    }

    protected TValue MergeBlockEditorDataForCulture(TValue sourceBlockValue, TValue targetBlockValue, string? culture)
    {
        // structure is global, layout and expose follows structure
        targetBlockValue.Layout = sourceBlockValue.Layout;
        targetBlockValue.Expose = sourceBlockValue.Expose;

        MergePartialPropertyValueForCulture(sourceBlockValue.ContentData, targetBlockValue.ContentData, culture);
        MergePartialPropertyValueForCulture(sourceBlockValue.SettingsData, targetBlockValue.SettingsData, culture);

        return targetBlockValue;
    }

    private void MergePartialPropertyValueForCulture(List<BlockItemData> sourceBlockItems, List<BlockItemData> targetBlockItems, string? culture)
    {
        // remove all target blocks that are not part of the source blocks (structure is global)
        targetBlockItems.RemoveAll(pb => sourceBlockItems.Any(eb => eb.Key == pb.Key) is false);

        // merge the source values into the target values for culture
        foreach (BlockItemData sourceBlockItem in sourceBlockItems)
        {
            BlockItemData? targetBlockItem = targetBlockItems.FirstOrDefault(i => i.Key == sourceBlockItem.Key);
            var targetBlockItemExisted = targetBlockItem is not null;
            if (targetBlockItem is null)
            {
                targetBlockItem = new BlockItemData(
                    sourceBlockItem.Key,
                    sourceBlockItem.ContentTypeKey,
                    sourceBlockItem.ContentTypeAlias);

                // NOTE: this only works because targetBlockItem is by ref!
                targetBlockItems.Add(targetBlockItem);
            }

            foreach (BlockPropertyValue sourceBlockPropertyValue in sourceBlockItem.Values)
            {
                // is this another editor that supports partial merging? i.e. blocks within blocks.
                IDataEditor? mergingDataEditor = null;
                var shouldPerformPartialMerge = sourceBlockPropertyValue.PropertyType is not null
                                  && _propertyEditors.TryGet(sourceBlockPropertyValue.PropertyType.PropertyEditorAlias, out mergingDataEditor)
                                  && mergingDataEditor.CanMergePartialPropertyValues(sourceBlockPropertyValue.PropertyType);

                if (shouldPerformPartialMerge is false && sourceBlockPropertyValue.Culture != culture)
                {
                    // skip for now (irrelevant for the current culture, but might be included in the next pass)
                    continue;
                }

                BlockPropertyValue? targetBlockPropertyValue = targetBlockItem
                    .Values
                    .FirstOrDefault(v =>
                        v.Alias == sourceBlockPropertyValue.Alias &&
                        v.Culture == sourceBlockPropertyValue.Culture &&
                        v.Segment == sourceBlockPropertyValue.Segment);

                if (targetBlockPropertyValue is null)
                {
                    targetBlockPropertyValue = new BlockPropertyValue
                    {
                        Alias = sourceBlockPropertyValue.Alias,
                        Culture = sourceBlockPropertyValue.Culture,
                        Segment = sourceBlockPropertyValue.Segment,
                        PropertyType = sourceBlockPropertyValue.PropertyType
                    };
                    targetBlockItem.Values.Add(targetBlockPropertyValue);
                }

                // assign source value to target value (or perform partial merge, depending on context)
                targetBlockPropertyValue.Value = shouldPerformPartialMerge is false
                    ? sourceBlockPropertyValue.Value
                    : mergingDataEditor!.MergePartialPropertyValueForCulture(sourceBlockPropertyValue.Value, targetBlockPropertyValue.Value, culture);
            }

            // Remove any values that are present in the target, but no longer present in the source,
            // to ensure they're not contained in any future publish.
            if (targetBlockItemExisted)
            {
                RemoveValuesMissingFromSource(sourceBlockItem, targetBlockItem, culture);
            }
        }

        // After merging, remove stale values when property variation changed.
        foreach (BlockItemData targetBlockItem in targetBlockItems)
        {
            targetBlockItem.Values.RemoveAll(value =>
            {
                if (value.PropertyType is null)
                {
                    throw new ArgumentException("One or more block item values did not have a resolved property type. Block item value property types must be resolved before attempting perform partial value merging.", nameof(targetBlockItem));
                }

                var propertyValueIsCultureVariant = value.Culture is not null;
                return propertyValueIsCultureVariant != value.PropertyType.VariesByCulture();
            });
        }
    }

    // Removes target values that have no corresponding entries in the source, scoped to the culture currently
    // being merged. A value that itself doesn't vary by culture but nests further partial-mergeable data
    // (e.g. blocks within blocks) is always reconciled here, mirroring the additive merge's equivalent exemption
    // above; any other value is only removed when it belongs to the culture currently being published.
    private void RemoveValuesMissingFromSource(BlockItemData sourceBlockItem, BlockItemData targetBlockItem, string? culture)
        => targetBlockItem.Values.RemoveAll(targetBlockPropertyValue =>
        {
            var sourceHasValue = sourceBlockItem.Values.Any(v =>
                v.Alias == targetBlockPropertyValue.Alias &&
                v.Culture == targetBlockPropertyValue.Culture &&
                v.Segment == targetBlockPropertyValue.Segment);
            if (sourceHasValue)
            {
                return false;
            }

            IDataEditor? mergingDataEditor = null;
            var shouldPerformPartialMerge = targetBlockPropertyValue.PropertyType is not null
                              && _propertyEditors.TryGet(targetBlockPropertyValue.PropertyType.PropertyEditorAlias, out mergingDataEditor)
                              && mergingDataEditor.CanMergePartialPropertyValues(targetBlockPropertyValue.PropertyType);

            return shouldPerformPartialMerge || targetBlockPropertyValue.Culture == culture;
        });

    /// <summary>
    /// Sorts block item values by culture to ensure consistent JSON serialization order.
    /// This prevents false positives in edited state detection where PublishedValue and EditedValue
    /// differ only in culture order.
    /// </summary>
    protected static void SortBlockItemValuesByCulture(TValue blockValue)
    {
        SortBlockItemValuesByCulture(blockValue.ContentData);
        SortBlockItemValuesByCulture(blockValue.SettingsData);
    }

    private static void SortBlockItemValuesByCulture(List<BlockItemData> blockItemData)
    {
        foreach (BlockItemData item in blockItemData)
        {
            item.Values = [.. item.Values.OrderBy(v => v.Culture, StringComparer.OrdinalIgnoreCase)];
        }
    }
}
