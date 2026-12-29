// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Packaging;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Web.BackOffice.UrlAndDomains;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Packaging;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, WithApplication = true)]
internal sealed class ImportPackageBuilderTests : UmbracoIntegrationTest
{
    private const string ManifestIsoCode = "da-DK";
    private const string EmbeddedContentTypeAlias = "textPageLang";

    // This namespace has no embedded package, whereas the namespace of DomainAndUrlsTests has one.
    private static readonly Type _typeWithoutEmbeddedPackage = typeof(ImportPackageBuilderTests);
    private static readonly Type _typeWithEmbeddedPackage = typeof(DomainAndUrlsTests);

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    [Test]
    public async Task Package_Migration_Imports_Data_From_Xml_Data_Manifest()
    {
        Assert.That(await LanguageService.GetAsync(ManifestIsoCode), Is.Null);

        MigrationPlan plan = new MigrationPlan("Test").From(string.Empty).To<XmlDataManifestMigration>("done");
        ExecutedMigrationPlan result = await GetRequiredService<IMigrationPlanExecutor>().ExecutePlanAsync(plan, string.Empty);

        Assert.That(result.Successful, Is.True, result.Exception?.ToString());
        Assert.That(await LanguageService.GetAsync(ManifestIsoCode), Is.Not.Null);
    }

    [Test]
    public async Task Embedded_Resource_Takes_Precedence_Over_Xml_Data_Manifest()
    {
        ImportPackageBuilder builder = CreateBuilder();
        builder.FromEmbeddedResource(_typeWithEmbeddedPackage);
        builder.FromXmlDataManifest(CreateManifest());

        builder.Do();

        Assert.That(ContentTypeService.Get(EmbeddedContentTypeAlias), Is.Not.Null);
        Assert.That(await LanguageService.GetAsync(ManifestIsoCode), Is.Null);
    }

    [Test]
    public async Task Missing_Embedded_Resource_Falls_Back_To_Xml_Data_Manifest()
    {
        ImportPackageBuilder builder = CreateBuilder();
        builder.FromEmbeddedResource(_typeWithoutEmbeddedPackage);
        builder.FromXmlDataManifest(CreateManifest());

        builder.Do();

        Assert.That(await LanguageService.GetAsync(ManifestIsoCode), Is.Not.Null);
    }

    [Test]
    public void Missing_Embedded_Resource_Without_Xml_Data_Manifest_Throws()
    {
        ImportPackageBuilder builder = CreateBuilder();
        builder.FromEmbeddedResource(_typeWithoutEmbeddedPackage);

        Assert.Throws<ArgumentNullException>(builder.Do);
    }

    [Test]
    public void No_Package_Source_Throws()
        => Assert.Throws<InvalidOperationException>(CreateBuilder().Do);

    [Test]
    public async Task Disabled_Schema_And_Content_Migrations_Skip_Xml_Data_Manifest()
    {
        ImportPackageBuilder builder = CreateBuilder(runSchemaAndContentMigrations: false);
        builder.FromXmlDataManifest(CreateManifest());

        builder.Do();

        Assert.That(await LanguageService.GetAsync(ManifestIsoCode), Is.Null);
    }

    private ImportPackageBuilder CreateBuilder(bool runSchemaAndContentMigrations = true)
    {
        var context = new Mock<IMigrationContext>();
        context.SetupGet(x => x.Logger).Returns(NullLogger<IMigrationContext>.Instance);

        return ActivatorUtilities.CreateInstance<ImportPackageBuilder>(
            Services,
            context.Object,
            Options.Create(new PackageMigrationSettings { RunSchemaAndContentMigrations = runSchemaAndContentMigrations }));
    }

    private static XDocument CreateManifest() => XDocument.Parse(
        $"""
        <umbPackage>
          <info><package><name>ManifestPackage</name></package></info>
          <Languages>
            <Language CultureAlias="{ManifestIsoCode}" FriendlyName="Danish (Denmark)" />
          </Languages>
        </umbPackage>
        """);

    private sealed class XmlDataManifestMigration : AsyncPackageMigrationBase
    {
        public XmlDataManifestMigration(
            IPackagingService packagingService,
            IMediaService mediaService,
            MediaFileManager mediaFileManager,
            MediaUrlGeneratorCollection mediaUrlGenerators,
            IShortStringHelper shortStringHelper,
            IContentTypeBaseServiceProvider contentTypeBaseServiceProvider,
            IMigrationContext context,
            IOptions<PackageMigrationSettings> options)
            : base(packagingService, mediaService, mediaFileManager, mediaUrlGenerators, shortStringHelper, contentTypeBaseServiceProvider, context, options)
        {
        }

        protected override Task MigrateAsync()
        {
            ImportPackage.FromXmlDataManifest(CreateManifest()).Do();

            return Task.CompletedTask;
        }
    }
}
