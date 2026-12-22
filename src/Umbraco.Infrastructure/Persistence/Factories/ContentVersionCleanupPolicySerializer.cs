using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Infrastructure.Persistence.Factories;

/// <summary>
///     Reads and writes a content type's version cleanup policy as stored in <c>cmsContentType.versionCleanupPolicy</c>.
/// </summary>
internal static class ContentVersionCleanupPolicySerializer
{
    private const string PreventCleanupPropertyName = "preventCleanup";

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(bool preventCleanup, ContentVersionRetentionRules rules)
    {
        var json = new JsonObject { [PreventCleanupPropertyName] = preventCleanup };
        foreach (KeyValuePair<string, JsonNode?> rule in JsonSerializer.SerializeToNode(rules, _options)!.AsObject().ToArray())
        {
            json[rule.Key] = rule.Value?.DeepClone();
        }

        return json.ToJsonString();
    }

    /// <remarks>
    ///     A value that cannot be read prevents cleanup, so a damaged value never lets cleanup delete more than intended.
    /// </remarks>
    public static ContentVersionRetentionRules Deserialize(string? json, int contentTypeId, out bool preventCleanup)
    {
        preventCleanup = false;
        if (string.IsNullOrWhiteSpace(json))
        {
            return ContentVersionRetentionRules.None;
        }

        Exception? exception = null;
        try
        {
            if (JsonNode.Parse(json) is JsonObject node)
            {
                preventCleanup = node[PreventCleanupPropertyName]?.GetValue<bool>() ?? false;
                return node.Deserialize<ContentVersionRetentionRules>(_options) ?? ContentVersionRetentionRules.None;
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or ArgumentException)
        {
            exception = ex;
        }

        StaticApplicationLogging.CreateLogger(typeof(ContentVersionCleanupPolicySerializer)).LogWarning(
            exception,
            "The version cleanup policy of content type {ContentTypeId} could not be read, so cleanup is prevented for it until the policy is saved again.",
            contentTypeId);
        preventCleanup = true;
        return ContentVersionRetentionRules.None;
    }
}
