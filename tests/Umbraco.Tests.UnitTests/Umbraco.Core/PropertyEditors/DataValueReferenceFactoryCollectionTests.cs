// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Extensions;
using static Umbraco.Cms.Core.Models.Property;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class DataValueReferenceFactoryCollectionTests
{
    private IDataValueEditorFactory DataValueEditorFactory { get; } = Mock.Of<IDataValueEditorFactory>(
        x => x.Create<MediaPickerPropertyEditorBase.MediaPickerPropertyValueEditor>(It.IsAny<DataEditorAttribute>())
             ==
             new MediaPickerPropertyEditorBase.MediaPickerPropertyValueEditor(
                 Mock.Of<IShortStringHelper>(),
                 Mock.Of<IJsonSerializer>(),
                 Mock.Of<IIOHelper>(),
                 new DataEditorAttribute("a"),
                 Mock.Of<IMediaImportService>(),
                 Mock.Of<IMediaService>(),
                 Mock.Of<ITemporaryFileService>(),
                 Mock.Of<IScopeProvider>(),
                 Mock.Of<IBackOfficeSecurityAccessor>(),
                 Mock.Of<IDataTypeConfigurationCache>(),
                 Mock.Of<ILocalizedTextService>(),
                 Mock.Of<IMediaTypeService>(),
                 Mock.Of<IMediaNavigationQueryService>(),
                 AppCaches.Disabled));

    private IIOHelper IOHelper { get; } = Mock.Of<IIOHelper>();

    private IShortStringHelper ShortStringHelper { get; } = Mock.Of<IShortStringHelper>();

    [Test]
    public void GetAllReferences_All_Variants_With_IDataValueReferenceFactory()
    {
        var collection = new DataValueReferenceFactoryCollection(() => new TestDataValueReferenceFactory().Yield(), new NullLogger<DataValueReferenceFactoryCollection>());

        // label does not implement IDataValueReference
        var labelEditor = new LabelPropertyEditor(
            DataValueEditorFactory,
            IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => labelEditor.Yield()));
        var trackedUdi1 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi2 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi3 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi4 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var property =
            new Property(
                new PropertyType(ShortStringHelper, new DataType(labelEditor, serializer))
                {
                    Variations = ContentVariation.CultureAndSegment,
                })
            {
                Values = new List<PropertyValue>
                {
                    // Ignored (no culture)
                    new() { EditedValue = trackedUdi1 },
                    new() { Culture = "en-US", EditedValue = trackedUdi2 },
                    new() { Culture = "en-US", Segment = "A", EditedValue = trackedUdi3 },

                    // Ignored (no culture)
                    new() { Segment = "A", EditedValue = trackedUdi4 },

                    // Duplicate
                    new() { Culture = "en-US", Segment = "B", EditedValue = trackedUdi3 },
                },
            };
        var properties = new PropertyCollection { property };
        var result = collection.GetAllReferences(properties, propertyEditors).ToArray();

        Assert.That(result.Count(), Is.EqualTo(2));
        Assert.That(result.ElementAt(0).Udi.ToString(), Is.EqualTo(trackedUdi2));
        Assert.That(result.ElementAt(1).Udi.ToString(), Is.EqualTo(trackedUdi3));
    }

    [Test]
    public void GetAllReferences_All_Variants_With_IDataValueReference_Editor()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        // mediaPicker does implement IDataValueReference
        var mediaPicker = new MediaPicker3PropertyEditor(
            DataValueEditorFactory,
            IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => mediaPicker.Yield()));
        var trackedUdi1 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi2 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi3 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi4 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var property =
            new Property(
                new PropertyType(ShortStringHelper, new DataType(mediaPicker, serializer))
                {
                    Variations = ContentVariation.CultureAndSegment,
                })
            {
                Values = new List<PropertyValue>
                {
                    // Ignored (no culture)
                    new() { EditedValue = trackedUdi1 },
                    new() { Culture = "en-US", EditedValue = trackedUdi2 },
                    new() { Culture = "en-US", Segment = "A", EditedValue = trackedUdi3 },

                    // Ignored (no culture)
                    new() { Segment = "A", EditedValue = trackedUdi4 },

                    // Duplicate
                    new() { Culture = "en-US", Segment = "B", EditedValue = trackedUdi3 },
                },
            };
        var properties = new PropertyCollection { property };
        var result = collection.GetAllReferences(properties, propertyEditors).ToArray();

        Assert.That(result.Count(), Is.EqualTo(2));
        Assert.That(result.ElementAt(0).Udi.ToString(), Is.EqualTo(trackedUdi2));
        Assert.That(result.ElementAt(1).Udi.ToString(), Is.EqualTo(trackedUdi3));
    }

    [Test]
    public void GetAllReferences_All_Variants_For_Published_And_Unpublished_States_With_IDataValueReference_Editor()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        var mediaPicker = new MediaPicker3PropertyEditor(
            DataValueEditorFactory,
            IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => mediaPicker.Yield()));
        var trackedUdi1 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi2 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi3 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi4 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi5 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var property =
            new Property(
                new PropertyType(ShortStringHelper, new DataType(mediaPicker, serializer))
                {
                    Variations = ContentVariation.CultureAndSegment,
                })
            {
                Values = new List<PropertyValue>
                {
                    // Ignored (no culture)
                    new() { EditedValue = trackedUdi1 },
                    new() { Culture = "en-US", EditedValue = trackedUdi2 },
                    new() { Culture = "en-US", Segment = "A", EditedValue = trackedUdi3, PublishedValue = trackedUdi5 },

                    // Ignored (no culture)
                    new() { Segment = "A", EditedValue = trackedUdi4 },

                    // Duplicate
                    new() { Culture = "en-US", Segment = "B", EditedValue = trackedUdi3 },
                },
            };
        var properties = new PropertyCollection { property };
        var result = collection.GetAllReferences(properties, propertyEditors, true).ToArray();

        var resultUdis = result.Select(x => x.Udi.ToString()).ToArray();
        Assert.That(resultUdis, Is.EquivalentTo(new[] { trackedUdi2, trackedUdi3, trackedUdi5 }));
    }

    [Test]
    public void GetAllReferences_All_Variants_For_Unpublished_State_With_IDataValueReference_Editor()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        var mediaPicker = new MediaPicker3PropertyEditor(
            DataValueEditorFactory,
            IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => mediaPicker.Yield()));
        var trackedUdi1 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi2 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi3 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi4 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi5 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var property =
            new Property(
                new PropertyType(ShortStringHelper, new DataType(mediaPicker, serializer))
                {
                    Variations = ContentVariation.CultureAndSegment,
                })
            {
                Values = new List<PropertyValue>
                {
                    // Ignored (no culture)
                    new() { EditedValue = trackedUdi1 },
                    new() { Culture = "en-US", EditedValue = trackedUdi2 },
                    new() { Culture = "en-US", Segment = "A", EditedValue = trackedUdi3, PublishedValue = trackedUdi5 },

                    // Ignored (no culture)
                    new() { Segment = "A", EditedValue = trackedUdi4 },

                    // Duplicate
                    new() { Culture = "en-US", Segment = "B", EditedValue = trackedUdi3 },
                },
            };
        var properties = new PropertyCollection { property };
        var result = collection.GetAllReferences(properties, propertyEditors, false).ToArray();

        var resultUdis = result.Select(x => x.Udi.ToString()).ToArray();
        Assert.That(resultUdis, Is.EquivalentTo(new[] { trackedUdi2, trackedUdi3 }));
    }

    [Test]
    public void GetAllReferences_Without_TrackPublishedValues_Argument_Tracks_Published_Values()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        var mediaPicker = new MediaPicker3PropertyEditor(
            DataValueEditorFactory,
            IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => mediaPicker.Yield()));
        var trackedUdi1 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi2 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var property =
            new Property(
                new PropertyType(ShortStringHelper, new DataType(mediaPicker, serializer))
                {
                    Variations = ContentVariation.CultureAndSegment,
                })
            {
                Values = new List<PropertyValue>
                {
                    new() { Culture = "en-US", Segment = "A", EditedValue = trackedUdi1, PublishedValue = trackedUdi2 },
                },
            };
        var properties = new PropertyCollection { property };

        // The flag-less overload must behave identically to passing trackPublishedValues: true.
        var defaultResult = collection.GetAllReferences(properties, propertyEditors).Select(x => x.Udi.ToString()).ToArray();
        var explicitResult = collection.GetAllReferences(properties, propertyEditors, true).Select(x => x.Udi.ToString()).ToArray();

        Assert.That(defaultResult, Is.EquivalentTo(explicitResult));
        Assert.That(defaultResult, Is.EquivalentTo(new[] { trackedUdi1, trackedUdi2 }));
    }

    [Test]
    public void GetAllReferences_Invariant_With_IDataValueReference_Editor()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        // mediaPicker does implement IDataValueReference
        var mediaPicker = new MediaPicker3PropertyEditor(
            DataValueEditorFactory,
            IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => mediaPicker.Yield()));
        var trackedUdi1 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi2 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi3 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var trackedUdi4 = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var property =
            new Property(new PropertyType(ShortStringHelper, new DataType(mediaPicker, serializer))
            {
                Variations = ContentVariation.Nothing | ContentVariation.Segment,
            })
            {
                Values = new List<PropertyValue>
                {
                    new() { EditedValue = trackedUdi1 },

                    // Ignored (has culture)
                    new() { Culture = "en-US", EditedValue = trackedUdi2 },

                    // Ignored (has culture)
                    new() { Culture = "en-US", Segment = "A", EditedValue = trackedUdi3 },
                    new() { Segment = "A", EditedValue = trackedUdi4 },

                    // Duplicate
                    new() { Segment = "B", EditedValue = trackedUdi4 },
                },
            };
        var properties = new PropertyCollection { property };
        var result = collection.GetAllReferences(properties, propertyEditors).ToArray();

        Assert.That(result.Count(), Is.EqualTo(2));
        Assert.That(result.ElementAt(0).Udi.ToString(), Is.EqualTo(trackedUdi1));
        Assert.That(result.ElementAt(1).Udi.ToString(), Is.EqualTo(trackedUdi4));
    }

    [Test]
    public void GetAutomaticRelationTypesAliases_ContainsDefault()
    {
        var collection = new DataValueReferenceFactoryCollection(Enumerable.Empty<IDataValueReferenceFactory>, new NullLogger<DataValueReferenceFactoryCollection>());
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(Enumerable.Empty<IDataEditor>));

        var result = collection.GetAllAutomaticRelationTypesAliases(propertyEditors).ToArray();

        var expected = Constants.Conventions.RelationTypes.AutomaticRelationTypes;
        Assert.That(result, Is.EquivalentTo(expected), "Result does not contain the expected relation type aliases.");
    }

    [Test]
    public void GetAutomaticRelationTypesAliases_ContainsCustom()
    {
        var collection = new DataValueReferenceFactoryCollection(() => new TestDataValueReferenceFactory().Yield(), new NullLogger<DataValueReferenceFactoryCollection>());

        var labelPropertyEditor = new LabelPropertyEditor(DataValueEditorFactory, IOHelper);
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => labelPropertyEditor.Yield()));
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());

        var result = collection.GetAllAutomaticRelationTypesAliases(propertyEditors).ToArray();

        var expected = Constants.Conventions.RelationTypes.AutomaticRelationTypes.Append("umbTest");
        Assert.That(result, Is.EquivalentTo(expected), "Result does not contain the expected relation type aliases.");
    }

    [Test]
    public void GetReferences_Does_Not_Throw_When_IDataValueReference_Editor_Throws()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        var throwingEditor = new ThrowingDataEditor();
        var result = collection.GetReferences(throwingEditor, "some incompatible value");

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void GetReferences_Does_Not_Throw_When_IDataValueReferenceFactory_Throws()
    {
        var collection = new DataValueReferenceFactoryCollection(() => new ThrowingDataValueReferenceFactory().Yield(), new NullLogger<DataValueReferenceFactoryCollection>());

        // label does not implement IDataValueReference, so only the factory path runs
        var labelEditor = new LabelPropertyEditor(DataValueEditorFactory, IOHelper);

        var result = collection.GetReferences(labelEditor, "some incompatible value");

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void GetReferences_Continues_Processing_After_Throwing_Value()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        var throwingEditor = new ThrowingDataEditor();

        // ThrowingDataValueReference throws on values that are NOT valid UDIs,
        // but returns a reference for valid UDIs.
        var validUdi = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var result = collection.GetReferences(throwingEditor, "incompatible value", validUdi).ToArray();

        Assert.That(result, Has.Length.EqualTo(1));
        Assert.That(result[0].Udi.ToString(), Is.EqualTo(validUdi));
    }

    [Test]
    public void GetAllReferences_Does_Not_Throw_When_Editor_Throws_On_Incompatible_Value()
    {
        var collection = new DataValueReferenceFactoryCollection(() => Enumerable.Empty<IDataValueReferenceFactory>(), new NullLogger<DataValueReferenceFactoryCollection>());

        var throwingEditor = new ThrowingDataEditor();
        var propertyEditors = new PropertyEditorCollection(new DataEditorCollection(() => ((IDataEditor)throwingEditor).Yield()));
        var serializer = new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var validUdi = Udi.Create(Constants.UdiEntityType.Media, Guid.NewGuid()).ToString();
        var property =
            new Property(
                new PropertyType(ShortStringHelper, new DataType(throwingEditor, serializer))
                {
                    Variations = ContentVariation.Nothing,
                })
            {
                Values = new List<PropertyValue>
                {
                    new() { EditedValue = "incompatible block list JSON value" },
                    new() { EditedValue = validUdi },
                },
            };
        var properties = new PropertyCollection { property };
        var result = collection.GetAllReferences(properties, propertyEditors).ToArray();

        Assert.That(result, Has.Length.EqualTo(1));
        Assert.That(result[0].Udi.ToString(), Is.EqualTo(validUdi));
    }

    private class TestDataValueReferenceFactory : IDataValueReferenceFactory
    {
        public IDataValueReference GetDataValueReference() => new TestMediaDataValueReference();

        public bool IsForEditor(IDataEditor dataEditor) => dataEditor.Alias == Constants.PropertyEditors.Aliases.Label;

        private class TestMediaDataValueReference : IDataValueReference
        {
            public IEnumerable<UmbracoEntityReference> GetReferences(object value)
            {
                // This is the same as the media picker, it will just try to parse the value directly as a UDI.
                var asString = value is string str ? str : value?.ToString();

                if (string.IsNullOrEmpty(asString))
                {
                    yield break;
                }

                if (UdiParser.TryParse(asString, out var udi))
                {
                    yield return new UmbracoEntityReference(udi);
                }
            }

            public IEnumerable<string> GetAutomaticRelationTypesAliases() => new[]
            {
                "umbTest",
                "umbTest", // Duplicate on purpose to test distinct aliases
            };
        }
    }

    private class ThrowingDataValueReferenceFactory : IDataValueReferenceFactory
    {
        public IDataValueReference GetDataValueReference() => new ThrowingDataValueReference();

        public bool IsForEditor(IDataEditor dataEditor) => dataEditor.Alias == Constants.PropertyEditors.Aliases.Label;
    }

    /// <summary>
    /// A data editor whose value editor throws on incompatible values, simulating
    /// the scenario where a property editor is changed and existing stored values
    /// are not compatible with the new editor (e.g. Block List JSON fed to Multi URL Picker).
    /// </summary>
    [DataEditor("Test.ThrowingEditor")]
    private class ThrowingDataEditor : DataEditor
    {
        public ThrowingDataEditor()
            : base(Mock.Of<IDataValueEditorFactory>())
        {
        }

        protected override IDataValueEditor CreateValueEditor() => new ThrowingDataValueReference();
    }

    private class ThrowingDataValueReference : DataValueEditor, IDataValueReference
    {
        public ThrowingDataValueReference()
            : base(Mock.Of<IShortStringHelper>(), Mock.Of<IJsonSerializer>(), Mock.Of<IIOHelper>(), new DataEditorAttribute("Test.ThrowingEditor"))
        {
        }

        public IEnumerable<UmbracoEntityReference> GetReferences(object? value)
        {
            var asString = value is string str ? str : value?.ToString();

            if (string.IsNullOrEmpty(asString))
            {
                return Enumerable.Empty<UmbracoEntityReference>();
            }

            if (UdiParser.TryParse(asString, out var udi))
            {
                return new[] { new UmbracoEntityReference(udi) };
            }

            // Simulate what happens when e.g. Block List JSON is deserialized as a List<LinkDto>
            throw new System.Text.Json.JsonException("Cannot deserialize incompatible property value");
        }
    }
}
