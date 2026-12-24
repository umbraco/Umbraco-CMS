using System.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Telemetry;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Telemetry;

[TestFixture]
public class SiteIdentifierServiceTests
{
    [TestCase("0F1785C5-7BA0-4C52-AB62-863BD2C8F3FE", true)]
    [TestCase("This is not a guid", false)]
    [TestCase("", false)]
    [TestCase("00000000-0000-0000-0000-000000000000", false)] // Don't count empty GUID as valid
    public void TryGetOnlyPassesIfValidId(string guidString, bool shouldSucceed)
    {
        var globalSettings = CreateGlobalSettings(guidString);
        var sut = new SiteIdentifierService(
            globalSettings,
            Mock.Of<IConfigManipulator>(),
            Mock.Of<ILogger<SiteIdentifierService>>(),
            Mock.Of<IKeyValueService>(),
            Mock.Of<IServerRoleAccessor>(),
            Mock.Of<ICoreScopeProvider>());

        var result = sut.TryGetSiteIdentifier(out var siteIdentifier);

        Assert.That(result, Is.EqualTo(shouldSucceed));
        if (shouldSucceed)
        {
            // When toString is called on a GUID it will to lower, so do the same to our guidString
            Assert.That(siteIdentifier.ToString(), Is.EqualTo(guidString.ToLower()));
        }
        else
        {
            Assert.That(siteIdentifier, Is.Empty);
        }
    }

    [TestCase("0F1785C5-7BA0-4C52-AB62-863BD2C8F3FE", false)]
    [TestCase("This is not a guid", true)]
    [TestCase("", true)]
    [TestCase("00000000-0000-0000-0000-000000000000", true)] // Don't count empty GUID as valid
    public void TryGetOrCreateOnlyCreatesNewGuidIfCurrentIsMissingOrInvalid(string guidString, bool shouldCreate)
    {
        var globalSettings = CreateGlobalSettings(guidString);
        var configManipulatorMock = new Mock<IConfigManipulator>();

        var sut = new SiteIdentifierService(
            globalSettings,
            configManipulatorMock.Object,
            Mock.Of<ILogger<SiteIdentifierService>>(),
            Mock.Of<IKeyValueService>(),
            Mock.Of<IServerRoleAccessor>(),
            Mock.Of<ICoreScopeProvider>());

        var result = sut.TryGetOrCreateSiteIdentifier(out var identifier);

        if (shouldCreate)
        {
            configManipulatorMock.Verify(x => x.SetGlobalIdAsync(It.IsAny<string>()), Times.Once);
            Assert.That(identifier, Is.Not.Empty);
            Assert.That(result, Is.True);
        }
        else
        {
            configManipulatorMock.Verify(x => x.SetGlobalIdAsync(It.IsAny<string>()), Times.Never());
            Assert.That(identifier.ToString(), Is.EqualTo(guidString.ToLower()));
            Assert.That(result, Is.True);
        }
    }

    private IOptionsMonitor<GlobalSettings> CreateGlobalSettings(string guidString)
    {
        var globalSettings = new GlobalSettings { Id = guidString };
        return Mock.Of<IOptionsMonitor<GlobalSettings>>(x => x.CurrentValue == globalSettings);
    }

