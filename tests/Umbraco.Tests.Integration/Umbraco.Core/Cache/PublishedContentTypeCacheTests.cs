using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentTypeEditing;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.TestHelpers;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Cache;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class PublishedContentTypeCacheTests : UmbracoIntegrationTestWithContentEditing
{
    protected override void CustomTestSetup(IUmbracoBuilder builder) => builder.AddUmbracoHybridCache();

    private IPublishedContentTypeCache PublishedContentTypeCache => GetRequiredService<IPublishedContentTypeCache>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    [Test]
    public async Task Can_Get_Published_DocumentType_By_Key()
    {
        // Act
        var contentType = PublishedContentTypeCache.Get(PublishedItemType.Content, ContentType.Key);

        // Assert
        Assert.That(contentType, Is.Not.Null);
    }

    [Test]
    public async Task Can_Get_Updated_Published_DocumentType_By_Key()
    {
        // Arrange
        var contentType = PublishedContentTypeCache.Get(PublishedItemType.Content, Textpage.ContentTypeKey);
        Assert.That(contentType, Is.Not.Null);
        Assert.That(ContentType.PropertyTypes.Count(), Is.EqualTo(1));

        // Update the content type
        var updateModel = ContentTypeUpdateHelper.CreateContentTypeUpdateModel(ContentType);
        updateModel.Properties = new List<ContentTypePropertyTypeModel>();
        await ContentTypeEditingService.UpdateAsync(ContentType, updateModel, Constants.Security.SuperUserKey);

        // Act
        var updatedContentType = PublishedContentTypeCache.Get(PublishedItemType.Content, ContentType.Key);

        // Assert
        Assert.That(updatedContentType, Is.Not.Null);
        Assert.That(updatedContentType.PropertyTypes.Count(), Is.EqualTo(0));
    }

    [Test]
    public async Task Published_DocumentType_Gets_Deleted()
    {
        var contentType = PublishedContentTypeCache.Get(PublishedItemType.Content, ContentType.Key);
        Assert.That(contentType, Is.Not.Null);

        await ContentTypeService.DeleteAsync(contentType.Key, Constants.Security.SuperUserKey);
        Assert.Catch(() => PublishedContentTypeCache.Get(PublishedItemType.Content, ContentType.Key));
    }

    [Test]
    public async Task Can_Get_Updated_Published_ElementType_By_Alias_When_Looked_Up_As_Content()
    {
        // Arrange — create an element type and prime the cache via Get(Content, alias),
        // exercising the case where the requested itemType differs from the type's actual ItemType.
        IContentType element = await CreateElementTypeAsync("myElementContent");

        IPublishedContentType initial = PublishedContentTypeCache.Get(PublishedItemType.Content, element.Alias);
        Assert.That(initial.PropertyTypes.Count(), Is.EqualTo(1));

        // Act — add a property and save; the save should invalidate the primed cache entry.
        await AddPropertyAndSaveAsync(element, "extra");
        IPublishedContentType updated = PublishedContentTypeCache.Get(PublishedItemType.Content, element.Alias);

        // Assert
        Assert.That(updated.PropertyTypes.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Can_Get_Updated_Published_ElementType_By_Alias_When_Looked_Up_As_Element()
    {
        // Arrange — create an element type and prime the cache via Get(Element, alias),
        // the natural lookup shape for an element type.
        IContentType element = await CreateElementTypeAsync("myElementElement");

        IPublishedContentType initial = PublishedContentTypeCache.Get(PublishedItemType.Element, element.Alias);
        Assert.That(initial.PropertyTypes.Count(), Is.EqualTo(1));

        // Act — add a property and save; the save should invalidate the primed cache entry, and
        // the next Get must successfully resolve an element type via the alias overload.
        await AddPropertyAndSaveAsync(element, "extra");
        IPublishedContentType updated = PublishedContentTypeCache.Get(PublishedItemType.Element, element.Alias);

        // Assert
        Assert.That(updated.PropertyTypes.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Can_Get_Published_ElementType_By_Id_When_Looked_Up_As_Element()
    {
        // Arrange — element type fetched on a cold cache via the int overload, exercising
        // Element handling in Get(PublishedItemType, int).
        IContentType element = await CreateElementTypeAsync("myElementById");

        // Act
        IPublishedContentType byId = PublishedContentTypeCache.Get(PublishedItemType.Element, element.Id);

        // Assert
        Assert.That(byId, Is.Not.Null);
        Assert.That(byId.ItemType, Is.EqualTo(PublishedItemType.Element));
        Assert.That(byId.Alias, Is.EqualTo(element.Alias));
    }

    [Test]
    public async Task ClearByDataTypeId_Removes_Element_Type_Looked_Up_As_Content()
    {
        // Arrange — element type whose property uses a data type, primed via Get(Content, alias)
        // so the alias-keyed entry uses the requested itemType prefix rather than the type's own.
        IContentType element = await CreateElementTypeAsync("myDataTypeElement");
        int dataTypeId = element.PropertyTypes.First().DataTypeId;

        IPublishedContentType primed = PublishedContentTypeCache.Get(PublishedItemType.Content, element.Alias);
        Assert.That(primed, Is.Not.Null);

        // Act — clearing by data-type id must remove every alias-keyed entry pointing at the
        // affected content type, regardless of which itemType prefix was used to insert it.
        PublishedContentTypeCache.ClearByDataTypeId(dataTypeId);
        IPublishedContentType after = PublishedContentTypeCache.Get(PublishedItemType.Content, element.Alias);

        // Assert — a fresh instance signals the cache was invalidated rather than re-served,
        // and the freshly loaded type should be structurally equivalent to the one that was cached.
        Assert.That(ReferenceEquals(primed, after), Is.False);
        Assert.That(after.PropertyTypes.Count(), Is.EqualTo(primed.PropertyTypes.Count()));
    }

    [Test]
    public async Task Published_Child_Type_Exposes_Property_From_Composition_On_Inherited_Parent()
    {
        // A composition that carries a "title" property.
        var composition = (await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateSimpleContentType("composition", "Composition"),
            Constants.Security.SuperUserKey)).Result;

        // A parent that already has the composition applied, and a child that inherits from it.
        var parentModel = ContentTypeEditingBuilder.CreateBasicContentType("parent", "Parent");
        parentModel.Compositions = [new Composition { CompositionType = CompositionType.Composition, Key = composition.Key }];
        var parent = (await ContentTypeEditingService.CreateAsync(parentModel, Constants.Security.SuperUserKey)).Result!;

        var childModel = ContentTypeEditingBuilder.CreateBasicContentType("child", "Child");
        childModel.Compositions = [new Composition { CompositionType = CompositionType.Inheritance, Key = parent.Key }];
        var child = (await ContentTypeEditingService.CreateAsync(childModel, Constants.Security.SuperUserKey)).Result!;

        // The published child exposes the composition's "title" property, inherited through its parent.
        var publishedChild = PublishedContentTypeCache.Get(PublishedItemType.Content, child.Key);
        Assert.That(publishedChild, Is.Not.Null);
        Assert.That(publishedChild.PropertyTypes.Any(p => p.Alias == "title"), Is.True);
    }

    [Test]
    public async Task Published_Child_Type_Reflects_Composition_Added_To_Inherited_Parent_After_Caching()
    {
        // A parent with no properties, inherited by a child.
        var parent = (await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateBasicContentType("parent", "Parent"),
            Constants.Security.SuperUserKey)).Result;

        var childModel = ContentTypeEditingBuilder.CreateBasicContentType("child", "Child");
        childModel.Compositions = [new Composition { CompositionType = CompositionType.Inheritance, Key = parent.Key }];
        var child = (await ContentTypeEditingService.CreateAsync(childModel, Constants.Security.SuperUserKey)).Result;

        // Prime the published content type cache for the child; it does not expose "title" yet.
        var before = PublishedContentTypeCache.Get(PublishedItemType.Content, child.Key);
        Assert.That(before.PropertyTypes.Any(p => p.Alias == "title"), Is.False, "precondition: child should not yet expose 'title'");

        // Add a composition carrying "title" to the (already inherited-from) parent.
        var composition = (await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateSimpleContentType("composition", "Composition"),
            Constants.Security.SuperUserKey)).Result;
        var updateModel = ContentTypeUpdateHelper.CreateContentTypeUpdateModel(parent);
        updateModel.Compositions = [new Composition { CompositionType = CompositionType.Composition, Key = composition.Key }];
        var result = await ContentTypeEditingService.UpdateAsync(parent, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        // Adding the composition to the parent must invalidate the cached published content type of the
        // inheriting child, so the child now exposes the property it inherits through the parent's composition.
        var after = PublishedContentTypeCache.Get(PublishedItemType.Content, child.Key);
        Assert.That(
            after.PropertyTypes.Any(p => p.Alias == "title"),
            Is.True,
            "child published content type should pick up the property composed onto its inherited-from parent");
    }

    [Test]
    public async Task Published_Composing_Type_Reflects_Property_Added_To_Composition_After_Caching()
    {
        // A composition, applied to a composing content type.
        var composition = (await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateSimpleContentType("composition", "Composition"),
            Constants.Security.SuperUserKey)).Result!;

        var composingModel = ContentTypeEditingBuilder.CreateBasicContentType("composing", "Composing");
        composingModel.Compositions = [new Composition { CompositionType = CompositionType.Composition, Key = composition.Key }];
        var composing = (await ContentTypeEditingService.CreateAsync(composingModel, Constants.Security.SuperUserKey)).Result!;

        // Prime the published content type cache for the composing type; it does not expose "subtitle" yet.
        var before = PublishedContentTypeCache.Get(PublishedItemType.Content, composing.Key);
        Assert.That(before.PropertyTypes.Any(p => p.Alias == "subtitle"), Is.False, "precondition: composing type should not yet expose 'subtitle'");

        // Add a "subtitle" property to the composition.
        await AddPropertyAndSaveAsync(composition, "subtitle");

        // Adding the property must invalidate the cached published content type of the composing type, so it
        // now exposes the property it gains through the composition.
        var after = PublishedContentTypeCache.Get(PublishedItemType.Content, composing.Key);
        Assert.That(
            after.PropertyTypes.Any(p => p.Alias == "subtitle"),
            Is.True,
            "composing published content type should pick up the property added to its composition");
    }

    [Test]
    public async Task Published_Descendant_Type_Reflects_Property_Added_Further_Up_The_Inheritance_Chain_After_Caching()
    {
        // Root <- Middle <- Leaf, each inheriting from the one before.
        var root = (await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateSimpleContentType("root", "Root"),
            Constants.Security.SuperUserKey)).Result!;

        var middleModel = ContentTypeEditingBuilder.CreateBasicContentType("middle", "Middle");
        middleModel.Compositions = [new Composition { CompositionType = CompositionType.Inheritance, Key = root.Key }];
        var middle = (await ContentTypeEditingService.CreateAsync(middleModel, Constants.Security.SuperUserKey)).Result!;

        var leafModel = ContentTypeEditingBuilder.CreateBasicContentType("leaf", "Leaf");
        leafModel.Compositions = [new Composition { CompositionType = CompositionType.Inheritance, Key = middle.Key }];
        var leaf = (await ContentTypeEditingService.CreateAsync(leafModel, Constants.Security.SuperUserKey)).Result!;

        // Prime the published content type cache for the leaf; it does not expose "subtitle" yet.
        var before = PublishedContentTypeCache.Get(PublishedItemType.Content, leaf.Key);
        Assert.That(before.PropertyTypes.Any(p => p.Alias == "subtitle"), Is.False, "precondition: leaf should not yet expose 'subtitle'");

        // Add a "subtitle" property two levels up.
        await AddPropertyAndSaveAsync(root, "subtitle");

        // The refresh has to reach the whole closure of deriving types, not just the direct one.
        var after = PublishedContentTypeCache.Get(PublishedItemType.Content, leaf.Key);
        Assert.That(
            after.PropertyTypes.Any(p => p.Alias == "subtitle"),
            Is.True,
            "leaf published content type should pick up the property added to the root of its inheritance chain");
    }

    [Test]
    public async Task Published_Composing_Type_Reflects_Alias_Changed_On_Composition_After_Caching()
    {
        // A composition, applied to a composing content type.
        var composition = (await ContentTypeEditingService.CreateAsync(
            ContentTypeEditingBuilder.CreateSimpleContentType("composition", "Composition"),
            Constants.Security.SuperUserKey)).Result!;

        var composingModel = ContentTypeEditingBuilder.CreateBasicContentType("composing", "Composing");
        composingModel.Compositions = [new Composition { CompositionType = CompositionType.Composition, Key = composition.Key }];
        var composing = (await ContentTypeEditingService.CreateAsync(composingModel, Constants.Security.SuperUserKey)).Result!;

        // Prime the published content type cache for the composing type; it reports the composition's current alias.
        var before = PublishedContentTypeCache.Get(PublishedItemType.Content, composing.Key);
        Assert.That(before.CompositionAliases, Does.Contain("composition"), "precondition: composing type should report the original composition alias");

        // Rename the composition.
        var updateModel = ContentTypeUpdateHelper.CreateContentTypeUpdateModel(composition);
        updateModel.Alias = "renamedComposition";
        var result = await ContentTypeEditingService.UpdateAsync(composition, updateModel, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True, result.Status.ToString());

        // A published content type's composition aliases are resolved recursively from its compositions, so the
        // composing type has to be refreshed for IPublishedContent.IsComposedOf to report the new alias.
        var after = PublishedContentTypeCache.Get(PublishedItemType.Content, composing.Key);
        Assert.Multiple(() =>
        {
            Assert.That(after.CompositionAliases, Does.Contain("renamedComposition"), "composing published content type should report the new composition alias");
            Assert.That(after.CompositionAliases.Contains("composition"), Is.False, "composing published content type should no longer report the old composition alias");
        });
    }

    private async Task<IContentType> CreateElementTypeAsync(string alias)
    {
        ContentTypeCreateModel createModel = ContentTypeEditingBuilder.CreateElementType(alias, alias);
        var attempt = await ContentTypeEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.That(attempt.Success, Is.True);
        return attempt.Result!;
    }

    private async Task AddPropertyAndSaveAsync(IContentType element, string newPropertyAlias)
    {
        ContentTypeUpdateModel updateModel = ContentTypeUpdateHelper.CreateContentTypeUpdateModel(element);
        var properties = updateModel.Properties.ToList();
        properties.Add(new ContentTypePropertyTypeModel
        {
            Alias = newPropertyAlias,
            Name = newPropertyAlias,
            DataTypeKey = Constants.DataTypes.Guids.TextstringGuid,
            ContainerKey = updateModel.Containers.First().Key,
        });
        updateModel.Properties = properties;

        var updateAttempt = await ContentTypeEditingService.UpdateAsync(element, updateModel, Constants.Security.SuperUserKey);
        Assert.That(updateAttempt.Success, Is.True);
    }
}
