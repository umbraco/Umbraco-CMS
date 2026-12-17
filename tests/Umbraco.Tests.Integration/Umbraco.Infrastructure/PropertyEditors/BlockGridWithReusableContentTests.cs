using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Relations;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

internal class BlockGridWithReusableContentTests : BlockEditorWithReusableContentTestBase
{
    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);
        builder
            .AddNotificationHandler<ContentSavedNotification, ContentRelationsUpdate>()
            .AddNotificationHandler<ContentPublishedNotification, ContentRelationsUpdate>();
    }

    [Test]
    public async Task External_Block_Content_In_Nested_Areas_Creates_ExternalBlockElement_Relations()
    {
        var areaKey = Guid.NewGuid();
        var elementType = await CreateElementType(ContentVariation.Nothing);
        var blockGridDataType = await CreateBlockGridDataType(elementType, areaKey);
        var contentType = await CreateContentType(ContentVariation.Nothing, blockGridDataType);

        var areaElementKey = await CreateAndPublishInvariantReusableElement(elementType.Key);
        var nestedAreaElementKey = await CreateAndPublishInvariantReusableElement(elementType.Key);

        var rootContainerKey = Guid.NewGuid();
        var nestedContainerKey = Guid.NewGuid();
        var blockGridValue = new BlockGridValue(
        [
            new BlockGridLayoutItem(rootContainerKey)
            {
                ColumnSpan = 12,
                RowSpan = 1,
                Areas =
                [
                    new BlockGridLayoutAreaItem(areaKey)
                    {
                        Items =
                        [
                            new BlockGridLayoutItem { ContentKey = areaElementKey, IsExternalContent = true, ColumnSpan = 12, RowSpan = 1 },
                            new BlockGridLayoutItem(nestedContainerKey)
                            {
                                ColumnSpan = 12,
                                RowSpan = 1,
                                Areas =
                                [
                                    new BlockGridLayoutAreaItem(areaKey)
                                    {
                                        Items =
                                        [
                                            new BlockGridLayoutItem { ContentKey = nestedAreaElementKey, IsExternalContent = true, ColumnSpan = 12, RowSpan = 1 },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
        ])
        {
            ContentData =
            [
                new(rootContainerKey, elementType.Key, elementType.Alias),
                new(nestedContainerKey, elementType.Key, elementType.Alias),
            ],
            Expose =
            [
                new(rootContainerKey, null),
                new(nestedContainerKey, null),
            ],
        };

        var content = new ContentBuilder().WithContentType(contentType).WithName("Page").Build();
        content.Properties["blocks"]!.SetValue(JsonSerializer.Serialize(blockGridValue));
        ContentService.Save(content);
        PublishContent(content, ["*"]);

        var entityService = GetRequiredService<IEntityService>();
        int[] expectedElementIds =
        [
            entityService.GetId(areaElementKey, UmbracoObjectTypes.Element).Result,
            entityService.GetId(nestedAreaElementKey, UmbracoObjectTypes.Element).Result,
        ];

        var relatedElementIds = GetRequiredService<IRelationService>()
            .GetByParent(content, Constants.Conventions.RelationTypes.RelatedExternalBlockElementAlias)
            .Select(relation => relation.ChildId)
            .ToArray();
        CollectionAssert.AreEquivalent(expectedElementIds, relatedElementIds);
    }

    private async Task<IDataType> CreateBlockGridDataType(IContentType elementType, Guid areaKey)
        => await CreateBlockEditorDataType(
            Constants.PropertyEditors.Aliases.BlockGrid,
            new BlockGridConfiguration.BlockGridBlockConfiguration[]
            {
                new()
                {
                    ContentElementTypeKey = elementType.Key,
                    AreaGridColumns = 12,
                    Areas =
                    [
                        new() { Alias = "area", Key = areaKey, ColumnSpan = 12, RowSpan = 1 },
                    ],
                },
            });
}
