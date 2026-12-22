using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Core.Configuration;

/// <summary>
///     Creates <see cref="ContentTypeVersionCleanupPolicySettings" /> for a content type alias, starting from the value saved
///     in the backoffice and the content type's configuration section, before any <c>Configure</c> call runs.
/// </summary>
internal sealed class ContentTypeVersionCleanupPolicySettingsFactory : OptionsFactory<ContentTypeVersionCleanupPolicySettings>
{
    private readonly IContentTypeService _contentTypeService;
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;

    public ContentTypeVersionCleanupPolicySettingsFactory(
        IContentTypeService contentTypeService,
        IOptionsMonitor<ContentSettings> contentSettings,
        IEnumerable<IConfigureOptions<ContentTypeVersionCleanupPolicySettings>> setups,
        IEnumerable<IPostConfigureOptions<ContentTypeVersionCleanupPolicySettings>> postConfigures,
        IEnumerable<IValidateOptions<ContentTypeVersionCleanupPolicySettings>> validations)
        : base(setups, postConfigures, validations)
    {
        _contentTypeService = contentTypeService;
        _contentSettings = contentSettings;
    }

    protected override ContentTypeVersionCleanupPolicySettings CreateInstance(string name)
    {
        var settings = new ContentTypeVersionCleanupPolicySettings();
        if (string.IsNullOrEmpty(name))
        {
            return settings;
        }

        if (_contentTypeService.Get(name)?.HistoryCleanup is HistoryCleanup stored)
        {
            settings.OverrideWith(stored.PreventCleanup, stored.Rules);
        }

        ApplyConfigurationSection(settings, _contentSettings.CurrentValue, name);
        return settings;
    }

    /// <summary>
    ///     Applies the <c>ContentVersionCleanupPolicy:ContentTypes:{alias}</c> section to the settings of a content type.
    /// </summary>
    internal static void ApplyConfigurationSection(ContentTypeVersionCleanupPolicySettings settings, ContentSettings contentSettings, string name)
    {
        ContentTypeVersionCleanupPolicySettings? configured = contentSettings.ContentVersionCleanupPolicy.ContentTypes
            .FirstOrDefault(x => string.Equals(x.Key, name, StringComparison.OrdinalIgnoreCase))
            .Value;
        if (configured is not null)
        {
            settings.OverrideWith(configured.PreventCleanup, configured.GetRetentionRules());
        }
    }
}
