using Umbraco.Cms.Core.Models.ContentEditing;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// The property values of a content editing model that a user is allowed to edit, and the scope to validate them in.
/// </summary>
/// <param name="CulturesToValidate">The cultures to validate property values in, or <c>null</c> to validate all cultures.</param>
/// <param name="ValidateCultureInvariantProperties">Whether to validate the values of properties that don't vary by culture.</param>
/// <param name="CanEdit">Whether the user is allowed to edit a property value. Values they can't edit aren't mapped.</param>
internal sealed record PropertyValueEditScope(
    IEnumerable<string?>? CulturesToValidate,
    bool ValidateCultureInvariantProperties,
    Func<PropertyValueModel, bool> CanEdit)
{
    /// <summary>
    /// Gets a scope in which every property value can be edited.
    /// </summary>
    /// <param name="culturesToValidate">The cultures to validate property values in, or <c>null</c> to validate all cultures.</param>
    /// <returns>The scope.</returns>
    public static PropertyValueEditScope Unrestricted(IEnumerable<string?>? culturesToValidate)
        => new(culturesToValidate, true, _ => true);
}