    [TestCase(ServerRole.Single)]
    [TestCase(ServerRole.SchedulingPublisher)]
    [TestCase(ServerRole.Subscriber)]
    [TestCase(ServerRole.Unknown)]
    public void TryGetOrCreateEnvironmentIdentifier_Returns_The_Stored_Identifier_On_Any_Server_Role(ServerRole serverRole)
    {
        var storedIdentifier = new Guid("8C1E4A27-3B5D-4F69-9A0E-2D7C6B5A4F31");
        var keyValueServiceMock = CreateKeyValueService(storedIdentifier.ToString());
        var sut = CreateSiteIdentifierService(keyValueServiceMock.Object, serverRole);

        var result = sut.TryGetOrCreateEnvironmentIdentifier(out var environmentIdentifier);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(environmentIdentifier, Is.EqualTo(storedIdentifier));
        });
        keyValueServiceMock.Verify(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(ServerRole.Single, null)]
    [TestCase(ServerRole.Single, "This is not a guid")]
    [TestCase(ServerRole.Single, "00000000-0000-0000-0000-000000000000")]
    [TestCase(ServerRole.SchedulingPublisher, null)]
    [TestCase(ServerRole.SchedulingPublisher, "This is not a guid")]
    [TestCase(ServerRole.SchedulingPublisher, "00000000-0000-0000-0000-000000000000")]
    public void TryGetOrCreateEnvironmentIdentifier_Creates_A_Missing_Or_Invalid_Identifier_On_A_Server_That_Writes(ServerRole serverRole, string? storedValue)
    {
        var keyValueServiceMock = CreateKeyValueService(storedValue);
        var sut = CreateSiteIdentifierService(keyValueServiceMock.Object, serverRole);

        var result = sut.TryGetOrCreateEnvironmentIdentifier(out var environmentIdentifier);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(environmentIdentifier, Is.Not.EqualTo(Guid.Empty));
        });
        keyValueServiceMock.Verify(
            x => x.SetValue(Constants.Telemetry.EnvironmentIdentifierKey, environmentIdentifier.ToString()),
            Times.Once);
    }

    [TestCase(ServerRole.Subscriber)]
    [TestCase(ServerRole.Unknown)]
    public void TryGetOrCreateEnvironmentIdentifier_Does_Not_Write_And_Logs_A_Warning_On_Other_Server_Roles(ServerRole serverRole)
    {
        var keyValueServiceMock = CreateKeyValueService(null);
        var loggerMock = new Mock<ILogger<SiteIdentifierService>>();
        var sut = CreateSiteIdentifierService(keyValueServiceMock.Object, serverRole, loggerMock.Object);

        AssertNoEnvironmentIdentifier(sut);
        keyValueServiceMock.Verify(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public void TryGetOrCreateEnvironmentIdentifier_Returns_An_Identifier_Created_Since_It_Was_Read()
    {
        var concurrentIdentifier = Guid.NewGuid();
        var keyValueServiceMock = new Mock<IKeyValueService>();
        keyValueServiceMock
            .SetupSequence(x => x.GetValue(Constants.Telemetry.EnvironmentIdentifierKey))
            .Returns((string?)null)
            .Returns(concurrentIdentifier.ToString());
        var sut = CreateSiteIdentifierService(keyValueServiceMock.Object, ServerRole.SchedulingPublisher);

        var result = sut.TryGetOrCreateEnvironmentIdentifier(out var environmentIdentifier);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(environmentIdentifier, Is.EqualTo(concurrentIdentifier));
        });
        keyValueServiceMock.Verify(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void TryGetOrCreateEnvironmentIdentifier_Fails_When_The_Identifier_Cannot_Be_Stored()
    {
        var keyValueServiceMock = CreateKeyValueService(null);
        keyValueServiceMock
            .Setup(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()))
            .Throws(new InvalidOperationException("The database is read-only."));
        var sut = CreateSiteIdentifierService(keyValueServiceMock.Object, ServerRole.SchedulingPublisher);

        AssertNoEnvironmentIdentifier(sut);
    }

    [Test]
    public void TryGetOrCreateEnvironmentIdentifier_Fails_When_The_Identifier_Cannot_Be_Read()
    {
        var keyValueServiceMock = new Mock<IKeyValueService>();
        keyValueServiceMock
            .Setup(x => x.GetValue(Constants.Telemetry.EnvironmentIdentifierKey))
            .Throws(new InvalidOperationException("The database is unavailable."));
        var sut = CreateSiteIdentifierService(keyValueServiceMock.Object, ServerRole.SchedulingPublisher);

        AssertNoEnvironmentIdentifier(sut);
        keyValueServiceMock.Verify(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    private static void AssertNoEnvironmentIdentifier(SiteIdentifierService sut)
    {
        var result = sut.TryGetOrCreateEnvironmentIdentifier(out var environmentIdentifier);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(environmentIdentifier, Is.EqualTo(Guid.Empty));
        });
    }

    private static Mock<IKeyValueService> CreateKeyValueService(string? storedValue)
    {
        var keyValueServiceMock = new Mock<IKeyValueService>();
        keyValueServiceMock
            .Setup(x => x.GetValue(Constants.Telemetry.EnvironmentIdentifierKey))
            .Returns(storedValue);
        return keyValueServiceMock;
    }

    private SiteIdentifierService CreateSiteIdentifierService(
        IKeyValueService keyValueService,
        ServerRole serverRole,
        ILogger<SiteIdentifierService>? logger = null)
        => new(
            CreateGlobalSettings("0F1785C5-7BA0-4C52-AB62-863BD2C8F3FE"),
            Mock.Of<IConfigManipulator>(),
            logger ?? Mock.Of<ILogger<SiteIdentifierService>>(),
            keyValueService,
            Mock.Of<IServerRoleAccessor>(x => x.CurrentServerRole == serverRole),
            CreateScopeProvider());

    private static ICoreScopeProvider CreateScopeProvider()
    {
        var scopeProviderMock = new Mock<ICoreScopeProvider>();
        scopeProviderMock
            .Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(Mock.Of<ICoreScope>());
        return scopeProviderMock.Object;
    }
}
