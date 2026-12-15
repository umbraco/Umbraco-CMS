using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentEditing.Validation;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Services;

/// <summary>
/// Provides services for validating, creating, updating, and deleting members, including support for member data
/// validation, password management, role assignment, and two-factor authentication operations.
/// </summary>
internal sealed class MemberEditingService : IMemberEditingService
{
    private readonly IMemberService _memberService;
    private readonly IMemberTypeService _memberTypeService;
    private readonly IMemberContentEditingService _memberContentEditingService;
    private readonly IMemberManager _memberManager;
    private readonly ITwoFactorLoginService _twoFactorLoginService;
    private readonly IPasswordChanger<MemberIdentityUser> _passwordChanger;
    private readonly ILogger<MemberEditingService> _logger;
    private readonly IMemberGroupService _memberGroupService;
    private readonly SecuritySettings _securitySettings;
    private readonly IExternalMemberService _externalMemberService;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemberEditingService"/> class.
    /// </summary>
    /// <param name="memberService">The <see cref="IMemberService"/> used for member operations.</param>
    /// <param name="memberTypeService">The <see cref="IMemberTypeService"/> used for member type operations.</param>
    /// <param name="memberContentEditingService">The <see cref="IMemberContentEditingService"/> used for editing member content.</param>
    /// <param name="memberManager">The <see cref="IMemberManager"/> for managing member authentication and identity.</param>
    /// <param name="twoFactorLoginService">The <see cref="ITwoFactorLoginService"/> for handling two-factor authentication.</param>
    /// <param name="passwordChanger">The <see cref="IPasswordChanger{MemberIdentityUser}"/> for changing member passwords.</param>
    /// <param name="logger">The <see cref="ILogger{MemberEditingService}"/> for logging.</param>
    /// <param name="memberGroupService">The <see cref="IMemberGroupService"/> for managing member groups.</param>
    /// <param name="securitySettings">The <see cref="IOptions{SecuritySettings}"/> containing security configuration.</param>
    /// <param name="externalMemberService">The <see cref="IExternalMemberService"/> for cross-store uniqueness validation.</param>
    public MemberEditingService(
        IMemberService memberService,
        IMemberTypeService memberTypeService,
        IMemberContentEditingService memberContentEditingService,
        IMemberManager memberManager,
        ITwoFactorLoginService twoFactorLoginService,
        IPasswordChanger<MemberIdentityUser> passwordChanger,
        ILogger<MemberEditingService> logger,
        IMemberGroupService memberGroupService,
        IOptions<SecuritySettings> securitySettings,
        IExternalMemberService externalMemberService)
    {
        _memberService = memberService;
        _memberTypeService = memberTypeService;
        _memberContentEditingService = memberContentEditingService;
        _memberManager = memberManager;
        _twoFactorLoginService = twoFactorLoginService;
        _passwordChanger = passwordChanger;
        _logger = logger;
        _memberGroupService = memberGroupService;
        _securitySettings = securitySettings.Value;
        _externalMemberService = externalMemberService;
    }

    /// <summary>
    /// Gets a member by its unique identifier asynchronously.
    /// </summary>
    /// <param name="key">The unique identifier of the member.</param>
    /// <returns>The member if found; otherwise, null.</returns>
    public Task<IMember?> GetAsync(Guid key)
        => _memberService.GetByIdAsync(key, CancellationToken.None);

    /// <summary>
    /// Validates the creation of a member based on the provided create model.
    /// </summary>
    /// <param name="createModel">The model containing member creation details.</param>
    /// <returns>A task that represents the asynchronous validation operation. The task result contains an attempt with the content validation result and operation status.</returns>
    public async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateCreateAsync(
        MemberCreateModel createModel) =>
        await ValidateMember(createModel, null, createModel.Password, createModel.ContentTypeKey);



    /// <summary>
    /// Asynchronously validates an update operation for a member identified by the specified key, using the provided update model.
    /// </summary>
    /// <param name="key">The unique identifier (GUID) of the member to validate for update.</param>
    /// <param name="updateModel">The <see cref="MemberUpdateModel"/> containing the updated member data.</param>
    /// <returns>A <see cref="Task{TResult}"/> that, when completed, contains an <see cref="Attempt{ContentValidationResult, ContentEditingOperationStatus}"/> indicating whether the update is valid and, if not, the validation errors and status.</returns>
    public async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateUpdateAsync(Guid key, MemberUpdateModel updateModel)
    {
        IMember? member = await _memberService.GetByIdAsync(key, CancellationToken.None);
        if (member is null)
        {
            return Attempt.FailWithStatus(ContentEditingOperationStatus.NotFound, new ContentValidationResult());
        }

        return await ValidateMember(updateModel, key, updateModel.NewPassword, member.ContentType.Key);
    }

