// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class ExternalMemberServiceTests
{
    [Test]
    public async Task ConvertToContentMemberAsync_Rolls_Back_When_The_Group_Memberships_Cannot_Be_Carried_Over()
    {
        var externalMember = new ExternalMemberIdentity { UserName = "user", Email = "user@example.com", Name = "User" };
        var repository = new Mock<IExternalMemberRepository>();
        repository
            .Setup(x => x.GetByKeyAsync(externalMember.Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(externalMember);
        repository
            .Setup(x => x.GetRolesAsync(externalMember.Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(["Gold"]);

        var memberService = new Mock<IMemberService>();
        memberService
            .Setup(x => x.CreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<IMember>());
        memberService
            .Setup(x => x.SaveAsync(It.IsAny<IMember>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Succeed(ContentSaveOperationStatus.Success));
        memberService
            .Setup(x => x.AssignRolesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Attempt.Fail(MemberRoleOperationStatus.CancelledByNotification));

        var scope = new Mock<ICoreScope>();
        var scopeProvider = new Mock<ICoreScopeProvider>();
        scopeProvider
            .Setup(x => x.CreateCoreScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher>(),
                It.IsAny<IScopedNotificationPublisher>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(scope.Object);

        var externalMemberService = new ExternalMemberService(
            scopeProvider.Object,
            Mock.Of<ILoggerFactory>(),
            Mock.Of<IEventMessagesFactory>(),
            repository.Object,
            memberService.Object,
            Mock.Of<IMemberGroupService>(),
            Mock.Of<IExternalLoginWithKeyRepository>(),
            Mock.Of<IOptionsMonitor<SecuritySettings>>(x => x.CurrentValue == new SecuritySettings()));

        Attempt<IMember?, ExternalMemberOperationStatus> result =
            await externalMemberService.ConvertToContentMemberAsync(externalMember.Key, "member", null, CancellationToken.None);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(ExternalMemberOperationStatus.CancelledByNotification, result.Status);
        repository.Verify(x => x.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        scope.Verify(x => x.Complete(), Times.Never);
    }
}
