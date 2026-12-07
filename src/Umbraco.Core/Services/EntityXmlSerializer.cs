using System.Globalization;
using System.Net;
using System.Xml.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
///     Serializes entities to XML for export, packaging, and data transfer operations.
/// </summary>
/// <remarks>
///     This service supports serializing content, media, members, data types, dictionary items,
///     templates, stylesheets, languages, and content types to XML format.
/// </remarks>
internal sealed class EntityXmlSerializer : IEntityXmlSerializer
{
    private readonly IConfigurationEditorJsonSerializer _configurationEditorJsonSerializer;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeService _dataTypeService;
    private readonly IDataTypeContainerService _dataTypeContainerService;
    private readonly IIdKeyMap _idKeyMap;
    private readonly IDictionaryItemService _dictionaryItemService;
    private readonly IDictionaryItemContainerService _dictionaryItemContainerService;
    private readonly IMediaService _mediaService;
    private readonly IElementContainerService _elementContainerService;
    private readonly PropertyEditorCollection _propertyEditors;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly UrlSegmentProviderCollection _urlSegmentProviders;
    private readonly ITemplateService _templateService;
    private readonly IUserService _userService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EntityXmlSerializer" /> class.
    /// </summary>
    /// <param name="contentService">The content service for content operations.</param>
    /// <param name="mediaService">The media service for media operations.</param>
    /// <param name="dataTypeService">The data type service for data type operations.</param>
    /// <param name="userService">The user service for user lookups.</param>
    /// <param name="dictionaryItemService">The dictionary item service for dictionary item operations.</param>
    /// <param name="contentTypeService">The content type service for content type operations.</param>
    /// <param name="urlSegmentProviders">The collection of URL segment providers.</param>
    /// <param name="shortStringHelper">The helper for string operations.</param>
    /// <param name="propertyEditors">The collection of property editors.</param>
    /// <param name="configurationEditorJsonSerializer">The serializer for configuration data.</param>
    /// <param name="dataTypeContainerService">The data type container service for resolving ancestor folders.</param>
    /// <param name="idKeyMap">The cached id-to-key map used to resolve int data type IDs to GUID keys.</param>
    /// <param name="elementContainerService">The element container service used to resolve an element's ancestor folders.</param>
    /// <param name="templateService">The template service for template lookups.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service used to export dictionary folders.</param>
    public EntityXmlSerializer(
        IContentService contentService,
        IMediaService mediaService,
        IDataTypeService dataTypeService,
        IUserService userService,
        IDictionaryItemService dictionaryItemService,
        IContentTypeService contentTypeService,
        UrlSegmentProviderCollection urlSegmentProviders,
        IShortStringHelper shortStringHelper,
        PropertyEditorCollection propertyEditors,
        IConfigurationEditorJsonSerializer configurationEditorJsonSerializer,
        IDataTypeContainerService dataTypeContainerService,
        IIdKeyMap idKeyMap,
        IElementContainerService elementContainerService,
        ITemplateService templateService,
        IDictionaryItemContainerService dictionaryItemContainerService)
    {
        _contentTypeService = contentTypeService;
        _mediaService = mediaService;
        _elementContainerService = elementContainerService;
        _contentService = contentService;
        _dataTypeService = dataTypeService;
        _userService = userService;
        _dictionaryItemService = dictionaryItemService;
        _urlSegmentProviders = urlSegmentProviders;
        _shortStringHelper = shortStringHelper;
        _propertyEditors = propertyEditors;
        _configurationEditorJsonSerializer = configurationEditorJsonSerializer;
        _dataTypeContainerService = dataTypeContainerService;
        _idKeyMap = idKeyMap;
        _templateService = templateService;
        _dictionaryItemContainerService = dictionaryItemContainerService;
    }

    /// <inheritdoc />
    public XElement Serialize(
        IContent content,
        bool published,
        bool withDescendants = false) // TODO: take care of usage! only used for the packager
    {
        if (content == null)
        {
            throw new ArgumentNullException(nameof(content));
        }

        return Serialize(content, published, withDescendants, new Dictionary<int, ITemplate?>());
    }

