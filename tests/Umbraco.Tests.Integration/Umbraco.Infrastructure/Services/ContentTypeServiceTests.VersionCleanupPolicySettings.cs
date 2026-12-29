// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

internal sealed partial class ContentTypeServiceTests
{
    [Test]
    public async Task VersionCleanupPolicyResolver_FromTheContainer_UsesTheBackofficeValue()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType("cleanupSettings", "Cleanup Settings");
        contentType.HistoryCleanup = new() { PreventCleanup = true, Rules = new ContentVersionRetentionRules { KeepLast = 7 } };
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        ContentTypeVersionCleanupPolicy policy = GetRequiredService<IContentTypeVersionCleanupPolicyResolver>()
            .Resolve(ContentTypeService.Get("cleanupSettings"));

        Assert.Multiple(() =>
        {
            Assert.That(policy.PreventCleanup, Is.True);
            Assert.That(policy.Rules.KeepLast, Is.EqualTo(7));
        });
    }

    [Test]
    public async Task Saving_WithAnInvalidRetentionRule_IsRefused([Values] bool update)
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType("cleanupSettings", "Cleanup Settings");
        if (update)
        {
            await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        }

        contentType.HistoryCleanup = new() { Rules = new ContentVersionRetentionRules { KeepWithin = new CalendarDuration(weeks: 2) } };

        Attempt<ContentTypeOperationStatus> result = update
            ? await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey)
            : await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Result, Is.EqualTo(ContentTypeOperationStatus.InvalidHistoryCleanup));
            Assert.That(ContentTypeService.Get("cleanupSettings")?.HistoryCleanup?.Rules.KeepWithin, Is.Null);
        });
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureInvalidCleanupCount))]
    public void VersionCleanupPolicySettings_FromTheContainer_RejectAnInvalidCountSetInCode()
    {
        OptionsValidationException? exception = Assert.Throws<OptionsValidationException>(
            () => GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>().Create("cleanupSettings"));

        Assert.That(exception!.Message, Does.Contain(nameof(ContentTypeVersionCleanupPolicySettings.KeepLast)));
    }

    public static void ConfigureInvalidCleanupCount(IUmbracoBuilder builder)
        => builder.Services.Configure<ContentTypeVersionCleanupPolicySettings>("cleanupSettings", settings => settings.KeepLast = -2);
}
