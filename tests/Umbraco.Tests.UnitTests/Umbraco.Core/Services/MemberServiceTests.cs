// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Moq;
using Umbraco.Cms.Core;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.UnitTests.TestHelpers;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Core.Services;

[TestFixture]
public class MemberServiceTests
{
    [TestCase("INFO@EXAMPLE.COM", "info@example.com")]
    [TestCase(" Iris@Example.com ", "iris@example.com")]
    [SetCulture("tr-TR")] // tr-TR lower-cases "I" to a dotless "ı"
    public void Create_Lowercases_The_Email_With_The_Invariant_Culture(string email, string expected)
    {
        MemberService memberService = CreateMemberService(Mock.Of<IMemberTypeRepository>());
        IMemberType memberType = new MemberTypeBuilder().Build();

        IMember member = memberService.Create("user", email, "User", memberType);

        Assert.AreEqual(expected, member.Email);
    }

    [TestCase("INFO@EXAMPLE.COM", "info@example.com")]
    [TestCase(" Iris@Example.com ", "iris@example.com")]
    [SetCulture("tr-TR")] // tr-TR lower-cases "I" to a dotless "ı"
    public async Task CreateAsync_Lowercases_The_Email_With_The_Invariant_Culture(string email, string expected)
    {
        IMemberType memberType = new MemberTypeBuilder().Build();
        var memberTypeRepository = new Mock<IMemberTypeRepository>();
        memberTypeRepository
            .Setup(x => x.GetAsync(memberType.Alias, It.IsAny<CancellationToken>()))
            .ReturnsAsync(memberType);
        MemberService memberService = CreateMemberService(memberTypeRepository.Object);

        IMember member = await memberService.CreateAsync("user", email, "User", memberType.Alias, CancellationToken.None);

        Assert.AreEqual(expected, member.Email);
    }

    [Test]
    public async Task DeleteRoleAsync_Checks_The_Stored_Role_Name_For_Members()
    {
        IMemberGroup group = new MemberGroup { Name = "Admin", Key = Guid.NewGuid() };
        var memberGroupRepository = new Mock<IAsyncMemberGroupRepository>();
        memberGroupRepository
            .Setup(x => x.GetByNamesAsync(It.Is<IReadOnlyCollection<string>>(names => names.Single() == "admin"), It.IsAny<CancellationToken>()))
            .ReturnsAsync([group]);
        var memberRepository = new Mock<IAsyncMemberRepository>();
        memberRepository
            .Setup(x => x.GetByMemberGroupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        memberRepository
            .Setup(x => x.GetByMemberGroupAsync("Admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync([Mock.Of<IMember>()]);
        var memberGroupService = new Mock<IMemberGroupService>();
        MemberService memberService = CreateMemberService(
            Mock.Of<IMemberTypeRepository>(),
            memberRepository.Object,
            memberGroupRepository.Object,
            memberGroupService.Object);

        Attempt<MemberRoleOperationStatus> result = await memberService.DeleteRoleAsync("admin", true, CancellationToken.None);

        Assert.IsFalse(result.Success);
        Assert.AreEqual(MemberRoleOperationStatus.RoleInUse, result.Result);
        memberGroupService.Verify(x => x.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static MemberService CreateMemberService(
        IMemberTypeRepository memberTypeRepository,
        IAsyncMemberRepository? memberRepository = null,
        IAsyncMemberGroupRepository? memberGroupRepository = null,
        IMemberGroupService? memberGroupService = null)
        => new(
            TestHelper.CoreScopeProvider,
            Mock.Of<ILoggerFactory>(),
            Mock.Of<IEventMessagesFactory>(),
            memberGroupService ?? Mock.Of<IMemberGroupService>(),
            memberRepository ?? Mock.Of<IAsyncMemberRepository>(),
            memberTypeRepository,
            memberGroupRepository ?? Mock.Of<IAsyncMemberGroupRepository>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IUserIdKeyResolver>());
}
