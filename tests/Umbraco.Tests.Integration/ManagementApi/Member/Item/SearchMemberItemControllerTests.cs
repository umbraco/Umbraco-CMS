using System.Linq.Expressions;
using Umbraco.Cms.Api.Management.Controllers.Member.Item;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.Member.Item;

public class SearchMemberItemControllerTests : ManagementApiUserGroupTestBase<SearchMemberItemController>
{
    protected override Expression<Func<SearchMemberItemController, object>> MethodSelector =>
        x => x.SearchWithAllowedTypes(CancellationToken.None, "test", 0, 100, null);
}
