using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;

namespace Umbraco.Cms.Core.Configuration;

internal sealed class ContentTypeVersionCleanupPolicyConfiguration : IContentTypeVersionCleanupPolicyConfiguration
{
    private readonly ConfiguredSettingsFactory _factory;

    public ContentTypeVersionCleanupPolicyConfiguration(
        IOptionsMonitor<ContentSettings> contentSettings,
        IEnumerable<IConfigureOptions<ContentTypeVersionCleanupPolicySettings>> setups,
        IEnumerable<IPostConfigureOptions<ContentTypeVersionCleanupPolicySettings>> postConfigures,
        IEnumerable<IValidateOptions<ContentTypeVersionCleanupPolicySettings>> validations)
        => _factory = new ConfiguredSettingsFactory(contentSettings, setups, postConfigures, validations);

    public ContentTypeVersionCleanupPolicySettings GetConfigured(string contentTypeAlias)
        => string.IsNullOrEmpty(contentTypeAlias)
            ? new ContentTypeVersionCleanupPolicySettings()
            : _factory.Create(contentTypeAlias);

    private sealed class ConfiguredSettingsFactory : OptionsFactory<ContentTypeVersionCleanupPolicySettings>
    {
        private readonly IOptionsMonitor<ContentSettings> _contentSettings;

        public ConfiguredSettingsFactory(
            IOptionsMonitor<ContentSettings> contentSettings,
            IEnumerable<IConfigureOptions<ContentTypeVersionCleanupPolicySettings>> setups,
            IEnumerable<IPostConfigureOptions<ContentTypeVersionCleanupPolicySettings>> postConfigures,
            IEnumerable<IValidateOptions<ContentTypeVersionCleanupPolicySettings>> validations)
            : base(setups, postConfigures, validations)
            => _contentSettings = contentSettings;

        protected override ContentTypeVersionCleanupPolicySettings CreateInstance(string name)
        {
            var settings = new ContentTypeVersionCleanupPolicySettings();
            ContentTypeVersionCleanupPolicySettingsFactory.ApplyConfigurationSection(settings, _contentSettings.CurrentValue, name);
            return settings;
        }
    }
}