    private XElement Serialize(IContent content, bool published, bool withDescendants, Dictionary<int, ITemplate?> templateCache)
    {
        var nodeName = content.ContentType.Alias.ToSafeAlias(_shortStringHelper);

        XElement xml = SerializeContentBase(content, content.GetUrlSegment(_shortStringHelper, _urlSegmentProviders), nodeName, published);

        xml.Add(new XAttribute("nodeType", content.ContentType.Id));
        xml.Add(new XAttribute("nodeTypeAlias", content.ContentType.Alias));

        xml.Add(new XAttribute("creatorName", content.GetCreatorProfile(_userService)?.Name ?? "??"));

        // xml.Add(new XAttribute("creatorID", content.CreatorId));
        xml.Add(new XAttribute("writerName", content.GetWriterProfile(_userService)?.Name ?? "??"));
        xml.Add(new XAttribute("writerID", content.WriterId));

        xml.Add(new XAttribute("template", content.TemplateId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty));

        ITemplate? assignedTemplate = null;
        if (content.TemplateId.HasValue && !templateCache.TryGetValue(content.TemplateId.Value, out assignedTemplate))
        {
            assignedTemplate = _templateService.GetAsync(content.TemplateId.Value).GetAwaiter().GetResult();
            templateCache[content.TemplateId.Value] = assignedTemplate;
        }

        xml.Add(new XAttribute("templateAlias", assignedTemplate?.Alias ?? string.Empty));

        xml.Add(new XAttribute("isPublished", content.Published));

        if (withDescendants)
        {
            const int pageSize = 500;
            var page = 0;
            var total = long.MaxValue;
            while (page * pageSize < total)
            {
                IEnumerable<IContent> children =
                    _contentService.GetPagedChildren(content.Id, page++, pageSize, out total, propertyAliases: null, filter: null, ordering: null);
                SerializeChildren(children, xml, published, templateCache);
            }
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var nodeName = element.ContentType.Alias.ToSafeAlias(_shortStringHelper);

        XElement xml = SerializeContentBase(element, element.GetUrlSegment(_shortStringHelper, _urlSegmentProviders), nodeName, element.Published);

        xml.Add(new XAttribute("nodeType", element.ContentType.Id));
        xml.Add(new XAttribute("nodeTypeAlias", element.ContentType.Alias));
        xml.Add(new XAttribute("creatorName", _userService.GetProfileById(element.CreatorId)?.Name ?? "??"));
        xml.Add(new XAttribute("writerName", _userService.GetProfileById(element.WriterId)?.Name ?? "??"));
        xml.Add(new XAttribute("writerID", element.WriterId));
        xml.Add(new XAttribute("isPublished", element.Published));

        // Elements live in (nestable) containers, not in an element hierarchy. Encode the ancestor
        // container path so the structure can be recreated on import (mirrors how data types store folders).
        if (element.Level != 1)
        {
            IReadOnlyList<EntityContainer> folders = GetAncestorContainersAsync(element).GetAwaiter().GetResult();
            if (folders.Count > 0)
            {
                xml.Add(new XAttribute("Folders", string.Join("/", folders.Select(x => WebUtility.UrlEncode(x.Name)))));
                xml.Add(new XAttribute("FolderKeys", string.Join("/", folders.Select(x => x.Key))));
            }
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(
        IMedia media,
        bool withDescendants = false,
        Action<IMedia, XElement>? onMediaItemSerialized = null)
    {
        if (_mediaService == null)
        {
            throw new ArgumentNullException(nameof(_mediaService));
        }

        if (_dataTypeService == null)
        {
            throw new ArgumentNullException(nameof(_dataTypeService));
        }

        if (_userService == null)
        {
            throw new ArgumentNullException(nameof(_userService));
        }

        if (_dictionaryItemService == null)
        {
            throw new ArgumentNullException(nameof(_dictionaryItemService));
        }

        if (media == null)
        {
            throw new ArgumentNullException(nameof(media));
        }

        if (_urlSegmentProviders == null)
        {
            throw new ArgumentNullException(nameof(_urlSegmentProviders));
        }

        var nodeName = media.ContentType.Alias.ToSafeAlias(_shortStringHelper);

        const bool published = false; // always false for media
        var urlValue = media.GetUrlSegment(_shortStringHelper, _urlSegmentProviders);
        XElement xml = SerializeContentBase(media, urlValue, nodeName, published);

        xml.Add(new XAttribute("nodeType", media.ContentType.Id));
        xml.Add(new XAttribute("nodeTypeAlias", media.ContentType.Alias));

        // xml.Add(new XAttribute("creatorName", media.GetCreatorProfile(userService).Name));
        // xml.Add(new XAttribute("creatorID", media.CreatorId));
        xml.Add(new XAttribute("writerName", media.GetWriterProfile(_userService)?.Name ?? string.Empty));
        xml.Add(new XAttribute("writerID", media.WriterId));
        xml.Add(new XAttribute("udi", media.GetUdi()));

        // xml.Add(new XAttribute("template", 0)); // no template for media
        onMediaItemSerialized?.Invoke(media, xml);

        if (withDescendants)
        {
            const int pageSize = 500;
            var page = 0;
            var total = long.MaxValue;
            while (page * pageSize < total)
            {
                IEnumerable<IMedia> children = _mediaService.GetPagedChildren(media.Id, page++, pageSize, out total);
                SerializeChildren(children, xml, onMediaItemSerialized);
            }
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IMember member)
    {
        var nodeName = member.ContentType.Alias.ToSafeAlias(_shortStringHelper);

        const bool published = false; // always false for member
        XElement xml = SerializeContentBase(member, string.Empty, nodeName, published);

        xml.Add(new XAttribute("nodeType", member.ContentType.Id));
        xml.Add(new XAttribute("nodeTypeAlias", member.ContentType.Alias));

        // what about writer/creator/version?
        xml.Add(new XAttribute("loginName", member.Username));
        xml.Add(new XAttribute("email", member.Email));
        xml.Add(new XAttribute("icon", member.ContentType.Icon!));

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IEnumerable<IDataType> dataTypeDefinitions)
    {
        var container = new XElement("DataTypes");
        foreach (IDataType dataTypeDefinition in dataTypeDefinitions)
        {
            container.Add(Serialize(dataTypeDefinition));
        }

        return container;
    }

    /// <inheritdoc />
    public XElement Serialize(IDataType dataType)
    {
        var xml = new XElement("DataType");
        xml.Add(new XAttribute("Name", dataType.Name!));

        // The 'ID' when exporting is actually the property editor alias (in pre v7 it was the IDataType GUID id)
        xml.Add(new XAttribute("Id", dataType.EditorAlias));
        xml.Add(new XAttribute("EditorUiAlias", dataType.EditorUiAlias ?? dataType.EditorAlias));
        xml.Add(new XAttribute("Definition", dataType.Key));
        xml.Add(new XAttribute("DatabaseType", dataType.DatabaseType.ToString()));
        xml.Add(new XAttribute("Configuration", SerializeDataTypeConfiguration(dataType)));

        var folderNames = string.Empty;
        var folderKeys = string.Empty;
        if (dataType.Level != 1)
        {
            // get URL encoded folder names
            IOrderedEnumerable<EntityContainer> folders = GetAncestorContainers(dataType)
                .OrderBy(x => x.Level);

            folderNames = string.Join("/", folders.Select(x => WebUtility.UrlEncode(x.Name)).ToArray());
            folderKeys = string.Join("/", folders.Select(x => x.Key).ToArray());
        }

        if (string.IsNullOrWhiteSpace(folderNames) == false)
        {
            xml.Add(new XAttribute("Folders", folderNames));
            xml.Add(new XAttribute("FolderKeys", folderKeys));
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IEnumerable<IDictionaryItem> dictionaryItem, bool includeChildren = true)
    {
        var xml = new XElement("DictionaryItems");
        foreach (IDictionaryItem item in dictionaryItem)
        {
            xml.Add(Serialize(item, includeChildren));
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IDictionaryItem dictionaryItem, bool includeChildren)
    {
        XElement xml = Serialize(dictionaryItem);

        if (includeChildren)
        {
            IEnumerable<IDictionaryItem>? children = _dictionaryItemService.GetChildrenAsync(dictionaryItem.Key).GetAwaiter().GetResult();
            if (children is not null)
            {
                foreach (IDictionaryItem child in children)
                {
                    xml.Add(Serialize(child, true));
                }
            }
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement SerializeDictionaryFolder(EntityContainer dictionaryFolder)
    {
        if (dictionaryFolder.ContainedObjectType != Constants.ObjectTypes.DictionaryItem)
        {
            throw new ArgumentException("The container is not a dictionary item folder.", nameof(dictionaryFolder));
        }

        EntityContainer[] folders = _dictionaryItemContainerService.GetAllAsync().GetAwaiter().GetResult().ToArray();
        IDictionaryItem[] items = _dictionaryItemService.GetDescendantsAsync(null).GetAwaiter().GetResult().ToArray();

        return SerializeDictionaryFolder(dictionaryFolder, folders, items);
    }

    private XElement SerializeDictionaryFolder(EntityContainer folder, EntityContainer[] folders, IDictionaryItem[] items)
    {
        var xml = new XElement(
            "DictionaryFolder",
            new XAttribute("Key", folder.Key),
            new XAttribute("Name", folder.Name ?? string.Empty));

        foreach (EntityContainer childFolder in folders.Where(x => x.ParentId == folder.Id).OrderBy(x => x.Name))
        {
            xml.Add(SerializeDictionaryFolder(childFolder, folders, items));
        }

        foreach (IDictionaryItem item in items.Where(x => x.ContainerKey == folder.Key).OrderBy(x => x.ItemKey))
        {
            xml.Add(Serialize(item, true));
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IStylesheet stylesheet, bool includeProperties)
    {
        var xml = new XElement(
            "Stylesheet",
            new XElement("Name", stylesheet.Alias),
            new XElement("FileName", stylesheet.Path),
            new XElement("Content", new XCData(stylesheet.Content!)));

        if (!includeProperties)
        {
            return xml;
        }

        var props = new XElement("Properties");
        xml.Add(props);

        if (stylesheet.Properties is not null)
        {
            foreach (IStylesheetProperty prop in stylesheet.Properties)
            {
                props.Add(new XElement(
                    "Property",
                    new XElement("Name", prop.Name),
                    new XElement("Alias", prop.Alias),
                    new XElement("Value", prop.Value)));
            }
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IEnumerable<ILanguage> languages)
    {
        var xml = new XElement("Languages");
        foreach (ILanguage language in languages)
        {
            xml.Add(Serialize(language));
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(ILanguage language)
    {
        var xml = new XElement(
            "Language",
            new XAttribute("Id", language.Id),
            new XAttribute("CultureAlias", language.IsoCode),
            new XAttribute("FriendlyName", language.CultureName));

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(ITemplate template)
    {
        var xml = new XElement("Template");
        xml.Add(new XElement("Name", template.Name));
        xml.Add(new XElement("Key", template.Key));
        xml.Add(new XElement("Alias", template.Alias));
        xml.Add(new XElement("Design", new XCData(template.Content!)));

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IEnumerable<ITemplate> templates)
    {
        var xml = new XElement("Templates");
        foreach (ITemplate item in templates)
        {
            xml.Add(Serialize(item));
        }

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IMediaType mediaType) => SerializeMediaOrMemberType(mediaType, IEntityXmlSerializer.MediaTypeElementName);

    /// <inheritdoc />
    public XElement Serialize(IMemberType memberType) => SerializeMediaOrMemberType(memberType, IEntityXmlSerializer.MemberTypeElementName);

    /// <summary>
    ///     Serializes a media type or member type to an <see cref="XElement" />.
    /// </summary>
    /// <param name="mediaType">The content type composition to serialize.</param>
    /// <param name="elementName">The XML element name to use for the root element.</param>
    /// <returns>An <see cref="XElement" /> containing the XML representation of the content type.</returns>
    private XElement SerializeMediaOrMemberType(IContentTypeComposition mediaType, string elementName)
    {
        var info = new XElement(
            "Info",
            new XElement("Name", mediaType.Name),
            new XElement("Alias", mediaType.Alias),
            new XElement("Key", mediaType.Key),
            new XElement("Icon", mediaType.Icon),
            new XElement("Thumbnail", mediaType.Thumbnail),
            new XElement("Description", mediaType.Description),
            new XElement("AllowAtRoot", mediaType.AllowedAsRoot.ToString()));

        var masterContentType = mediaType.CompositionAliases().FirstOrDefault();
        if (masterContentType != null)
        {
            info.Add(new XElement("Master", masterContentType));
        }

        var structure = new XElement("Structure");
        if (mediaType.AllowedContentTypes is not null)
        {
            foreach (ContentTypeSort allowedType in mediaType.AllowedContentTypes)
            {
                structure.Add(new XElement(IEntityXmlSerializer.MediaTypeElementName, allowedType.Alias));
            }
        }

        var genericProperties = new XElement(
            "GenericProperties",
            SerializePropertyTypes(mediaType.PropertyTypes, mediaType.PropertyGroups)); // actually, all of them

        var tabs = new XElement(
            "Tabs",
            SerializePropertyGroups(mediaType.PropertyGroups)); // TODO Rename to PropertyGroups

        var xml = new XElement(
            elementName,
            info,
            structure,
            genericProperties,
            tabs);

        return xml;
    }

    /// <inheritdoc />
    public XElement Serialize(IContentType contentType)
    {
        var info = new XElement(
            "Info",
            new XElement("Name", contentType.Name),
            new XElement("Alias", contentType.Alias),
            new XElement("Key", contentType.Key),
            new XElement("Icon", contentType.Icon),
            new XElement("Thumbnail", contentType.Thumbnail),
            new XElement("Description", contentType.Description),
            new XElement("AllowAtRoot", contentType.AllowedAsRoot.ToString()),
            new XElement("ListView", contentType.ListView.ToString()),
            new XElement("IsElement", contentType.IsElement.ToString()),
            new XElement("AllowedInLibrary", contentType.AllowedInLibrary.ToString()),
            new XElement("Variations", contentType.Variations.ToString()));

        IContentTypeComposition? masterContentType =
            contentType.ContentTypeComposition.FirstOrDefault(x => x.Id == contentType.ParentId);
        if (masterContentType != null)
        {
            info.Add(new XElement("Master", masterContentType.Alias));
        }

        var compositionsElement = new XElement("Compositions");
        IEnumerable<IContentTypeComposition> compositions = contentType.ContentTypeComposition;
        foreach (IContentTypeComposition composition in compositions)
        {
            compositionsElement.Add(new XElement("Composition", composition.Alias));
        }

        info.Add(compositionsElement);

        var allowedTemplates = new XElement("AllowedTemplates");
        if (contentType.AllowedTemplates is not null)
        {
            foreach (ITemplate template in contentType.AllowedTemplates)
            {
                allowedTemplates.Add(new XElement("Template", template.Alias));
            }
        }

        info.Add(allowedTemplates);

        if (contentType.DefaultTemplate != null && contentType.DefaultTemplate.Id != 0)
        {
            info.Add(new XElement("DefaultTemplate", contentType.DefaultTemplate.Alias));
        }
        else
        {
            info.Add(new XElement("DefaultTemplate", string.Empty));
        }

        var structure = new XElement("Structure");
        if (contentType.AllowedContentTypes is not null)
        {
            foreach (ContentTypeSort allowedType in contentType.AllowedContentTypes)
            {
                structure.Add(new XElement(IEntityXmlSerializer.DocumentTypeElementName, allowedType.Alias));
            }
        }

        var genericProperties = new XElement(
            "GenericProperties",
            SerializePropertyTypes(contentType.PropertyTypes, contentType.PropertyGroups)); // actually, all of them

        var tabs = new XElement(
            "Tabs",
            SerializePropertyGroups(contentType.PropertyGroups)); // TODO Rename to PropertyGroups

        var xml = new XElement(
            IEntityXmlSerializer.DocumentTypeElementName,
            info,
            structure,
            genericProperties,
            tabs);

        if (contentType is IContentType withCleanup && withCleanup.HistoryCleanup is not null)
        {
            xml.Add(SerializeCleanupPolicy(withCleanup.HistoryCleanup));
        }

        var folderNames = string.Empty;
        var folderKeys = string.Empty;

        // don't add folders if this is a child doc type
        if (contentType.Level != 1 && masterContentType == null)
        {
            // get URL encoded folder names
            IOrderedEnumerable<EntityContainer> folders = _contentTypeService.GetContainers(contentType)
                .OrderBy(x => x.Level);

            folderNames = string.Join("/", folders.Select(x => WebUtility.UrlEncode(x.Name)).ToArray());
            folderKeys = string.Join("/", folders.Select(x => x.Key).ToArray());
        }

        if (string.IsNullOrWhiteSpace(folderNames) == false)
        {
            xml.Add(new XAttribute("Folders", folderNames));
            xml.Add(new XAttribute("FolderKeys", folderKeys));
        }

        return xml;
    }

    /// <summary>
    ///     Serializes a single dictionary item to an <see cref="XElement" /> without child items.
    /// </summary>
    /// <param name="dictionaryItem">The dictionary item to serialize.</param>
    /// <returns>An <see cref="XElement" /> containing the XML representation of the dictionary item.</returns>
    private XElement Serialize(IDictionaryItem dictionaryItem)
    {
        var xml = new XElement(
            "DictionaryItem",
            new XAttribute("Key", dictionaryItem.Key),
            new XAttribute("Name", dictionaryItem.ItemKey));

        foreach (IDictionaryTranslation translation in dictionaryItem.Translations)
        {
            xml.Add(new XElement(
                "Value",
                new XAttribute("LanguageCultureAlias", translation.LanguageIsoCode),
                new XCData(translation.Value)));
        }

        return xml;
    }

    /// <summary>
    ///     Serializes property types to a collection of <see cref="XElement" /> objects.
    /// </summary>
    /// <param name="propertyTypes">The property types to serialize.</param>
    /// <param name="propertyGroups">The property groups for looking up group information.</param>
    /// <returns>A collection of <see cref="XElement" /> objects representing the property types.</returns>
    private IEnumerable<XElement> SerializePropertyTypes(
        IEnumerable<IPropertyType> propertyTypes,
        IEnumerable<PropertyGroup> propertyGroups)
    {
        foreach (IPropertyType propertyType in propertyTypes)
        {
            IDataType? definition = null;
            Attempt<Guid> keyAttempt = _idKeyMap.GetKeyForId(propertyType.DataTypeId, UmbracoObjectTypes.DataType);
            if (keyAttempt.Success)
            {
                definition = _dataTypeService.GetAsync(keyAttempt.Result).GetAwaiter().GetResult();
            }

            PropertyGroup? propertyGroup = propertyType.PropertyGroupId == null // true generic property
                ? null
                : propertyGroups.FirstOrDefault(x => x.Id == propertyType.PropertyGroupId.Value);

            XElement genericProperty = SerializePropertyType(propertyType, definition, propertyGroup);
            genericProperty.Add(new XElement("Variations", propertyType.Variations.ToString()));

            yield return genericProperty;
        }
    }

    /// <summary>
    ///     Serializes property groups to a collection of <see cref="XElement" /> objects.
    /// </summary>
    /// <param name="propertyGroups">The property groups to serialize.</param>
    /// <returns>A collection of <see cref="XElement" /> objects representing the property groups.</returns>
    private IEnumerable<XElement> SerializePropertyGroups(IEnumerable<PropertyGroup> propertyGroups)
    {
        foreach (PropertyGroup propertyGroup in propertyGroups)
        {
            yield return new XElement(
                "Tab", // TODO Rename to PropertyGroup
                new XElement("Id", propertyGroup.Id),
                new XElement("Key", propertyGroup.Key),
                new XElement("Type", propertyGroup.Type.ToString()),
                new XElement("Caption", propertyGroup.Name), // TODO Rename to Name (same in PackageDataInstallation)
                new XElement("Alias", propertyGroup.Alias),
                new XElement("SortOrder", propertyGroup.SortOrder));
        }
    }

    /// <summary>
    ///     Serializes a single property type to an <see cref="XElement" />.
    /// </summary>
    /// <param name="propertyType">The property type to serialize.</param>
    /// <param name="definition">The data type definition for the property.</param>
    /// <param name="propertyGroup">The property group the property belongs to, if any.</param>
    /// <returns>An <see cref="XElement" /> containing the XML representation of the property type.</returns>
    private XElement SerializePropertyType(IPropertyType propertyType, IDataType? definition, PropertyGroup? propertyGroup)
        => new(
            "GenericProperty",
            new XElement("Name", propertyType.Name),
            new XElement("Alias", propertyType.Alias),
            new XElement("Key", propertyType.Key),
            new XElement("Type", propertyType.PropertyEditorAlias),
            definition is not null ? new XElement("Definition", definition.Key) : null,
            propertyGroup is not null ? new XElement("Tab", propertyGroup.Name, new XAttribute("Alias", propertyGroup.Alias)) : null, // TODO Replace with PropertyGroupAlias
            new XElement("SortOrder", propertyType.SortOrder),
            new XElement("Mandatory", propertyType.Mandatory.ToString()),
            new XElement("LabelOnTop", propertyType.LabelOnTop.ToString()),
            propertyType.MandatoryMessage != null ? new XElement("MandatoryMessage", propertyType.MandatoryMessage) : null,
            propertyType.ValidationRegExp != null ? new XElement("Validation", propertyType.ValidationRegExp) : null,
            propertyType.ValidationRegExpMessage != null ? new XElement("ValidationRegExpMessage", propertyType.ValidationRegExpMessage) : null,
            propertyType.Description != null ? new XElement("Description", new XCData(propertyType.Description)) : null);

    /// <summary>
    ///     Serializes a history cleanup policy to an <see cref="XElement" />.
    /// </summary>
    /// <param name="cleanupPolicy">The cleanup policy to serialize.</param>
    /// <returns>An <see cref="XElement" /> containing the XML representation of the cleanup policy.</returns>
    private XElement SerializeCleanupPolicy(HistoryCleanup cleanupPolicy)
    {
        if (cleanupPolicy == null)
        {
            throw new ArgumentNullException(nameof(cleanupPolicy));
        }

        var element = new XElement(
            "HistoryCleanupPolicy",
            new XAttribute("preventCleanup", cleanupPolicy.PreventCleanup));

        if (cleanupPolicy.KeepAllVersionsNewerThanDays.HasValue)
        {
            element.Add(new XAttribute("keepAllVersionsNewerThanDays", cleanupPolicy.KeepAllVersionsNewerThanDays));
        }

        if (cleanupPolicy.KeepLatestVersionPerDayForDays.HasValue)
        {
            element.Add(new XAttribute("keepLatestVersionPerDayForDays", cleanupPolicy.KeepLatestVersionPerDayForDays));
        }

        return element;
    }

    /// <summary>
    ///     Exports an <see cref="IContentBase" /> (IContent, IMedia or IMember) as an <see cref="XElement" />.
    /// </summary>
    /// <param name="contentBase">The content base item to serialize.</param>
    /// <param name="urlValue">The URL segment value for the content.</param>
    /// <param name="nodeName">The XML node name to use.</param>
    /// <param name="published">Whether to serialize the published version.</param>
    /// <returns>An <see cref="XElement" /> containing the XML representation of the content base.</returns>
    private XElement SerializeContentBase(IContentBase contentBase, string? urlValue, string nodeName, bool published)
    {
        var xml = new XElement(
            nodeName,
            new XAttribute("id", contentBase.Id.ToInvariantString()),
            new XAttribute("key", contentBase.Key),
            new XAttribute("parentID", (contentBase.Level > 1 ? contentBase.ParentId : -1).ToInvariantString()),
            new XAttribute("level", contentBase.Level),
            new XAttribute("creatorID", contentBase.CreatorId.ToInvariantString()),
            new XAttribute("sortOrder", contentBase.SortOrder),
            new XAttribute("createDate", contentBase.CreateDate.ToString("s")),
            new XAttribute("updateDate", contentBase.UpdateDate.ToString("s")),
            new XAttribute("nodeName", contentBase.Name!),
            new XAttribute("urlName", urlValue!),
            new XAttribute("path", contentBase.Path),
            new XAttribute("isDoc", string.Empty));

        // Add culture specific node names
        foreach (var culture in contentBase.AvailableCultures)
        {
            xml.Add(new XAttribute("nodeName-" + culture, contentBase.GetCultureName(culture)!));
        }

        foreach (IProperty property in contentBase.Properties)
        {
            xml.Add(SerializeProperty(property, published));
        }

        return xml;
    }

    /// <summary>
    ///     Exports a property as <see cref="XElement" /> objects.
    /// </summary>
    /// <param name="property">The property to serialize.</param>
    /// <param name="published">Whether to serialize the published value.</param>
    /// <returns>A collection of <see cref="XElement" /> objects representing the property.</returns>
    private IEnumerable<XElement> SerializeProperty(IProperty property, bool published)
    {
        IPropertyType propertyType = property.PropertyType;

        // get the property editor for this property and let it convert it to the xml structure
        IDataEditor? propertyEditor = _propertyEditors[propertyType.PropertyEditorAlias];
        return propertyEditor == null
            ? Array.Empty<XElement>()
            : propertyEditor.GetValueEditor().ConvertDbToXml(property, published);
    }

    /// <summary>
    ///     Exports <see cref="IContent" /> item descendants recursively.
    /// </summary>
    /// <param name="children">The child content items to serialize.</param>
    /// <param name="xml">The parent XML element to add children to.</param>
    /// <param name="published">Whether to serialize the published version.</param>
    private void SerializeChildren(IEnumerable<IContent> children, XElement xml, bool published, Dictionary<int, ITemplate?> templateCache)
    {
        foreach (IContent child in children)
        {
            // add the child xml
            XElement childXml = Serialize(child, published, false, templateCache);
            xml.Add(childXml);

            const int pageSize = 500;
            var page = 0;
            var total = long.MaxValue;
            while (page * pageSize < total)
            {
                IEnumerable<IContent> grandChildren =
                    _contentService.GetPagedChildren(child.Id, page++, pageSize, out total, propertyAliases: null, filter: null, ordering: null);

                // recurse
                SerializeChildren(grandChildren, childXml, published, templateCache);
            }
        }
    }

    /// <summary>
    ///     Exports <see cref="IMedia" /> item descendants recursively.
    /// </summary>
    /// <param name="children">The child media items to serialize.</param>
    /// <param name="xml">The parent XML element to add children to.</param>
    /// <param name="onMediaItemSerialized">Optional callback invoked after each media item is serialized.</param>
    private void SerializeChildren(IEnumerable<IMedia> children, XElement xml, Action<IMedia, XElement>? onMediaItemSerialized)
    {
        foreach (IMedia child in children)
        {
            // add the child xml
            XElement childXml = Serialize(child, onMediaItemSerialized: onMediaItemSerialized);
            xml.Add(childXml);

            const int pageSize = 500;
            var page = 0;
            var total = long.MaxValue;
            while (page * pageSize < total)
            {
                IEnumerable<IMedia> grandChildren =
                    _mediaService.GetPagedChildren(child.Id, page++, pageSize, out total);

                // recurse
                SerializeChildren(grandChildren, childXml, onMediaItemSerialized);
            }
        }
    }

    /// <summary>
    ///     Serializes the configuration data for a data type to JSON.
    /// </summary>
    /// <param name="dataType">The data type whose configuration to serialize.</param>
    /// <returns>A JSON string representing the data type configuration.</returns>
    /// <remarks>
    ///     We have two properties containing configuration data:
    ///     <list type="number">
    ///         <item><description>ConfigurationData - a dictionary that contains all the configuration data stored as key/value pairs.</description></item>
    ///         <item><description>ConfigurationObject - a strongly typed object that represents the configuration data known to the server.</description></item>
    ///     </list>
    ///     To fully be able to restore the package, we need to serialize the full ConfigurationData dictionary, not
    ///     just the configuration properties known to the server.
    /// </remarks>
    private string SerializeDataTypeConfiguration(IDataType dataType) =>
        _configurationEditorJsonSerializer.Serialize(dataType.ConfigurationData);

    /// <summary>
    ///     Gets all ancestor containers of a given data type by walking up the container tree
    ///     using <see cref="IDataTypeContainerService"/>.
    /// </summary>
    /// <param name="dataType">The data type whose ancestor containers to retrieve.</param>
    /// <returns>The ancestor containers of the data type, ordered from root to nearest parent.</returns>
    private IEnumerable<EntityContainer> GetAncestorContainers(IDataType dataType)
    {
        var ancestors = new List<EntityContainer>();
        EntityContainer? parent = _dataTypeContainerService.GetParentAsync(dataType).GetAwaiter().GetResult();
        while (parent is not null)
        {
            ancestors.Add(parent);
            parent = _dataTypeContainerService.GetParentAsync(parent).GetAwaiter().GetResult();
        }

        // Reverse to go from root to closest ancestor (matches the previous ordering by Level).
        ancestors.Reverse();
        return ancestors;
    }

    private async Task<IReadOnlyList<EntityContainer>> GetAncestorContainersAsync(IElement element)
    {
        var ancestors = new List<EntityContainer>();
        EntityContainer? parent = await _elementContainerService.GetParentAsync(element);
        while (parent is not null)
        {
            ancestors.Add(parent);
            parent = await _elementContainerService.GetParentAsync(parent);
        }

        // Reverse to go from root to closest ancestor.
        ancestors.Reverse();
        return ancestors;
    }
}
