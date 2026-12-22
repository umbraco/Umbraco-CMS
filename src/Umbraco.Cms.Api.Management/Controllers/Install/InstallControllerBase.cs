using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Filters;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.Installer;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Api.Management.Controllers.Install;

/// <summary>
/// Serves as the base class for controllers that handle installation-related API endpoints in Umbraco CMS.
/// </summary>
[AllowAnonymous]
[VersionedApiBackOfficeRoute("install")]
[ApiExplorerSettings(GroupName = "Install")]
[RequireRuntimeLevel(RuntimeLevel.Install)]
public abstract class InstallControllerBase : ManagementApiControllerBase
{
    protected IActionResult InstallOperationResult(InstallOperationStatus status, InstallationResult? result = null) =>
        status is InstallOperationStatus.Success
            ? Ok()
            : OperationStatusResult(status, problemDetailsBuilder => status switch
            {
                InstallOperationStatus.UnknownDatabaseProvider => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("The database provider is unknown.")
                    .Build()),
                InstallOperationStatus.MissingConnectionString => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("The connection string is missing.")
                    .Build()),
                InstallOperationStatus.MissingProviderName => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("The provider name is missing.")
                    .Build()),
                InstallOperationStatus.DatabaseConnectionFailed => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("Could not connect to the database. See the log files for details.")
                    .Build()),
                InstallOperationStatus.DatabaseLoginFailed => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("The database login failed. Check the username and password. See the log files for details.")
                    .Build()),
                InstallOperationStatus.DatabaseNotAccessible => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("The database does not exist, or the user does not have access to it. See the log files for details.")
                    .Build()),
                InstallOperationStatus.DatabaseServerUnreachable => BadRequest(problemDetailsBuilder
                    .WithTitle("Invalid database configuration")
                    .WithDetail("Could not reach the database server. Check the server address and that the server is running. See the log files for details.")
                    .Build()),
                InstallOperationStatus.InstallFailed => StatusCode(StatusCodes.Status500InternalServerError, problemDetailsBuilder
                    .WithTitle("Install failed")
                    .WithDetail(result?.ErrorMessage ?? "An unknown error occurred.")
                    .Build()),
                _ => StatusCode(StatusCodes.Status500InternalServerError, problemDetailsBuilder
                    .WithTitle("Unknown install operation status.")
                    .Build()),
            });
}
