using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Management.ViewModels.DocumentType;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using ContentVersionCleanupPolicySettings = Umbraco.Cms.Core.Configuration.Models.ContentVersionCleanupPolicySettings;

namespace Umbraco.Cms.Api.Management.Factories;

internal sealed class DocumentTypeCleanupConfigurationPresentationFactory : IDocumentTypeCleanupConfigurationPresentationFactory
{
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;
    private readonly IContentTypeVersionCleanupPolicyConfiguration _cleanupPolicyConfiguration;

    public DocumentTypeCleanupConfigurationPresentationFactory(
        IOptionsMonitor<ContentSettings> contentSettings,
        IContentTypeVersionCleanupPolicyConfiguration cleanupPolicyConfiguration)
    {
        _contentSettings = contentSettings;
        _cleanupPolicyConfiguration = cleanupPolicyConfiguration;
    }

    public DocumentTypeCleanupConfigurationResponseModel Create(string alias)
    {
        ContentVersionCleanupPolicySettings global = _contentSettings.CurrentValue.ContentVersionCleanupPolicy;
        ContentTypeVersionCleanupPolicySettings configured = _cleanupPolicyConfiguration.GetConfigured(alias);

        return new DocumentTypeCleanupConfigurationResponseModel
        {
            EnableCleanup = global.EnableCleanup,
            Global = CreateRules(null, global.GetRetentionRules()),
            Configured = CreateRules(configured.PreventCleanup, configured.GetRetentionRules()),
        };
    }

    private static DocumentTypeCleanupRulesModel CreateRules(bool? preventCleanup, ContentVersionRetentionRules rules) => new()
    {
        PreventCleanup = preventCleanup,
        KeepLast = rules.KeepLast,
        KeepHourly = rules.KeepHourly,
        KeepDaily = rules.KeepDaily,
        KeepWeekly = rules.KeepWeekly,
        KeepMonthly = rules.KeepMonthly,
        KeepYearly = rules.KeepYearly,
        KeepWithin = rules.KeepWithin?.ToString(),
        KeepWithinHourly = rules.KeepWithinHourly?.ToString(),
        KeepWithinDaily = rules.KeepWithinDaily?.ToString(),
        KeepWithinWeekly = rules.KeepWithinWeekly?.ToString(),
        KeepWithinMonthly = rules.KeepWithinMonthly?.ToString(),
        KeepWithinYearly = rules.KeepWithinYearly?.ToString(),
    };
}
