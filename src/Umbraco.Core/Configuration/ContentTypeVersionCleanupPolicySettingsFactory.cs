using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;

namespace Umbraco.Cms.Core.Configuration;

/// <summary>
///     Creates <see cref="ContentTypeVersionCleanupPolicySettings" /> for a content type alias, starting from the content type's
///     configuration section, before any <c>Configure</c> call runs, whatever order they are registered in.
/// </summary>
internal sealed class ContentTypeVersionCleanupPolicySettingsFactory : OptionsFactory<ContentTypeVersionCleanupPolicySettings>
{
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;

    public ContentTypeVersionCleanupPolicySettingsFactory(
        IOptionsMonitor<ContentSettings> contentSettings,
        IEnumerable<IConfigureOptions<ContentTypeVersionCleanupPolicySettings>> setups,
        IEnumerable<IPostConfigureOptions<ContentTypeVersionCleanupPolicySettings>> postConfigures,
        IEnumerable<IValidateOptions<ContentTypeVersionCleanupPolicySettings>> validations)
        : base(setups, postConfigures, validations)
        => _contentSettings = contentSettings;

    protected override ContentTypeVersionCleanupPolicySettings CreateInstance(string name)
        => _contentSettings.CurrentValue.ContentVersionCleanupPolicy.ContentTypes
            .FirstOrDefault(x => string.Equals(x.Key, name, StringComparison.OrdinalIgnoreCase))
            .Value?.Clone() ?? new ContentTypeVersionCleanupPolicySettings();
}
