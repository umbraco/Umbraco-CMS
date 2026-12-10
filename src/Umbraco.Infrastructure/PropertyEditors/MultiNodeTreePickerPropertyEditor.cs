// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors.Validation;
using Umbraco.Cms.Core.PropertyEditors.Validators;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
/// Represents a multi-node tree picker property editor.
/// </summary>
[Obsolete("The multi node tree picker is replaced by the dedicated document, media, element and member pickers. Scheduled for removal in Umbraco 22.")]
[DataEditor(
    Constants.PropertyEditors.Aliases.MultiNodeTreePicker,
    ValueType = ValueTypes.Text,
    ValueEditorIsReusable = true)]
public class MultiNodeTreePickerPropertyEditor : DataEditor, IValueSchemaProvider
{
    private readonly IIOHelper _ioHelper;

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiNodeTreePickerPropertyEditor"/> class.
    /// </summary>
    /// <param name="dataValueEditorFactory">Factory used to create data value editors for property values.</param>
    /// <param name="ioHelper">Helper for IO operations, such as path and file handling.</param>
    public MultiNodeTreePickerPropertyEditor(IDataValueEditorFactory dataValueEditorFactory, IIOHelper ioHelper)
        : base(dataValueEditorFactory)
    {
        _ioHelper = ioHelper;
        SupportsReadOnly = true;
    }

    /// <inheritdoc />
    public Type? GetValueType(object? configuration) => typeof(MultiNodeTreePickerPropertyValueEditor.EditorEntityReference[]);

