// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Text.Json;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Cache;

[TestFixture]
public class RefresherTests
{
    [Test]
    public void MediaCacheRefresherCanDeserializeJsonPayload()
    {
        MediaCacheRefresher.JsonPayload[] source =
        {
            new MediaCacheRefresher.JsonPayload(1234, Guid.NewGuid(), TreeChangeTypes.None),
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<MediaCacheRefresher.JsonPayload[]>(json);

        Assert.AreEqual(source[0].Id, payload[0].Id);
        Assert.AreEqual(source[0].Key, payload[0].Key);
        Assert.AreEqual(source[0].ChangeTypes, payload[0].ChangeTypes);
    }

    [TestCase(TreeChangeTypes.None, false)]
    [TestCase(TreeChangeTypes.RefreshAll, true)]
    [TestCase(TreeChangeTypes.RefreshBranch, false)]
    [TestCase(TreeChangeTypes.Remove, true)]
    [TestCase(TreeChangeTypes.RefreshNode, false)]
    public void ContentCacheRefresherCanDeserializeJsonPayload(TreeChangeTypes changeTypes, bool blueprint)
    {
        var key = Guid.NewGuid();
        ContentCacheRefresher.JsonPayload[] source =
        {
            new ContentCacheRefresher.JsonPayload()
            {
                Id = 1234,
                Key = key,
                ChangeTypes = changeTypes,
                Blueprint = blueprint
            }
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<ContentCacheRefresher.JsonPayload[]>(json);

        Assert.AreEqual(1234, payload[0].Id);
        Assert.AreEqual(key, payload[0].Key);
        Assert.AreEqual(changeTypes, payload[0].ChangeTypes);
        Assert.AreEqual(blueprint, payload[0].Blueprint);
        Assert.IsNull(payload[0].PublishedCultures);
        Assert.IsNull(payload[0].UnpublishedCultures);
    }

    [Test]
    public void ContentCacheRefresherCanDeserializeJsonPayloadWithCultures()
    {
        var key = Guid.NewGuid();
        ContentCacheRefresher.JsonPayload[] source =
        {
            new ContentCacheRefresher.JsonPayload()
            {
                Id = 1234,
                Key = key,
                PublishedCultures = ["en-US", "da-DK"],
                UnpublishedCultures = ["de-DE"]
            }
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<ContentCacheRefresher.JsonPayload[]>(json);

        Assert.IsNotNull(payload[0].PublishedCultures);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, payload[0].PublishedCultures.Length);
            Assert.AreEqual("en-US", payload[0].PublishedCultures.First());
            Assert.AreEqual("da-DK", payload[0].PublishedCultures.Last());
        });

        Assert.IsNotNull(payload[0].UnpublishedCultures);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, payload[0].UnpublishedCultures.Length);
            Assert.AreEqual("de-DE", payload[0].UnpublishedCultures.First());
        });
    }

    [TestCase(TreeChangeTypes.None)]
    [TestCase(TreeChangeTypes.RefreshAll)]
    [TestCase(TreeChangeTypes.RefreshBranch)]
    [TestCase(TreeChangeTypes.Remove)]
    [TestCase(TreeChangeTypes.RefreshNode)]
    public void ElementCacheRefresherCanDeserializeJsonPayload(TreeChangeTypes changeTypes)
    {
        var key = Guid.NewGuid();
        ElementCacheRefresher.JsonPayload[] source =
        {
            new(1234, key, changeTypes)
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<ElementCacheRefresher.JsonPayload[]>(json);

        Assert.AreEqual(1234, payload[0].Id);
        Assert.AreEqual(key, payload[0].Key);
        Assert.AreEqual(changeTypes, payload[0].ChangeTypes);
        Assert.IsNull(payload[0].PublishedCultures);
        Assert.IsNull(payload[0].UnpublishedCultures);
    }

    [Test]
    public void ElementCacheRefresherCanDeserializeJsonPayloadWithCultures()
    {
        var key = Guid.NewGuid();
        ElementCacheRefresher.JsonPayload[] source =
        {
            new(1234, key, TreeChangeTypes.RefreshNode)
            {
                PublishedCultures = ["en-US", "da-DK"],
                UnpublishedCultures = ["de-DE"]
            }
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<ElementCacheRefresher.JsonPayload[]>(json);

        Assert.IsNotNull(payload[0].PublishedCultures);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(2, payload[0].PublishedCultures.Length);
            Assert.AreEqual("en-US", payload[0].PublishedCultures.First());
            Assert.AreEqual("da-DK", payload[0].PublishedCultures.Last());
        });

        Assert.IsNotNull(payload[0].UnpublishedCultures);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, payload[0].UnpublishedCultures.Length);
            Assert.AreEqual("de-DE", payload[0].UnpublishedCultures.First());
        });
    }

    [Test]
    public void ContentTypeCacheRefresherCanDeserializeJsonPayload()
    {
        ContentTypeCacheRefresher.JsonPayload[] source =
        {
            new ContentTypeCacheRefresher.JsonPayload("xxx", 1234, ContentTypeChangeTypes.None),
            new ContentTypeCacheRefresher.JsonPayload("xxx", 5678, ContentTypeChangeTypes.None, true),
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<ContentTypeCacheRefresher.JsonPayload[]>(json);

        Assert.AreEqual(source[0].ItemType, payload[0].ItemType);
        Assert.AreEqual(source[0].Id, payload[0].Id);
        Assert.AreEqual(source[0].ChangeTypes, payload[0].ChangeTypes);

        // IsElement drives which cache service a content type change is routed to, and on subscriber servers
        // the payload only ever arrives via this JSON round trip.
        Assert.IsFalse(payload[0].IsElement);
        Assert.AreEqual(source[1].Id, payload[1].Id);
        Assert.IsTrue(payload[1].IsElement);
    }

    [Test]
    public void DataTypeCacheRefresherCanDeserializeJsonPayload()
    {
        DataTypeCacheRefresher.JsonPayload[] source =
        {
            new DataTypeCacheRefresher.JsonPayload(1234, Guid.NewGuid(), true),
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<DataTypeCacheRefresher.JsonPayload[]>(json);

        Assert.AreEqual(source[0].Id, payload[0].Id);
        Assert.AreEqual(source[0].Key, payload[0].Key);
        Assert.AreEqual(source[0].Removed, payload[0].Removed);
    }

    [Test]
    public void MemberCacheRefresherCanDeserializeJsonPayload()
    {
        var key = Guid.NewGuid();
        MemberCacheRefresher.JsonPayload[] source =
        {
            new(1234, "fred", true, false)
            {
                PreviousUsername = "frederick",
                Key = key
            }
        };

        // The serializer cache instructions are written and read with.
        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var json = serializer.Serialize(source);
        var payload = serializer.Deserialize<MemberCacheRefresher.JsonPayload[]>(json);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(1234, payload[0].Id);
            Assert.AreEqual("fred", payload[0].Username);
            Assert.AreEqual("frederick", payload[0].PreviousUsername);
            Assert.AreEqual(key, payload[0].Key);
            Assert.IsTrue(payload[0].Removed);
            Assert.IsFalse(payload[0].IndexableFieldsChanged);
        });
    }

    [Test]
    public void MemberCacheRefresherCanDeserializeJsonPayloadWithoutKey()
    {
        const string Json = """[{"id":1234,"username":"fred","previousUsername":"frederick","removed":true,"indexableFieldsChanged":false}]""";

        var serializer = new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory());
        var payload = serializer.Deserialize<MemberCacheRefresher.JsonPayload[]>(Json);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(1234, payload[0].Id);
            Assert.AreEqual("fred", payload[0].Username);
            Assert.AreEqual("frederick", payload[0].PreviousUsername);
            Assert.IsNull(payload[0].Key);
            Assert.IsTrue(payload[0].Removed);
            Assert.IsFalse(payload[0].IndexableFieldsChanged);
        });
    }

    [Test]
    public void DomainCacheRefresherCanDeserializeJsonPayload()
    {
        DomainCacheRefresher.JsonPayload[] source =
        {
            new DomainCacheRefresher.JsonPayload(1234, DomainChangeTypes.None)
        };

        var json = JsonSerializer.Serialize(source);
        var payload = JsonSerializer.Deserialize<DomainCacheRefresher.JsonPayload[]>(json);

        Assert.AreEqual(source[0].Id, payload[0].Id);
        Assert.AreEqual(source[0].ChangeType, payload[0].ChangeType);
    }
}