    /// <summary>
    /// Asynchronously creates a new member using the provided member creation model and user context.
    /// </summary>
    /// <param name="createModel">The model containing the data required to create the member, including username, email, password, and member type.</param>
    /// <param name="user">The user performing the creation operation.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation. The result is an <see cref="Attempt{MemberCreateResult, MemberEditingStatus}"/> indicating whether the member was created successfully, along with the creation result and status information describing any validation or processing issues.
    /// </returns>
    public async Task<Attempt<MemberCreateResult, MemberEditingStatus>> CreateAsync(MemberCreateModel createModel, IUser user)
    {
        var status = new MemberEditingStatus();

        MemberEditingOperationStatus validationStatus = await ValidateMemberDataAsync(createModel, null, createModel.Password);
        if (validationStatus is not MemberEditingOperationStatus.Success)
        {
            status.MemberEditingOperationStatus = validationStatus;
            return Attempt.FailWithStatus(status, new MemberCreateResult());
        }

        IMemberType? memberType = await _memberTypeService.GetAsync(createModel.ContentTypeKey);
        if (memberType is null)
        {
            status.MemberEditingOperationStatus = MemberEditingOperationStatus.MemberTypeNotFound;
            return Attempt.FailWithStatus(status, new MemberCreateResult());
        }

        // this should be validated already so it's OK to throw an exception here
        var memberName = createModel.Variants.FirstOrDefault(v => v.Culture is null)?.Name
                         ?? throw new ArgumentException("Expected an invariant variant for the member name.", nameof(createModel));

        var identityMember = MemberIdentityUser.CreateNew(
            createModel.Username,
            createModel.Email,
            memberType.Alias,
            createModel.IsApproved,
            memberName,
            createModel.Key);

        IdentityResult createResult = await _memberManager.CreateAsync(identityMember, createModel.Password);
        if (createResult.Succeeded is false)
        {
            return IdentityMemberCreationFailed(createResult, status);
        }

        IMember member = await _memberService.GetByUsernameAsync(createModel.Username, CancellationToken.None)
                          ?? throw new InvalidOperationException("Member creation succeeded, but member could not be found by username.");

        var updateRolesResult = await UpdateRoles(createModel.Roles, identityMember);
        if (updateRolesResult is false)
        {
            status.MemberEditingOperationStatus = MemberEditingOperationStatus.RoleAssignmentFailed;
            return Attempt.FailWithStatus(status, new MemberCreateResult { Content = member });
        }

        Attempt<MemberUpdateResult, ContentEditingOperationStatus> contentUpdateResult = await _memberContentEditingService.UpdateAsync(member, createModel, user.Key);

        status.MemberEditingOperationStatus = MemberEditingOperationStatus.Success;
        status.ContentEditingOperationStatus = contentUpdateResult.Status;

        return contentUpdateResult.Success
            ? Attempt.SucceedWithStatus(status, new MemberCreateResult { Content = member, ValidationResult = contentUpdateResult.Result.ValidationResult })
            : Attempt.FailWithStatus(status, new MemberCreateResult { Content = member });
    }

