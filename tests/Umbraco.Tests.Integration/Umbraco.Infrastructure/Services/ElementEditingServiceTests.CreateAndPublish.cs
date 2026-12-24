using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

public partial class ElementEditingServiceTests
{
    [Test]
    public async Task Can_CreateAndPublish_Invariant_Element()
    {
        var elementType = await CreateInvariantElementType();

        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Variants =
            [
                new VariantModel { Name = "Test Create And Publish" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title" },
                new PropertyValueModel { Alias = "text", Value = "The text" }
            ],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        VerifyCreateAndPublish(result.Result.Content);

        // re-get and re-test
        VerifyCreateAndPublish(await ElementEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreateAndPublish(IElement? element)
        {
            Assert.That(element, Is.Not.Null);
            Assert.That(element.HasIdentity, Is.True);
            Assert.That(element.Published, Is.True);
            Assert.That(element.Name, Is.EqualTo("Test Create And Publish"));
            Assert.That(element.GetValue<string>("title", published: true), Is.EqualTo("The title"));
            Assert.That(element.GetValue<string>("text", published: true), Is.EqualTo("The text"));
        }
    }

    [Test]
    public async Task Can_CreateAndPublish_Culture_Variant_All_Cultures()
    {
        var elementType = await CreateVariantElementType();

        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The English Title", Culture = "en-US" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The Danish Title", Culture = "da-DK" }
            ],
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English Name" },
                new VariantModel { Culture = "da-DK", Name = "Danish Name" }
            ],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US", "da-DK" }, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        VerifyCreateAndPublish(result.Result.Content);

        // re-get and re-test
        VerifyCreateAndPublish(await ElementEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreateAndPublish(IElement? element)
        {
            Assert.That(element, Is.Not.Null);
            Assert.That(element.Published, Is.True);
            Assert.That(element.IsCulturePublished("en-US"), Is.True);
            Assert.That(element.IsCulturePublished("da-DK"), Is.True);
            Assert.That(element.GetCultureName("en-US"), Is.EqualTo("English Name"));
            Assert.That(element.GetCultureName("da-DK"), Is.EqualTo("Danish Name"));
            Assert.That(element.GetValue<string>("invariantTitle"), Is.EqualTo("The Invariant Title"));
            Assert.That(element.GetValue<string>("variantTitle", "en-US", published: true), Is.EqualTo("The English Title"));
            Assert.That(element.GetValue<string>("variantTitle", "da-DK", published: true), Is.EqualTo("The Danish Title"));
        }
    }

    [Test]
    public async Task Can_CreateAndPublish_Culture_Variant_Single_Culture()
    {
        var elementType = await CreateVariantElementType();

        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The English Title", Culture = "en-US" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The Danish Title", Culture = "da-DK" }
            ],
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English Name" },
                new VariantModel { Culture = "da-DK", Name = "Danish Name" }
            ],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US" }, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        VerifyCreateAndPublish(result.Result.Content);

        // re-get and re-test
        VerifyCreateAndPublish(await ElementEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreateAndPublish(IElement? element)
        {
            Assert.That(element, Is.Not.Null);
            Assert.That(element.IsCulturePublished("en-US"), Is.True);
            Assert.That(element.IsCulturePublished("da-DK"), Is.False);

            // both values should still be saved
            Assert.That(element.GetValue<string>("variantTitle", "en-US", published: true), Is.EqualTo("The English Title"));
            Assert.That(element.GetValue<string>("variantTitle", "da-DK"), Is.EqualTo("The Danish Title"));
        }
    }

    [Test]
    public async Task Cannot_CreateAndPublish_Invariant_Without_Variants()
    {
        var elementType = await CreateInvariantElementType();

        // An invariant content type requires exactly one invariant variant (which carries the name);
        // supplying no variants is therefore a variance mismatch.
        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value" }
            ],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(
            result.Status.ContentEditingOperationStatus,
            Is.EqualTo(ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch),
            "Creating an invariant element without any variants should fail with a variance mismatch.");
    }

    [Test]
    public async Task Cannot_CreateAndPublish_Without_Content_Type()
    {
        var createModel = new ElementCreateModel
        {
            ContentTypeKey = Guid.NewGuid(),
            ParentKey = null,
            Variants =
            [
                new VariantModel { Name = "Test" }
            ],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.ContentTypeNotFound));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Invalid_Property_Values()
    {
        var elementType = await CreateVariantElementType();

        // "variantTitle" is mandatory, so publishing is rejected while saving is not
        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Variants = [new VariantModel { Culture = "en-US", Name = "English Name" }],
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" },
                new PropertyValueModel { Alias = "variantTitle", Value = null, Culture = "en-US" }
            ],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US" }, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.Success));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.EqualTo(ContentPublishingOperationStatus.ContentInvalid));
            Assert.That(result.Result.InvalidPropertyAliases.ToArray(), Is.EqualTo(new[] { "variantTitle" }));
        });

        var created = await ElementEditingService.GetAsync(result.Result.Content!.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.GetCultureName("en-US"), Is.EqualTo("English Name"));
            Assert.That(created.IsCulturePublished("en-US"), Is.False);
            Assert.That(created.GetValue<string>("invariantTitle"), Is.EqualTo("The Invariant Title"));
        });
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Cultures_For_An_Invariant_Element_Type()
    {
        var elementType = await CreateInvariantElementType();

        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Variants = [new VariantModel { Name = "The Element" }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US" }, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });
    }

    [TestCase("*")]
    [TestCase("zz-ZZ")]
    public async Task Cannot_CreateAndPublish_With_An_Invalid_Culture_To_Publish(string culture)
    {
        var elementType = await CreateVariantElementType();

        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Variants = [new VariantModel { Culture = "en-US", Name = "English Name" }],
            Properties = [new PropertyValueModel { Alias = "variantTitle", Value = "The English Title", Culture = "en-US" }],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { culture }, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.InvalidCulture));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_An_Over_Long_Name()
    {
        var elementType = await CreateInvariantElementType();

        var createModel = new ElementCreateModel
        {
            ContentTypeKey = elementType.Key,
            ParentKey = null,
            Variants = [new VariantModel { Name = new string('x', Constants.Validation.MaxNameLength + 1) }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ElementEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.InvalidName));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });
    }
}
