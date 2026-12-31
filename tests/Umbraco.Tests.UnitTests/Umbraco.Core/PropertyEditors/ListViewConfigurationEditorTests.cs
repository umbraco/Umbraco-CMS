// Copyright (c) Umbraco.
// See LICENSE for more details.

using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Infrastructure.Serialization;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.PropertyEditors;

[TestFixture]
public class ListViewConfigurationEditorTests
{
    private const string StoredConfiguration = """
        {
            "includeProperties": [
                { "alias": "sortOrder", "isSystem": true },
                { "alias": "updateDate", "isSystem": true },
                { "alias": "creator", "isSystem": true },
                { "alias": "itemName", "isSystem": false }
            ],
            "orderBy": "{orderBy}"
        }
        """;

    private static IConfigurationEditorJsonSerializer ConfigurationEditorJsonSerializer()
        => new SystemTextConfigurationEditorJsonSerializer(new DefaultJsonSerializerEncoderFactory());

    private static ListViewConfigurationEditor CreateEditor() => new(Mock.Of<IIOHelper>());

    private static IDictionary<string, object> ToConfigurationEditor(string orderBy)
    {
        ListViewConfigurationEditor editor = CreateEditor();
        IDictionary<string, object> configuration = editor.FromDatabase(
            StoredConfiguration.Replace("{orderBy}", orderBy),
            ConfigurationEditorJsonSerializer());
        return editor.ToConfigurationEditor(configuration);
    }

    [TestCase("sortOrder", "sortOrder")]
    [TestCase("SortOrder", "sortOrder")]
    [TestCase("SORTORDER", "sortOrder")]
    [TestCase("ItemName", "itemName")]
    [TestCase("Name", "name")]
    public void Order_By_Resolves_To_Configured_Alias_Regardless_Of_Case(string storedOrderBy, string expectedOrderBy)
        => Assert.AreEqual(expectedOrderBy, ToConfigurationEditor(storedOrderBy)["orderBy"]);

    [TestCase("owner")]
    [TestCase("Owner")]
    public void Order_By_Owner_Resolves_To_Creator_Column(string storedOrderBy)
        => Assert.AreEqual("creator", ToConfigurationEditor(storedOrderBy)["orderBy"]);

    [Test]
    public void Order_By_Not_Matching_A_Column_Is_Unchanged()
        => Assert.AreEqual("price", ToConfigurationEditor("price")["orderBy"]);

    [Test]
    public void Configuration_Without_Order_By_Is_Unchanged()
    {
        var configuration = new Dictionary<string, object> { ["pageSize"] = 10 };

        IDictionary<string, object> result = CreateEditor().ToConfigurationEditor(configuration);

        CollectionAssert.AreEquivalent(configuration, result);
    }

    [Test]
    public void Stored_Configuration_Is_Not_Modified()
    {
        ListViewConfigurationEditor editor = CreateEditor();
        IDictionary<string, object> configuration = editor.FromDatabase(
            StoredConfiguration.Replace("{orderBy}", "SortOrder"),
            ConfigurationEditorJsonSerializer());

        editor.ToConfigurationEditor(configuration);

        Assert.AreEqual("SortOrder", configuration["orderBy"]);
    }

    [Test]
    public void Order_By_Resolves_Against_Columns_Configured_As_Dictionaries()
    {
        var configuration = new Dictionary<string, object>
        {
            ["includeProperties"] = new[]
            {
                new Dictionary<string, object> { ["alias"] = "sortOrder", ["isSystem"] = true },
            },
            ["orderBy"] = "SortOrder",
        };

        IDictionary<string, object> result = CreateEditor().ToConfigurationEditor(configuration);

        Assert.AreEqual("sortOrder", result["orderBy"]);
    }
}
