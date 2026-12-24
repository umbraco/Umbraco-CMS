using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Tests.Common.Testing;
using IHostingEnvironment = Umbraco.Cms.Core.Hosting.IHostingEnvironment;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Routing;

[TestFixture]
public class UmbracoRequestPathsTests
{
    private IWebHostEnvironment _hostEnvironment;
    private UmbracoRequestPathsOptions _umbracoRequestPathsOptions;
    private DeliveryApiSettings _deliveryApiSettings;

    [OneTimeSetUp]
    public void Setup()
    {
        _hostEnvironment = Mock.Of<IWebHostEnvironment>();
        _umbracoRequestPathsOptions = new UmbracoRequestPathsOptions();
        _deliveryApiSettings = new DeliveryApiSettings();
    }

    private IHostingEnvironment CreateHostingEnvironment(string virtualPath = "")
    {
        var hostingSettings = new HostingSettings { ApplicationVirtualPath = virtualPath };
        var webRoutingSettings = new WebRoutingSettings();
        var mockedOptionsMonitorOfHostingSettings = Mock.Of<IOptionsMonitor<HostingSettings>>(x => x.CurrentValue == hostingSettings);
        var mockedOptionsMonitorOfWebRoutingSettings = Mock.Of<IOptionsMonitor<WebRoutingSettings>>(x => x.CurrentValue == webRoutingSettings);

        return new TestHostingEnvironment(
            mockedOptionsMonitorOfHostingSettings,
            mockedOptionsMonitorOfWebRoutingSettings,
            _hostEnvironment);
    }

    [TestCase("/favicon.ico", true)]
    [TestCase("/umbraco_client/Tree/treeIcons.css", true)]
    [TestCase("/umbraco_client/Tree/Themes/umbraco/style.css?cdv=37", true)]
    [TestCase("/base/somebasehandler", false)]
    [TestCase("/", false)]
    [TestCase("/home.aspx", true)] // has ext, assume client side
    [TestCase("http://www.domain.com/Umbraco/test/test.aspx", true)] // has ext, assume client side
    [TestCase("http://www.domain.com/umbraco/test/test.js", true)]
    [TestCase("http://www.domain.com/umbraco/delivery/api/v1.0/my/controller/some.file", true)]
    public void Is_Client_Side_Request(string url, bool assert)
    {
        var hostingEnvironment = CreateHostingEnvironment();
        var umbracoRequestPaths = new UmbracoRequestPaths(
            hostingEnvironment,
            Options.Create(_umbracoRequestPathsOptions),
            Options.Create(_deliveryApiSettings));

        var uri = new Uri("http://test.com" + url);
        var result = umbracoRequestPaths.IsClientSideRequest(uri.AbsolutePath);
        Assert.That(result, Is.EqualTo(assert));
    }

    [Test]
    public void Is_Client_Side_Request_InvalidPath_ReturnFalse()
    {
        var hostingEnvironment = CreateHostingEnvironment();
        var umbracoRequestPaths = new UmbracoRequestPaths(
            hostingEnvironment,
            Options.Create(_umbracoRequestPathsOptions),
            Options.Create(_deliveryApiSettings));

        // This URL is invalid. Default to false when the extension cannot be determined
        var uri = new Uri("http://test.com/installing-modules+foobar+\"yipee\"");
        var result = umbracoRequestPaths.IsClientSideRequest(uri.AbsolutePath);
        Assert.That(result, Is.EqualTo(false));
    }