    /// <summary>
    /// Asynchronously updates a member with the specified data and user context.
    /// </summary>
    /// <param name="key">The unique identifier (GUID) of the member to update.</param>
    /// <param name="updateModel">A <see cref="MemberUpdateModel"/> containing the updated member data and properties.</param>
    /// <param name="user">The <see cref="IUser"/> performing the update operation, used for permissions and auditing.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation. The result is an <see cref="Attempt{TResult, TStatus}"/>, where <c>TResult</c> is a <see cref="MemberUpdateResult"/> containing the updated member (and validation results), and <c>TStatus</c> is a <see cref="MemberEditingStatus"/> describing the outcome and any errors encountered during the update process.
    /// </returns>
    public async Task<Attempt<MemberUpdateResult, MemberEditingStatus>> UpdateAsync(Guid key, MemberUpdateModel updateModel, IUser user)
    {
        var status = new MemberEditingStatus();

        IMember? member = await _memberService.GetByIdAsync(key, CancellationToken.None);
        if (member is null)
        {
            status.ContentEditingOperationStatus = ContentEditingOperationStatus.NotFound;
            return Attempt.FailWithStatus(status, new MemberUpdateResult());
        }

        if (user.HasAccessToSensitiveData() is false)
        {
            // The member account state gated by sensitive data access was withheld from this user, so the
            // update model carries default values for it rather than the member's own. Restore it from the
            // member before proceeding: otherwise saving silently resets state the user is not permitted to
            // see, let alone change.
            updateModel.IsApproved = member.IsApproved;
            updateModel.IsLockedOut = member.IsLockedOut;
            updateModel.IsTwoFactorEnabled = await _twoFactorLoginService.IsTwoFactorEnabledAsync(member.Key);
        }

        MemberIdentityUser? identityMember = await _memberManager.FindByIdAsync(member.Id.ToString(CultureInfo.InvariantCulture));
        if (identityMember is null)
        {
            status.MemberEditingOperationStatus = MemberEditingOperationStatus.MemberNotFound;
            return Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
        }

        MemberEditingOperationStatus validationStatus = await ValidateMemberDataAsync(updateModel, member.Key, updateModel.NewPassword);
        if (validationStatus is not MemberEditingOperationStatus.Success)
        {
            status.MemberEditingOperationStatus = validationStatus;
            return Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
        }

        if (identityMember.IsLockedOut && updateModel.IsLockedOut is false)
        {
            var unlockResult = await UnlockMember(identityMember);
            if (unlockResult is false)
            {
                status.MemberEditingOperationStatus = MemberEditingOperationStatus.UnlockFailed;
                return Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
            }
        }

        if (updateModel.IsTwoFactorEnabled is false)
        {
            var disableTwoFactorResult = await DisableTwoFactor(member);
            if (disableTwoFactorResult is false)
            {
                status.MemberEditingOperationStatus = MemberEditingOperationStatus.DisableTwoFactorFailed;
                return Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
            }
        }

        if (updateModel.NewPassword.IsNullOrWhiteSpace() is false)
        {
            var changePasswordResult = await ChangePassword(member, updateModel.OldPassword, updateModel.NewPassword, user);
            if (changePasswordResult is false)
            {
                status.MemberEditingOperationStatus = MemberEditingOperationStatus.PasswordChangeFailed;
                return Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
            }
        }

        var updateRolesResult = await UpdateRoles(updateModel.Roles, identityMember);
        if (updateRolesResult is false)
        {
            status.MemberEditingOperationStatus = MemberEditingOperationStatus.RoleAssignmentFailed;
            return Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
        }

        member.IsLockedOut = updateModel.IsLockedOut;
        member.IsApproved = updateModel.IsApproved;
        member.Email = updateModel.Email;
        member.Username = updateModel.Username;

        Attempt<MemberUpdateResult, ContentEditingOperationStatus> contentUpdateResult = await _memberContentEditingService.UpdateAsync(member, updateModel, user.Key);

        status.MemberEditingOperationStatus = MemberEditingOperationStatus.Success;
        status.ContentEditingOperationStatus = contentUpdateResult.Status;

        return contentUpdateResult.Success
            ? Attempt.SucceedWithStatus(status, new MemberUpdateResult { Content = member, ValidationResult = contentUpdateResult.Result.ValidationResult })
            : Attempt.FailWithStatus(status, new MemberUpdateResult { Content = member });
    }

