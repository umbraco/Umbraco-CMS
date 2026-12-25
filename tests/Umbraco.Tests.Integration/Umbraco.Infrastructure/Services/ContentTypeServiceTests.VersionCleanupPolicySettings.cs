// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

internal sealed partial class ContentTypeServiceTests
{
    [Test]
    public async Task VersionCleanupPolicySettings_FromTheContainer_StartFromTheBackofficeValue()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType("cleanupSettings", "Cleanup Settings");
        contentType.HistoryCleanup = new() { PreventCleanup = true, Rules = new ContentVersionRetentionRules { KeepLast = 7 } };
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        ContentTypeVersionCleanupPolicySettings settings = GetRequiredService<IOptionsFactory<ContentTypeVersionCleanupPolicySettings>>()
            .Create("cleanupSettings");

        Assert.Multiple(() =>
        {
            Assert.That(settings.PreventCleanup, Is.True);
            Assert.That(settings.KeepLast, Is.EqualTo(7));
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
