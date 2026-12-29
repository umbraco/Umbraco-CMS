namespace Umbraco.Cms.Core.Models;

/// <summary>
///     The version cleanup policy that applies to a content type, with every source of settings resolved.
/// </summary>
/// <param name="PreventCleanup">Whether cleanup skips the versions of the content type.</param>
/// <param name="Rules">The rules that decide which versions are kept; a rule that is <c>null</c> is off.</param>
public sealed record ContentTypeVersionCleanupPolicy(bool PreventCleanup, ContentVersionRetentionRules Rules)
{
    /// <summary>
    ///     Gets the reasons the settings of the content type are invalid, in which case <see cref="PreventCleanup" /> is
    ///     <c>true</c>; empty when they are valid.
    /// </summary>
    public IReadOnlyCollection<string> ValidationErrors { get; init; } = [];
}