    /// <summary>
    /// Asynchronously deletes a member by its unique key.
    /// Checks for external-only members first and routes to the external member service if found.
    /// </summary>
    /// <param name="key">The unique key (identifier) of the member to delete.</param>
    /// <param name="userKey">The unique key (identifier) of the user performing the deletion.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The result is an <see cref="Attempt{T, TStatus}"/> containing the deleted <see cref="IMember"/> (if successful) and a <see cref="MemberEditingStatus"/> indicating the outcome of the operation.
    /// </returns>
    public async Task<Attempt<IMember?, MemberEditingStatus>> DeleteAsync(Guid key, Guid userKey)
    {
        // Check if this is an external-only member and delete via the external service.
        ExternalMemberIdentity? externalMember = await _externalMemberService.GetByKeyAsync(key, CancellationToken.None);
        if (externalMember is not null)
        {
            Attempt<ExternalMemberIdentity?, ExternalMemberOperationStatus> externalResult = await _externalMemberService.DeleteAsync(key, CancellationToken.None);
            return externalResult.Success
                ? Attempt.SucceedWithStatus(
                    new MemberEditingStatus
                    {
                        MemberEditingOperationStatus = MemberEditingOperationStatus.Success,
                    },
                    (IMember?)null)
                : Attempt.FailWithStatus(
                    new MemberEditingStatus
                    {
                        MemberEditingOperationStatus = MemberEditingOperationStatus.MemberNotFound,
                    },
                    (IMember?)null);
        }

        Attempt<IMember?, ContentEditingOperationStatus> contentDeleteResult = await _memberContentEditingService.DeleteAsync(key, userKey);
        return contentDeleteResult.Success
            ? Attempt.SucceedWithStatus(
                new MemberEditingStatus
                {
                    MemberEditingOperationStatus = MemberEditingOperationStatus.Success,
                    ContentEditingOperationStatus = contentDeleteResult.Status
                },
                contentDeleteResult.Result)
            : Attempt.FailWithStatus(
                new MemberEditingStatus
                {
                    MemberEditingOperationStatus = MemberEditingOperationStatus.Unknown,
                    ContentEditingOperationStatus = contentDeleteResult.Status
                },
                contentDeleteResult.Result);
    }

    /// <summary>
    /// Checks whether the specified key belongs to an external-only member.
    /// </summary>
    /// <param name="key">The unique key to check.</param>
    /// <returns><c>true</c> if the key belongs to an external-only member; otherwise, <c>false</c>.</returns>
    public async Task<bool> IsExternalMemberAsync(Guid key)
        => await _externalMemberService.GetByKeyAsync(key, CancellationToken.None) is not null;

    /// <inheritdoc />
    public async Task<ExternalMemberIdentity?> GetExternalMemberAsync(Guid key)
        => await _externalMemberService.GetByKeyAsync(key, CancellationToken.None);

    private async Task<Attempt<ContentValidationResult, ContentEditingOperationStatus>> ValidateMember(MemberEditingModelBase model, Guid? memberKey, string? password, Guid memberTypeKey)
    {
        var validationErrors = new List<PropertyValidationError>();
        MemberEditingOperationStatus validationStatus = await ValidateMemberDataAsync(model, memberKey, password);
        if (validationStatus is not MemberEditingOperationStatus.Success)
        {
            validationErrors.Add(MapStatusToPropertyValidationError(validationStatus));
        }
        Attempt<ContentValidationResult, ContentEditingOperationStatus> propertyValidation = await _memberContentEditingService.ValidateAsync(model, memberTypeKey);

        if (propertyValidation.Success is false)
        {
            if (propertyValidation.Status is ContentEditingOperationStatus.ContentTypeNotFound)
            {
                return Attempt.FailWithStatus(ContentEditingOperationStatus.ContentTypeNotFound, new ContentValidationResult());
            }
            else
            {
                validationErrors.AddRange(propertyValidation.Result.ValidationErrors);
            }
        }

        var result = new ContentValidationResult { ValidationErrors = validationErrors };
        return result.ValidationErrors.Any() is false
            ? Attempt.SucceedWithStatus(ContentEditingOperationStatus.Success, result)
            : Attempt.FailWithStatus(ContentEditingOperationStatus.PropertyValidationError, result);
    }

    private PropertyValidationError MapStatusToPropertyValidationError(MemberEditingOperationStatus memberEditingOperationStatus)
    {
        string alias;
        string[] errorMessages;
        switch (memberEditingOperationStatus)
        {
            case MemberEditingOperationStatus.InvalidName:
                alias = "name";
                errorMessages = ["Invalid or empty name"];
                break;
            case MemberEditingOperationStatus.InvalidPassword:
                alias = "password";
                errorMessages = ["Invalid password"];
                break;
            case MemberEditingOperationStatus.InvalidUsername:
                alias = "username";
                errorMessages = ["Invalid username"];
                break;
            case MemberEditingOperationStatus.InvalidEmail:
                alias = "email";
                errorMessages = ["Invalid email"];
                break;
            case MemberEditingOperationStatus.DuplicateUsername:
                alias = "username";
                errorMessages = ["Duplicate username"];
                break;
            case MemberEditingOperationStatus.DuplicateEmail:
                alias = "email";
                errorMessages = ["Duplicate email"];
                break;
            default:
                alias = string.Empty;
                errorMessages = [];
                break;
        }

        return new PropertyValidationError { Alias = alias, Culture = null, Segment = null, ErrorMessages = errorMessages, JsonPath = string.Empty };
    }

