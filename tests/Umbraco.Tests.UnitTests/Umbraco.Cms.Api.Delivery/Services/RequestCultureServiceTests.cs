using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Api.Delivery.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Api.Delivery.Services;

[TestFixture]
public class RequestCultureServiceTests
{
    [Test]
    public void Missing_Accept_Language_Header_Yields_Null()
    {
        var subject = CreateSubject(acceptLanguage: null, configuredIsoCodes: "en-US");

        Assert.IsNull(subject.GetRequestedCulture());
    }

    [Test]
    public void Configured_Language_Is_Returned()
    {
        var subject = CreateSubject(acceptLanguage: "en-US", configuredIsoCodes: "en-US");

        Assert.AreEqual("en-US", subject.GetRequestedCulture());
    }

    [Test]
    public void Configured_Language_Is_Returned_When_Multiple_Languages_Are_Configured()
    {
        var subject = CreateSubject(acceptLanguage: "da-DK", configuredIsoCodes: new[] { "en-US", "da-DK" });

        Assert.AreEqual("da-DK", subject.GetRequestedCulture());
    }

    [Test]
    public void Unconfigured_Language_Yields_Null_So_The_Request_Falls_Back_To_The_Default_Culture()
    {
        // a culture that is not a configured language cannot be served (see #25015): invariant content
        // matches it in search but has no route in it, so the requested culture must be ignored here
        var subject = CreateSubject(acceptLanguage: "fr-FR", configuredIsoCodes: "en-US");

        Assert.IsNull(subject.GetRequestedCulture());
    }

    [TestCase("en-GB,en-US;q=0.9,en;q=0.8")]
    [TestCase("fr-FR,fr;q=0.9")]
    public void Accept_Language_List_Headers_Yield_Null(string acceptLanguage)
    {
        var subject = CreateSubject(acceptLanguage, configuredIsoCodes: "en-US");

        Assert.IsNull(subject.GetRequestedCulture());
    }

    private static RequestCultureService CreateSubject(string? acceptLanguage, params string[] configuredIsoCodes)
    {
        var httpContext = new DefaultHttpContext();
        if (acceptLanguage is not null)
        {
            httpContext.Request.Headers[HeaderNames.AcceptLanguage] = acceptLanguage;
        }

        var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

        var languageServiceMock = new Mock<ILanguageService>();
        languageServiceMock
            .Setup(x => x.GetAsync(It.IsAny<string>()))
            .ReturnsAsync((ILanguage?)null);
        foreach (var isoCode in configuredIsoCodes)
        {
            languageServiceMock
                .Setup(x => x.GetAsync(isoCode))
                .ReturnsAsync(Mock.Of<ILanguage>());
        }

        return new RequestCultureService(httpContextAccessorMock.Object, languageServiceMock.Object);
    }
}
