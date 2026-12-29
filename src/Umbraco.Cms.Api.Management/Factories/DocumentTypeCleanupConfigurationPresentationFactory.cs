using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Management.ViewModels.DocumentType;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using ContentVersionCleanupPolicySettings = Umbraco.Cms.Core.Configuration.Models.ContentVersionCleanupPolicySettings;

namespace Umbraco.Cms.Api.Management.Factories;

internal sealed class DocumentTypeCleanupConfigurationPresentationFactory : IDocumentTypeCleanupConfigurationPresentationFactory
{
    private readonly IOptionsMonitor<ContentSettings> _contentSettings;
    private readonly IOptionsFactory<ContentTypeVersionCleanupPolicySettings> _contentTypeSettingsFactory;

    public DocumentTypeCleanupConfigurationPresentationFactory(
        IOptionsMonitor<ContentSettings> contentSettings,
        IOptionsFactory<ContentTypeVersionCleanupPolicySettings> contentTypeSettingsFactory)
    {
        _contentSettings = contentSettings;
        _contentTypeSettingsFactory = contentTypeSettingsFactory;
    }

    public DocumentTypeCleanupConfigurationResponseModel Create(string alias)
    {
        ContentVersionCleanupPolicySettings global = _contentSettings.CurrentValue.ContentVersionCleanupPolicy;
        ContentTypeVersionCleanupPolicySettings settings = CreateSettings(alias);
        ContentVersionRetentionRules inheritedRules = settings.GetRetentionRules().InheritFrom(global.GetRetentionRules());

        return new DocumentTypeCleanupConfigurationResponseModel
        {
            EnableCleanup = global.EnableCleanup,
            Inherited = CreateRules(null, inheritedRules),
            Configured = CreateRules(settings.PreventCleanup, settings.GetLockedRules(inheritedRules)),
        };
    }

    private ContentTypeVersionCleanupPolicySettings CreateSettings(string alias)
    {
        try
        {
            return _contentTypeSettingsFactory.Create(alias);
        }
        catch (OptionsValidationException)
        {
            // The cleanup skips a content type with invalid settings.
            return new ContentTypeVersionCleanupPolicySettings { PreventCleanup = true };
        }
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
