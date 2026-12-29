using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Configuration;

internal sealed class ContentTypeVersionCleanupPolicyResolver : IContentTypeVersionCleanupPolicyResolver
{
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;
    private readonly IOptionsFactory<ContentTypeVersionCleanupPolicySettings> _settingsFactory;

    public ContentTypeVersionCleanupPolicyResolver(
        IOptionsMonitor<ContentSettings> contentSettings,
        IOptionsFactory<ContentTypeVersionCleanupPolicySettings> settingsFactory)
    {
        _contentSettings = contentSettings;
        _settingsFactory = settingsFactory;
    }

    /// <inheritdoc />
    public ContentTypeVersionCleanupPolicy Resolve(IContentType? contentType)
    {
        // Read outside the try block, so invalid global settings are never mistaken for a problem with one content type.
        ContentVersionRetentionRules globalRules = _contentSettings.CurrentValue.ContentVersionCleanupPolicy.GetRetentionRules();
        if (contentType is null)
        {
            return new ContentTypeVersionCleanupPolicy(false, globalRules);
        }

        ContentTypeVersionCleanupPolicySettings settings;
        try
        {
            settings = _settingsFactory.Create(contentType.Alias);
        }
        catch (OptionsValidationException exception)
        {
            return Invalid(globalRules, exception.Failures);
        }

        ContentVersionRetentionRules inheritedRules = settings.GetRetentionRules().InheritFrom(globalRules);
        ContentVersionRetentionRules rules = settings.GetLockedRules(inheritedRules)
            .InheritFrom(contentType.HistoryCleanup?.Rules ?? ContentVersionRetentionRules.None)
            .InheritFrom(inheritedRules);

        IReadOnlyCollection<string> errors = rules.GetValidationErrors();
        return errors.Count > 0
            ? Invalid(globalRules, errors)
            : new ContentTypeVersionCleanupPolicy(settings.PreventCleanup ?? contentType.HistoryCleanup?.PreventCleanup ?? false, rules);
    }

    private static ContentTypeVersionCleanupPolicy Invalid(ContentVersionRetentionRules rules, IEnumerable<string> errors)
        => new(true, rules) { ValidationErrors = errors.ToArray() };
}