    [TestCase("http://www.domain.com/umbraco/preview/frame?id=1234", "", true)]
    [TestCase("http://www.domain.com/umbraco", "", true)]
    [TestCase("http://www.domain.com/Umbraco/", "", true)]
    [TestCase("http://www.domain.com/umbraco/default.aspx", "", true)]
    [TestCase("http://www.domain.com/umbraco/test/test", "", false)]
    [TestCase("http://www.domain.com/umbraco/test/test/test", "", false)]
    [TestCase("http://www.domain.com/umbrac", "", false)]
    [TestCase("http://www.domain.com/test", "", false)]
    [TestCase("http://www.domain.com/test/umbraco", "", false)]
    [TestCase("http://www.domain.com/Umbraco/Backoffice/blah", "", true)]
    [TestCase("http://www.domain.com/Umbraco/anything", "", true)]
    [TestCase("http://www.domain.com/Umbraco/anything/", "", true)]
    [TestCase("http://www.domain.com/Umbraco/surface/blah", "", false)]
    [TestCase("http://www.domain.com/umbraco/api/blah", "", false)]
    [TestCase("http://www.domain.com/myvdir/umbraco/api/blah", "myvdir", false)]
    [TestCase("http://www.domain.com/MyVdir/umbraco/api/blah", "/myvdir", false)]
    [TestCase("http://www.domain.com/MyVdir/Umbraco/", "myvdir", true)]
    [TestCase("http://www.domain.com/Umbraco/management/api/", "", true)]
    [TestCase("http://www.domain.com/Umbraco/management/api", "", false)]
    [TestCase("http://www.domain.com/umbraco/management/api/v1.0/my/controller/action/", "", true)]
    public void Is_Back_Office_Request(string input, string virtualPath, bool expected)
    {
        var source = new Uri(input);
        var hostingEnvironment = CreateHostingEnvironment(virtualPath);
        var umbracoRequestPaths = new UmbracoRequestPaths(
            hostingEnvironment,
            Options.Create(_umbracoRequestPathsOptions),
            Options.Create(_deliveryApiSettings));
        Assert.That(umbracoRequestPaths.IsBackOfficeRequest(source.AbsolutePath), Is.EqualTo(expected));
    }

    [TestCase("http://www.domain.com/some/path", false)]
    [TestCase("http://www.domain.com/umbraco/surface/blah", false)]
    [TestCase("http://www.domain.com/umbraco/api/blah", false)]
    [TestCase("http://www.domain.com/umbraco/management/api/v1.0/my/controller/action/", true)]
    public void Force_Back_Office_Request_With_Request_Paths_Options(string input, bool expected)
    {
        var source = new Uri(input);
        var hostingEnvironment = CreateHostingEnvironment();
        var umbracoRequestPathsOptions = new UmbracoRequestPathsOptions
        {
            IsBackOfficeRequest = _ => true
        };
        var umbracoRequestPaths = new UmbracoRequestPaths(
            hostingEnvironment,
            Options.Create(umbracoRequestPathsOptions),
            Options.Create(_deliveryApiSettings));
        Assert.That(umbracoRequestPaths.IsBackOfficeRequest(source.AbsolutePath), Is.EqualTo(expected));
    }

    [TestCase("http://www.domain.com/umbraco/delivery/api/v2/content/item/1234", "", true)]
    [TestCase("http://www.domain.com/Umbraco/Delivery/Api/v2/content", "", true)]
    [TestCase("http://www.domain.com/myvdir/umbraco/delivery/api/v2/content", "myvdir", true)]
    [TestCase("http://www.domain.com/umbraco/management/api/v1/document", "", false)]
    [TestCase("http://www.domain.com/umbraco/api/blah", "", false)]
    [TestCase("http://www.domain.com/delivery/api/v2/content", "", false)]
    [TestCase("http://www.domain.com/some/page", "", false)]
    public void Is_Delivery_Api_Request(string input, string virtualPath, bool expected)
    {
        var source = new Uri(input);
        var umbracoRequestPaths = new UmbracoRequestPaths(
            CreateHostingEnvironment(virtualPath),
            Options.Create(_umbracoRequestPathsOptions),
            Options.Create(_deliveryApiSettings));
        Assert.That(umbracoRequestPaths.IsDeliveryApiRequest(source.AbsolutePath), Is.EqualTo(expected));
    }

    [TestCase("/favicon.ico", true)]
    [TestCase("/umbraco_client/Tree/treeIcons.css", true)]
    [TestCase("/test/test.aspx", true)]
    [TestCase("/test/test.js", true)]
    [TestCase("/umbraco/delivery/api/v1.0/my/controller/some.file", false)]
    [TestCase("/umbraco/delivery/api/v2/media/item/%2Froot%20folder%2Fchild%20folder%2Funicorn.png%2F", false)]
    public void Is_Client_Side_Request_Delivery_Api_Enabled(string url, bool assert)
    {
        var hostingEnvironment = CreateHostingEnvironment();
        var umbracoRequestPaths = new UmbracoRequestPaths(
            hostingEnvironment,
            Options.Create(_umbracoRequestPathsOptions),
            Options.Create(new DeliveryApiSettings { Enabled = true }));

        var uri = new Uri("http://test.com" + url);
        var result = umbracoRequestPaths.IsClientSideRequest(uri.AbsolutePath);
        Assert.That(result, Is.EqualTo(assert));
    }
}
