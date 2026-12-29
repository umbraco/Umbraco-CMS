using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Packaging;
using Umbraco.Cms.Core.Semver;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Telemetry;
using Umbraco.Cms.Core.Telemetry.Models;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Telemetry;

[TestFixture]
public class TelemetryServiceTests
{
    [Test]
    public async Task UsesGetOrCreateSiteId()
    {
        var version = CreateUmbracoVersion(9, 3, 1);
        var siteIdentifierServiceMock = new Mock<ISiteIdentifierService>();
        var usageInformationServiceMock = new Mock<IUsageInformationService>();
        var sut = new TelemetryService(
            Mock.Of<IPackagingService>(),
            version,
            siteIdentifierServiceMock.Object,
            usageInformationServiceMock.Object,
            Mock.Of<IMetricsConsentService>());
        Guid guid;

        await sut.GetTelemetryReportDataAsync();
        siteIdentifierServiceMock.Verify(x => x.TryGetOrCreateSiteIdentifier(out guid), Times.Once);
    }

    [Test]
    public async Task SkipsIfCantGetOrCreateId()
    {
        var version = CreateUmbracoVersion(9, 3, 1);
        var sut = new TelemetryService(
            Mock.Of<IPackagingService>(),
            version,
            CreateSiteIdentifierService(false),
            Mock.Of<IUsageInformationService>(),
            Mock.Of<IMetricsConsentService>());

        var result = await sut.GetTelemetryReportDataAsync();
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task ReturnsSemanticVersionWithoutBuild()
    {
        var version = CreateUmbracoVersion(9, 1, 1, "-rc", "-ad2f4k2d");

        var metricsConsentService = new Mock<IMetricsConsentService>();
        metricsConsentService.Setup(x => x.GetConsentLevel()).Returns(TelemetryLevel.Detailed);
        var sut = new TelemetryService(
            Mock.Of<IPackagingService>(),
            version,
            CreateSiteIdentifierService(),
            Mock.Of<IUsageInformationService>(),
            metricsConsentService.Object);

        var result = await sut.GetTelemetryReportDataAsync();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Version, Is.EqualTo("9.1.1-rc"));
        Assert.That(result.SchemaVersion, Is.EqualTo(TelemetryReportData.CurrentSchemaVersion));
    }

    [Test]
    public async Task CanGatherPackageTelemetry()
    {
        var version = CreateUmbracoVersion(9, 1, 1);
        var versionPackageId = "VersionPackageId";
        var versionPackageName = "VersionPackageName";
        var packageVersion = "1.0.0";
        var noVersionPackageName = "NoVersionPackageName";
        InstalledPackage[] installedPackages =
        {
            new() { PackageId = versionPackageId, PackageName = versionPackageName, Version = packageVersion },
            new() { PackageName = noVersionPackageName },
        };
        var packagingService = CreatePackagingService(installedPackages);
        var metricsConsentService = new Mock<IMetricsConsentService>();
        metricsConsentService.Setup(x => x.GetConsentLevel()).Returns(TelemetryLevel.Detailed);
        var sut = new TelemetryService(
            packagingService,
            version,
            CreateSiteIdentifierService(),
            Mock.Of<IUsageInformationService>(),
            metricsConsentService.Object);

        var result = await sut.GetTelemetryReportDataAsync();

        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Packages.Count(), Is.EqualTo(2));
            var versionPackage = result.Packages.FirstOrDefault(x => x.Name == versionPackageName);
            Assert.That(versionPackage.Id, Is.EqualTo(versionPackageId));
            Assert.That(versionPackage.Name, Is.EqualTo(versionPackageName));
            Assert.That(versionPackage.Version, Is.EqualTo(packageVersion));

