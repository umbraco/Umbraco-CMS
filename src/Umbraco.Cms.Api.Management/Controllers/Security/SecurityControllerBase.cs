using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Api.Management.Controllers.Security;

/// <summary>
/// Serves as the base controller for implementing security-related operations in the management API.
/// Provides common functionality for derived security controllers.
/// </summary>
[VersionedApiBackOfficeRoute("security")]
[ApiExplorerSettings(GroupName = "Security")]
public abstract class SecurityControllerBase : ManagementApiControllerBase
{
    protected IActionResult UserOperationStatusResult(UserOperationStatus status, ErrorMessageResult? errorMessageResult = null) =>
        OperationStatusResult(status, problemDetailsBuilder => status switch
        {
            UserOperationStatus.UserNotFound => NotFound(problemDetailsBuilder
                .WithTitle("The user was not found")
                .WithDetail("The specified user was not found.")
                .Build()),
            UserOperationStatus.InvalidPasswordResetToken => BadRequest(problemDetailsBuilder
                .WithTitle("The password reset token was invalid")
                .WithDetail("The specified password reset token was either used already or wrong.")
                .Build()),
            UserOperationStatus.CancelledByNotification => BadRequest(problemDetailsBuilder
                .WithTitle("Cancelled by notification")
                .WithDetail("A notification handler prevented the user operation.")
                .Build()),
            UserOperationStatus.UnknownFailure => BadRequest(problemDetailsBuilder
                .WithTitle("Unknown failure")
                .WithDetail(errorMessageResult?.Error?.ErrorMessage ?? "The error was unknown")
                .Build()),
            UserOperationStatus.ApplicationUrlNotConfigured => BadRequest(problemDetailsBuilder
                .WithTitle("Application URL not configured")
                .WithDetail("The application URL is not configured. Set Umbraco:CMS:WebRouting:UmbracoApplicationUrl in configuration, or change Umbraco:CMS:WebRouting:ApplicationUrlDetection to 'FirstRequest' or 'EveryRequest'.")
                .Build()),
            UserOperationStatus.PasswordResetUnavailable => BadRequest(problemDetailsBuilder
                .WithTitle("Password reset unavailable")
                .WithDetail("Password reset is not currently available because email cannot currently be sent.")
                .Build()),
            UserOperationStatus.UserInvitePending => BadRequest(problemDetailsBuilder
                .WithTitle("The user has not accepted their invitation")
                .WithDetail("The password can't be reset because the user has not yet accepted their invitation.")
                .Build()),
            UserOperationStatus.UserDisabled => BadRequest(problemDetailsBuilder
                .WithTitle("The user account is disabled")
                .WithDetail("The password can't be reset because the user account is disabled.")
                .Build()),
            _ => StatusCode(StatusCodes.Status500InternalServerError, problemDetailsBuilder
                .WithTitle("Unknown user operation status.")
                .Build()),
        });
}
