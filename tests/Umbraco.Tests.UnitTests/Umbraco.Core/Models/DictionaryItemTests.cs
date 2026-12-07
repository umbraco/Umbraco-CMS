// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Text.Json;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Extensions;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Models;

[TestFixture]
public class DictionaryItemTests
{
    [SetUp]
    public void SetUp() => _builder = new DictionaryItemBuilder();

    private DictionaryItemBuilder _builder = new();

    [Test]
    public void Can_Deep_Clone()
    {
        var item = _builder
            .WithRandomTranslations(2)
            .Build();

        var clone = (DictionaryItem)item.DeepClone();

        Assert.AreNotSame(clone, item);
        Assert.AreEqual(clone, item);
        Assert.AreEqual(clone.CreateDate, item.CreateDate);
        Assert.AreEqual(clone.Id, item.Id);
        Assert.AreEqual(clone.ItemKey, item.ItemKey);
        Assert.AreEqual(clone.Key, item.Key);
        Assert.AreEqual(clone.ParentId, item.ParentId);
        Assert.AreEqual(clone.UpdateDate, item.UpdateDate);
        Assert.AreEqual(clone.Translations.Count(), item.Translations.Count());
        for (var i = 0; i < item.Translations.Count(); i++)
        {
            Assert.AreNotSame(clone.Translations.ElementAt(i), item.Translations.ElementAt(i));
            Assert.AreEqual(clone.Translations.ElementAt(i), item.Translations.ElementAt(i));
        }

        // This double verifies by reflection
        var allProps = clone.GetType().GetProperties();
        foreach (var propertyInfo in allProps)
        {
            Assert.AreEqual(propertyInfo.GetValue(clone, null), propertyInfo.GetValue(item, null));
        }
    }

    [Test]
    public void Can_Serialize_Without_Error()
    {
        var item = _builder
            .WithRandomTranslations(2)
            .Build();

        Assert.DoesNotThrow(() => JsonSerializer.Serialize(item));
    }

#pragma warning disable CS0618 // Type or member is obsolete
    [Test]
    public void Setting_A_Container_Clears_The_Parent_Item()
    {
        var item = new DictionaryItem(Guid.NewGuid(), "Item");
        var containerKey = Guid.NewGuid();

        item.ContainerKey = containerKey;

        Assert.Multiple(() =>
        {
            Assert.AreEqual(containerKey, item.ContainerKey);
            Assert.IsNull(item.ParentId);
        });
    }

    [Test]
    public void Setting_A_Parent_Item_Clears_The_Container()
    {
        var item = new DictionaryItem("Item") { ContainerKey = Guid.NewGuid() };
        var parentKey = Guid.NewGuid();

        item.ParentId = parentKey;

        Assert.Multiple(() =>
        {
            Assert.AreEqual(parentKey, item.ParentId);
            Assert.IsNull(item.ContainerKey);
        });
    }

    [Test]
    public void Clearing_The_Container_Keeps_The_Parent_Item()
    {
        var parentKey = Guid.NewGuid();
        var item = new DictionaryItem(parentKey, "Item");

        item.ContainerKey = null;

        Assert.AreEqual(parentKey, item.ParentId);
    }

    [Test]
    public void Clearing_The_Parent_Item_Keeps_The_Container()
    {
        var containerKey = Guid.NewGuid();
        var item = new DictionaryItem("Item") { ContainerKey = containerKey };

        item.ParentId = null;

        Assert.AreEqual(containerKey, item.ContainerKey);
    }
#pragma warning restore CS0618 // Type or member is obsolete

    [Test]
    public void New_Item_Is_Located_At_The_Tree_Root()
    {
        ITreeEntity item = new DictionaryItem("Item");

        Assert.Multiple(() =>
        {
            Assert.AreEqual(Constants.System.Root, item.ParentId);
            Assert.IsFalse(item.Trashed);
        });
    }

    [Test]
    public void Tree_Parent_Is_Resolved_From_The_Assigned_Parent_Entity()
    {
        ITreeEntity item = new DictionaryItem("Item");
        var container = new EntityContainer(Constants.ObjectTypes.DictionaryItem) { Id = 1234 };

        item.SetParent(container);

        Assert.AreEqual(1234, item.ParentId);
    }

    [Test]
    public void Tree_Parent_Without_Identity_Cannot_Be_Resolved()
    {
        ITreeEntity item = new DictionaryItem("Item");

        item.SetParent(new EntityContainer(Constants.ObjectTypes.DictionaryItem));

        Assert.Throws<InvalidOperationException>(() => _ = item.ParentId);
    }

    [TestCase("en-AU", "en-AU value")]
    [TestCase("en-GB", "en-GB value")]
    [TestCase("en-US", "")]
    public void Can_Get_Translated_Value_By_IsoCode(string isoCode, string expectedValue)
    {
        var item = _builder
            .AddTranslation()
            .AddLanguage()
            .WithCultureInfo("en-AU")
            .Done()
            .WithValue("en-AU value")
            .Done()
            .AddTranslation()
            .AddLanguage()
            .WithCultureInfo("en-GB")
            .Done()
            .WithValue("en-GB value")
            .Done()
            .Build();

        var value = item.GetTranslatedValue(isoCode);
        Assert.AreEqual(expectedValue, value);
    }
}
