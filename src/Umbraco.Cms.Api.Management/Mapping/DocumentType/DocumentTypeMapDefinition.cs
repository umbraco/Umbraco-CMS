using Umbraco.Cms.Api.Management.Mapping.ContentType;
using Umbraco.Cms.Api.Management.ViewModels;
using Umbraco.Cms.Api.Management.ViewModels.DocumentType;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Mapping.DocumentType;

/// <summary>
/// Provides mapping configuration for document types in the Umbraco CMS Management API.
/// </summary>
public class DocumentTypeMapDefinition : ContentTypeMapDefinition<IContentType, DocumentTypePropertyTypeResponseModel, DocumentTypePropertyTypeContainerResponseModel>, IMapDefinition
{
    /// <summary>
    /// Configures the object-object mappings for document type-related models within the Umbraco CMS API.
    /// This includes mappings between core content type interfaces and various response models used by the management API.
    /// </summary>
    /// <param name="mapper">The <see cref="IUmbracoMapper"/> instance used to register the mapping definitions.</param>
    public void DefineMaps(IUmbracoMapper mapper)
    {
        mapper.Define<IContentType, DocumentTypeResponseModel>((_, _) => new DocumentTypeResponseModel(), Map);
        mapper.Define<IContentType, DocumentTypeReferenceResponseModel>((_, _) => new DocumentTypeReferenceResponseModel(), Map);
        mapper.Define<ISimpleContentType, DocumentTypeReferenceResponseModel>((_, _) => new DocumentTypeReferenceResponseModel(), Map);
        mapper.Define<IContentType, AllowedDocumentType>((_, _) => new AllowedDocumentType(), Map);
        mapper.Define<ISimpleContentType, DocumentTypeCollectionReferenceResponseModel>((_, _) => new DocumentTypeCollectionReferenceResponseModel(), Map);
        mapper.Define<IContentEntitySlim, DocumentTypeReferenceResponseModel>((_, _) => new DocumentTypeReferenceResponseModel(), Map);
        mapper.Define<IDocumentEntitySlim, DocumentTypeReferenceResponseModel>((_, _) => new DocumentTypeReferenceResponseModel(), Map);
        mapper.Define<IElementEntitySlim, DocumentTypeReferenceResponseModel>((_, _) => new DocumentTypeReferenceResponseModel(), Map);
        mapper.Define<IContent, DocumentTypeBlueprintItemResponseModel>((_, _) => new DocumentTypeBlueprintItemResponseModel(), Map);
    }

    // Umbraco.Code.MapAll
    private void Map(IContentType source, DocumentTypeResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.Alias = source.Alias;
        target.Name = source.Name ?? string.Empty;
        target.Description = source.Description;
        target.Icon = source.Icon ?? string.Empty;
        target.AllowedAsRoot = source.AllowedAsRoot;
        target.VariesByCulture = source.VariesByCulture();
        target.VariesBySegment = source.VariesBySegment();
        target.IsElement = source.IsElement;
        target.AllowedInLibrary = source.AllowedInLibrary;
        target.Collection = ReferenceByIdModel.ReferenceOrNull(source.ListView);
        target.Containers = MapPropertyTypeContainers(source);
        target.Properties = MapPropertyTypes(source);
        target.AllowedDocumentTypes = source.AllowedContentTypes?.Select(ct =>
                new DocumentTypeSort { DocumentType = new ReferenceByIdModel(ct.Key), SortOrder = ct.SortOrder })
            .OrderBy(ct => ct.SortOrder)
            .ToArray() ?? Enumerable.Empty<DocumentTypeSort>();
        target.Compositions = MapCompositions(
            source.ContentTypeComposition,
            source.ParentId,
            (referenceByIdModel, compositionType) => new DocumentTypeComposition
            {
                DocumentType = referenceByIdModel,
                CompositionType = compositionType,
            });

        if (source.AllowedTemplates != null)
        {
            target.AllowedTemplates = source.AllowedTemplates.Select(template => new ReferenceByIdModel(template.Key));
        }

        target.DefaultTemplate = ReferenceByIdModel.ReferenceOrNull(source.DefaultTemplate?.Key);

        if (source.HistoryCleanup != null)
        {
            ContentVersionRetentionRules rules = source.HistoryCleanup.Rules;
            target.Cleanup = new DocumentTypeCleanup
            {
                PreventCleanup = source.HistoryCleanup.PreventCleanup,
#pragma warning disable CS0618 // Type or member is obsolete
                KeepAllVersionsNewerThanDays = source.HistoryCleanup.KeepAllVersionsNewerThanDays,
                KeepLatestVersionPerDayForDays = source.HistoryCleanup.KeepLatestVersionPerDayForDays,
#pragma warning restore CS0618 // Type or member is obsolete
                KeepLast = rules.KeepLast,
                KeepHourly = rules.KeepHourly,
                KeepDaily = rules.KeepDaily,
                KeepWeekly = rules.KeepWeekly,
                KeepMonthly = rules.KeepMonthly,
                KeepYearly = rules.KeepYearly,
                KeepWithin = rules.KeepWithin?.ToString(),
                KeepWithinHourly = rules.KeepWithinHourly?.ToString(),
                KeepWithinDaily = rules.KeepWithinDaily?.ToString(),
                KeepWithinWeekly = rules.KeepWithinWeekly?.ToString(),
                KeepWithinMonthly = rules.KeepWithinMonthly?.ToString(),
                KeepWithinYearly = rules.KeepWithinYearly?.ToString(),
            };
        }
    }

    // Umbraco.Code.MapAll
    private void Map(IContentType source, DocumentTypeReferenceResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.Icon = source.Icon ?? string.Empty;
        target.Collection = ReferenceByIdModel.ReferenceOrNull(source.ListView);
    }

    // Umbraco.Code.MapAll
    private void Map(IContentEntitySlim source, DocumentTypeReferenceResponseModel target, MapperContext context)
    {
        target.Id = source.ContentTypeKey;
        target.Icon = source.ContentTypeIcon ?? string.Empty;
        target.Collection = ReferenceByIdModel.ReferenceOrNull(source.ListViewKey);
    }

    // Umbraco.Code.MapAll
    private void Map(IDocumentEntitySlim source, DocumentTypeReferenceResponseModel target, MapperContext context)
    {
        target.Id = source.ContentTypeKey;
        target.Icon = source.ContentTypeIcon ?? string.Empty;
        target.Collection = ReferenceByIdModel.ReferenceOrNull(source.ListViewKey);
    }

    // Umbraco.Code.MapAll
    private void Map(ISimpleContentType source, DocumentTypeReferenceResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.Icon = source.Icon ?? string.Empty;
        target.Collection = ReferenceByIdModel.ReferenceOrNull(source.ListView);
    }

    // Umbraco.Code.MapAll
    private void Map(IContentType source, AllowedDocumentType target, MapperContext context)
    {
        target.Id = source.Key;
        target.Name = source.Name ?? string.Empty;
        target.Description = source.Description;
        target.Icon = source.Icon ?? string.Empty;
    }

    // Umbraco.Code.MapAll
    private void Map(ISimpleContentType source, DocumentTypeCollectionReferenceResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.Alias = source.Alias;
        target.Icon = source.Icon ?? string.Empty;
        target.Collection = ReferenceByIdModel.ReferenceOrNull(source.ListView);
    }

    // Umbraco.Code.MapAll -Flags
    private void Map(IContent source, DocumentTypeBlueprintItemResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.Name = source.Name ?? string.Empty;
    }
}
