using System.Text.Json.Nodes;
using NUnit.Framework;
using Umbraco.Cms.Core.Telemetry.Models;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Telemetry;

[TestFixture]
public class TelemetryReportDataSerializationTests
{
    [Test]
    public void Serialized_Payload_Includes_Schema_Version()
    {
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var data = new TelemetryReportData { Id = Guid.NewGuid(), Version = "19.0.0" };

        JsonNode? json = JsonNode.Parse(serializer.Serialize(data));

        Assert.That(json?["schemaVersion"]?.GetValue<int>(), Is.EqualTo(TelemetryReportData.CurrentSchemaVersion));
        Assert.That(json?["version"]?.GetValue<string>(), Is.EqualTo("19.0.0"));
    }

    [Test]
    public void Serialized_Payload_Includes_The_Environment_Identifier()
    {
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var environmentIdentifier = Guid.NewGuid();
        var data = new TelemetryReportData { Id = Guid.NewGuid(), EnvironmentId = environmentIdentifier };

        JsonNode? json = JsonNode.Parse(serializer.Serialize(data));

        Assert.That(json?["environmentId"]?.GetValue<string>(), Is.EqualTo(environmentIdentifier.ToString()));
    }

    [Test]
    public void Serialized_Payload_Sends_A_Missing_Environment_Identifier_As_Null()
    {
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var data = new TelemetryReportData { Id = Guid.NewGuid() };

        JsonObject? json = JsonNode.Parse(serializer.Serialize(data))?.AsObject();

        Assert.That(json, Is.Not.Null);
        Assert.That(json!.TryGetPropertyValue("environmentId", out JsonNode? environmentId), Is.True);
        Assert.That(environmentId, Is.Null);
    }
}
