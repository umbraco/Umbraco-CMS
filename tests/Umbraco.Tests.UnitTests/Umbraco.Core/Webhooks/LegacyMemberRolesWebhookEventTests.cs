// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Text.Json;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks.Events;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Webhooks;

[TestFixture]
public class LegacyMemberRolesWebhookEventTests
{
    private static readonly Guid _firstKey = new("6B1F2C3D-4E5A-4B7C-8D9E-0F1A2B3C4D5E");
    private static readonly Guid _secondKey = new("7C2A3D4E-5F6B-4C8D-9E0F-1A2B3C4D5E6F");

    [Test]
    public void Assigned_Roles_Payload_Lists_The_Member_Ids()
    {
        var webhookEvent = new LegacyAssignedMemberRolesWebhookEvent(
            Mock.Of<IWebhookFiringService>(),
            Mock.Of<IWebhookService>(),
            Mock.Of<IOptionsMonitor<WebhookSettings>>(),
            Mock.Of<IServerRoleAccessor>(),
            CreateIdKeyMap());

        object? payload = webhookEvent.ConvertNotificationToRequestPayload(
            new AssignedMemberRolesNotification([_firstKey, _secondKey], ["Editors"]));

        AssertLegacyPayload(payload);
    }

    [Test]
    public void Removed_Roles_Payload_Lists_The_Member_Ids()
    {
        var webhookEvent = new LegacyRemovedMemberRolesWebhookEvent(
            Mock.Of<IWebhookFiringService>(),
            Mock.Of<IWebhookService>(),
            Mock.Of<IOptionsMonitor<WebhookSettings>>(),
            Mock.Of<IServerRoleAccessor>(),
            CreateIdKeyMap());

        object? payload = webhookEvent.ConvertNotificationToRequestPayload(
            new RemovedMemberRolesNotification([_firstKey, _secondKey], ["Editors"]));

        AssertLegacyPayload(payload);
    }

    private static IIdKeyMap CreateIdKeyMap()
    {
        var idKeyMap = new Mock<IIdKeyMap>();
        idKeyMap.Setup(x => x.GetIdForKeyAsync(_firstKey, UmbracoObjectTypes.Member)).ReturnsAsync(Attempt.Succeed(1234));
        idKeyMap.Setup(x => x.GetIdForKeyAsync(_secondKey, UmbracoObjectTypes.Member)).ReturnsAsync(Attempt.Succeed(5678));
        return idKeyMap.Object;
    }

    private static void AssertLegacyPayload(object? payload)
    {
        using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        JsonElement root = document.RootElement;

        Assert.AreEqual(new[] { 1234, 5678 }, root.GetProperty("memberIds").EnumerateArray().Select(x => x.GetInt32()).ToArray());
        Assert.AreEqual(new[] { "Editors" }, root.GetProperty("roles").EnumerateArray().Select(x => x.GetString()).ToArray());
        Assert.IsFalse(root.TryGetProperty("memberKeys", out _));
    }
}
