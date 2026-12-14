using System.Text.Json.Nodes;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
///     Represents a property editor for selecting member groups.
/// </summary>
[DataEditor(
    Constants.PropertyEditors.Aliases.MemberGroupPicker,
    ValueType = ValueTypes.Text,
    ValueEditorIsReusable = true)]
public class MemberGroupPickerPropertyEditor : DataEditor, IValueSchemaProvider
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberGroupPickerPropertyEditor" /> class.
    /// </summary>
    /// <param name="dataValueEditorFactory">The data value editor factory.</param>
    public MemberGroupPickerPropertyEditor(IDataValueEditorFactory dataValueEditorFactory)
        : base(dataValueEditorFactory)
        => SupportsReadOnly = true;

    /// <inheritdoc />
    public Type? GetValueType(object? configuration) => typeof(string);

    /// <inheritdoc />
    public JsonObject? GetValueSchema(object? configuration) => new()
    {
        ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
        ["type"] = new JsonArray("string", "null"),
        ["description"] = "Comma-separated list of member group GUIDs",
    };

    /// <inheritdoc />
    protected override IDataValueEditor CreateValueEditor() =>
        DataValueEditorFactory.Create<MemberGroupPickerPropertyValueEditor>(Attribute!);

    /// <summary>
    ///     Provides the value editor for the member group picker property editor.
    /// </summary>
    private sealed class MemberGroupPickerPropertyValueEditor : DataValueEditor
    {
        private readonly IMemberGroupService _memberGroupService;
        private readonly IIdKeyMap _idKeyMap;

        public MemberGroupPickerPropertyValueEditor(
            IShortStringHelper shortStringHelper,
            IJsonSerializer jsonSerializer,
            IIOHelper ioHelper,
            DataEditorAttribute attribute,
            IMemberGroupService memberGroupService,
            IIdKeyMap idKeyMap)
            : base(shortStringHelper, jsonSerializer, ioHelper, attribute)
        {
            _memberGroupService = memberGroupService;
            _idKeyMap = idKeyMap;
        }

        public override object? ToEditor(IProperty property, string? culture = null, string? segment = null)
        {
            // the stored value is a CSV of member group integer IDs - need to transform them into the corresponding member group keys
            var value = base.ToEditor(property, culture, segment);
            if (value is not string stringValue || stringValue.IsNullOrWhiteSpace())
            {
                return value;
            }

            Guid[] memberGroupKeys = stringValue
                .Split(Constants.CharArrays.Comma)
                .Select(memberGroupIdStringValue =>
                    int.TryParse(memberGroupIdStringValue, out int memberId) ? memberId : -1)
                .Where(id => id > 0)
                .Select(id => _idKeyMap.GetKeyForIdAsync(id, UmbracoObjectTypes.MemberGroup).GetAwaiter().GetResult())
                .Where(keyAttempt => keyAttempt.Success)
                .Select(keyAttempt => keyAttempt.Result)
                .ToArray();

            IEnumerable<IMemberGroup> memberGroups = _memberGroupService.GetAsync(memberGroupKeys, CancellationToken.None).GetAwaiter().GetResult();
            return string.Join(',', memberGroups.Select(group => group.Key));
        }

        public override object? FromEditor(ContentPropertyData editorValue, object? currentValue)
        {
            // the editor value is a CSV of member group keys - need to store a CSV of the corresponding member group integer IDs
            if (editorValue.Value is not string stringValue)
            {
                return null;
            }

            Guid[] memberGroupKeys = stringValue
                .Split(Constants.CharArrays.Comma)
                .Select(memberGroupKeyStringValue => Guid.TryParse(memberGroupKeyStringValue, out Guid memberGroupKey)
                    ? memberGroupKey
                    : Guid.Empty)
                .Where(memberGroupKey => memberGroupKey != Guid.Empty)
                .ToArray();

            IMemberGroup[] memberGroups = memberGroupKeys
                .Select(memberGroupKey => _memberGroupService.GetAsync(memberGroupKey, CancellationToken.None).GetAwaiter().GetResult())
                .WhereNotNull()
                .ToArray();

            return string.Join(',', memberGroups.Select(memberGroup => memberGroup.Id));
        }
    }
}
