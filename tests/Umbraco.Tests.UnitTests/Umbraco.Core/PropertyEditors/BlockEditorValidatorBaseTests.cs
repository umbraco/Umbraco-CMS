using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache.PropertyEditors;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class BlockEditorValidatorBaseTests
{
    [Test]
    public void Validation_Path_Keeps_Original_Index_When_First_Block_Is_Not_Exposed()
    {
        var elementTypeKey = Guid.NewGuid();
        IContentType elementType = new ContentTypeBuilder()
            .WithAlias("blockElement")
            .WithName("Block element")
            .WithKey(elementTypeKey)
            .WithIsElement(true)
            .AddPropertyType()
                .WithAlias("picker")
                .WithName("Picker")
                .Done()
            .Build();
        IPropertyType picker = elementType.CompositionPropertyTypes.Single(propertyType => propertyType.Alias == "picker");

        var hiddenContentKey = Guid.NewGuid();
        var visibleContentKey = Guid.NewGuid();
        var hiddenSettingsKey = Guid.NewGuid();
        var visibleSettingsKey = Guid.NewGuid();

        var blockValue = new BlockListValue(
        [
            new BlockListLayoutItem(hiddenContentKey, hiddenSettingsKey),
            new BlockListLayoutItem(visibleContentKey, visibleSettingsKey),
        ]);
        blockValue.ContentData.Add(CreateItem(hiddenContentKey, elementType, picker));
        blockValue.ContentData.Add(CreateItem(visibleContentKey, elementType, picker));
        blockValue.SettingsData.Add(CreateItem(hiddenSettingsKey, elementType, picker));
        blockValue.SettingsData.Add(CreateItem(visibleSettingsKey, elementType, picker));

        // Only the second block is exposed, so a filtered array would number it 0.
        // The client resolves the index against the unfiltered contentData/settingsData.
        blockValue.Expose.Add(new BlockItemVariation(visibleContentKey, null, null));

        var data = new BlockEditorData<BlockListValue, BlockListLayoutItem>([], blockValue);
        var validator = new ExposedValidator(new ElementTypeCache(elementType));

        var paths = validator
            .ValidateBlocks(data, PropertyValidationContext.Empty())
            .SelectMany(model => model.PropertyTypeValidation)
            .Select(model => model.JsonPath)
            .ToArray();

        Assert.That(paths, Does.Contain("contentData[1].values[0].value"));
        Assert.That(paths, Does.Contain("settingsData[1].values[0].value"));
        Assert.That(paths, Does.Not.Contain("contentData[0].values[0].value"));
        Assert.That(paths, Does.Not.Contain("settingsData[0].values[0].value"));
    }

    private static BlockItemData CreateItem(Guid key, IContentType elementType, IPropertyType propertyType)
        => new(key, elementType.Key, elementType.Alias)
        {
            Values =
            {
                new BlockPropertyValue
                {
                    Alias = propertyType.Alias,
                    Value = "value",
                    PropertyType = propertyType,
                },
            },
        };

    private sealed class ElementTypeCache : IBlockEditorElementTypeCache
    {
        private readonly Dictionary<Guid, IContentType> _types;

        public ElementTypeCache(params IContentType[] types)
            => _types = types.ToDictionary(type => type.Key);

        public IEnumerable<IContentType> GetMany(IEnumerable<Guid> keys)
            => keys.Where(_types.ContainsKey).Select(key => _types[key]);

        public IEnumerable<IContentType> GetAll() => _types.Values;
    }

    private sealed class ExposedValidator : BlockEditorValidatorBase<BlockListValue, BlockListLayoutItem>
    {
        public ExposedValidator(IBlockEditorElementTypeCache elementTypeCache)
            : base(Mock.Of<IPropertyValidationService>(), elementTypeCache)
        {
        }

        public IEnumerable<ElementTypeValidationModel> ValidateBlocks(
            BlockEditorData<BlockListValue, BlockListLayoutItem> data,
            PropertyValidationContext validationContext)
            => GetBlockEditorDataValidation(data, validationContext);

        protected override IEnumerable<ElementTypeValidationModel> GetElementTypeValidation(
            object? value,
            PropertyValidationContext validationContext)
            => value is BlockEditorData<BlockListValue, BlockListLayoutItem> data
                ? GetBlockEditorDataValidation(data, validationContext)
                : [];
    }
}
