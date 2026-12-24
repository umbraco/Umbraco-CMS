using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

public partial class ContentEditingServiceTests
{
    [Test]
    public async Task Can_CreateAndPublish_Invariant_Content()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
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

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        VerifyCreateAndPublish(result.Result.Content);

        // re-get and re-test
        VerifyCreateAndPublish(await ContentEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreateAndPublish(IContent? content)
        {
            Assert.That(content, Is.Not.Null);
            Assert.That(content.HasIdentity, Is.True);
            Assert.That(content.Published, Is.True);
            Assert.That(content.Name, Is.EqualTo("Test Create And Publish"));
            Assert.That(content.GetValue<string>("title", published: true), Is.EqualTo("The title"));
            Assert.That(content.GetValue<string>("text", published: true), Is.EqualTo("The text"));
        }
    }

    [Test]
    public async Task Can_CreateAndPublish_Culture_Variant_All_Cultures()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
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

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US", "da-DK" }, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        VerifyCreateAndPublish(result.Result.Content);

        // re-get and re-test
        VerifyCreateAndPublish(await ContentEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreateAndPublish(IContent? content)
        {
            Assert.That(content, Is.Not.Null);
            Assert.That(content.Published, Is.True);
            Assert.That(content.IsCulturePublished("en-US"), Is.True);
            Assert.That(content.IsCulturePublished("da-DK"), Is.True);
            Assert.That(content.GetCultureName("en-US"), Is.EqualTo("English Name"));
            Assert.That(content.GetCultureName("da-DK"), Is.EqualTo("Danish Name"));
            Assert.That(content.GetValue<string>("invariantTitle"), Is.EqualTo("The Invariant Title"));
            Assert.That(content.GetValue<string>("variantTitle", "en-US", published: true), Is.EqualTo("The English Title"));
            Assert.That(content.GetValue<string>("variantTitle", "da-DK", published: true), Is.EqualTo("The Danish Title"));
        }
    }

    [Test]
    public async Task Can_CreateAndPublish_Culture_Variant_Single_Culture()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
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

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US" }, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);
        VerifyCreateAndPublish(result.Result.Content);

        // re-get and re-test
        VerifyCreateAndPublish(await ContentEditingService.GetAsync(result.Result.Content!.Key));

