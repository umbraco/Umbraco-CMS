using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

internal partial class BlockListElementLevelVariationTests
{
    /// <summary>
    /// Tests whether the user can update the variant values of existing blocks inside an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    [ConfigureBuilder(ActionName = nameof(ConfigureAllowEditInvariantFromNonDefaultTrue))]
    public async Task Can_Handle_Limited_User_Access_To_Languages_With_AllowEditInvariantFromNonDefault(bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null))
            ]);

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockListValue));
        ContentService.Save(content);


        blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value = "#1: The second invariant content value";
        blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value = "#1: The second content value in English";
        blockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value = "#1: The second content value in Danish";
        blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value = "#1: The second content value in German";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value = "#1: The second invariant settings value";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value = "#1: The second settings value in English";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value = "#1: The second settings value in Danish";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value = "#1: The second settings value in German";

        blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value = "#2: The second invariant content value";
        blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value = "#2: The second content value in English";
        blockListValue.ContentData[1].Values.Single(v => v.Culture == "da-DK").Value = "#2: The second content value in Danish";
        blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value = "#2: The second content value in German";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value = "#2: The second invariant settings value";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value = "#2: The second settings value in English";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == "da-DK").Value = "#2: The second settings value in Danish";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value = "#2: The second settings value in German";

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            }
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        // the Danish and invariant values should be updated regardless of the executing user
        Assert.Multiple(() =>
        {
            Assert.AreEqual("#1: The second invariant content value", blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#1: The second content value in Danish", blockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value);
            Assert.AreEqual("#1: The second invariant settings value", blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#1: The second settings value in Danish", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value);

            Assert.AreEqual("#2: The second invariant content value", blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#2: The second content value in Danish", blockListValue.ContentData[1].Values.Single(v => v.Culture == "da-DK").Value);
            Assert.AreEqual("#2: The second invariant settings value", blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#2: The second settings value in Danish", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "da-DK").Value);
        });

        // limited user access means English and German should not have been updated - changes should be rolled back to the initial block values
        if (updateWithLimitedUserAccess)
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual("#1: The first content value in English", blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The first settings value in English", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The first content value in German", blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#1: The first settings value in German", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#2: The first content value in English", blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The first settings value in English", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The first content value in German", blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#2: The first settings value in German", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual("#1: The second content value in English", blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second settings value in English", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second content value in German", blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#1: The second settings value in German", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#2: The second content value in English", blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second settings value in English", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second content value in German", blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#2: The second settings value in German", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
    }

    /// <summary>
    /// Tests whether the user can add new variant blocks to an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    [ConfigureBuilder(ActionName = nameof(ConfigureAllowEditInvariantFromNonDefaultTrue))]
    public async Task Can_Handle_Limited_User_Access_To_Languages_With_AllowEditInvariantFromNonDefault_WithoutInitialValues(bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);


        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The second invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The second content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The second content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The second content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The second invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The second settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The second settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The second settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The second invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The second content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The second content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The second content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The second invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The second settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The second settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The second settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null))
            ]);

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            }
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        // the Danish and invariant values should be updated regardless of the executing user
        Assert.Multiple(() =>
        {
            Assert.AreEqual("#1: The second invariant content value", blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#1: The second content value in Danish", blockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value);
            Assert.AreEqual("#1: The second invariant settings value", blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#1: The second settings value in Danish", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value);

            Assert.AreEqual("#2: The second invariant content value", blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#2: The second content value in Danish", blockListValue.ContentData[1].Values.Single(v => v.Culture == "da-DK").Value);
            Assert.AreEqual("#2: The second invariant settings value", blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("#2: The second settings value in Danish", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "da-DK").Value);
        });

        // limited user access means English and German should not have been updated - changes should be rolled back to the initial block values
        if (updateWithLimitedUserAccess)
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual(2, blockListValue.ContentData[0].Values.Count);
                Assert.AreEqual(2, blockListValue.ContentData[1].Values.Count);
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual(4, blockListValue.ContentData[0].Values.Count);
                Assert.AreEqual(4, blockListValue.ContentData[1].Values.Count);

                Assert.AreEqual("#1: The second content value in English", blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second settings value in English", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second content value in German", blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#1: The second settings value in German", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#2: The second content value in English", blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second settings value in English", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second content value in German", blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#2: The second settings value in German", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
    }

    /// <summary>
    /// Tests whether the user can update the variant values of existing blocks inside an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Handle_Limited_User_Access_To_Languages_Without_AllowEditInvariantFromNonDefault(bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null))
            ]);

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockListValue));
        ContentService.Save(content);

        blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value = "#1: The second invariant content value";
        blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value = "#1: The second content value in English";
        blockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value = "#1: The second content value in Danish";
        blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value = "#1: The second content value in German";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value = "#1: The second invariant settings value";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value = "#1: The second settings value in English";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value = "#1: The second settings value in Danish";
        blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value = "#1: The second settings value in German";

        blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value = "#2: The second invariant content value";
        blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value = "#2: The second content value in English";
        blockListValue.ContentData[1].Values.Single(v => v.Culture == "da-DK").Value = "#2: The second content value in Danish";
        blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value = "#2: The second content value in German";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value = "#2: The second invariant settings value";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value = "#2: The second settings value in English";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == "da-DK").Value = "#2: The second settings value in Danish";
        blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value = "#2: The second settings value in German";

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            }
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        // the Danish values should be updated regardless of the executing user
        Assert.Multiple(() =>
        {
            Assert.AreEqual("#1: The second content value in Danish", blockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value);
            Assert.AreEqual("#1: The second settings value in Danish", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value);

            Assert.AreEqual("#2: The second content value in Danish", blockListValue.ContentData[1].Values.Single(v => v.Culture == "da-DK").Value);
            Assert.AreEqual("#2: The second settings value in Danish", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "da-DK").Value);
        });

        // limited user access means invariant, English and German should not have been updated - changes should be rolled back to the initial block values
        if (updateWithLimitedUserAccess)
        {
            Assert.Multiple(() =>
            {

                Assert.AreEqual("#1: The first invariant content value", blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#1: The first invariant settings value", blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#1: The first content value in English", blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The first settings value in English", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The first content value in German", blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#1: The first settings value in German", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#2: The first invariant content value", blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#2: The first invariant settings value", blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#2: The first content value in English", blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The first settings value in English", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The first content value in German", blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#2: The first settings value in German", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual("#1: The second invariant content value", blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#1: The second invariant settings value", blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#1: The second content value in English", blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second settings value in English", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second content value in German", blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#1: The second settings value in German", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#2: The second invariant content value", blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#2: The second invariant settings value", blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#2: The second content value in English", blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second settings value in English", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second content value in German", blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#2: The second settings value in German", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
    }

    /// <summary>
    /// Tests whether the user can add new variant blocks to an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Handle_Limited_User_Access_To_Languages_Without_AllowEditInvariantFromNonDefault_WithoutInitialValue(bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The second invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The second content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The second content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The second content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The second invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The second settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The second settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The second settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The second invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The second content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The second content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The second content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The second invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The second settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The second settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The second settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null))
            ]);

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) },
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            }
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        blockListValue = savedBlocksValue is null ? null : JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        // limited user access means invariant data is inaccessible since AllowEditInvariantFromNonDefault is disabled
        if (updateWithLimitedUserAccess)
        {
            Assert.IsNull(blockListValue);
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual(4, blockListValue.ContentData[0].Values.Count);
                Assert.AreEqual(4, blockListValue.ContentData[1].Values.Count);

                Assert.AreEqual("#1: The second invariant content value", blockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#1: The second invariant settings value", blockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#1: The second content value in English", blockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second settings value in English", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#1: The second content value in German", blockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#1: The second settings value in German", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#2: The second invariant content value", blockListValue.ContentData[1].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#2: The second invariant settings value", blockListValue.SettingsData[1].Values.Single(v => v.Culture == null).Value);
                Assert.AreEqual("#2: The second content value in English", blockListValue.ContentData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second settings value in English", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("#2: The second content value in German", blockListValue.ContentData[1].Values.Single(v => v.Culture == "de-DE").Value);
                Assert.AreEqual("#2: The second settings value in German", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("#1: The second content value in Danish", blockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value);
                Assert.AreEqual("#1: The second settings value in Danish", blockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value);

                Assert.AreEqual("#2: The second content value in Danish", blockListValue.ContentData[1].Values.Single(v => v.Culture == "da-DK").Value);
                Assert.AreEqual("#2: The second settings value in Danish", blockListValue.SettingsData[1].Values.Single(v => v.Culture == "da-DK").Value);
            });
        }
    }

    /// <summary>
    /// Tests whether the user can add/remove new variant blocks to an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Handle_BlockStructureManipulation_For_Limited_Users_Without_AllowEditInvariantFromNonDefault(
            bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var firstContentElementKey = Guid.NewGuid();
        var firstSettingsElementKey = Guid.NewGuid();

        var secondContentElementKey = Guid.NewGuid();
        var secondSettingsElementKey = Guid.NewGuid();

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    firstContentElementKey,
                    firstSettingsElementKey,
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first content value in German", Culture = "de-DE" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in German", Culture = "de-DE" },
                        },
                        null,
                        null)),
                (
                    secondContentElementKey,
                    secondSettingsElementKey,
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first content value in German", Culture = "de-DE" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in German", Culture = "de-DE" },
                        },
                        null,
                        null))
            ]);

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockListValue));
        ContentService.Save(content);

        var newContentElementKey = Guid.NewGuid();
        RemoveBlock(blockListValue, firstContentElementKey);
        AddBlock(
            blockListValue,
            new BlockItemData
            {
                Key = newContentElementKey,
                ContentTypeAlias = elementType.Alias,
                ContentTypeKey = elementType.Key,
                Values = new List<BlockPropertyValue>
                        {
                    new() { Alias = "invariantText", Value = "#new: The new invariant settings value" },
                    new() { Alias = "variantText", Value = "#new: The new settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "#new: The new settings value in Danish", Culture = "da-DK" },
                    new() { Alias = "variantText", Value = "#new: The new settings value in German", Culture = "de-DE" },
                },
            },
            null,
            elementType);

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            },
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        if (updateWithLimitedUserAccess)
        {
            Assert.Multiple(() =>
            {
                // new one can't be added
                Assert.AreEqual(0, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == newContentElementKey));
                Assert.AreEqual(0, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#new") == true)));
                Assert.AreEqual(0, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#new") == true)));

                // can't remove first
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == firstContentElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == firstSettingsElementKey));
                Assert.AreEqual(4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));
                Assert.AreEqual(4, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));

                // second wasn't touched
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == secondSettingsElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == secondContentElementKey));
                Assert.AreEqual(4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
                Assert.AreEqual(4, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                // add new one, did not add settings
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == newContentElementKey));
                Assert.AreEqual(4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#new") == true)));
                Assert.AreEqual(0, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#new") == true)));

                // first one removed
                Assert.AreEqual(0, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == firstContentElementKey));
                Assert.AreEqual(0, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == firstSettingsElementKey));
                Assert.AreEqual(0, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));
                Assert.AreEqual(0, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));

                // second wasn't touched
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == secondSettingsElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == secondContentElementKey));
                Assert.AreEqual(4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
                Assert.AreEqual(4, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
            });
        }
    }

    /// <summary>
    /// Tests whether the user can add/remove new variant blocks to an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    [ConfigureBuilder(ActionName = nameof(ConfigureAllowEditInvariantFromNonDefaultTrue))]
    public async Task Can_Handle_BlockStructureManipulation_For_Limited_Users_With_AllowEditInvariantFromNonDefault(
            bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var firstContentElementKey = Guid.NewGuid();
        var firstSettingsElementKey = Guid.NewGuid();

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    firstContentElementKey,
                    firstSettingsElementKey,
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first content value in German", Culture = "de-DE" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in German", Culture = "de-DE" },
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first content value in German", Culture = "de-DE" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in German", Culture = "de-DE" },
                        },
                        null,
                        null))
            ]);

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockListValue));
        ContentService.Save(content);

        var newContentElementKey = Guid.NewGuid();
        RemoveBlock(blockListValue, firstContentElementKey);
        AddBlock(
            blockListValue,
            new BlockItemData
            {
                Key = newContentElementKey,
                ContentTypeAlias = elementType.Alias,
                ContentTypeKey = elementType.Key,
                Values = new List<BlockPropertyValue>
                        {
                    new() { Alias = "invariantText", Value = "#new: The new invariant settings value" },
                    new() { Alias = "variantText", Value = "#new: The new settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "#new: The new settings value in Danish", Culture = "da-DK" },
                    new() { Alias = "variantText", Value = "#new: The new settings value in German", Culture = "de-DE" },
                },
            },
            null,
            elementType);

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            },
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        // In both cases we are allowed to change the invariant structure
        // But the amount of new cultured values we can add differs
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == newContentElementKey));
            Assert.AreEqual(0, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == firstContentElementKey));
            Assert.AreEqual(0, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == firstSettingsElementKey));
            Assert.AreEqual(updateWithLimitedUserAccess ? 2 : 4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#new") == true)));
        });
    }

    /// <summary>
    /// Tests whether the user can update the variant values of existing blocks inside an invariant blocklist
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_ClearBlocks_Limited_User_Access_To_Languages_Without_AllowEditInvariantFromNonDefault(bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null)),
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first content value in German", Culture = "de-DE" }
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in German", Culture = "de-DE" }
                        },
                        null,
                        null))
            ]);

        var serializedBlockListValue = JsonSerializer.Serialize(blockListValue);
        content.Properties["blocks"]!.SetValue(serializedBlockListValue);
        ContentService.Save(content);

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = null },
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" },
            },
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();

        // limited user access means English and German should not have been updated - changes should be rolled back to the initial block values
        if (updateWithLimitedUserAccess)
        {
            Assert.NotNull(savedBlocksValue);
            Assert.AreEqual(serializedBlockListValue, savedBlocksValue);
        }
        else
        {
            Assert.IsNull(savedBlocksValue);
        }
    }

    /// <summary>
    /// Tests whether the user can add/remove a value for a given culture
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Handle_ValueRemoval_For_Limited_Users(
            bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var firstContentElementKey = Guid.NewGuid();
        var firstSettingsElementKey = Guid.NewGuid();

        var secondContentElementKey = Guid.NewGuid();
        var secondSettingsElementKey = Guid.NewGuid();

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    firstContentElementKey,
                    firstSettingsElementKey,
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#1: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first content value in German", Culture = "de-DE" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#1: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#1: The first settings value in German", Culture = "de-DE" },
                        },
                        null,
                        null)),
                (
                    secondContentElementKey,
                    secondSettingsElementKey,
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant content value" },
                            new() { Alias = "variantText", Value = "#2: The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first content value in German", Culture = "de-DE" },
                        },
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "#2: The first invariant settings value" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "#2: The first settings value in German", Culture = "de-DE" },
                        },
                        null,
                        null))
            ]);

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockListValue));
        ContentService.Save(content);

        // remove a value the limited user can remove
        blockListValue.ContentData.First().Values.RemoveAll(value => value.Culture == "da-DK");
        blockListValue.SettingsData.First().Values.RemoveAll(value => value.Culture == "da-DK");
        // remove a value the admin user can remove
        blockListValue.ContentData.First().Values.RemoveAll(value => value.Culture == "en-US");
        blockListValue.SettingsData.First().Values.RemoveAll(value => value.Culture == "en-US");

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            },
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        if (updateWithLimitedUserAccess)
        {
            Assert.Multiple(() =>
            {

                // Should only have removed the danish value
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == firstContentElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == firstSettingsElementKey));
                Assert.AreEqual(3, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));
                Assert.AreEqual(3, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));
                Assert.AreEqual(0, blockListValue.ContentData.First().Values.Count(value => value.Culture == "da-DK"));
                Assert.AreEqual(1, blockListValue.ContentData.First().Values.Count(value => value.Culture == "en-US"));
                Assert.AreEqual(0, blockListValue.SettingsData.First().Values.Count(value => value.Culture == "da-DK"));
                Assert.AreEqual(1, blockListValue.SettingsData.First().Values.Count(value => value.Culture == "en-US"));

                // second wasn't touched
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == secondSettingsElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == secondContentElementKey));
                Assert.AreEqual(4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
                Assert.AreEqual(4, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                // both danish and english should be removed
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == firstContentElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == firstSettingsElementKey));
                Assert.AreEqual(2, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));
                Assert.AreEqual(2, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#1") == true)));
                Assert.AreEqual(0, blockListValue.ContentData.First().Values.Count(value => value.Culture == "da-DK"));
                Assert.AreEqual(0, blockListValue.ContentData.First().Values.Count(value => value.Culture == "en-US"));
                Assert.AreEqual(0, blockListValue.SettingsData.First().Values.Count(value => value.Culture == "da-DK"));
                Assert.AreEqual(0, blockListValue.SettingsData.First().Values.Count(value => value.Culture == "en-US"));

                // second wasn't touched
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.SettingsKey == secondSettingsElementKey));
                Assert.AreEqual(1, blockListValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Count(layoutItem => layoutItem.ContentKey == secondContentElementKey));
                Assert.AreEqual(4, blockListValue.ContentData.Sum(contentData => contentData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
                Assert.AreEqual(4, blockListValue.SettingsData.Sum(settingsData => settingsData.Values.Count(value => value.Value?.ToString()?.StartsWith("#2") == true)));
            });
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    [ConfigureBuilder(ActionName = nameof(ConfigureAllowEditInvariantFromNonDefaultTrue))]
    public async Task Can_Handle_Limited_User_Access_To_Languages_In_Nested_Blocks_Without_Access_With_AllowEditInvariantFromNonDefault(bool updateWithLimitedUserAccess)
    {
        await LanguageService.CreateAsync(
            new Language("de-DE", "German"), Constants.Security.SuperUserKey);
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;
        var nestedElementType = CreateElementType(ContentVariation.Culture);
        var nestedBlockListDataType = await CreateBlockListDataType(nestedElementType);

        var rootElementType = new ContentTypeBuilder()
            .WithAlias("myRootElementType")
            .WithName("My Root Element Type")
            .WithIsElement(true)
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
            .WithAlias("nestedBlocks")
            .WithName("Nested blocks")
            .WithDataTypeId(nestedBlockListDataType.Id)
            .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.BlockList)
            .WithValueStorageType(ValueStorageType.Ntext)
            .WithVariations(ContentVariation.Nothing)
            .Done()
            .Build();
        await ContentTypeService.CreateAsync(rootElementType, Constants.Security.SuperUserKey);
        var rootBlockListDataType = await CreateBlockListDataType(rootElementType);
        var contentType = CreateContentType(ContentVariation.Culture, rootBlockListDataType);

        var nestedElementContentKey = Guid.NewGuid();
        var nestedElementSettingsKey = Guid.NewGuid();
        var content = CreateContent(
            contentType,
            rootElementType,
            new List<BlockPropertyValue>
            {
                new()
                {
                    Alias = "nestedBlocks",
                    Value = BlockListPropertyValue(
                        nestedElementType,
                        nestedElementContentKey,
                        nestedElementSettingsKey,
                        new BlockProperty(
                            new List<BlockPropertyValue>
                            {
                                new() { Alias = "invariantText", Value = "The first nested invariant content value" },
                                new() { Alias = "variantText", Value = "The first nested content value in English", Culture = "en-US" },
                                new() { Alias = "variantText", Value = "The first nested content value in Danish", Culture = "da-DK" },
                                new() { Alias = "variantText", Value = "The first nested content value in German", Culture = "de-DE" },
                            },
                            new List<BlockPropertyValue>
                            {
                                new() { Alias = "invariantText", Value = "The first nested invariant settings value" },
                                new() { Alias = "variantText", Value = "The first nested settings value in English", Culture = "en-US" },
                                new() { Alias = "variantText", Value = "The first nested settings value in Danish", Culture = "da-DK" },
                                new() { Alias = "variantText", Value = "The first nested settings value in German", Culture = "de-DE" },
                            },
                            null,
                            null))
                }
            },
            [],
            false);
        content.SetCultureName("Home (de)", "de-DE");
        ContentService.Save(content);

        var blockListValue = JsonSerializer.Deserialize<BlockListValue>((string)content.Properties["blocks"]!.GetValue()!);
        blockListValue.ContentData[0].Values[0].Value = BlockListPropertyValue(
            nestedElementType,
            nestedElementContentKey,
            nestedElementSettingsKey,
            new BlockProperty(
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "The second nested invariant content value" },
                    new() { Alias = "variantText", Value = "The second nested content value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "The second nested content value in Danish", Culture = "da-DK" },
                    new() { Alias = "variantText", Value = "The second nested content value in German", Culture = "de-DE" },
                },
                new List<BlockPropertyValue>
                {
                    new() { Alias = "invariantText", Value = "The second nested invariant settings value" },
                    new() { Alias = "variantText", Value = "The second nested settings value in English", Culture = "en-US" },
                    new() { Alias = "variantText", Value = "The second nested settings value in Danish", Culture = "da-DK" },
                    new() { Alias = "variantText", Value = "The second nested settings value in German", Culture = "de-DE" },
                },
                null,
                null));

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" },
                new VariantModel { Name = content.GetCultureName("de-DE")!, Culture = "de-DE" }
            }
        };

        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        var nestedBlocksPropertyValue = blockListValue.ContentData
            .FirstOrDefault()?.Values
            .FirstOrDefault(v => v.Alias == "nestedBlocks")?.Value?.ToString();
        Assert.IsNotNull(nestedBlocksPropertyValue);
        var nestedBlockListValue = JsonSerializer.Deserialize<BlockListValue>(nestedBlocksPropertyValue);


        // the Danish and invariant values should be updated regardless of the executing user
        Assert.Multiple(() =>
        {
            Assert.AreEqual("The second nested invariant content value", nestedBlockListValue.ContentData[0].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("The second nested content value in Danish", nestedBlockListValue.ContentData[0].Values.Single(v => v.Culture == "da-DK").Value);

            Assert.AreEqual("The second nested invariant settings value", nestedBlockListValue.SettingsData[0].Values.Single(v => v.Culture == null).Value);
            Assert.AreEqual("The second nested settings value in Danish", nestedBlockListValue.SettingsData[0].Values.Single(v => v.Culture == "da-DK").Value);
        });

        // limited user access means English and German should not have been updated - changes should be rolled back to the initial block values
        if (updateWithLimitedUserAccess)
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual("The first nested content value in English", nestedBlockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("The first nested content value in German", nestedBlockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("The first nested settings value in English", nestedBlockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("The first nested settings value in German", nestedBlockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.AreEqual("The second nested content value in English", nestedBlockListValue.ContentData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("The second nested content value in German", nestedBlockListValue.ContentData[0].Values.Single(v => v.Culture == "de-DE").Value);

                Assert.AreEqual("The second nested settings value in English", nestedBlockListValue.SettingsData[0].Values.Single(v => v.Culture == "en-US").Value);
                Assert.AreEqual("The second nested settings value in German", nestedBlockListValue.SettingsData[0].Values.Single(v => v.Culture == "de-DE").Value);
            });
        }
    }

    [Test]
    public async Task Can_Align_Culture_Variance_For_Variant_Element_Types()
    {
        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Nothing, blockListDataType);

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "Another invariant content value" }
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "Another invariant settings value" }
            },
            false);

        contentType.Variations = ContentVariation.Culture;
        await ContentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey);

        // re-fetch content
        content = ContentService.GetById(content.Key);

        var valueEditor = (BlockListPropertyEditorBase.BlockListEditorPropertyValueEditor)blockListDataType.Editor!.GetValueEditor();

        var blockListValue = valueEditor.ToEditor(content!.Properties["blocks"]!) as BlockListValue;
        Assert.IsNotNull(blockListValue);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.ContentData.Count);
            Assert.AreEqual(2, blockListValue.ContentData.First().Values.Count);
            var invariantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "invariantText");
            var variantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(invariantValue.Culture);
            Assert.AreEqual("en-US", variantValue.Culture);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.SettingsData.Count);
            Assert.AreEqual(2, blockListValue.SettingsData.First().Values.Count);
            var invariantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "invariantText");
            var variantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(invariantValue.Culture);
            Assert.AreEqual("en-US", variantValue.Culture);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.Expose.Count);
            Assert.AreEqual("en-US", blockListValue.Expose.First().Culture);
        });
    }

    [TestCase(ContentVariation.Culture)]
    [TestCase(ContentVariation.Nothing)]
    public async Task Can_Turn_Invariant_Element_Variant(ContentVariation contentTypeVariation)
    {
        var elementType = CreateElementType(ContentVariation.Nothing);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(contentTypeVariation, blockListDataType);

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "Another invariant content value" }
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "Another invariant settings value" }
            },
            false);

        elementType.Variations = ContentVariation.Culture;
        elementType.PropertyTypes.First(p => p.Alias == "variantText").Variations = ContentVariation.Culture;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        // re-fetch content
        content = ContentService.GetById(content.Key);

        var valueEditor = (BlockListPropertyEditorBase.BlockListEditorPropertyValueEditor)blockListDataType.Editor!.GetValueEditor();

        var blockListValue = valueEditor.ToEditor(content!.Properties["blocks"]!) as BlockListValue;
        Assert.IsNotNull(blockListValue);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.ContentData.Count);
            Assert.AreEqual(2, blockListValue.ContentData.First().Values.Count);
            var invariantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "invariantText");
            var variantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(invariantValue.Culture);
            Assert.AreEqual("en-US", variantValue.Culture);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.SettingsData.Count);
            Assert.AreEqual(2, blockListValue.SettingsData.First().Values.Count);
            var invariantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "invariantText");
            var variantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(invariantValue.Culture);
            Assert.AreEqual("en-US", variantValue.Culture);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.Expose.Count);
            Assert.AreEqual("en-US", blockListValue.Expose.First().Culture);
        });
    }

    [TestCase(ContentVariation.Nothing)]
    [TestCase(ContentVariation.Culture)]
    public async Task Can_Turn_Variant_Element_Invariant(ContentVariation contentTypeVariation)
    {
        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(contentTypeVariation, blockListDataType);

        var content = CreateContent(
            contentType,
            elementType,
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant content value" },
                new() { Alias = "variantText", Value = "Variant content in English", Culture = "en-US" },
                new() { Alias = "variantText", Value = "Variant content in Danish", Culture = "da-DK" }
            },
            new List<BlockPropertyValue>
            {
                new() { Alias = "invariantText", Value = "The invariant settings value" },
                new() { Alias = "variantText", Value = "Variant settings in English", Culture = "en-US" },
                new() { Alias = "variantText", Value = "Variant settings in Danish", Culture = "da-DK" }
            },
            false);

        elementType.Variations = ContentVariation.Nothing;
        elementType.PropertyTypes.First(p => p.Alias == "variantText").Variations = ContentVariation.Nothing;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        // re-fetch content
        content = ContentService.GetById(content.Key);

        var valueEditor = (BlockListPropertyEditorBase.BlockListEditorPropertyValueEditor)blockListDataType.Editor!.GetValueEditor();

        var blockListValue = valueEditor.ToEditor(content!.Properties["blocks"]!) as BlockListValue;
        Assert.IsNotNull(blockListValue);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.ContentData.Count);
            Assert.AreEqual(2, blockListValue.ContentData.First().Values.Count);
            var invariantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "invariantText");
            var variantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(invariantValue.Culture);
            Assert.IsNull(variantValue.Culture);
            Assert.AreEqual("Variant content in English", variantValue.Value);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.SettingsData.Count);
            Assert.AreEqual(2, blockListValue.SettingsData.First().Values.Count);
            var invariantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "invariantText");
            var variantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(invariantValue.Culture);
            Assert.IsNull(variantValue.Culture);
            Assert.AreEqual("Variant settings in English", variantValue.Value);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.Expose.Count);
            Assert.IsNull(blockListValue.Expose.First().Culture);
        });
    }

    [TestCase("en-US", "Variant content in English", "Variant settings in English", false)]
    [TestCase("en-US", "Variant content in English", "Variant settings in English", true)]
    [TestCase("da-DK", "Variant content in Danish", "Variant settings in Danish", false)]
    [TestCase("da-DK", "Variant content in Danish", "Variant settings in Danish", true)]
    public async Task Can_Turn_Variant_Element_Invariant_For_Variant_Block_Property(string culture, string expectedContentValue, string expectedSettingsValue, bool addCarriedPropertyValues)
    {
        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.Culture, blockListDataType, ContentVariation.Culture);

        // Each culture of this block property is stored as its own document, and a document can carry entries
        // for cultures other than its own. The value retained must be the one for the culture being mapped,
        // not the default language's.
        var content = CreateContent(
            contentType,
            elementType,
            new[]
            {
                new BlockProperty(
                    new List<BlockPropertyValue>(
                        new[]
                        {
                            new BlockPropertyValue { Alias = "invariantText", Value = "The invariant content value" },
                            new BlockPropertyValue { Alias = "variantText", Value = "Variant content in English", Culture = "en-US" },
                            addCarriedPropertyValues
                                ? new BlockPropertyValue { Alias = "variantText", Value = "Carried content in Danish", Culture = "da-DK" }
                                : null,
                        }.WhereNotNull()),
                    new List<BlockPropertyValue>(
                        new[]
                        {
                            new BlockPropertyValue { Alias = "invariantText", Value = "The invariant settings value" },
                            new BlockPropertyValue { Alias = "variantText", Value = "Variant settings in English", Culture = "en-US" },
                            addCarriedPropertyValues
                                ? new BlockPropertyValue { Alias = "variantText", Value = "Carried settings in Danish", Culture = "da-DK" }
                                : null,
                        }.WhereNotNull()),
                    "en-US",
                    null),
                new BlockProperty(
                    new List<BlockPropertyValue>(
                        new[]
                        {
                            new BlockPropertyValue { Alias = "invariantText", Value = "The invariant content value" },
                            new BlockPropertyValue { Alias = "variantText", Value = "Variant content in Danish", Culture = "da-DK" },
                            addCarriedPropertyValues
                                ? new BlockPropertyValue { Alias = "variantText", Value = "Carried content in English", Culture = "en-US" }
                                : null,
                        }.WhereNotNull()),
                    new List<BlockPropertyValue>(
                        new[]
                        {
                            new BlockPropertyValue { Alias = "invariantText", Value = "The invariant settings value" },
                            new BlockPropertyValue { Alias = "variantText", Value = "Variant settings in Danish", Culture = "da-DK" },
                            addCarriedPropertyValues
                                ? new BlockPropertyValue { Alias = "variantText", Value = "Carried settings in English", Culture = "en-US" }
                                : null,
                        }.WhereNotNull()),
                    "da-DK",
                    null),
            },
            false);

        elementType.Variations = ContentVariation.Nothing;
        elementType.PropertyTypes.First(p => p.Alias == "variantText").Variations = ContentVariation.Nothing;
        await ContentTypeService.UpdateAsync(elementType, Constants.Security.SuperUserKey);

        // re-fetch content
        content = ContentService.GetById(content.Key);

        var valueEditor = (BlockListPropertyEditorBase.BlockListEditorPropertyValueEditor)blockListDataType.Editor!.GetValueEditor();

        var blockListValue = valueEditor.ToEditor(content!.Properties["blocks"]!, culture) as BlockListValue;
        Assert.IsNotNull(blockListValue);
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.ContentData.Count);
            Assert.AreEqual(2, blockListValue.ContentData.First().Values.Count);
            var variantValue = blockListValue.ContentData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(variantValue.Culture);
            Assert.AreEqual(expectedContentValue, variantValue.Value);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.SettingsData.Count);
            Assert.AreEqual(2, blockListValue.SettingsData.First().Values.Count);
            var variantValue = blockListValue.SettingsData.First().Values.First(value => value.Alias == "variantText");
            Assert.IsNull(variantValue.Culture);
            Assert.AreEqual(expectedSettingsValue, variantValue.Value);
        });
        Assert.Multiple(() =>
        {
            Assert.AreEqual(1, blockListValue.Expose.Count);
            Assert.IsNull(blockListValue.Expose.First().Culture);
        });
    }

    /// <summary>
    /// Tests whether culture variant values without a culture inside an invariant nested block property align to the
    /// culture of the enclosing property value, falling back to the default language only when there is no
    /// enclosing culture specific property value. Mirrors the legacy block editor data conversion, which maps the
    /// stored value to the editor and back again.
    /// </summary>
    /// <param name="variantBlocksProperty">Whether the block property of the document varies by culture.</param>
    /// <param name="propertyCulture">The culture the block property value is stored and converted for.</param>
    /// <param name="expectedCulture">The culture expected for the culture variant values at all nesting levels.</param>
    [TestCase(true, "da-DK", "da-DK")]
    [TestCase(false, null, "en-US")]
    public async Task Nested_Values_Without_Culture_Align_To_Culture_Of_Enclosing_Property_Value(bool variantBlocksProperty, string? propertyCulture, string expectedCulture)
    {
        var nestedElementType = CreateElementType(ContentVariation.Culture, "myNestedElementType");
        var nestedBlockListDataType = await CreateBlockListDataType(nestedElementType);

        var rootElementType = new ContentTypeBuilder()
            .WithAlias("myRootElementType")
            .WithName("My Root Element Type")
            .WithIsElement(true)
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
                .WithAlias("variantText")
                .WithName("Variant text")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.Culture)
                .Done()
            .AddPropertyType()
                .WithAlias("nestedBlocks")
                .WithName("Nested blocks")
                .WithDataTypeId(nestedBlockListDataType.Id)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.BlockList)
                .WithValueStorageType(ValueStorageType.Ntext)
                .WithVariations(ContentVariation.Nothing)
                .Done()
            .Build();
        await ContentTypeService.CreateAsync(rootElementType, Constants.Security.SuperUserKey);
        var rootBlockListDataType = await CreateBlockListDataType(rootElementType);
        var contentType = CreateContentType(
            ContentVariation.Culture,
            rootBlockListDataType,
            variantBlocksProperty ? ContentVariation.Culture : ContentVariation.Nothing);

        // Legacy block editor data carries no culture information for the block property values.
        var legacyJson = $$"""
                           {
                               "layout": {
                                   "{{Constants.PropertyEditors.Aliases.BlockList}}": [
                                       { "contentUdi": "umb://element/2b4d1b0c6b7e4a4c9d0d6e2f2a5b1c01" }
                                   ]
                               },
                               "contentData": [
                                   {
                                       "contentTypeKey": "{{rootElementType.Key}}",
                                       "udi": "umb://element/2b4d1b0c6b7e4a4c9d0d6e2f2a5b1c01",
                                       "variantText": "Root text",
                                       "nestedBlocks": {
                                           "layout": {
                                               "{{Constants.PropertyEditors.Aliases.BlockList}}": [
                                                   { "contentUdi": "umb://element/7c1e5f3a9d2b4e6f8a0b1c2d3e4f5a02" }
                                               ]
                                           },
                                           "contentData": [
                                               {
                                                   "contentTypeKey": "{{nestedElementType.Key}}",
                                                   "udi": "umb://element/7c1e5f3a9d2b4e6f8a0b1c2d3e4f5a02",
                                                   "invariantText": "Nested invariant text",
                                                   "variantText": "Nested text"
                                               }
                                           ],
                                           "settingsData": []
                                       }
                                   }
                               ],
                               "settingsData": []
                           }
                           """;

        var content = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Home (en)")
            .WithCultureName("da-DK", "Home (da)")
            .Build();
        content.Properties["blocks"]!.SetValue(legacyJson, propertyCulture);
        ContentService.Save(content);
        var savedContent = ContentService.GetById(content.Key)!;

        var valueEditor = rootBlockListDataType.Editor!.GetValueEditor();

        var toEditorValue = valueEditor.ToEditor(savedContent.Properties["blocks"]!, propertyCulture) as BlockListValue;
        Assert.IsNotNull(toEditorValue);
        AssertCultures(toEditorValue, "ToEditor");

        var fromEditorValue = valueEditor.FromEditor(new ContentPropertyData(JsonSerializer.Serialize(toEditorValue), null), null) as string;
        Assert.IsNotNull(fromEditorValue);
        AssertCultures(JsonSerializer.Deserialize<BlockListValue>(fromEditorValue)!, "FromEditor");

        void AssertCultures(BlockListValue blockListValue, string stage)
        {
            BlockItemData rootData = blockListValue.ContentData.Single();
            BlockPropertyValue rootVariantValue = rootData.Values.Single(value => value.Alias == "variantText");
            BlockPropertyValue nestedBlocksValue = rootData.Values.Single(value => value.Alias == "nestedBlocks");
            Assert.IsNull(nestedBlocksValue.Culture, stage);

            var nestedBlockListValue = nestedBlocksValue.Value as BlockListValue
                ?? JsonSerializer.Deserialize<BlockListValue>(nestedBlocksValue.Value as string ?? JsonSerializer.Serialize(nestedBlocksValue.Value))!;
            BlockItemData nestedData = nestedBlockListValue.ContentData.Single();
            BlockPropertyValue nestedVariantValue = nestedData.Values.Single(value => value.Alias == "variantText");
            BlockPropertyValue nestedInvariantValue = nestedData.Values.Single(value => value.Alias == "invariantText");

            Assert.Multiple(() =>
            {
                Assert.AreEqual(expectedCulture, rootVariantValue.Culture, $"{stage}: root variant value culture");
                Assert.AreEqual("Root text", rootVariantValue.Value?.ToString(), $"{stage}: root variant value");
                Assert.AreEqual(expectedCulture, blockListValue.Expose.Single().Culture, $"{stage}: root expose culture");

                Assert.AreEqual(expectedCulture, nestedVariantValue.Culture, $"{stage}: nested variant value culture");
                Assert.AreEqual("Nested text", nestedVariantValue.Value?.ToString(), $"{stage}: nested variant value");
                Assert.IsNull(nestedInvariantValue.Culture, $"{stage}: nested invariant value culture");
                Assert.AreEqual(expectedCulture, nestedBlockListValue.Expose.Single().Culture, $"{stage}: nested expose culture");
            });
        }
    }

    /// <summary>
    /// Tests whether culture variant block values without a culture inside an invariant nested rich text property
    /// align to the culture of the enclosing property value.
    /// </summary>
    /// <param name="variantBlocksProperty">Whether the block property of the document varies by culture.</param>
    /// <param name="propertyCulture">The culture the block property value is stored and converted for.</param>
    /// <param name="expectedCulture">The culture expected for the culture variant values at all nesting levels.</param>
    [TestCase(true, "da-DK", "da-DK")]
    [TestCase(false, null, "en-US")]
    public async Task Nested_Rich_Text_Block_Values_Without_Culture_Align_To_Culture_Of_Enclosing_Property_Value(bool variantBlocksProperty, string? propertyCulture, string expectedCulture)
    {
        var leafElementType = CreateElementType(ContentVariation.Culture, "myLeafElementType");
        var richTextDataType = await CreateBlockEditorDataType(
            Constants.PropertyEditors.Aliases.RichText,
            new RichTextConfiguration.RichTextBlockConfiguration[]
            {
                new() { ContentElementTypeKey = leafElementType.Key },
            });
        var rootElementType = await CreateElementTypeWithInvariantNestedProperty("myRootElementType", richTextDataType, Constants.PropertyEditors.Aliases.RichText);
        var rootBlockListDataType = await CreateBlockListDataType(rootElementType);

        var leafKey = Guid.NewGuid();
        var richTextValue = new RichTextEditorValue
        {
            Markup = $"""<umb-rte-block data-content-key="{leafKey:D}"><!--Umbraco-Block--></umb-rte-block>""",
            Blocks = new RichTextBlockValue([new RichTextBlockLayoutItem(leafKey)])
            {
                ContentData = [CreateBlockItemWithoutCultures(leafElementType, leafKey, "Leaf text")],
                Expose = [new BlockItemVariation(leafKey, null, null)],
            },
        };
        var rootValue = CreateBlockListValueWithoutCultures(CreateBlockItemWithoutCultures(rootElementType, Guid.NewGuid(), "Root text", richTextValue));

        foreach (var (stage, blockListValue) in await MapToEditorAndBack(rootBlockListDataType, rootValue, variantBlocksProperty, propertyCulture))
        {
            BlockItemData rootData = blockListValue.ContentData.Single();
            RichTextBlockValue nestedBlocks = ReadNestedValue<RichTextEditorValue>(rootData).Blocks!;
            Assert.Multiple(() =>
            {
                AssertBlockCultures(blockListValue, "Root text", expectedCulture, $"{stage}: root");
                AssertBlockCultures(nestedBlocks, "Leaf text", expectedCulture, $"{stage}: nested rich text");
            });
        }
    }

    /// <summary>
    /// Tests whether the culture of the enclosing property value carries through more than one level of invariant
    /// nested block properties.
    /// </summary>
    /// <param name="variantBlocksProperty">Whether the block property of the document varies by culture.</param>
    /// <param name="propertyCulture">The culture the block property value is stored and converted for.</param>
    /// <param name="expectedCulture">The culture expected for the culture variant values at all nesting levels.</param>
    [TestCase(true, "da-DK", "da-DK")]
    [TestCase(false, null, "en-US")]
    public async Task Deeply_Nested_Values_Without_Culture_Align_To_Culture_Of_Enclosing_Property_Value(bool variantBlocksProperty, string? propertyCulture, string expectedCulture)
    {
        var leafElementType = CreateElementType(ContentVariation.Culture, "myLeafElementType");
        var leafBlockListDataType = await CreateBlockListDataType(leafElementType);
        var middleElementType = await CreateElementTypeWithInvariantNestedProperty("myMiddleElementType", leafBlockListDataType, Constants.PropertyEditors.Aliases.BlockList);
        var middleBlockListDataType = await CreateBlockListDataType(middleElementType);
        var rootElementType = await CreateElementTypeWithInvariantNestedProperty("myRootElementType", middleBlockListDataType, Constants.PropertyEditors.Aliases.BlockList);
        var rootBlockListDataType = await CreateBlockListDataType(rootElementType);

        var leafValue = CreateBlockListValueWithoutCultures(CreateBlockItemWithoutCultures(leafElementType, Guid.NewGuid(), "Leaf text"));
        var middleValue = CreateBlockListValueWithoutCultures(CreateBlockItemWithoutCultures(middleElementType, Guid.NewGuid(), "Middle text", leafValue));
        var rootValue = CreateBlockListValueWithoutCultures(CreateBlockItemWithoutCultures(rootElementType, Guid.NewGuid(), "Root text", middleValue));

        foreach (var (stage, blockListValue) in await MapToEditorAndBack(rootBlockListDataType, rootValue, variantBlocksProperty, propertyCulture))
        {
            BlockListValue middleBlocks = ReadNestedValue<BlockListValue>(blockListValue.ContentData.Single());
            BlockListValue leafBlocks = ReadNestedValue<BlockListValue>(middleBlocks.ContentData.Single());
            Assert.Multiple(() =>
            {
                AssertBlockCultures(blockListValue, "Root text", expectedCulture, $"{stage}: root");
                AssertBlockCultures(middleBlocks, "Middle text", expectedCulture, $"{stage}: middle");
                AssertBlockCultures(leafBlocks, "Leaf text", expectedCulture, $"{stage}: leaf");
            });
        }
    }

    private async Task<IContentType> CreateElementTypeWithInvariantNestedProperty(string alias, IDataType nestedDataType, string nestedPropertyEditorAlias)
    {
        var elementType = new ContentTypeBuilder()
            .WithAlias(alias)
            .WithName(alias)
            .WithIsElement(true)
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
                .WithAlias("variantText")
                .WithName("Variant text")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.Culture)
                .Done()
            .AddPropertyType()
                .WithAlias("nestedBlocks")
                .WithName("Nested blocks")
                .WithDataTypeId(nestedDataType.Id)
                .WithPropertyEditorAlias(nestedPropertyEditorAlias)
                .WithValueStorageType(ValueStorageType.Ntext)
                .WithVariations(ContentVariation.Nothing)
                .Done()
            .Build();
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);
        return elementType;
    }

    private static BlockItemData CreateBlockItemWithoutCultures(IContentType elementType, Guid key, string variantText, object? nestedBlocks = null)
    {
        var blockItemData = new BlockItemData(key, elementType.Key, elementType.Alias)
        {
            Values = [new BlockPropertyValue { Alias = "variantText", Value = variantText }],
        };
        if (nestedBlocks is not null)
        {
            blockItemData.Values.Add(new BlockPropertyValue { Alias = "nestedBlocks", Value = nestedBlocks });
        }

        return blockItemData;
    }

    private static BlockListValue CreateBlockListValueWithoutCultures(BlockItemData contentData)
        => new([new BlockListLayoutItem(contentData.Key)])
        {
            ContentData = [contentData],
            Expose = [new BlockItemVariation(contentData.Key, null, null)],
        };

    private async Task<IEnumerable<(string Stage, BlockListValue Value)>> MapToEditorAndBack(IDataType blockListDataType, BlockListValue value, bool variantBlocksProperty, string? propertyCulture)
    {
        var contentType = CreateContentType(
            ContentVariation.Culture,
            blockListDataType,
            variantBlocksProperty ? ContentVariation.Culture : ContentVariation.Nothing);
        var content = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Home (en)")
            .WithCultureName("da-DK", "Home (da)")
            .Build();
        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(value), propertyCulture);
        ContentService.Save(content);
        var savedContent = ContentService.GetById(content.Key)!;

        var valueEditor = blockListDataType.Editor!.GetValueEditor();
        var toEditorValue = valueEditor.ToEditor(savedContent.Properties["blocks"]!, propertyCulture) as BlockListValue;
        Assert.IsNotNull(toEditorValue);

        var fromEditorValue = valueEditor.FromEditor(new ContentPropertyData(JsonSerializer.Serialize(toEditorValue), null), null) as string;
        Assert.IsNotNull(fromEditorValue);

        return [("ToEditor", toEditorValue), ("FromEditor", JsonSerializer.Deserialize<BlockListValue>(fromEditorValue)!)];
    }

    private T ReadNestedValue<T>(BlockItemData blockItemData)
        where T : class
    {
        BlockPropertyValue nestedBlocksValue = blockItemData.Values.Single(value => value.Alias == "nestedBlocks");
        Assert.IsNull(nestedBlocksValue.Culture);
        return nestedBlocksValue.Value as T
            ?? JsonSerializer.Deserialize<T>(nestedBlocksValue.Value as string ?? JsonSerializer.Serialize(nestedBlocksValue.Value))!;
    }

    private static void AssertBlockCultures(BlockValue blockValue, string expectedVariantText, string expectedCulture, string level)
    {
        BlockPropertyValue variantValue = blockValue.ContentData.Single().Values.Single(value => value.Alias == "variantText");
        Assert.AreEqual(expectedCulture, variantValue.Culture, $"{level} variant value culture");
        Assert.AreEqual(expectedVariantText, variantValue.Value?.ToString(), $"{level} variant value");
        Assert.AreEqual(expectedCulture, blockValue.Expose.Single().Culture, $"{level} expose culture");
    }

    /// <summary>
    /// Tests whether the segment values of a culture the user cannot edit are each restored from their own
    /// segment, rather than from another segment of the same culture.
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    [ConfigureBuilder(ActionName = nameof(ConfigureAllowEditInvariantFromNonDefaultTrue))]
    public async Task Can_Handle_Limited_User_Access_To_Languages_With_Segment_Variant_Elements(bool updateWithLimitedUserAccess)
    {
        // Arrange: prepare an invariant block property whose element type varies by culture AND segment,
        // holding a value per culture and segment, and an editor restricted to Danish.
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.CultureAndSegment);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.CultureAndSegment, blockListDataType);
        var content = CreateContent(contentType, elementType, [], false);

        var blockListValue = BlockListPropertyValue(
            elementType,
            [
                (
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = "The first invariant content value" },
                            new() { Alias = "variantText", Value = "The first content value in English", Culture = "en-US" },
                            new() { Alias = "variantText", Value = "The first content value in English (Segment 1)", Culture = "en-US", Segment = "s1" },
                            new() { Alias = "variantText", Value = "The first content value in Danish", Culture = "da-DK" },
                            new() { Alias = "variantText", Value = "The first content value in Danish (Segment 1)", Culture = "da-DK", Segment = "s1" }
                        },
                        [],
                        null,
                        null))
            ]);

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockListValue));
        ContentService.Save(content);

        foreach (BlockPropertyValue value in blockListValue.ContentData[0].Values)
        {
            value.Value = ((string)value.Value!).Replace("The first", "The second");
        }

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(blockListValue) }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" }
            }
        };

        // Act: update the content, attempting to change every culture and segment of the block.
        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        // Assert: the Danish values are updated, and for a limited user the English values are rolled back
        // per segment - the segmented value must not be restored from the segment-less one.
        content = ContentService.GetById(content.Key);
        var savedBlocksValue = content?.Properties["blocks"]?.GetValue()?.ToString();
        Assert.NotNull(savedBlocksValue);
        blockListValue = JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue);

        Assert.Multiple(() =>
        {
            Assert.AreEqual("The second invariant content value", BlockValue(null, null));
            Assert.AreEqual("The second content value in Danish", BlockValue("da-DK", null));
            Assert.AreEqual("The second content value in Danish (Segment 1)", BlockValue("da-DK", "s1"));

            Assert.AreEqual(
                updateWithLimitedUserAccess ? "The first content value in English" : "The second content value in English",
                BlockValue("en-US", null));
            Assert.AreEqual(
                updateWithLimitedUserAccess ? "The first content value in English (Segment 1)" : "The second content value in English (Segment 1)",
                BlockValue("en-US", "s1"));
        });

        string? BlockValue(string? culture, string? segment)
            => blockListValue.ContentData[0].Values
                .Single(value => value.Culture == culture && value.Segment == segment).Value as string;
    }

    /// <summary>
    /// Tests whether a block property that varies by segment has every one of its segments merged for a user
    /// with limited language access, rather than only its segment-less value.
    /// </summary>
    /// <param name="updateWithLimitedUserAccess">true => danish only which is not the default. false => admin which is all languages</param>
    [TestCase(true)]
    [TestCase(false)]
    [ConfigureBuilder(ActionName = nameof(ConfigureAllowEditInvariantFromNonDefaultTrue))]
    public async Task Can_Handle_Limited_User_Access_To_Languages_With_Segment_Variant_Block_Property(bool updateWithLimitedUserAccess)
    {
        // Arrange: prepare a culture invariant, segment variant block property holding a separate block
        // value per segment, each with a value per culture, and an editor restricted to Danish.
        var userKey = updateWithLimitedUserAccess
            ? (await CreateLimitedUser()).Key
            : Constants.Security.SuperUserKey;

        var elementType = CreateElementType(ContentVariation.Culture);
        var blockListDataType = await CreateBlockListDataType(elementType);
        var contentType = CreateContentType(ContentVariation.CultureAndSegment, blockListDataType, ContentVariation.Segment);
        var content = CreateContent(contentType, elementType, [], false);

        var contentElementKey = Guid.NewGuid();
        var settingsElementKey = Guid.NewGuid();

        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(BlockValueForSegment("default")), null, null);
        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(BlockValueForSegment("s1")), null, "s1");
        ContentService.Save(content);

        var updateModel = new ContentUpdateModel
        {
            Properties = new[]
            {
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(UpdatedBlockValueForSegment("default")) },
                new PropertyValueModel { Alias = "blocks", Value = JsonSerializer.Serialize(UpdatedBlockValueForSegment("s1")), Segment = "s1" }
            },
            Variants = new[]
            {
                new VariantModel { Name = content.GetCultureName("en-US")!, Culture = "en-US" },
                new VariantModel { Name = content.GetCultureName("da-DK")!, Culture = "da-DK" }
            }
        };

        // Act: update the content, attempting to change every culture in every segment.
        var result = await ContentEditingService.UpdateAsync(content.Key, updateModel, userKey);
        Assert.IsTrue(result.Success);

        // Assert: the Danish values are updated in both segments, and for a limited user the English values
        // are rolled back in both segments - not only in the segment-less one.
        content = ContentService.GetById(content.Key);

        Assert.Multiple(() =>
        {
            foreach (var segment in new[] { null, "s1" })
            {
                var label = segment ?? "default";
                Assert.AreEqual($"The second content value in Danish ({label})", BlockValue(segment, "da-DK"));
                Assert.AreEqual(
                    updateWithLimitedUserAccess
                        ? $"The first content value in English ({label})"
                        : $"The second content value in English ({label})",
                    BlockValue(segment, "en-US"));
            }
        });

        BlockListValue BlockValueForSegment(string label) => BlockListPropertyValue(
            elementType,
            [
                (
                    contentElementKey,
                    settingsElementKey,
                    new BlockProperty(
                        new List<BlockPropertyValue>
                        {
                            new() { Alias = "invariantText", Value = $"The first invariant content value ({label})" },
                            new() { Alias = "variantText", Value = $"The first content value in English ({label})", Culture = "en-US" },
                            new() { Alias = "variantText", Value = $"The first content value in Danish ({label})", Culture = "da-DK" }
                        },
                        [],
                        null,
                        null))
            ]);

        BlockListValue UpdatedBlockValueForSegment(string label)
        {
            BlockListValue blockListValue = BlockValueForSegment(label);
            foreach (BlockPropertyValue value in blockListValue.ContentData[0].Values)
            {
                value.Value = ((string)value.Value!).Replace("The first", "The second");
            }

            return blockListValue;
        }

        string? BlockValue(string? segment, string culture)
        {
            var savedBlocksValue = content?.Properties["blocks"]?.GetValue(null, segment)?.ToString();
            Assert.NotNull(savedBlocksValue);
            return JsonSerializer.Deserialize<BlockListValue>(savedBlocksValue)!.ContentData[0].Values
                .Single(value => value.Alias == "variantText" && value.Culture == culture).Value as string;
        }
    }

    private async Task<IUser> CreateLimitedUser()
    {
        var userGroupService = GetRequiredService<IUserGroupService>();
        var userService = GetRequiredService<IUserService>();

        var danish = await LanguageService.GetAsync("da-DK");
        Assert.IsNotNull(danish);

        var user = UserBuilder.CreateUser();
        userService.Save(user);

        var group = UserGroupBuilder.CreateUserGroup();
        group.ClearAllowedLanguages();
        group.AddAllowedLanguage(danish.Id);

        var userGroupResult = await userGroupService.CreateAsync(group, Constants.Security.SuperUserKey, [user.Key]);
        Assert.IsTrue(userGroupResult.Success);

        return user;
    }

    private void AddBlock(BlockListValue listValue, BlockItemData contentData, BlockItemData? settingsData, IContentType elementType)
    {
        listValue.ContentData.Add(contentData);
        if (settingsData != null)
        {
            listValue.SettingsData.Add(settingsData);
        }

        var cultures = elementType.VariesByCulture()
            ? contentData.Values.Select(value => value.Culture)
                .WhereNotNull()
                .Distinct()
                .ToArray()
            : [null];
        if (cultures.Any() is false)
        {
            cultures = [null];
        }

        var segments = elementType.VariesBySegment()
            ? contentData.Values.Select(value => value.Segment)
                .Distinct()
                .ToArray()
            : [null];

        foreach (var exposeItem in cultures.SelectMany(culture => segments.Select(segment =>
                     new BlockItemVariation(contentData.Key, culture, segment))))
        {
            listValue.Expose.Add(exposeItem);
        }


        listValue.Layout[Constants.PropertyEditors.Aliases.BlockList] = listValue
            .Layout[Constants.PropertyEditors.Aliases.BlockList]
            .Append(new BlockListLayoutItem { ContentKey = contentData.Key, SettingsKey = settingsData?.Key });
    }

    private void RemoveBlock(BlockListValue listValue, Guid blockKey)
    {
        // remove the item from the layout
        var layoutItem = listValue.Layout[Constants.PropertyEditors.Aliases.BlockList].First(x => x.ContentKey == blockKey);
        listValue.Layout[Constants.PropertyEditors.Aliases.BlockList] = listValue.Layout[Constants.PropertyEditors.Aliases.BlockList].Where(layout => layout.ContentKey != blockKey);
        listValue.ContentData.RemoveAll(contentData => contentData.Key == blockKey);
        if (layoutItem.SettingsKey != null)
        {
            listValue.SettingsData.RemoveAll(settingsData => settingsData.Key == layoutItem.SettingsKey);
        }

        listValue.Expose.RemoveAll(exposeItem => exposeItem.ContentKey == blockKey);
    }
}
