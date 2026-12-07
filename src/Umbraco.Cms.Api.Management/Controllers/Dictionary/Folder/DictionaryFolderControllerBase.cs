using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Permissions;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Authorization;

namespace Umbraco.Cms.Api.Management.Controllers.Dictionary.Folder;

/// <summary>
///     Base class for the controllers that manage dictionary item folders.
/// </summary>
[VersionedApiBackOfficeRoute("dictionary/folder")]
[ApiExplorerSettings(GroupName = "Dictionary")]
[Authorize(Policy = AuthorizationPolicies.TreeAccessDictionary)]
[RequiresPermissionsFor(Constants.Permissions.Entities.DictionaryItem.Resource)]
public abstract class DictionaryFolderControllerBase : FolderManagementControllerBase<IDictionaryItem>
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryFolderControllerBase"/> class.
    /// </summary>
    /// <param name="backOfficeSecurityAccessor">The back office security accessor.</param>
    /// <param name="dictionaryItemContainerService">The dictionary item container service.</param>
    protected DictionaryFolderControllerBase(
        IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
        IDictionaryItemContainerService dictionaryItemContainerService)
        : base(backOfficeSecurityAccessor, dictionaryItemContainerService)
    {
    }
}