            var noVersionPackage = result.Packages.FirstOrDefault(x => x.Name == noVersionPackageName);
            Assert.That(noVersionPackage.Id, Is.EqualTo(null));
            Assert.That(noVersionPackage.Name, Is.EqualTo(noVersionPackageName));
            Assert.That(noVersionPackage.Version, Is.EqualTo(null));
        });
    }

    [Test]
    public async Task RespectsAllowPackageTelemetry()
    {
        var version = CreateUmbracoVersion(9, 1, 1);
        InstalledPackage[] installedPackages =
        {
            new() { PackageName = "DoNotTrack", AllowPackageTelemetry = false},
            new() { PackageName = "TrackingAllowed", AllowPackageTelemetry = true },
        };
        var packagingService = CreatePackagingService(installedPackages);
        var metricsConsentService = new Mock<IMetricsConsentService>();
        metricsConsentService.Setup(x => x.GetConsentLevel()).Returns(TelemetryLevel.Detailed);
        var sut = new TelemetryService(
            packagingService,
            version,
            CreateSiteIdentifierService(),
            Mock.Of<IUsageInformationService>(),
            metricsConsentService.Object);

        var result = await sut.GetTelemetryReportDataAsync();

        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Packages.Count(), Is.EqualTo(1));
            Assert.That(result.Packages.First().Name, Is.EqualTo("TrackingAllowed"));
        });
    }

    [TestCase(TelemetryLevel.Minimal)]
    [TestCase(TelemetryLevel.Basic)]
    [TestCase(TelemetryLevel.Detailed)]
    public async Task Includes_The_Environment_Identifier_At_Every_Level(TelemetryLevel telemetryLevel)
    {
        var environmentIdentifier = Guid.NewGuid();
        var metricsConsentService = new Mock<IMetricsConsentService>();
        metricsConsentService.Setup(x => x.GetConsentLevel()).Returns(telemetryLevel);
        var sut = new TelemetryService(
            CreatePackagingService([]),
            CreateUmbracoVersion(9, 1, 1),
            CreateSiteIdentifierService(environmentIdentifier: environmentIdentifier),
            Mock.Of<IUsageInformationService>(),
            metricsConsentService.Object);

        var result = await sut.GetTelemetryReportDataAsync();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.EnvironmentId, Is.EqualTo(environmentIdentifier));
    }

    [Test]
    public async Task Reports_Without_The_Environment_Identifier_When_There_Is_None()
    {
        var sut = new TelemetryService(
            CreatePackagingService([]),
            CreateUmbracoVersion(9, 1, 1),
            CreateSiteIdentifierService(),
            Mock.Of<IUsageInformationService>(),
            Mock.Of<IMetricsConsentService>());

        var result = await sut.GetTelemetryReportDataAsync();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Id, Is.Not.Empty);
        Assert.That(result.EnvironmentId, Is.Null);
    }

    private IPackagingService CreatePackagingService(IEnumerable<InstalledPackage> installedPackages)
    {
        var packagingServiceMock = new Mock<IPackagingService>();
        packagingServiceMock.Setup(x => x.GetAllInstalledPackagesAsync()).ReturnsAsync(installedPackages);
        return packagingServiceMock.Object;
    }

    private IUmbracoVersion CreateUmbracoVersion(int major, int minor, int patch, string prerelease = "", string build = "")
    {
        var version = new SemVersion(major, minor, patch, prerelease, build);
        return Mock.Of<IUmbracoVersion>(x => x.SemanticVersion == version);
    }

    private static ISiteIdentifierService CreateSiteIdentifierService(bool shouldSucceed = true, Guid? environmentIdentifier = null)
    {
        var mock = new Mock<ISiteIdentifierService>();
        var siteIdentifier = shouldSucceed ? Guid.NewGuid() : Guid.Empty;
        mock.Setup(x => x.TryGetOrCreateSiteIdentifier(out siteIdentifier)).Returns(shouldSucceed);
        var storedEnvironmentIdentifier = environmentIdentifier ?? Guid.Empty;
        mock.Setup(x => x.TryGetOrCreateEnvironmentIdentifier(out storedEnvironmentIdentifier)).Returns(environmentIdentifier.HasValue);
        return mock.Object;
    }
}
