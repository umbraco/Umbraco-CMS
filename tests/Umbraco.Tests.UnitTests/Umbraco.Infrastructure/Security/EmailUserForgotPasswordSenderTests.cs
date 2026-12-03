using System.Globalization;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Mail;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Email;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Security;
using Umbraco.Cms.Tests.Common;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Security;

[TestFixture]
public class EmailUserForgotPasswordSenderTests
{
    [Test]
    public async Task IsPasswordResetAvailableAsync_Returns_False_Without_Checking_Email_When_Password_Reset_Is_Not_Allowed()
    {
        var emailSenderMock = new Mock<IEmailSender>();
        emailSenderMock.Setup(x => x.IsEmailAvailableAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var sender = CreateSender(allowPasswordReset: false, emailSenderMock.Object);

        Assert.IsFalse(await sender.IsPasswordResetAvailableAsync());
        emailSenderMock.Verify(x => x.IsEmailAvailableAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task IsPasswordResetAvailableAsync_Returns_Email_Availability_When_Password_Reset_Is_Allowed(bool isEmailAvailable)
    {
        var emailSenderMock = new Mock<IEmailSender>();
        emailSenderMock.Setup(x => x.IsEmailAvailableAsync(It.IsAny<CancellationToken>())).ReturnsAsync(isEmailAvailable);
        var sender = CreateSender(allowPasswordReset: true, emailSenderMock.Object);

        Assert.AreEqual(isEmailAvailable, await sender.IsPasswordResetAvailableAsync());
    }

    [TestCase(UserAccountNotActiveReason.InvitationPending, "invitePendingEmailCopyFormat")]
    [TestCase(UserAccountNotActiveReason.Disabled, "accountDisabledEmailCopyFormat")]
    public async Task SendAccountNotActive_Sends_Email_For_The_Reason(UserAccountNotActiveReason reason, string expectedBodyKey)
    {
        var textServiceMock = new Mock<ILocalizedTextService>();
        textServiceMock
            .Setup(x => x.ConvertToSupportedCultureWithRegionCode(It.IsAny<CultureInfo>()))
            .Returns<CultureInfo>(culture => culture);
        textServiceMock
            .Setup(x => x.Localize(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CultureInfo?>(), It.IsAny<IDictionary<string, string?>?>()))
            .Returns<string?, string?, CultureInfo?, IDictionary<string, string?>?>((area, alias, _, _) => $"{area}/{alias}");
        var emailSenderMock = new Mock<IEmailSender>();
        var sender = new EmailUserForgotPasswordSender(
            emailSenderMock.Object,
            textServiceMock.Object,
            new TestOptionsMonitor<GlobalSettings>(new GlobalSettings()),
            new TestOptionsMonitor<SecuritySettings>(new SecuritySettings()));
        var recipient = Mock.Of<IUser>(x => x.Language == "en-US" && x.Name == "Test" && x.Email == "test@umbraco.com" && x.Username == "test@umbraco.com");

        await sender.SendAccountNotActive(new UserAccountNotActiveMessage { Recipient = recipient, Reason = reason });

        emailSenderMock.Verify(
            x => x.SendAsync(
                It.Is<EmailMessage>(m => m.Subject == "login/accountNotActiveEmailCopySubject" && m.Body == $"login/{expectedBodyKey}" && m.To.Single().Contains("test@umbraco.com")),
                Constants.Web.EmailTypes.AccountNotActive,
                true,
                It.IsAny<TimeSpan?>()),
            Times.Once);
    }

    private static EmailUserForgotPasswordSender CreateSender(bool allowPasswordReset, IEmailSender emailSender)
        => new(
            emailSender,
            Mock.Of<ILocalizedTextService>(),
            new TestOptionsMonitor<GlobalSettings>(new GlobalSettings()),
            new TestOptionsMonitor<SecuritySettings>(new SecuritySettings { AllowPasswordReset = allowPasswordReset }));
}
