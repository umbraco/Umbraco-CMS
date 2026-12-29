using System.Linq.Expressions;
using System.Net;
using System.Text;
using System.Text.Json;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.DocumentType;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.DocumentType;

public class DocumentTypeCleanupRetentionRulesTests : ManagementApiTest<CreateDocumentTypeController>
{
    protected override Expression<Func<CreateDocumentTypeController, object>> MethodSelector
    {
        get => x => x.Create(CancellationToken.None, null);
        set => throw new NotSupportedException();
    }

    [Test]
    public async Task Retention_Rules_Round_Trip_Through_Create_And_ByKey()
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        HttpResponseMessage createResponse = await CreateAsync(Guid.NewGuid(), "\"keepLast\": 10, \"keepWithinMonthly\": \"P2Y\"");
        Assert.AreEqual(HttpStatusCode.Created, createResponse.StatusCode, await createResponse.Content.ReadAsStringAsync());

        HttpResponseMessage getResponse = await Client.GetAsync(createResponse.Headers.Location);
        var body = await getResponse.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode, body);

        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement cleanup = document.RootElement.GetProperty("cleanup");
        Assert.AreEqual(10, cleanup.GetProperty("keepLast").GetInt32());
        Assert.AreEqual("P2Y", cleanup.GetProperty("keepWithinMonthly").GetString());
        Assert.AreEqual(JsonValueKind.Null, cleanup.GetProperty("keepWithin").ValueKind);
        Assert.AreEqual(JsonValueKind.Null, cleanup.GetProperty("keepDaily").ValueKind);
    }

    [TestCase("\"keepWithin\": \"P7d\"")]
    [TestCase("\"keepWithinHourly\": \"P1D1Y\"")]
    [TestCase("\"keepWithinDaily\": \"PT30M\"")]
    [TestCase("\"keepWithinWeekly\": \"P2W\"")]
    [TestCase("\"keepLast\": -2")]
    [TestCase("\"keepAllVersionsNewerThanDays\": -1")]
    [TestCase("\"keepLatestVersionPerDayForDays\": -1")]
    public async Task Invalid_Retention_Rule_Returns_Bad_Request(string cleanupProperty)
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        HttpResponseMessage response = await CreateAsync(Guid.NewGuid(), cleanupProperty);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [TestCase("\"keepAllVersionsNewerThanDays\": 30, \"keepWithin\": \"P7D\"", "KeepAllVersionsNewerThanDays")]
    [TestCase("\"keepAllVersionsNewerThanDays\": 30, \"keepWithin\": \"P1M\"", "KeepAllVersionsNewerThanDays")]
    [TestCase("\"keepLatestVersionPerDayForDays\": 30, \"keepWithinDaily\": \"P90D\"", "KeepLatestVersionPerDayForDays")]
    public async Task Legacy_Days_That_Differ_From_The_Rule_Return_Bad_Request(string cleanupProperties, string legacyName)
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        HttpResponseMessage response = await CreateAsync(Guid.NewGuid(), cleanupProperties);

        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, body);
        Assert.That(body, Does.Contain(legacyName).IgnoreCase);
    }

    [TestCase("\"keepAllVersionsNewerThanDays\": 7, \"keepWithin\": \"P7D\"")]
    [TestCase("\"keepAllVersionsNewerThanDays\": null, \"keepWithin\": \"P1M\"")]
    [TestCase("\"keepAllVersionsNewerThanDays\": 7, \"keepWithin\": null")]
    public async Task Legacy_Days_That_Match_The_Rule_Are_Accepted(string cleanupProperties)
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        HttpResponseMessage response = await CreateAsync(Guid.NewGuid(), cleanupProperties);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task Retention_Window_That_Overflows_Int_Returns_Bad_Request()
    {
        await AuthenticateClientAsync(Client, "admin@umbraco.com", UserPassword, isAdmin: true);

        HttpResponseMessage response = await CreateAsync(Guid.NewGuid(), "\"keepWithin\": \"P9999999999D\"");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpResponseMessage> CreateAsync(Guid key, string cleanupProperty)
    {
        var json = $$"""
            {
              "alias": "test{{key:N}}",
              "name": "Test {{key:N}}",
              "description": null,
              "icon": "icon-document",
              "allowedAsRoot": false,
              "variesByCulture": false,
              "variesBySegment": false,
              "collection": null,
              "isElement": false,
              "properties": [],
              "containers": [],
              "id": "{{key}}",
              "parent": null,
              "allowedTemplates": [],
              "defaultTemplate": null,
              "cleanup": { "preventCleanup": false, {{cleanupProperty}} },
              "allowedDocumentTypes": [],
              "compositions": []
            }
            """;
        return await Client.PostAsync(Url, new StringContent(json, Encoding.UTF8, "application/json"));
    }
}