        void VerifyCreateAndPublish(IContent? content)
        {
            Assert.That(content, Is.Not.Null);
            Assert.That(content.IsCulturePublished("en-US"), Is.True);
            Assert.That(content.IsCulturePublished("da-DK"), Is.False);

            // both values should still be saved
            Assert.That(content.GetValue<string>("variantTitle", "en-US", published: true), Is.EqualTo("The English Title"));
            Assert.That(content.GetValue<string>("variantTitle", "da-DK"), Is.EqualTo("The Danish Title"));
        }
    }

    [Test]
    public async Task Can_CreateAndPublish_With_Template()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            TemplateKey = template.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "With Template" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title" },
                new PropertyValueModel { Alias = "bodyText", Value = "The body" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        var content = result.Result.Content!;
        Assert.That(content.Published, Is.True);
        Assert.That(content.TemplateId, Is.EqualTo(template.Id));
    }

    [Test]
    public async Task Can_CreateAndPublish_With_Explicit_Key()
    {
        var contentType = await CreateInvariantContentType();
        var explicitKey = Guid.NewGuid();

        var createModel = new ContentCreateModel
        {
            Key = explicitKey,
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Explicit Key" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        var content = result.Result.Content!;
        Assert.That(content.Published, Is.True);
        Assert.That(content.Key, Is.EqualTo(explicitKey));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_Without_Content_Type()
    {
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = Guid.NewGuid(),
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.ContentTypeNotFound));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Non_Existing_Parent()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Guid.NewGuid(),
            Variants =
            [
                new VariantModel { Name = "Test" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.ParentNotFound));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Non_Existing_Template()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            TemplateKey = Guid.NewGuid(),
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.TemplateNotFound));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Disallowed_Template()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        // content type without allowed templates
        var contentType = ContentTypeBuilder.CreateBasicContentType();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            TemplateKey = template.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.TemplateNotAllowed));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_Invariant_Without_Name()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Invalid_Culture()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "Invariant" },
                new PropertyValueModel { Alias = "variantTitle", Value = "English", Culture = "en-us" }
            ],
            Variants =
            [
                new VariantModel { Culture = "en-us", Name = "English" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.InvalidCulture));
    }

    [Test]
    public async Task Cannot_CreateAndPublish_Under_Unpublished_Parent()
    {
        var contentType = await CreateTextPageContentTypeAsync();
        var (root, _) = await CreateRootAndChildAsync(contentType);
        Assert.That(root.Published, Is.False);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = root.Key,
            Variants = [new VariantModel { Name = "The Grandchild" }],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.Success));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.EqualTo(ContentPublishingOperationStatus.PathNotPublished));
        });

        // the save is part of the same operation, so the document exists even though it could not be published
        var created = await ContentEditingService.GetAsync(result.Result.Content!.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("The Grandchild"));
            Assert.That(created.Published, Is.False);
        });
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Invalid_Property_Values()
    {
        var contentType = await CreateInvariantContentType();

        // "title" is mandatory, so publishing is rejected while saving is not
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = "The Page" }],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = null },
                new PropertyValueModel { Alias = "text", Value = "The text" }
            ],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.Success));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.EqualTo(ContentPublishingOperationStatus.ContentInvalid));

            // the reason the publish was rejected must reach the caller, both as aliases and as validation errors
            Assert.That(result.Result.InvalidPropertyAliases.ToArray(), Is.EqualTo(new[] { "title" }));
            Assert.That(result.Result.ValidationResult.ValidationErrors, Is.Not.Empty);
            Assert.That(result.Result.ValidationResult.ValidationErrors.Any(error => error.Alias == "title"), Is.True);
        });

        var created = await ContentEditingService.GetAsync(result.Result.Content!.Key);
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created.Name, Is.EqualTo("The Page"));
            Assert.That(created.Published, Is.False);
            Assert.That(created.GetValue<string>("text"), Is.EqualTo("The text"));
        });
    }

    [Test]
    public async Task Cannot_CreateAndPublish_When_Saving_Notification_Is_Cancelled()
    {
        var contentType = await CreateInvariantContentType();
        ContentEditingNotificationHandler.SavingContent = notification => notification.Cancel = true;

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = "The Page" }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.CancelledByNotification));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });

        // nothing was persisted, so the outcome belongs to the save rather than the publish
        Assert.That(await ContentEditingService.GetAsync(result.Result.Content!.Key), Is.Null);
    }

    [Test]
    public async Task Cannot_CreateAndPublish_When_Publishing_Notification_Is_Cancelled()
    {
        var contentType = await CreateInvariantContentType();
        ContentEditingNotificationHandler.PublishingContent = notification => notification.Cancel = true;

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = "The Page" }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            // the publishing notification is raised before the document is persisted, so a cancel here loses the
            // save too - which is why both cancel points report against the editing status
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.CancelledByNotification));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });

        Assert.That(await ContentEditingService.GetAsync(result.Result.Content!.Key), Is.Null);
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_Cultures_For_An_Invariant_Content_Type()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = "The Page" }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "en-US" }, Constants.Security.SuperUserKey);

        // Cultures cannot be published for an invariant content type. The publish is never attempted, so the outcome
        // belongs to the save - reported rather than surfacing as an unknown error.
        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_A_Wildcard_Culture()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Culture = "en-US", Name = "English" }],
            Properties = [new PropertyValueModel { Alias = "variantTitle", Value = "English title", Culture = "en-US" }],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "*" }, Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.InvalidCulture));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });
    }

    [Test]
    public async Task Cannot_CreateAndPublish_With_An_Unconfigured_Culture()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Culture = "en-US", Name = "English" }],
            Properties = [new PropertyValueModel { Alias = "variantTitle", Value = "English title", Culture = "en-US" }],
        };

        // publishing a culture that is not a configured language would otherwise silently publish nothing
        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string> { "zz-ZZ" }, Constants.Security.SuperUserKey);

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
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = new string('x', 256) }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ContentEditingService.CreateAndPublishAsync(createModel, new HashSet<string>(), Constants.Security.SuperUserKey);

        Assert.That(result.Success, Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status.ContentEditingOperationStatus, Is.EqualTo(ContentEditingOperationStatus.InvalidName));
            Assert.That(result.Status.ContentPublishingOperationStatus, Is.Null);
        });
    }
}