    private async Task<MemberEditingOperationStatus> ValidateMemberDataAsync(MemberEditingModelBase model, Guid? memberKey, string? password)
    {
        if (model.Variants.FirstOrDefault(v => v.Culture is null)?.Name.IsNullOrWhiteSpace() is not false)
        {
            return MemberEditingOperationStatus.InvalidName;
        }

        if (model.Username.IsNullOrWhiteSpace())
        {
            return MemberEditingOperationStatus.InvalidUsername;
        }

        // User names can only contain the configured allowed characters. This is validated by ASP.NET Identity on create
        // as the setting is applied to the BackOfficeIdentityOptions, but we need to check ourselves for updates.
        var allowedUserNameCharacters = _securitySettings.AllowedUserNameCharacters;
        if (string.IsNullOrEmpty(allowedUserNameCharacters) is false &&
            model.Username.Any(c => allowedUserNameCharacters.Contains(c) == false))
        {
            return MemberEditingOperationStatus.InvalidUsername;
        }

        if (model.Email.IsEmail() is false)
        {
            return MemberEditingOperationStatus.InvalidEmail;
        }

        if (password is not null)
        {
            IdentityResult validatePassword = await _memberManager.ValidatePasswordAsync(password);
            if (validatePassword.Succeeded == false)
            {
                return MemberEditingOperationStatus.InvalidPassword;
            }
        }

        IMember? byUsername = await _memberService.GetByUsernameAsync(model.Username, CancellationToken.None);
        if (byUsername is not null && byUsername.Key != memberKey)
        {
            return MemberEditingOperationStatus.DuplicateUsername;
        }

        // Cross-store uniqueness: also check external members for duplicate username.
        ExternalMemberIdentity? externalByUsername = await _externalMemberService.GetByUsernameAsync(model.Username, CancellationToken.None);
        if (externalByUsername is not null && externalByUsername.Key != memberKey)
        {
            return MemberEditingOperationStatus.DuplicateUsername;
        }

        if (_securitySettings.MemberRequireUniqueEmail)
        {
            IMember? byEmail = await _memberService.GetByEmailAsync(model.Email, CancellationToken.None);
            if (byEmail is not null && byEmail.Key != memberKey)
            {
                return MemberEditingOperationStatus.DuplicateEmail;
            }

            // Cross-store uniqueness: also check external members for duplicate email.
            ExternalMemberIdentity? externalByEmail = await _externalMemberService.GetByEmailAsync(model.Email, CancellationToken.None);
            if (externalByEmail is not null && externalByEmail.Key != memberKey)
            {
                return MemberEditingOperationStatus.DuplicateEmail;
            }
        }

        return MemberEditingOperationStatus.Success;
    }

    private async Task<bool> UpdateRoles(IEnumerable<Guid>? roles, MemberIdentityUser identityMember)
    {
        // We have to convert the GUIDS to names here, as roles on a member are stored by name, not key.
        var memberGroups = new List<IMemberGroup>();
        foreach (Guid key in roles ?? Enumerable.Empty<Guid>())
        {

            IMemberGroup? group = await _memberGroupService.GetAsync(key, CancellationToken.None);
            if (group is not null)
            {
                memberGroups.Add(group);
            }
        }

        // We're gonna look up the current roles now because the below code can cause
        // events to be raised and developers could be manually adding roles to members in
        // their handlers. If we don't look this up now there's a chance we'll just end up
        // removing the roles they've assigned.
        IEnumerable<string> currentRoles = (await _memberManager.GetRolesAsync(identityMember)).ToList();

        // find the ones to remove and remove them
        IEnumerable<string> memberGroupNames = memberGroups.Select(x => x.Name).WhereNotNull().ToArray();
        var rolesToRemove = currentRoles.Except(memberGroupNames).ToArray();

        // Now let's do the role provider stuff - now that we've saved the content item (that is important since
        // if we are changing the username, it must be persisted before looking up the member roles).
        if (rolesToRemove.Any())
        {
            IdentityResult identityResult = await _memberManager.RemoveFromRolesAsync(identityMember, rolesToRemove);
            if (!identityResult.Succeeded)
            {
                _logger.LogError("Could not remove roles from member: {errorMessage}", identityResult.Errors.ToErrorMessage());
                return false;
            }
        }

        // find the ones to add and add them
        var rolesToAdd = memberGroupNames.Except(currentRoles).ToArray();
        if (rolesToAdd.Any())
        {
            // add the ones submitted
            IdentityResult identityResult = await _memberManager.AddToRolesAsync(identityMember, rolesToAdd);
            if (!identityResult.Succeeded)
            {
                _logger.LogError("Could not add roles to member: {errorMessage}", identityResult.Errors.ToErrorMessage());
                return false;
            }
        }

        return true;
    }

