using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.EFCore;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Persistence.Repositories;

/// <summary>
///     The orderings of the member repository against sequences in which the position of a row, its node id and
///     its sort order all disagree. A database returns rows that tie in the order it stored them, which is the
///     order of their node ids, so a missing tiebreak does not show there.
/// </summary>
[TestFixture]
internal sealed class AsyncMemberRepositoryOrderingTests
{
    private const int ZuluTypeId = 10;
    private const int AlphaTypeId = 20;

    private static readonly DateTime _oldDate = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _sharedDate = new(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _recentDate = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    // The type with the lower id has the later name, so ordering by the type's id gives the reverse.
    private static readonly List<NodeDto> _memberTypeNodes =
    [
        new() { NodeId = ZuluTypeId, Text = "Zulu Members" },
        new() { NodeId = AlphaTypeId, Text = "Alpha Members" },
    ];

    [Test]
    public void OrderBySortOrder_Orders_By_Sort_Order_Then_By_Node_Id()
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 300, sortOrder: 2),
            CreateRow(nodeId: 200, sortOrder: 2),
            CreateRow(nodeId: 100, sortOrder: 5),
            CreateRow(nodeId: 400, sortOrder: 1),
        ];

        List<int> nodeIds = NodeIds(AsyncMemberRepository.OrderBySortOrder(rows.AsQueryable()));

        Assert.That(nodeIds, Is.EqualTo(new[] { 400, 200, 300, 100 }));
    }

    [Test]
    public void OrderGroupMembers_Orders_By_Latest_Version_Date_Then_By_Sort_Order_Then_By_Node_Id()
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 300, sortOrder: 5, versionDate: _sharedDate),
            CreateRow(nodeId: 200, sortOrder: 5, versionDate: _sharedDate),
            CreateRow(nodeId: 100, sortOrder: 9, versionDate: _sharedDate),
            CreateRow(nodeId: 400, sortOrder: 20, versionDate: _recentDate),
            CreateRow(nodeId: 50, sortOrder: 1, versionDate: _oldDate),
        ];

        List<int> nodeIds = NodeIds(AsyncMemberRepository.OrderGroupMembers(rows.AsQueryable()));

        Assert.That(nodeIds, Is.EqualTo(new[] { 400, 200, 300, 100, 50 }));
    }

    [Test]
    public void OrderByText_Orders_By_The_Text_Then_By_Node_Id()
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 300, sortOrder: 1, name: "Same"),
            CreateRow(nodeId: 200, sortOrder: 2, name: "Same"),
            CreateRow(nodeId: 100, sortOrder: 3, name: "Zulu"),
            CreateRow(nodeId: 400, sortOrder: 4, name: "Alpha"),
        ];

        List<int> nodeIds = NodeIds(AsyncMemberRepository.OrderByText(rows.AsQueryable(), joined => joined.Node.Text));

        Assert.That(nodeIds, Is.EqualTo(new[] { 400, 200, 300, 100 }));
    }

    [Test]
    public void OrderFilterPage_Without_A_Field_Orders_By_Node_Id()
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 300, sortOrder: 1, name: "Alpha"),
            CreateRow(nodeId: 100, sortOrder: 3, name: "Charlie"),
            CreateRow(nodeId: 200, sortOrder: 2, name: "Bravo"),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(OrderFilterPage(rows, ordering: null), Is.EqualTo(new[] { 100, 200, 300 }));
            Assert.That(OrderFilterPage(rows, new Ordering(" ", Direction.Descending)), Is.EqualTo(new[] { 100, 200, 300 }));
        });
    }

    [TestCase("username")]
    [TestCase("name")]
    [TestCase("email")]
    public void OrderFilterPage_Breaks_Ties_By_Ascending_Node_Id_In_Both_Directions(string orderBy)
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 300, sortOrder: 1, name: "Same", email: "same@example.com", username: "same"),
            CreateRow(nodeId: 100, sortOrder: 3, name: "Same", email: "same@example.com", username: "same"),
            CreateRow(nodeId: 200, sortOrder: 2, name: "Zulu", email: "zulu@example.com", username: "zulu"),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(OrderFilterPage(rows, Ordering.By(orderBy)), Is.EqualTo(new[] { 100, 300, 200 }));
            Assert.That(
                OrderFilterPage(rows, Ordering.By(orderBy, Direction.Descending)),
                Is.EqualTo(new[] { 200, 100, 300 }),
                "the tiebreak stays ascending on node id when the field is ordered descending");
        });
    }

    [Test]
    public void OrderFilterPage_By_Member_Type_Orders_By_The_Types_Name_Then_By_Name_Then_By_Node_Id()
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 400, memberTypeId: ZuluTypeId, name: "Bravo"),
            CreateRow(nodeId: 300, memberTypeId: AlphaTypeId, name: "Charlie"),
            CreateRow(nodeId: 200, memberTypeId: AlphaTypeId, name: "Charlie"),
            CreateRow(nodeId: 100, memberTypeId: ZuluTypeId, name: "Alpha"),
            CreateRow(nodeId: 500, memberTypeId: AlphaTypeId, name: "Delta"),
        ];

        Assert.Multiple(() =>
        {
            Assert.That(OrderFilterPage(rows, Ordering.By("memberType")), Is.EqualTo(new[] { 200, 300, 500, 100, 400 }));
            Assert.That(
                OrderFilterPage(rows, Ordering.By("memberType", Direction.Descending)),
                Is.EqualTo(new[] { 400, 100, 500, 200, 300 }),
                "the names follow the direction of the types; the tiebreak stays ascending on node id");
        });
    }

    [Test]
    public void OrderFilterPage_Rejects_Another_Field() =>
        Assert.Throws<NotSupportedException>(() => OrderFilterPage([CreateRow(nodeId: 100)], Ordering.By("lastLoginDate")));

    [TestCase("email")]
    [TestCase("loginName")]
    [TestCase("userName")]
    [TestCase("failedPasswordAttempts")]
    [TestCase("approved")]
    [TestCase("lockedOut")]
    [TestCase("lastLockoutDate")]
    [TestCase("lastLoginDate")]
    [TestCase("lastPasswordChangeDate")]
    public void ApplyOrdering_By_A_Member_Field_Breaks_Ties_By_Ascending_Node_Id(string orderBy)
    {
        List<MemberJoinRow> rows =
        [
            CreateRow(nodeId: 200, sortOrder: 1),
            CreateRow(nodeId: 100, sortOrder: 2),
        ];

        List<int> NodeIdsOrderedBy(Direction direction) =>
            NodeIds(AsyncMemberRepository.ApplyOrdering(
                rows.AsQueryable(),
                new List<UserDto>().AsQueryable(),
                Ordering.By(orderBy, direction),
                AsyncMemberRepository.OrderByMemberField));

        Assert.Multiple(() =>
        {
            Assert.That(NodeIdsOrderedBy(Direction.Ascending), Is.EqualTo(new[] { 100, 200 }));
            Assert.That(NodeIdsOrderedBy(Direction.Descending), Is.EqualTo(new[] { 100, 200 }));
        });
    }

    [TestCase("name")]
    [TestCase("sortorder")]
    [TestCase("nosuchfield")]
    public void OrderByMemberField_Declines_A_Field_That_Is_Not_A_Member_Field(string field) =>
        Assert.That(AsyncMemberRepository.OrderByMemberField(new List<MemberJoinRow>().AsQueryable(), field, descending: false), Is.Null);

    private static List<int> OrderFilterPage(List<MemberJoinRow> rows, Ordering? ordering) =>
        NodeIds(AsyncMemberRepository.OrderFilterPage(rows.AsQueryable(), _memberTypeNodes.AsQueryable(), ordering));

    private static List<int> NodeIds(IQueryable<MemberJoinRow> rows) => [.. rows.Select(row => row.Node.NodeId)];

    private static MemberJoinRow CreateRow(
        int nodeId,
        int sortOrder = 0,
        string name = "Same",
        string email = "same@example.com",
        string username = "same",
        int memberTypeId = ZuluTypeId,
        DateTime? versionDate = null) =>
        new()
        {
            Node = new NodeDto { NodeId = nodeId, SortOrder = sortOrder, Text = name },
            Content = new ContentDto { NodeId = nodeId, ContentTypeId = memberTypeId },
            ContentVersion = new ContentVersionDto { NodeId = nodeId, VersionDate = versionDate ?? _sharedDate },
            Member = new MemberDto { NodeId = nodeId, Email = email, LoginName = username },
        };
}
