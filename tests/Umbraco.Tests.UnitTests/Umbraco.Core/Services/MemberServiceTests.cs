// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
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

    private static MemberService CreateMemberService(IMemberTypeRepository memberTypeRepository)
        => new(
            TestHelper.CoreScopeProvider,
            Mock.Of<ILoggerFactory>(),
            Mock.Of<IEventMessagesFactory>(),
            Mock.Of<IMemberGroupService>(),
            Mock.Of<IAsyncMemberRepository>(),
            memberTypeRepository,
            Mock.Of<IAsyncMemberGroupRepository>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IUserIdKeyResolver>());
}
