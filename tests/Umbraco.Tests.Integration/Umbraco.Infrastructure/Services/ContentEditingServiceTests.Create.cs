using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services.Filters;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

public partial class ContentEditingServiceTests
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Create_At_Root(bool allowedAtRoot)
        => await Test_Can_Create_At_Root(allowedAtRoot, allowedAtRoot);

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureContentTypeFilterToAllowTextPageAtRoot))]
    public async Task Can_Create_At_Root_With_Content_Type_Filter() =>

        // Verifies that when allowed at root, the content can be created if not filtered out by a content type filter.
        await Test_Can_Create_At_Root(true, true);

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureContentTypeFilterToDisallowTextPageAtRoot))]
    public async Task Cannot_Create_At_Root_With_Content_Type_Filter() =>

        // Verifies that when allowed at root, the content cannot be created if filtered out by a content type filter.
        await Test_Can_Create_At_Root(true, false);

    public static void ConfigureContentTypeFilterToAllowTextPageAtRoot(IUmbracoBuilder builder)
        => builder.ContentTypeFilters()
            .Append<ContentTypeFilterForAllowedTextPageAtRoot>();

    public static void ConfigureContentTypeFilterToDisallowTextPageAtRoot(IUmbracoBuilder builder)
        => builder.ContentTypeFilters()
            .Append<ContentTypeFilterForDisallowedTextPageAtRoot>();

    private class ContentTypeFilterForAllowedTextPageAtRoot : ContentTypeFilterForTextPageAtRoot
    {
        public ContentTypeFilterForAllowedTextPageAtRoot()
            : base(true)
        {
        }
    }

    private class ContentTypeFilterForDisallowedTextPageAtRoot : ContentTypeFilterForTextPageAtRoot
    {
        public ContentTypeFilterForDisallowedTextPageAtRoot()
            : base(false)
        {
        }
    }

    private abstract class ContentTypeFilterForTextPageAtRoot : IContentTypeFilter
    {
        private readonly bool _allowed;

        protected ContentTypeFilterForTextPageAtRoot(bool allowed) => _allowed = allowed;

        public Task<IEnumerable<TItem>> FilterAllowedAtRootAsync<TItem>(IEnumerable<TItem> contentTypes)
            where TItem : IContentTypeComposition
            => Task.FromResult(contentTypes.Where(x => (_allowed && x.Alias == "textPage") || (!_allowed && x.Alias != "textPage")));
    }

    private async Task Test_Can_Create_At_Root(bool allowedAtRoot, bool expectSuccess)
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);
        contentType.AllowedAsRoot = allowedAtRoot;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            TemplateKey = template.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value" },
                new PropertyValueModel { Alias = "bodyText", Value = "The body text"  }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        if (expectSuccess)
        {
            Assert.IsTrue(result.Success);
            Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
            VerifyCreate(result.Result.Content);

            // re-get and re-test
            VerifyCreate(await ContentEditingService.GetAsync(result.Result.Content!.Key));

            void VerifyCreate(IContent? createdContent)
            {
                Assert.IsNotNull(createdContent);
                Assert.AreNotEqual(Guid.Empty, createdContent.Key);
                Assert.IsTrue(createdContent.HasIdentity);
                Assert.AreEqual("Test Create", createdContent.Name);
                Assert.AreEqual("The title value", createdContent.GetValue<string>("title"));
                AssertBodyTextEquals("The body text", createdContent);
            }
        }
        else
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(ContentEditingOperationStatus.NotAllowed, result.Status);
            Assert.IsNotNull(result.Result);
            Assert.IsNull(result.Result.Content);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Create_As_Child(bool allowedAsChild)
        => await Test_Can_Create_As_Child(allowedAsChild, allowedAsChild);

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureContentTypeFilterToAllowTextPageAsChild))]
    public async Task Can_Create_As_Child_With_Content_Type_Filter() =>

        // Verifies that when allowed as a child, the content can be created if not filtered out by a content type filter.
        await Test_Can_Create_As_Child(true, true);

    [Test]
    [ConfigureBuilder(ActionName = nameof(ConfigureContentTypeFilterToDisallowTextPageAsChild))]
    public async Task Cannot_Create_As_Child_With_Content_Type_Filter() =>

        // Verifies that when allowed as a child, the content cannot be created if filtered out by a content type filter.
        await Test_Can_Create_As_Child(true, false);

    public static void ConfigureContentTypeFilterToAllowTextPageAsChild(IUmbracoBuilder builder)
        => builder.ContentTypeFilters()
            .Append<ContentTypeFilterForAllowedTextPageAsChild>();

    public static void ConfigureContentTypeFilterToDisallowTextPageAsChild(IUmbracoBuilder builder)
        => builder.ContentTypeFilters()
            .Append<ContentTypeFilterForDisallowedTextPageAsChild>();

    private class ContentTypeFilterForAllowedTextPageAsChild : ContentTypeFilterForTextPageAsChild
    {
        public ContentTypeFilterForAllowedTextPageAsChild()
            : base(true)
        {
        }
    }

    private class ContentTypeFilterForDisallowedTextPageAsChild : ContentTypeFilterForTextPageAsChild
    {
        public ContentTypeFilterForDisallowedTextPageAsChild()
            : base(false)
        {
        }
    }

    private abstract class ContentTypeFilterForTextPageAsChild : IContentTypeFilter
    {
        private readonly bool _allowed;

        protected ContentTypeFilterForTextPageAsChild(bool allowed) => _allowed = allowed;

        public Task<IEnumerable<ContentTypeSort>> FilterAllowedChildrenAsync(IEnumerable<ContentTypeSort> contentTypes, Guid parentContentTypeKey, Guid? parentContentKey)
            => Task.FromResult(contentTypes.Where(x => (_allowed && x.Alias == "textPage") || (!_allowed && x.Alias != "textPage")));
    }

    private async Task Test_Can_Create_As_Child(bool allowedAsChild, bool expectSuccess)
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var childContentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);
        childContentType.AllowedAsRoot = false;
        await ContentTypeService.CreateAsync(childContentType, Constants.Security.SuperUserKey);

        var rootContentType = ContentTypeBuilder.CreateBasicContentType();
        rootContentType.AllowedAsRoot = true;
        if (allowedAsChild)
        {
            rootContentType.AllowedContentTypes = new[]
            {
                new ContentTypeSort(childContentType.Key, 1, childContentType.Alias)
            };
        }
        await ContentTypeService.CreateAsync(rootContentType, Constants.Security.SuperUserKey);

        var rootKey = (await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = rootContentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants =
                [
                    new VariantModel { Name = "Root" }
                ],
            },
            Constants.Security.SuperUserKey)).Result.Content!.Key;

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = childContentType.Key,
            TemplateKey = template.Key,
            ParentKey = rootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create Child" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The child title value"  },
                new PropertyValueModel { Alias = "bodyText", Value = "The child body text"  }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        if (expectSuccess)
        {
            Assert.IsTrue(result.Success);
            Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);

            var createdContent = result.Result.Content;
            Assert.NotNull(createdContent);
            Assert.AreNotEqual(Guid.Empty, createdContent.Key);
            Assert.IsTrue(createdContent.HasIdentity);
            Assert.AreEqual("Test Create Child", createdContent.Name);
            Assert.AreEqual("The child title value", createdContent.GetValue<string>("title"));
            AssertBodyTextEquals("The child body text", createdContent);
        }
        else
        {
            Assert.IsFalse(result.Success);
            Assert.AreEqual(ContentEditingOperationStatus.NotAllowed, result.Status);
            Assert.IsNotNull(result.Result);
            Assert.IsNull(result.Result.Content);
        }
    }

    [Test]
    public async Task Can_Create_Without_Template()
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value"  }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsTrue(result.Result.Content!.HasIdentity);
        Assert.AreEqual("The title value", result.Result.Content!.GetValue<string>("title"));
    }

    [Test]
    public async Task Can_Create_Without_Properties()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsTrue(result.Result.Content!.HasIdentity);
        Assert.AreEqual(null, result.Result.Content!.GetValue<string>("title"));
        Assert.AreEqual(null, result.Result.Content!.GetValue<string>("bodyText"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Can_Create_With_Property_Validation(bool addValidProperties)
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

        var contentType = ContentTypeBuilder.CreateTextPageContentType(defaultTemplateId: template.Id);
        contentType.PropertyTypes.First(pt => pt.Alias == "title").Mandatory = true;
        contentType.PropertyTypes.First(pt => pt.Alias == "keywords").ValidationRegExp = "^\\d*$";
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var titleValue = addValidProperties ? "The title value" : null;
        var keywordsValue = addValidProperties ? "12345" : "This is not a number";
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
            Properties = new[]
            {
                new PropertyValueModel { Alias = "title", Value = titleValue  },
                new PropertyValueModel { Alias = "keywords", Value = keywordsValue  }
            }
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        // success is expected regardless of property level validation - the validation error status is communicated in the attempt status (see below)
        Assert.IsTrue(result.Success);
        Assert.AreEqual(addValidProperties ? ContentEditingOperationStatus.Success : ContentEditingOperationStatus.PropertyValidationError, result.Status);
        Assert.IsNotNull(result.Result);

        if (addValidProperties is false)
        {
            Assert.AreEqual(2, result.Result.ValidationResult.ValidationErrors.Count());
            Assert.IsNotNull(result.Result.ValidationResult.ValidationErrors.FirstOrDefault(v => v.Alias == "title" && v.ErrorMessages.Length == 1));
            Assert.IsNotNull(result.Result.ValidationResult.ValidationErrors.FirstOrDefault(v => v.Alias == "keywords" && v.ErrorMessages.Length == 1));
        }

        // NOTE: content creation must be successful, even if the mandatory property is missing (publishing however should not!)
        Assert.IsTrue(result.Result.Content!.HasIdentity);
        Assert.AreEqual(titleValue, result.Result.Content!.GetValue<string>("title"));
        Assert.AreEqual(keywordsValue, result.Result.Content!.GetValue<string>("keywords"));
    }

    [Test]
    public async Task Cannot_Create_With_Non_Existing_Parent()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Guid.NewGuid(),
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.ParentNotFound, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_With_Element_Type_At_Root()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType();
        contentType.AllowedAsRoot = true;
        contentType.IsElement = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.NotAllowed, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_With_Element_Type_As_Child()
    {
        var rootContentType = ContentTypeBuilder.CreateBasicContentType("root", "Root");
        rootContentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(rootContentType, Constants.Security.SuperUserKey);

        var elementType = ContentTypeBuilder.CreateBasicContentType("element", "Element");
        elementType.IsElement = true;
        await ContentTypeService.CreateAsync(elementType, Constants.Security.SuperUserKey);

        rootContentType.AllowedContentTypes = new[]
        {
            new ContentTypeSort(elementType.Key, 1, elementType.Alias)
        };
        await ContentTypeService.UpdateAsync(rootContentType, Constants.Security.SuperUserKey);

        var rootKey = (await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = rootContentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants =
                [
                    new () { Name = "Root" }
                ]
            },
            Constants.Security.SuperUserKey)).Result.Content!.Key;

        var result = await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = elementType.Key,
                ParentKey = rootKey,
                Variants =
                [
                    new () { Name = "Child" }
                ]
            },
            Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.NotAllowed, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_Without_Content_Type()
    {
        var createModel = new ContentCreateModel
        {
            ContentTypeKey = Guid.NewGuid(),
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.ContentTypeNotFound, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_With_Invalid_Template()
    {
        var template = TemplateBuilder.CreateTextPageTemplate();
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);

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
                new VariantModel { Name = "Test Create" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.TemplateNotAllowed, result.Status);
        Assert.IsNotNull(result.Result.Content);
        Assert.IsFalse(result.Result.Content.HasIdentity);
    }

    [Test]
    public async Task Cannot_Create_With_Non_Existing_Template()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            TemplateKey = Guid.NewGuid(),
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.TemplateNotFound, result.Status);
        Assert.IsNotNull(result.Result.Content);
        Assert.IsFalse(result.Result.Content.HasIdentity);
    }

    [Test]
    public async Task Cannot_Create_With_Non_Existing_Properties()
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value"  },
                new PropertyValueModel { Alias = "no_such_property", Value = "No such property value"  }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyTypeNotFound, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_Invariant_Content_Without_Name()
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value"  }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [TestCase(ContentVariation.Culture, ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch)]
    [TestCase(ContentVariation.Segment, ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch)]
    [TestCase(ContentVariation.CultureAndSegment, ContentEditingOperationStatus.ContentTypeCultureVarianceMismatch)]
    public async Task Cannot_Create_Variant_Content_Without_Name(ContentVariation variation, ContentEditingOperationStatus expectedStatus)
    {
        var contentType = await CreateVariantContentType(variation, variantTitleAsMandatory: false);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [],
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(expectedStatus, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [TestCase("")]
    [TestCase(" ")]
    public async Task Cannot_Create_Invariant_Content_With_Blank_Name(string name)
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = name }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidName, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [TestCase("")]
    [TestCase(" ")]
    public async Task Cannot_Create_Culture_Variant_Content_With_Only_Blank_Names(string name)
    {
        var contentType = await CreateVariantContentType(variantTitleAsMandatory: false);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = name },
                new VariantModel { Culture = "da-DK", Name = name }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidName, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Can_Create_Culture_Variant_Content_With_A_Blank_Name_In_Some_Cultures()
    {
        var contentType = await CreateVariantContentType(variantTitleAsMandatory: false);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "The English Name" },
                new VariantModel { Culture = "da-DK", Name = string.Empty }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Result.Content);
        Assert.AreEqual("The English Name", result.Result.Content!.GetCultureName("en-US"));
        Assert.IsNull(result.Result.Content.GetCultureName("da-DK"));
    }

    [Test]
    public async Task Cannot_Create_With_Culture_Variant_Property_Value_For_Invariant_Content()
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
            Properties =
            [
                new PropertyValueModel
                {
                    Alias = "title",
                    Value = "The title value",
                    Culture = "en-US"
                }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyTypeCultureVarianceMismatch, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_With_Segment_Variant_Property_Value_For_Invariant_Content()
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new VariantModel { Name = "Test Create" }
            ],
            Properties =
            [
                new PropertyValueModel
                {
                    Alias = "title",
                    Value = "The title value",
                    Segment = "segment"
                }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyTypeSegmentVarianceMismatch, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Can_Create_Culture_Variant()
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
                new VariantModel { Culture = "en-US", Name = "The English Name" },
                new VariantModel { Culture = "da-DK", Name = "The Danish Name" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        VerifyCreate(result.Result.Content);

        // re-get and re-test
        VerifyCreate(await ContentEditingService.GetAsync(result.Result.Content.Key));

        void VerifyCreate(IContent? createdContent)
        {
            Assert.IsNotNull(createdContent);
            Assert.AreEqual("The English Name", createdContent.GetCultureName("en-US"));
            Assert.AreEqual("The Danish Name", createdContent.GetCultureName("da-DK"));
            Assert.AreEqual("The Invariant Title", createdContent.GetValue<string>("invariantTitle"));
            Assert.AreEqual("The English Title", createdContent.GetValue<string>("variantTitle", "en-US"));
            Assert.AreEqual("The Danish Title", createdContent.GetValue<string>("variantTitle", "da-DK"));
        }
    }

    [Test]
    public async Task Can_Create_Culture_Variant_With_Extraneous_Invariant_Variant()
    {
        // the Management API's GET responses include a synthetic (Culture = null, Segment = null) variant
        // representing invariant properties, distinct from any specific culture. A client that echoes the
        // full variant list it previously received back into a create/update request must not have that
        // extraneous entry rejected as a culture variance mismatch.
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
                new VariantModel { Culture = "en-US", Name = "The English Name" },
                new VariantModel { Culture = "da-DK", Name = "The Danish Name" },
                new VariantModel { Culture = null, Name = string.Empty }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        Assert.AreEqual("The English Name", result.Result.Content!.GetCultureName("en-US"));
        Assert.AreEqual("The Danish Name", result.Result.Content.GetCultureName("da-DK"));
        Assert.AreEqual("The Invariant Title", result.Result.Content.GetValue<string>("invariantTitle"));
    }

    [Test]
    public async Task Ignores_Name_Of_Extraneous_Invariant_Variant_For_Culture_Variant_Content()
    {
        // a client echoing back the variant list it received carries a name on the culture-less variant (it
        // mirrors the content's own name). That name must be accepted, but never replace a culture's name.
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
                new VariantModel { Culture = "en-US", Name = "The English Name" },
                new VariantModel { Culture = "da-DK", Name = "The Danish Name" },
                new VariantModel { Culture = null, Name = "Some Other Name" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success);
        Assert.AreEqual("The English Name", result.Result.Content!.GetCultureName("en-US"));
        Assert.AreEqual("The Danish Name", result.Result.Content.GetCultureName("da-DK"));
        Assert.AreNotEqual("Some Other Name", result.Result.Content.GetCultureName("en-US"));
        Assert.AreNotEqual("Some Other Name", result.Result.Content.GetCultureName("da-DK"));
    }

    [Test]
    public async Task Can_Create_Segment_Variant()
    {
        var contentType = await CreateVariantContentType(ContentVariation.Segment);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new () { Alias = "invariantTitle", Value = "The Invariant Title" },
                new () { Alias = "variantTitle", Value = "The Default Title" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title", Segment = "seg-2" }
            ],
            Variants =
            [
                new () { Name = "The Name" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        VerifyCreate(result.Result.Content);

        // re-get and re-test
        VerifyCreate(await ContentEditingService.GetAsync(result.Result.Content.Key));

        void VerifyCreate(IContent? createdContent)
        {
            Assert.IsNotNull(createdContent);
            Assert.Multiple(() =>
            {
                Assert.AreEqual("The Name", createdContent.Name);
                Assert.AreEqual("The Invariant Title", createdContent.GetValue<string>("invariantTitle"));
                Assert.AreEqual("The Default Title", createdContent.GetValue<string>("variantTitle", segment: null));
                Assert.AreEqual("The Seg-1 Title", createdContent.GetValue<string>("variantTitle", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title", createdContent.GetValue<string>("variantTitle", segment: "seg-2"));
            });
        }
    }

    [Test]
    public async Task Can_Create_Culture_And_Segment_Variant()
    {
        var contentType = await CreateVariantContentType(ContentVariation.CultureAndSegment);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new () { Alias = "invariantTitle", Value = "The Invariant Title" },
                new () { Alias = "variantTitle", Value = "The Default Title in English", Culture = "en-US" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title in English", Culture = "en-US", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title in English", Culture = "en-US", Segment = "seg-2" },
                new () { Alias = "variantTitle", Value = "The Default Title in Danish", Culture = "da-DK" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title in Danish", Culture = "da-DK", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title in Danish", Culture = "da-DK", Segment = "seg-2" }
            ],
            Variants =
            [
                new () { Name = "The English Name", Culture = "en-US" },
                new () { Name = "The Danish Name", Culture = "da-DK" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        VerifyCreate(result.Result.Content);

        // re-get and re-test
        VerifyCreate(await ContentEditingService.GetAsync(result.Result.Content.Key));

        void VerifyCreate(IContent? createdContent)
        {
            Assert.IsNotNull(createdContent);
            Assert.Multiple(() =>
            {
                Assert.AreEqual("The English Name", createdContent.GetCultureName("en-US"));
                Assert.AreEqual("The Danish Name", createdContent.GetCultureName("da-DK"));
                Assert.AreEqual("The Invariant Title", createdContent.GetValue<string>("invariantTitle"));
                Assert.AreEqual("The Default Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: null));
                Assert.AreEqual("The Seg-1 Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: "seg-2"));
                Assert.AreEqual("The Default Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: null));
                Assert.AreEqual("The Seg-1 Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: "seg-2"));
            });
        }
    }

    [Test]
    public async Task Can_Create_Culture_And_Segment_Variant_With_Segment_Only_Variant_Property()
    {
        var contentType = await CreateVariantContentType(ContentVariation.CultureAndSegment);
        var propertyType = contentType.PropertyTypes.First(pt => pt.Alias == "invariantTitle");
        propertyType.Alias = "segmentVariantTitle";
        propertyType.Variations = ContentVariation.Segment;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new () { Alias = "segmentVariantTitle", Value = "The Default Segment Variant Title", Segment = null },
                new () { Alias = "segmentVariantTitle", Value = "The Seg-1 Segment Variant Title", Segment = "seg-1" },
                new () { Alias = "segmentVariantTitle", Value = "The Seg-2 Segment Variant Title", Segment = "seg-2" },
                new () { Alias = "variantTitle", Value = "The Default Title in English", Culture = "en-US" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title in English", Culture = "en-US", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title in English", Culture = "en-US", Segment = "seg-2" },
                new () { Alias = "variantTitle", Value = "The Default Title in Danish", Culture = "da-DK" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title in Danish", Culture = "da-DK", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title in Danish", Culture = "da-DK", Segment = "seg-2" }
            ],
            Variants =
            [
                new () { Name = "The English Name", Culture = "en-US" },
                new () { Name = "The Danish Name", Culture = "da-DK" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        VerifyCreate(result.Result.Content);

        // re-get and re-test
        VerifyCreate(await ContentEditingService.GetAsync(result.Result.Content.Key));

        void VerifyCreate(IContent? createdContent)
        {
            Assert.IsNotNull(createdContent);
            Assert.Multiple(() =>
            {
                Assert.AreEqual("The English Name", createdContent.GetCultureName("en-US"));
                Assert.AreEqual("The Danish Name", createdContent.GetCultureName("da-DK"));
                Assert.AreEqual("The Default Segment Variant Title", createdContent.GetValue<string>("segmentVariantTitle"));
                Assert.AreEqual("The Seg-1 Segment Variant Title", createdContent.GetValue<string>("segmentVariantTitle", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Segment Variant Title", createdContent.GetValue<string>("segmentVariantTitle", segment: "seg-2"));
                Assert.AreEqual("The Default Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: null));
                Assert.AreEqual("The Seg-1 Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: "seg-2"));
                Assert.AreEqual("The Default Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: null));
                Assert.AreEqual("The Seg-1 Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: "seg-2"));
            });
        }
    }

    [Test]
    public async Task Can_Create_Culture_And_Segment_Variant_With_Culture_Only_Variant_Property()
    {
        var contentType = await CreateVariantContentType(ContentVariation.CultureAndSegment);
        var propertyType = contentType.PropertyTypes.First(pt => pt.Alias == "invariantTitle");
        propertyType.Alias = "cultureVariantTitle";
        propertyType.Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new () { Alias = "cultureVariantTitle", Value = "The English Culture Variant Title", Culture = "en-US" },
                new () { Alias = "cultureVariantTitle", Value = "The Danish Culture Variant Title", Culture = "da-DK" },
                new () { Alias = "variantTitle", Value = "The Default Title in English", Culture = "en-US" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title in English", Culture = "en-US", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title in English", Culture = "en-US", Segment = "seg-2" },
                new () { Alias = "variantTitle", Value = "The Default Title in Danish", Culture = "da-DK" },
                new () { Alias = "variantTitle", Value = "The Seg-1 Title in Danish", Culture = "da-DK", Segment = "seg-1" },
                new () { Alias = "variantTitle", Value = "The Seg-2 Title in Danish", Culture = "da-DK", Segment = "seg-2" }
            ],
            Variants =
            [
                new () { Name = "The English Name", Culture = "en-US" },
                new () { Name = "The Danish Name", Culture = "da-DK" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        VerifyCreate(result.Result.Content);

        // re-get and re-test
        VerifyCreate(await ContentEditingService.GetAsync(result.Result.Content.Key));

        void VerifyCreate(IContent? createdContent)
        {
            Assert.IsNotNull(createdContent);
            Assert.Multiple(() =>
            {
                Assert.AreEqual("The English Name", createdContent.GetCultureName("en-US"));
                Assert.AreEqual("The Danish Name", createdContent.GetCultureName("da-DK"));
                Assert.AreEqual("The English Culture Variant Title", createdContent.GetValue<string>("cultureVariantTitle", culture: "en-US"));
                Assert.AreEqual("The Danish Culture Variant Title", createdContent.GetValue<string>("cultureVariantTitle", culture: "da-DK"));
                Assert.AreEqual("The Default Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: null));
                Assert.AreEqual("The Seg-1 Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title in English", createdContent.GetValue<string>("variantTitle", culture: "en-US", segment: "seg-2"));
                Assert.AreEqual("The Default Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: null));
                Assert.AreEqual("The Seg-1 Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: "seg-1"));
                Assert.AreEqual("The Seg-2 Title in Danish", createdContent.GetValue<string>("variantTitle", culture: "da-DK", segment: "seg-2"));
            });
        }
    }

    [Test]
    public async Task Can_Create_With_Explicit_Key()
    {
        var contentType = ContentTypeBuilder.CreateContentMetaContentType();
        contentType.AllowedTemplates = null;
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var key = Guid.NewGuid();
        var createModel = new ContentCreateModel
        {
            Key = key,
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new () { Name = "Test Create" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "title", Value = "The title value" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.Success, result.Status);
        Assert.IsNotNull(result.Result.Content);
        Assert.IsTrue(result.Result.Content.HasIdentity);
        Assert.AreEqual(key, result.Result.Content.Key);
        Assert.AreEqual("The title value", result.Result.Content.GetValue<string>("title"));

        var content = await ContentEditingService.GetAsync(key);
        Assert.IsNotNull(content);
        Assert.AreEqual(result.Result.Content.Id, content.Id);
    }

    [Test]
    public async Task Cannot_Create_With_Invariant_Property_Value_For_Variant_Content()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants =
            [
                new () { Name = "Test Create", Culture = "en-US" }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The Variant Title" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyTypeCultureVarianceMismatch, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_With_Segment_Variant_Property_Value_For_Culture_Variant_Content()
    {
        var contentType = await CreateVariantContentType(ContentVariation.Culture);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new () { Alias = "invariantTitle", Value = "The Invariant Title" },
                new () { Alias = "variantTitle", Value = "The Variant Title", Culture = "en-US", Segment = "segment" }
            ],
            Variants =
            [
                new () { Name = "The name", Culture = "en-US" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.PropertyTypeSegmentVarianceMismatch, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_Under_Trashed_Parent()
    {
        var contentType = ContentTypeBuilder.CreateBasicContentType();
        contentType.AllowedAsRoot = true;
        contentType.AllowedContentTypes = new[]
        {
            new ContentTypeSort(contentType.Key, 1, contentType.Alias)
        };
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var rootKey = (await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants =
                [
                    new () { Name = "Root" }
                ]
            },
            Constants.Security.SuperUserKey)).Result.Content!.Key;

        await ContentEditingService.MoveToRecycleBinAsync(rootKey, Constants.Security.SuperUserKey);

        var result = await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                ParentKey = rootKey,
                Variants =
                [
                    new () { Name = "Child" }
                ]
            },
            Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InTrash, result.Status);
        Assert.IsNotNull(result.Result);
        Assert.IsNull(result.Result.Content);
    }

    [Test]
    public async Task Cannot_Create_Culture_Variant_With_Incorrect_Culture_Casing()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Properties =
            [
                new PropertyValueModel { Alias = "invariantTitle", Value = "The Invariant Title" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The English Title", Culture = "en-us" },
                new PropertyValueModel { Alias = "variantTitle", Value = "The Danish Title", Culture = "da-dk" }
            ],
            Variants =
            [
                new VariantModel { Culture = "en-us", Name = "The English Name" },
                new VariantModel { Culture = "da-dk", Name = "The Danish Name" }
            ]
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);
        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidCulture, result.Status);
    }

    private void AssertBodyTextEquals(string expected, IContent content)
    {
        var bodyTextValue = content.GetValue<string>("bodyText");
        Assert.IsTrue(
            RichTextPropertyEditorHelper.TryParseRichTextEditorValue(
                bodyTextValue,
                JsonSerializer,
                Mock.Of<ILogger>(),
                out RichTextEditorValue? richTextEditorValue));
        Assert.AreEqual(expected, richTextEditorValue!.Markup);
    }

    [Test]
    public async Task Cannot_Create_With_An_Over_Long_Name()
    {
        var contentType = await CreateInvariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = new string('x', 256) }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidName, result.Status);
    }

    [Test]
    public async Task Can_Create_With_A_Name_At_The_Maximum_Length()
    {
        var contentType = await CreateInvariantContentType();
        var name = new string('x', 255);

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            Variants = [new VariantModel { Name = name }],
            Properties = [new PropertyValueModel { Alias = "title", Value = "The title" }],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success);
        Assert.AreEqual(name, result.Result.Content!.Name);
    }

    [Test]
    public async Task Cannot_Create_With_An_Over_Long_Name_For_Any_Culture()
    {
        var contentType = await CreateVariantContentType();

        var createModel = new ContentCreateModel
        {
            ContentTypeKey = contentType.Key,
            ParentKey = Constants.System.RootKey,
            // only the non-default culture is too long, so a check on the entity name alone would miss it
            Variants =
            [
                new VariantModel { Culture = "en-US", Name = "English" },
                new VariantModel { Culture = "da-DK", Name = new string('x', 256) }
            ],
            Properties =
            [
                new PropertyValueModel { Alias = "variantTitle", Value = "English title", Culture = "en-US" },
                new PropertyValueModel { Alias = "variantTitle", Value = "Danish title", Culture = "da-DK" }
            ],
        };

        var result = await ContentEditingService.CreateAsync(createModel, Constants.Security.SuperUserKey);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ContentEditingOperationStatus.InvalidName, result.Status);
    }
}
