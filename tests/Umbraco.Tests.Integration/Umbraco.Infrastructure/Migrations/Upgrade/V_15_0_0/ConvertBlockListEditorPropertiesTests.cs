// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using Moq;
using NPoco;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_15_0_0;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V_15_0_0;

/// <summary>
/// Tests for the conversion of legacy Block List data performed by <see cref="ConvertBlockListEditorProperties" />.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class ConvertBlockListEditorPropertiesTests : UmbracoIntegrationTest
{
    private const string BlocksPropertyAlias = "blocks";
    private const string NestedBlocksPropertyAlias = "nestedBlocks";
    private const string TextPropertyAlias = "text";

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IJsonSerializer JsonSerializer => GetRequiredService<IJsonSerializer>();

    private IConfigurationEditorJsonSerializer ConfigurationEditorJsonSerializer
        => GetRequiredService<IConfigurationEditorJsonSerializer>();

    private PropertyEditorCollection PropertyEditors => GetRequiredService<PropertyEditorCollection>();

    [SetUp]
    public async Task SetUp() => await LanguageService.CreateAsync(
        new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

    [Test]
    public async Task Converts_Values_Within_Invariant_Nested_Block_List_To_Culture_Of_Enclosing_Property_Value()
    {
        IContentType nestedElementType = await CreateElementTypeAsync("nestedElement", null);
        IDataType nestedBlockListDataType = await CreateBlockListDataTypeAsync("Nested Blocks", nestedElementType.Key);
        IContentType rootElementType = await CreateElementTypeAsync("rootElement", nestedBlockListDataType);
        IDataType rootBlockListDataType = await CreateBlockListDataTypeAsync("Root Blocks", rootElementType.Key);

        IContentType contentType = new ContentTypeBuilder()
            .WithAlias("page")
            .WithName("Page")
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
                .WithAlias(BlocksPropertyAlias)
                .WithName("Blocks")
                .WithDataTypeId(rootBlockListDataType.Id)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.BlockList)
                .WithValueStorageType(ValueStorageType.Ntext)
                .WithVariations(ContentVariation.Culture)
                .Done()
            .Build();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        Content content = new ContentBuilder()
            .WithContentType(contentType)
            .WithCultureName("en-US", "Home (en)")
            .WithCultureName("da-DK", "Home (da)")
            .Build();
        content.SetValue(BlocksPropertyAlias, BuildLegacyJson(rootElementType, nestedElementType, "English"), "en-US");
        content.SetValue(BlocksPropertyAlias, BuildLegacyJson(rootElementType, nestedElementType, "Danish"), "da-DK");
        ContentService.Save(content);

        await ExecuteMigrationAsync();

        await AssertConvertedValueAsync(content.Id, "en-US", "English");
        await AssertConvertedValueAsync(content.Id, "da-DK", "Danish");
    }

    private static string BuildLegacyJson(IContentType rootElementType, IContentType nestedElementType, string text)
        => $$"""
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
                         "{{TextPropertyAlias}}": "Root text in {{text}}",
                         "{{NestedBlocksPropertyAlias}}": {
                             "layout": {
                                 "{{Constants.PropertyEditors.Aliases.BlockList}}": [
                                     { "contentUdi": "umb://element/7c1e5f3a9d2b4e6f8a0b1c2d3e4f5a02" }
                                 ]
                             },
                             "contentData": [
                                 {
                                     "contentTypeKey": "{{nestedElementType.Key}}",
                                     "udi": "umb://element/7c1e5f3a9d2b4e6f8a0b1c2d3e4f5a02",
                                     "{{TextPropertyAlias}}": "Nested text in {{text}}"
                                 }
                             ],
                             "settingsData": []
                         }
                     }
                 ],
                 "settingsData": []
             }
             """;

    private async Task AssertConvertedValueAsync(int contentId, string culture, string text)
    {
        var storedValue = await GetStoredValueAsync(contentId, culture);
        BlockListValue? blockListValue = JsonSerializer.Deserialize<BlockListValue>(storedValue);
        Assert.IsNotNull(blockListValue, culture);

        BlockItemData rootData = blockListValue.ContentData.Single();
        BlockPropertyValue rootTextValue = rootData.Values.Single(value => value.Alias == TextPropertyAlias);
        BlockPropertyValue nestedBlocksValue = rootData.Values.Single(value => value.Alias == NestedBlocksPropertyAlias);

        BlockListValue? nestedBlockListValue = JsonSerializer.Deserialize<BlockListValue>(
            nestedBlocksValue.Value as string ?? JsonSerializer.Serialize(nestedBlocksValue.Value));
        Assert.IsNotNull(nestedBlockListValue, culture);
        BlockPropertyValue nestedTextValue = nestedBlockListValue.ContentData.Single().Values.Single(value => value.Alias == TextPropertyAlias);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(culture, rootTextValue.Culture, $"{culture}: root text culture");
            Assert.AreEqual($"Root text in {text}", rootTextValue.Value?.ToString(), $"{culture}: root text");
            Assert.AreEqual(culture, blockListValue.Expose.Single().Culture, $"{culture}: root expose culture");

            Assert.IsNull(nestedBlocksValue.Culture, $"{culture}: nested blocks culture");
            Assert.AreEqual(culture, nestedTextValue.Culture, $"{culture}: nested text culture");
            Assert.AreEqual($"Nested text in {text}", nestedTextValue.Value?.ToString(), $"{culture}: nested text");
            Assert.AreEqual(culture, nestedBlockListValue.Expose.Single().Culture, $"{culture}: nested expose culture");
        });
    }

    private async Task<IContentType> CreateElementTypeAsync(string alias, IDataType? nestedBlockListDataType)
    {
        ContentTypeBuilder builder = new ContentTypeBuilder()
            .WithAlias(alias)
            .WithName(alias)
            .WithIsElement(true)
            .WithContentVariation(ContentVariation.Culture)
            .AddPropertyType()
                .WithAlias(TextPropertyAlias)
                .WithName("Text")
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .WithValueStorageType(ValueStorageType.Nvarchar)
                .WithVariations(ContentVariation.Culture)
                .Done();

        if (nestedBlockListDataType is not null)
        {
            builder = builder
                .AddPropertyType()
                    .WithAlias(NestedBlocksPropertyAlias)
                    .WithName("Nested blocks")
                    .WithDataTypeId(nestedBlockListDataType.Id)
                    .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.BlockList)
                    .WithValueStorageType(ValueStorageType.Ntext)
                    .WithVariations(ContentVariation.Nothing)
                    .Done();
        }

        IContentType elementType = builder.Build();
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        return (await ContentTypeService.GetAsync(elementType.Key))!;
    }

    private async Task<IDataType> CreateBlockListDataTypeAsync(string name, Guid elementTypeKey)
    {
        var dataType = new DataType(PropertyEditors[Constants.PropertyEditors.Aliases.BlockList], ConfigurationEditorJsonSerializer)
        {
            Name = name,
            DatabaseType = ValueStorageType.Ntext,
            ParentId = Constants.System.Root,
            ConfigurationData = new Dictionary<string, object>
            {
                {
                    "blocks",
                    new[] { new BlockListConfiguration.BlockConfiguration { ContentElementTypeKey = elementTypeKey } }
                },
            },
        };

        await DataTypeService.CreateAsync(dataType, Constants.Security.SuperUserKey);

        return dataType;
    }

    private async Task ExecuteMigrationAsync()
    {
#pragma warning disable CS0618 // Type or member is obsolete
        MigrationPlan plan = new MigrationPlan(nameof(ConvertBlockListEditorPropertiesTests))
            .From(string.Empty)
            .To<ConvertBlockListEditorProperties>("done");
#pragma warning restore CS0618 // Type or member is obsolete

        var executor = new MigrationPlanExecutor(
            GetRequiredService<ICoreScopeProvider>(),
            ScopeAccessor,
            LoggerFactory,
            GetRequiredService<IMigrationBuilder>(),
            GetRequiredService<IUmbracoDatabaseFactory>(),
            new NoopDatabaseCacheRebuilder(),
            GetRequiredService<DistributedCache>(),
            Mock.Of<IKeyValueService>(),
            GetRequiredService<IServiceScopeFactory>(),
            GetRequiredService<AppCaches>(),
            GetRequiredService<IPublishedContentTypeFactory>());

        ExecutedMigrationPlan result = await executor.ExecutePlanAsync(plan, string.Empty);

        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
    }

    private async Task<string> GetStoredValueAsync(int contentId, string culture)
    {
        var languageId = (await LanguageService.GetAsync(culture))!.Id;

        using Cms.Infrastructure.Scoping.IScope scope = ScopeProvider.CreateScope();

        Sql<ISqlContext> sql = scope.Database.SqlContext.Sql()
            .Select<PropertyDataDto>()
            .From<PropertyDataDto>()
            .InnerJoin<PropertyTypeDto>()
            .On<PropertyDataDto, PropertyTypeDto>(pd => pd.PropertyTypeId, pt => pt.Id)
            .InnerJoin<ContentVersionDto>()
            .On<PropertyDataDto, ContentVersionDto>(pd => pd.VersionId, cv => cv.Id)
            .Where<PropertyTypeDto>(pt => pt.Alias == BlocksPropertyAlias)
            .Where<PropertyDataDto>(pd => pd.LanguageId == languageId)
            .Where<ContentVersionDto>(cv => cv.NodeId == contentId && cv.Current);

        List<PropertyDataDto> dtos = await scope.Database.FetchAsync<PropertyDataDto>(sql);
        scope.Complete();

        return dtos.Single().TextValue!;
    }

    private sealed class NoopDatabaseCacheRebuilder : IDatabaseCacheRebuilder
    {
        public Task<Attempt<DatabaseCacheRebuildResult>> RebuildAsync(bool useBackgroundThread)
            => Task.FromResult(Attempt.Succeed(DatabaseCacheRebuildResult.Success));

#pragma warning disable CS0618 // Type or member is obsolete
        public void RebuildDatabaseCacheIfSerializerChanged() => throw new NotSupportedException();
#pragma warning restore CS0618 // Type or member is obsolete
    }
}
