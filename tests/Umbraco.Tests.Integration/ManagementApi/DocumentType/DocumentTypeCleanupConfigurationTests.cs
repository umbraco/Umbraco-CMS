using System.Linq.Expressions;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.DocumentType;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.DocumentType;

public class DocumentTypeCleanupConfigurationTests : ManagementApiTest<CleanupConfigurationDocumentTypeController>
{
    public DocumentTypeCleanupConfigurationTests()
    {
        InMemoryConfiguration["Umbraco:CMS:Content:ContentVersionCleanupPolicy:EnableCleanup"] = "true";
        InMemoryConfiguration["Umbraco:CMS:Content:ContentVersionCleanupPolicy:KeepLast"] = "4";
        InMemoryConfiguration["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepWithinMonthly"] = "P6M";
        InMemoryConfiguration["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepWithinMonthlyLocked"] = "true";
        InMemoryConfiguration["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:KeepWithinWeeklyLocked"] = "true";
        InMemoryConfiguration["Umbraco:CMS:Content:ContentVersionCleanupPolicy:ContentTypes:article:PreventCleanup"] = "false";
    }

    protected override Expression<Func<CleanupConfigurationDocumentTypeController, object>> MethodSelector
    {
        get => x => x.CleanupConfiguration(CancellationToken.None, null!);
        set => throw new NotSupportedException();
    }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.Services
            .Configure<ContentTypeVersionCleanupPolicySettings>("article", settings => settings.KeepDaily = 3)
            .Configure<ContentTypeVersionCleanupPolicySettings>("invalid", settings => settings.KeepDaily = -5);

    [Test]
    public async Task Returns_Inherited_Rules_And_The_Rules_Configuration_And_Code_Lock()
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        using JsonDocument document = await GetAsync("article");

        JsonElement root = document.RootElement;
        JsonElement inherited = root.GetProperty("inherited");
        JsonElement configured = root.GetProperty("configured");
        Assert.Multiple(() =>
        {
            Assert.That(root.GetProperty("enableCleanup").GetBoolean(), Is.True);
            Assert.That(inherited.GetProperty("keepLast").GetInt32(), Is.EqualTo(4));
            Assert.That(inherited.GetProperty("keepWithin").GetString(), Is.EqualTo("P7D"));
            Assert.That(inherited.GetProperty("preventCleanup").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(configured.GetProperty("keepWithinMonthly").GetString(), Is.EqualTo("P6M"));
            Assert.That(configured.GetProperty("keepWithinWeekly").GetString(), Is.EqualTo("P0D"));
            Assert.That(inherited.GetProperty("keepWithinMonthly").GetString(), Is.EqualTo("P6M"));
            Assert.That(inherited.GetProperty("keepDaily").GetInt32(), Is.EqualTo(3));
            Assert.That(configured.GetProperty("keepDaily").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(configured.GetProperty("preventCleanup").GetBoolean(), Is.False);
            Assert.That(configured.GetProperty("keepLast").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [Test]
    public async Task Ignores_The_Value_Saved_In_The_Backoffice()
    {
        IContentType contentType = new ContentTypeBuilder().WithAlias("article").WithName("Article").Build();
        contentType.HistoryCleanup = new HistoryCleanup { Rules = new ContentVersionRetentionRules { KeepYearly = 2 } };
        await GetRequiredService<IContentTypeService>().CreateAsync(contentType, Constants.Security.SuperUserKey);
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        using JsonDocument document = await GetAsync("article");

        Assert.That(document.RootElement.GetProperty("configured").GetProperty("keepYearly").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task Unconfigured_Alias_Has_No_Configured_Rules()
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        using JsonDocument document = await GetAsync("unconfigured");

        JsonElement configured = document.RootElement.GetProperty("configured");
        Assert.That(configured.EnumerateObject().All(property => property.Value.ValueKind == JsonValueKind.Null), Is.True);
    }

    [Test]
    public async Task Invalid_Rules_From_Code_Are_Returned_As_Prevented_Cleanup()
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        using JsonDocument document = await GetAsync("invalid");

        JsonElement root = document.RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(root.GetProperty("configured").GetProperty("preventCleanup").GetBoolean(), Is.True);
            Assert.That(root.GetProperty("configured").GetProperty("keepDaily").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(root.GetProperty("inherited").GetProperty("keepLast").GetInt32(), Is.EqualTo(4));
        });
    }

    [Test]
    public async Task Missing_Alias_Returns_Bad_Request()
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        HttpResponseMessage response = await Client.GetAsync(Url);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private async Task<JsonDocument> GetAsync(string alias)
    {
        HttpResponseMessage response = await Client.GetAsync($"{Url}?alias={Uri.EscapeDataString(alias)}");
        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, body);
        return JsonDocument.Parse(body);
    }
}