    /// <inheritdoc />
    public JsonObject? GetValueSchema(object? configuration)
    {
        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["type"] = new JsonArray("array", "null"),
            ["items"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["type"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["enum"] = new JsonArray(
                            Constants.UdiEntityType.Document,
                            Constants.UdiEntityType.Media,
                            Constants.UdiEntityType.Member),
                        ["description"] = "UDI entity type of the selected entity",
                    },
                    ["unique"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["format"] = "uuid",
                        ["pattern"] = ValueSchemaPatterns.Uuid,
                        ["description"] = "GUID of the selected entity",
                    },
                },
                ["required"] = new JsonArray("type", "unique"),
            },
            ["description"] = "Array of selected entity references",
        };

        // Add minItems/maxItems from configuration if available
        if (configuration is MultiNodePickerConfiguration pickerConfig)
        {
            if (pickerConfig.ValidationLimit.Min is int min && min > 0)
            {
                schema["minItems"] = min;
            }

            if (pickerConfig.ValidationLimit.Max is int max && max > 0)
            {
                schema["maxItems"] = max;
            }
        }

        return schema;
    }

    /// <inheritdoc/>
    protected override IConfigurationEditor CreateConfigurationEditor() =>
        new MultiNodePickerConfigurationEditor(_ioHelper);

    /// <inheritdoc/>
    protected override IDataValueEditor CreateValueEditor() =>
        DataValueEditorFactory.Create<MultiNodeTreePickerPropertyValueEditor>(Attribute!);

    /// <summary>
    /// Defines the value editor for the media picker property editor.
    /// </summary>
    /// <remarks>
    /// At first glance, the FromEditor and ToEditor methods might seem strange.
    /// This is because we wanted to stop the leaking of UDIs to the frontend while not having to do database migrations
    /// so we opted to, for now, translate the UDI string in the database into a structured format unique to the client.
    /// This way, for now, no migration is needed and no changes outside of the editor logic needs to be touched to stop the leaking.
    /// </remarks>
    public class MultiNodeTreePickerPropertyValueEditor : DataValueEditor, IDataValueReference
    {
        private readonly IJsonSerializer _jsonSerializer;

        /// <summary>
        /// Initializes a new instance of the <see cref="MultiNodeTreePickerPropertyValueEditor"/> class.
        /// </summary>
        public MultiNodeTreePickerPropertyValueEditor(
            IShortStringHelper shortStringHelper,
            IJsonSerializer jsonSerializer,
            IIOHelper ioHelper,
            DataEditorAttribute attribute,
            ILocalizedTextService localizedTextService,
            IEntityService entityService,
            ICoreScopeProvider coreScopeProvider,
            IContentService contentService,
            IMediaService mediaService,
            IMemberService memberService)
            : base(shortStringHelper, jsonSerializer, ioHelper, attribute)
        {
            _jsonSerializer = jsonSerializer;
            Validators.Add(new TypedJsonValidatorRunner<EditorEntityReference[], MultiNodePickerConfiguration>(
                jsonSerializer,
                new MinMaxValidator(localizedTextService),
                new ObjectTypeValidator(localizedTextService, coreScopeProvider, entityService),
                new ContentTypeValidator(localizedTextService, coreScopeProvider, contentService, mediaService, memberService)));
        }

        /// <inheritdoc/>
        public override IValueRequiredValidator RequiredValidator => new MultiNodeTreePickerRequiredValidator(_jsonSerializer);

        /// <inheritdoc/>
        public IEnumerable<UmbracoEntityReference> GetReferences(object? value)
        {
            var asString = value == null ? string.Empty : value is string str ? str : value.ToString();

            var udiPaths = asString!.Split(',');
            foreach (var udiPath in udiPaths)
            {
                if (UdiParser.TryParse(udiPath, out Udi? udi))
                {
                    yield return new UmbracoEntityReference(udi);
                }
            }
        }

        /// <inheritdoc/>
        public override object? FromEditor(ContentPropertyData editorValue, object? currentValue)
            => editorValue.Value is JsonArray jsonArray
                ? EntityReferencesToUdis(_jsonSerializer.Deserialize<IEnumerable<EditorEntityReference>>(jsonArray.ToJsonString()) ?? Enumerable.Empty<EditorEntityReference>())
                : null;

        /// <inheritdoc/>
        public override object? ToEditor(IProperty property, string? culture = null, string? segment = null)
        {
            var value = property.GetValue(culture, segment);
            return value is string stringValue
            ? UdisToEntityReferences(stringValue.Split(Constants.CharArrays.Comma)).ToArray()
            : null;
        }

        private static IEnumerable<EditorEntityReference> UdisToEntityReferences(IEnumerable<string> stringUdis)
        {
            foreach (var stringUdi in stringUdis)
            {
                if (UdiParser.TryParse(stringUdi, out GuidUdi? guidUdi) is false)
                {
                    continue;
                }

                yield return new EditorEntityReference() { Type = guidUdi.EntityType, Unique = guidUdi.Guid };
            }
        }

        private static string EntityReferencesToUdis(IEnumerable<EditorEntityReference> nodeReferences)
            => string.Join(",", nodeReferences.Select(entityReference => Udi.Create(entityReference.Type, entityReference.Unique).ToString()));

        /// <summary>
        /// Describes and editor entity reference.
        /// </summary>
        public class EditorEntityReference
        {
            /// <summary>
            /// Gets or sets the entity object type.
            /// </summary>
            public required string Type { get; set; }

            /// <summary>
            /// Gets or sets the entity unique identifier.
            /// </summary>
            public required Guid Unique { get; set; }
        }

        /// <summary>
        /// Gets the name of the configured object type for documents.
        /// </summary>
        internal const string DocumentObjectType = "content";

        /// <summary>
        /// Gets the name of the configured object type for media.
        /// </summary>
        internal const string MediaObjectType = "media";

        /// <summary>
        /// Gets the name of the configured object type for members.
        /// </summary>
        internal const string MemberObjectType = "member";

        /// <summary>
        /// A custom <see cref="IValueRequiredValidator" /> that treats a value holding no entity references as no value.
        /// </summary>
        /// <remarks>
        /// The editor value is a JSON array of entity references, which the default validator cannot detect as empty
        /// because the value is stored as text. The persisted value is a comma separated list of UDIs, which is already
        /// handled by the default validator.
        /// </remarks>
        internal sealed class MultiNodeTreePickerRequiredValidator : RequiredValidator
        {
            private readonly IJsonSerializer _jsonSerializer;

            /// <summary>
            /// Initializes a new instance of the <see cref="MultiNodeTreePickerRequiredValidator"/> class.
            /// </summary>
            /// <param name="jsonSerializer">The JSON serializer.</param>
            public MultiNodeTreePickerRequiredValidator(IJsonSerializer jsonSerializer) => _jsonSerializer = jsonSerializer;

            /// <inheritdoc/>
            public override IEnumerable<ValidationResult> ValidateRequired(object? value, string? valueType)
            {
                IEnumerable<ValidationResult> validationResults = base.ValidateRequired(value, valueType);

                if (value is null)
                {
                    return validationResults;
                }

                if (_jsonSerializer.TryDeserialize(value, out EditorEntityReference[]? entityReferences)
                    && entityReferences.Length == 0)
                {
                    validationResults = validationResults.Append(new ValidationResult(Constants.Validation.ErrorMessages.Properties.Empty, ["value"]));
                }

                return validationResults;
            }
        }

        /// <summary>
        /// Validates the min/max configuration for the multi-node tree picker property editor.
        /// </summary>
        internal sealed class MinMaxValidator : ITypedValidator<EditorEntityReference[], MultiNodePickerConfiguration>
        {
            private readonly ILocalizedTextService _localizedTextService;

            /// <summary>
            /// Initializes a new instance of the <see cref="MinMaxValidator"/> class.
            /// </summary>
            public MinMaxValidator(ILocalizedTextService localizedTextService) => _localizedTextService = localizedTextService;

            /// <inheritdoc/>
            public IEnumerable<ValidationResult> Validate(
                EditorEntityReference[]? entityReferences,
                MultiNodePickerConfiguration? configuration,
                string? valueType,
                PropertyValidationContext validationContext)
            {
                var validationResults = new List<ValidationResult>();

                if (configuration is null)
                {
                    return validationResults;
                }

                var minNumber = configuration.ValidationLimit.Min ?? 0;
                var maxNumber = configuration.ValidationLimit.Max ?? 0;

                if (ItemCountValidationHelper.IsAboveZeroAndBelowMinimum(entityReferences?.Length ?? 0, minNumber))
                {
                    validationResults.Add(new ValidationResult(
                        _localizedTextService.Localize(
                            "validation",
                            "entriesShort",
                            [minNumber.ToString(), (minNumber - (entityReferences?.Length ?? 0)).ToString()
                            ]),
                        ["value"]));
                }

                if (entityReferences is null)
                {
                    return validationResults;
                }

                if (maxNumber > 0 && entityReferences.Length > maxNumber)
                {
                    validationResults.Add(new ValidationResult(
                        _localizedTextService.Localize(
                            "validation",
                            "entriesExceed",
                            [maxNumber.ToString(), (entityReferences.Length - maxNumber).ToString()
                            ]),
                        ["value"]));
                }

                return validationResults;
            }
        }

        /// <inheritdoc/>
        /// <summary>
        /// Validates the selected object type for the multi-node tree picker property editor.
        /// </summary>
        internal sealed class ObjectTypeValidator : ITypedValidator<EditorEntityReference[], MultiNodePickerConfiguration>
        {
            private readonly ILocalizedTextService _localizedTextService;
            private readonly ICoreScopeProvider _coreScopeProvider;
            private readonly IEntityService _entityService;

            /// <summary>
            /// Initializes a new instance of the <see cref="ObjectTypeValidator"/> class.
            /// </summary>
            /// <param name="localizedTextService">Service used for retrieving localized text strings.</param>
            /// <param name="coreScopeProvider">Provider for managing database transaction scopes.</param>
            /// <param name="entityService">Service for accessing and managing Umbraco entities.</param>
            public ObjectTypeValidator(
                ILocalizedTextService localizedTextService,
                ICoreScopeProvider coreScopeProvider,
                IEntityService entityService)
            {
                _localizedTextService = localizedTextService;
                _coreScopeProvider = coreScopeProvider;
                _entityService = entityService;
            }

            /// <inheritdoc/>
            public IEnumerable<ValidationResult> Validate(
                EditorEntityReference[]? entityReferences,
                MultiNodePickerConfiguration? configuration,
                string? valueType,
                PropertyValidationContext validationContext)
            {
                var validationResults = new List<ValidationResult>();

                if (entityReferences is null || configuration?.TreeSource?.ObjectType is null)
                {
                    return validationResults;
                }

                Guid[] uniqueKeys = entityReferences.DistinctBy(x => x.Unique).Select(x => x.Unique).ToArray();

                if (uniqueKeys.Length == 0)
                {
                    return validationResults;
                }

                Guid? allowedObjectType = GetObjectType(configuration.TreeSource.ObjectType);
                if (allowedObjectType is null)
                {
                    return
                    [

                        // Some invalid object type was sent.
                        new ValidationResult(
                            _localizedTextService.Localize(
                                "validation",
                                "invalidObjectType"),
                            ["value"])
                    ];
                }

                using ICoreScope scope = _coreScopeProvider.CreateCoreScope();
                foreach (Guid key in uniqueKeys)
                {
                    IEntitySlim? entity = _entityService.Get(key);
                    if (entity is not null && entity.NodeObjectType != allowedObjectType)
                    {
                        validationResults.Add(new ValidationResult(
                            _localizedTextService.Localize(
                                "validation",
                                "invalidObjectType"),
                            ["value"]));
                    }
                }

                scope.Complete();

                return validationResults;
            }

            private static Guid? GetObjectType(string objectType) =>
                objectType switch
                {
                    DocumentObjectType => Constants.ObjectTypes.Document,
                    MediaObjectType => Constants.ObjectTypes.Media,
                    MemberObjectType => Constants.ObjectTypes.Member,
                    _ => null,
                };
        }

        /// <inheritdoc/>
        /// <summary>
        /// Validates the selected content type for the multi-node tree picker property editor.
        /// </summary>
        internal sealed class ContentTypeValidator : ITypedValidator<EditorEntityReference[], MultiNodePickerConfiguration>
        {
            private readonly ILocalizedTextService _localizedTextService;
            private readonly ICoreScopeProvider _coreScopeProvider;
            private readonly IContentService _contentService;
            private readonly IMediaService _mediaService;
            private readonly IMemberService _memberService;

            /// <summary>
            /// Initializes a new instance of the <see cref="ContentTypeValidator"/> class.
            /// </summary>
            /// <param name="localizedTextService">Service used for retrieving localized text strings.</param>
            /// <param name="coreScopeProvider">Provider for managing database transaction scopes.</param>
            /// <param name="contentService">Service for accessing and managing content items.</param>
            /// <param name="mediaService">Service for accessing and managing media items.</param>
            /// <param name="memberService">Service for accessing and managing member entities.</param>
            public ContentTypeValidator(
                ILocalizedTextService localizedTextService,
                ICoreScopeProvider coreScopeProvider,
                IContentService contentService,
                IMediaService mediaService,
                IMemberService memberService)
            {
                _localizedTextService = localizedTextService;
                _coreScopeProvider = coreScopeProvider;
                _contentService = contentService;
                _mediaService = mediaService;
                _memberService = memberService;
            }

            /// <inheritdoc/>
            public IEnumerable<ValidationResult> Validate(
                EditorEntityReference[]? entityReferences,
                MultiNodePickerConfiguration? configuration,
                string? valueType,
                PropertyValidationContext validationContext)
            {
                var validationResults = new List<ValidationResult>();

                Guid[] allowedTypes = configuration?.Filter?.Split(Constants.CharArrays.Comma, StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray() ?? [];

                // Don't need to validate if there's no filter.
                if (entityReferences is null || allowedTypes.Length == 0)
                {
                    return validationResults;
                }

                // If no object type is specified, it's considered as document.
                var objectType = configuration?.TreeSource?.ObjectType ?? DocumentObjectType;

                using ICoreScope scope = _coreScopeProvider.CreateCoreScope();

                Guid?[] uniqueContentTypeKeys = entityReferences
                    .Select(x => x.Unique)
                    .Distinct()
                    .Select(x => GetContent(objectType, x))
                    .Select(x => x?.ContentType.Key)
                    .Distinct()
                    .ToArray();

                scope.Complete();

                foreach (Guid? key in uniqueContentTypeKeys)
                {
                    if (key is null)
                    {
                        validationResults.Add(new ValidationResult(
                            _localizedTextService.Localize(
                                "validation",
                                "missingContent"),
                            ["value"]));
                        continue;
                    }

                    if (allowedTypes.Contains(key.Value) is false)
                    {
                        validationResults.Add(new ValidationResult(
                            _localizedTextService.Localize(
                                "validation",
                                "invalidObjectType"),
                            ["value"]));
                    }
                }

                return validationResults;
            }

            private IContentBase? GetContent(string objectType, Guid key) =>
                objectType switch
                {
                    // TODO (V20): await this once the ITypedValidator contract goes async.
                    DocumentObjectType => _contentService.GetByIdAsync(key, CancellationToken.None).GetAwaiter().GetResult(),
                    MediaObjectType => _mediaService.GetByIdAsync(key, CancellationToken.None).GetAwaiter().GetResult(),
                    MemberObjectType => _memberService.GetByIdAsync(key, CancellationToken.None).GetAwaiter().GetResult(),
                    _ => null,
                };
        }
    }
}
