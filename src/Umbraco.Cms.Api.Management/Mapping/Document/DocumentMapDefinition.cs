using Umbraco.Cms.Api.Management.Mapping.Content;
using Umbraco.Cms.Api.Management.ViewModels.Content;
using Umbraco.Cms.Api.Management.ViewModels.Document;
using Umbraco.Cms.Api.Management.ViewModels.Document.Collection;
using Umbraco.Cms.Api.Management.ViewModels.DocumentBlueprint;
using Umbraco.Cms.Api.Management.ViewModels.DocumentType;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Mapping;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Extensions;

namespace Umbraco.Cms.Api.Management.Mapping.Document;

/// <summary>
/// Provides mapping configuration for documents in the Umbraco CMS API management layer.
/// </summary>
public class DocumentMapDefinition : ContentMapDefinition<IContent, DocumentValueResponseModel, DocumentVariantResponseModel>, IMapDefinition
{
    private readonly CommonMapper _commonMapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentMapDefinition"/> class, used for mapping document entities in the Umbraco CMS API management layer.
    /// </summary>
    /// <param name="propertyEditorCollection">A collection containing all available property editors used for mapping document properties.</param>
    /// <param name="commonMapper">An instance of <see cref="CommonMapper"/> used for shared mapping logic.</param>
    /// <param name="dataValueEditorFactory">A factory for creating data value editors required during the mapping process.</param>
    public DocumentMapDefinition(
        PropertyEditorCollection propertyEditorCollection,
        CommonMapper commonMapper,
        IDataValueEditorFactory dataValueEditorFactory)
        : base(propertyEditorCollection, dataValueEditorFactory)
        => _commonMapper = commonMapper;

    /// <inheritdoc />
    protected override bool IncludeInvariantVariantForCultureVaryingContent => true;

    /// <summary>
    /// Configures the object mappings for document-related models in the Umbraco CMS API.
    /// This method registers mappings between <see cref="IContent"/> and various document response models,
    /// as well as between <see cref="ContentScheduleCollection"/> and <see cref="DocumentResponseModel"/>,
    /// using the provided <paramref name="mapper"/>.
    /// </summary>
    /// <param name="mapper">The <see cref="IUmbracoMapper"/> instance used to define the mappings.</param>
    public void DefineMaps(IUmbracoMapper mapper)
    {
        mapper.Define<IContent, DocumentResponseModel>((_, _) => new DocumentResponseModel(), Map);
        mapper.Define<IContent, PublishedDocumentResponseModel>((_, _) => new PublishedDocumentResponseModel(), Map);
        mapper.Define<IContent, DocumentCollectionResponseModel>((_, _) => new DocumentCollectionResponseModel(), Map);
        mapper.Define<IContent, DocumentBlueprintResponseModel>((_, _) => new DocumentBlueprintResponseModel(), Map);
        mapper.Define<ContentScheduleCollection, DocumentResponseModel>(Map);
    }

    // Umbraco.Code.MapAll -Urls -Template -Flags
    private void Map(IContent source, DocumentResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.DocumentType = context.Map<DocumentTypeReferenceResponseModel>(source.ContentType)!;
        target.Values = MapValueViewModels(source.Properties);
        target.Variants = MapVariantViewModels(
            source,
            (culture, documentVariantViewModel) =>
            {
                documentVariantViewModel.State = PublishableVariantStateHelper.GetState(source, culture);
                documentVariantViewModel.PublishDate = culture == null
                    ? source.PublishDate
                    : source.GetPublishDate(culture);
            });
        target.IsTrashed = source.Trashed;
    }

    // Umbraco.Code.MapAll -Urls -Template -Flags
    private void Map(IContent source, PublishedDocumentResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.DocumentType = context.Map<DocumentTypeReferenceResponseModel>(source.ContentType)!;
        target.Values = MapValueViewModels(source.Properties, published: true);
        target.Variants = MapVariantViewModels(
            source,
            (culture, documentVariantViewModel) =>
            {
                documentVariantViewModel.Name = source.GetPublishName(culture) ?? documentVariantViewModel.Name;
                PublishableVariantState variantState = PublishableVariantStateHelper.GetState(source, culture);
                documentVariantViewModel.State = variantState == PublishableVariantState.PublishedPendingChanges
                        ? PublishableVariantState.Published
                        : variantState;
                documentVariantViewModel.PublishDate = culture == null
                    ? source.PublishDate
                    : source.GetPublishDate(culture);
            });
        target.IsTrashed = source.Trashed;
    }

    // Umbraco.Code.MapAll -IsProtected -Ancestors -Flags -HasChildren
    private void Map(IContent source, DocumentCollectionResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.DocumentType = context.Map<DocumentTypeCollectionReferenceResponseModel>(source.ContentType)!;
        target.SortOrder = source.SortOrder;
        target.Creator = _commonMapper.GetOwnerName(source, context);
        target.Updater = _commonMapper.GetCreatorName(source, context);
        target.IsTrashed = source.Trashed;

        // If there's a set of property aliases specified in the collection configuration, we will check if the current property's
        // value should be mapped. If it isn't one of the ones specified in 'includeProperties', we will just return the result
        // without mapping the value.
        var includedProperties = context.GetIncludedProperties();

        IEnumerable<IProperty> properties = source.Properties;
        if (includedProperties is not null)
        {
            properties = properties.Where(property => includedProperties.Contains(property.Alias));
        }

        target.Values = MapValueViewModels(properties);
        target.Variants = MapVariantViewModels(
            source,
            (culture, documentVariantViewModel) =>
            {
                documentVariantViewModel.State = PublishableVariantStateHelper.GetState(source, culture);
                documentVariantViewModel.PublishDate = culture == null
                    ? source.PublishDate
                    : source.GetPublishDate(culture);
            });
    }


    // Umbraco.Code.MapAll -Flags
    private void Map(IContent source, DocumentBlueprintResponseModel target, MapperContext context)
    {
        target.Id = source.Key;
        target.DocumentType = context.Map<DocumentTypeReferenceResponseModel>(source.ContentType)!;
        target.Values = MapValueViewModels(source.Properties);
        target.Variants = MapVariantViewModels(
            source,
            (culture, documentVariantViewModel) =>
            {
                documentVariantViewModel.State = PublishableVariantState.Draft;
            });
    }

    private void Map(ContentScheduleCollection source, DocumentResponseModel target, MapperContext context)
        => MapContentScheduleCollection<DocumentResponseModel, DocumentVariantResponseModel>(source, target, context);
}
