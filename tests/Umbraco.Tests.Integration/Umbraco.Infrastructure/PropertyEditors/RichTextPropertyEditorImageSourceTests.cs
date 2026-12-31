using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.PropertyEditors;

/// <summary>
/// Verifies that the rich text editor resolves the sources of media images for the culture of the edited value.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class RichTextPropertyEditorImageSourceTests : UmbracoIntegrationTest
{
    private const string DanishCulture = "da-DK";

    private static readonly Guid _mediaKey = Guid.Parse("81BB2036-034F-418B-B61F-C7160D68DCD4");

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IDataTypeService DataTypeService => GetRequiredService<IDataTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        var publishedUrlProviderMock = new Mock<IPublishedUrlProvider>();
        publishedUrlProviderMock
            .Setup(x => x.GetMediaUrl(_mediaKey, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<Uri?>()))
            .Returns((Guid _, UrlMode _, string? culture, string _, Uri? _) => culture == DanishCulture ? "/media/da/image.jpg" : "/media/en/image.jpg");
        services.AddUnique(publishedUrlProviderMock.Object);
    }

    [Test]
    public async Task To_Editor_Resolves_Image_Sources_For_The_Culture_Of_The_Value()
    {
        await LanguageService.CreateAsync(new Language(DanishCulture, "Danish"), Constants.Security.SuperUserKey);
        var contentType = ContentTypeBuilder.CreateTextPageContentType("myContentType");
        contentType.AllowedTemplates = [];
        contentType.Variations = ContentVariation.Culture;
        IPropertyType bodyText = contentType.PropertyTypes.First(propertyType => propertyType.Alias == "bodyText");
        bodyText.Variations = ContentVariation.Culture;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var dataTypeKey = IdKeyMap.GetKeyForId(bodyText.DataTypeId, UmbracoObjectTypes.DataType).Result;
        var dataType = (await DataTypeService.GetAsync(dataTypeKey))!;
        var valueEditor = dataType.Editor!.GetValueEditor();

        var content = ContentService.Create("My Content", Constants.System.Root, contentType);
        content.SetCultureName("My Content", "en-US");
        content.SetCultureName("Mit Indhold", DanishCulture);
        var markup = $"<p><img src=\"?width=100\" data-udi=\"umb://media/{_mediaKey:N}\"></p>";
        content.SetValue("bodyText", markup, "en-US");
        content.SetValue("bodyText", markup, DanishCulture);
        ContentService.Save(content);

        var danish = valueEditor.ToEditor(content.Properties["bodyText"]!, DanishCulture) as RichTextEditorValue;
        var english = valueEditor.ToEditor(content.Properties["bodyText"]!, "en-US") as RichTextEditorValue;

        Assert.Multiple(() =>
        {
            Assert.That(danish?.Markup, Does.Contain("src=\"/media/da/image.jpg?width=100\""));
            Assert.That(english?.Markup, Does.Contain("src=\"/media/en/image.jpg?width=100\""));
        });
    }
}