    private static Attempt<MemberCreateResult, MemberEditingStatus> IdentityMemberCreationFailed(IdentityResult created, MemberEditingStatus status)
    {
        MemberEditingOperationStatus createStatus = MemberEditingOperationStatus.Unknown;
        foreach (IdentityError error in created.Errors)
        {
            switch (error.Code)
            {
                case nameof(IdentityErrorDescriber.InvalidUserName):
                    createStatus = MemberEditingOperationStatus.InvalidUsername;
                    break;
                case nameof(IdentityErrorDescriber.PasswordMismatch):
                case nameof(IdentityErrorDescriber.PasswordRequiresDigit):
                case nameof(IdentityErrorDescriber.PasswordRequiresLower):
                case nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric):
                case nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars):
                case nameof(IdentityErrorDescriber.PasswordRequiresUpper):
                case nameof(IdentityErrorDescriber.PasswordTooShort):
                    createStatus = MemberEditingOperationStatus.InvalidPassword;
                    break;
                case nameof(IdentityErrorDescriber.InvalidEmail):
                    createStatus = MemberEditingOperationStatus.InvalidEmail;
                    break;
                case nameof(IdentityErrorDescriber.DuplicateUserName):
                    createStatus = MemberEditingOperationStatus.DuplicateUsername;
                    break;
                case nameof(IdentityErrorDescriber.DuplicateEmail):
                    createStatus = MemberEditingOperationStatus.DuplicateEmail;
                    break;
                case MemberUserStore.CancelledIdentityErrorCode:
                    createStatus = MemberEditingOperationStatus.CancelledByNotificationHandler;
                    break;
            }

            if (createStatus is not MemberEditingOperationStatus.Unknown)
            {
                break;
            }
        }

        status.MemberEditingOperationStatus = createStatus;
        return Attempt.FailWithStatus(status, new MemberCreateResult());
    }

    private async Task<bool> UnlockMember(MemberIdentityUser identityMember)
    {
        // Handle unlocking with the member manager (takes care of other nuances)
        IdentityResult unlockResult = await _memberManager.SetLockoutEndDateAsync(identityMember, DateTimeOffset.Now.AddMinutes(-1));
        if (unlockResult.Succeeded is false)
        {
            _logger.LogError("Could not unlock member: {errorMessage}", unlockResult.Errors.ToErrorMessage());
        }

        return unlockResult.Succeeded;
    }

    private async Task<bool> DisableTwoFactor(IMember member)
    {
        IEnumerable<string> providers = await _twoFactorLoginService.GetEnabledTwoFactorProviderNamesAsync(member.Key);
        foreach (var provider in providers)
        {
            var disableResult = await _twoFactorLoginService.DisableAsync(member.Key, provider);
            if (disableResult is false)
            {
                _logger.LogError("2FA provider \"{provider}\" could not disable member", provider);
                return false;
            }
        }

        return true;
    }

    private async Task<bool> ChangePassword(IMember member, string? oldPassword, string newPassword, IUser user)
    {
        var changingPasswordModel = new ChangingPasswordModel
        {
            Id = member.Id,
            OldPassword = oldPassword,
            NewPassword = newPassword
        };

        // change and persist the password
        Attempt<PasswordChangedModel?> passwordChangeResult =
            await _passwordChanger.ChangePasswordWithIdentityAsync(changingPasswordModel, _memberManager, user);

        if (passwordChangeResult.Success is false)
        {
            _logger.LogError("Could not change member password: {errorMessage}", passwordChangeResult.Result?.Error?.ErrorMessage ?? "no error details available");
            return false;
        }

        return true;
    }
}
