import {
	LoginRequestModel,
	LoginResponse,
	MfaCodeResponse,
	NewPasswordResponse,
	ResetPasswordResponse,
	ValidateInviteCodeResponse,
	ValidatePasswordResetCodeResponse,
} from '../types.js';
import { SecurityService, UserService } from '@umbraco-cms/backoffice/external/backend-api';
import { UmbRepositoryBase } from '@umbraco-cms/backoffice/repository';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import { isProblemDetailsLike } from '@umbraco-cms/backoffice/resources';

export class UmbAuthRepository extends UmbRepositoryBase {
	#localize = new UmbLocalizationController(this);

	public async login(data: LoginRequestModel): Promise<LoginResponse> {
		try {
			const request = new Request('/umbraco/management/api/v1/security/back-office/login', {
				method: 'POST',
				body: JSON.stringify({
					username: data.username,
					password: data.password,
				}),
				headers: {
					'Content-Type': 'application/json',
				},
			});

			const response = await fetch(request);

			if (!response.ok) {
				// If the response code is 402, it means that the user has enabled 2-factor authentication
				if (response.status === 402) {
					const responseData = await response.json();
					return {
						status: response.status,
						twoFactorView: responseData.twoFactorLoginView ?? '',
						twoFactorProviders: responseData.enabledTwoFactorProviderNames ?? [],
					};
				}

				return {
					status: response.status,
					error: await this.#getErrorText(response),
				};
			}

			return {
				status: response.status,
				data: {
					username: data.username,
				},
			};
		} catch (error) {
			return {
				status: 500,
				error: error instanceof Error ? error.message : this.#localize.term('auth_receivedErrorFromServer'),
			};
		}
	}

	public async validateMfaCode(code: string, provider: string): Promise<MfaCodeResponse> {
		try {
			const requestData = new Request('/umbraco/management/api/v1/security/back-office/verify-2fa', {
				method: 'POST',
				body: JSON.stringify({
					code,
					provider,
				}),
				headers: {
					'Content-Type': 'application/json',
				},
			});

			const response = await fetch(requestData);

			if (!response.ok) {
				return {
					error:
						response.status === 400 ? this.#localize.term('auth_mfaInvalidCode') : await this.#getErrorText(response),
				};
			}

			return {};
		} catch (error) {
			return {
				error: error instanceof Error ? error.message : this.#localize.term('auth_receivedErrorFromServer'),
			};
		}
	}

	public async resetPassword(email: string): Promise<ResetPasswordResponse> {
		try {
			await SecurityService.postSecurityForgotPassword({
				body: {
					email,
				},
			});

			return {};
		} catch {
			// The request is anonymous, so the reason for a failure is for the server log, not the user.
			return {
				error: this.#localize.term('auth_passwordResetUnavailable'),
			};
		}
	}

	public async validatePasswordResetCode(
		userId: string,
		resetCode: string,
	): Promise<ValidatePasswordResetCodeResponse> {
		try {
			const { data } = await SecurityService.postSecurityForgotPasswordVerify({
				body: {
					user: {
						id: userId,
					},
					resetCode,
				},
			});

			return data;
		} catch (error) {
			return {
				error: this.#getApiErrorDetailText(error, 'Could not validate the password reset code'),
			};
		}
	}

	public async newPassword(password: string, resetCode: string, userId: string): Promise<NewPasswordResponse> {
		try {
			await SecurityService.postSecurityForgotPasswordReset({
				body: {
					password,
					resetCode,
					user: {
						id: userId,
					},
				},
			});
			return {};
		} catch (error) {
			return {
				error: this.#getApiErrorDetailText(error, 'Could not reset the password'),
			};
		}
	}

	public async validateInviteCode(token: string, userId: string): Promise<ValidateInviteCodeResponse> {
		try {
			const { data } = await UserService.postUserInviteVerify({
				body: {
					token,
					user: {
						id: userId,
					},
				},
			});
			return data;
		} catch (error) {
			return {
				error: this.#getApiErrorDetailText(error, 'Could not validate the invite code'),
			};
		}
	}

	public async newInvitedUserPassword(password: string, token: string, userId: string): Promise<NewPasswordResponse> {
		try {
			await UserService.postUserInviteCreatePassword({
				body: {
					password,
					token,
					user: {
						id: userId,
					},
				},
			});
			return {};
		} catch (error) {
			return {
				error: this.#getApiErrorDetailText(error, 'Could not create a password for the invited user'),
			};
		}
	}

	#getApiErrorDetailText(error: unknown, fallbackText?: string): string | undefined {
		if (isProblemDetailsLike(error)) {
			// Server errors can carry exception details, which must not be shown on the login screen.
			if (error.status >= 500) {
				return this.#localize.term('auth_receivedErrorFromServer');
			}

			const operationStatusText = this.#getOperationStatusText(error.operationStatus);
			if (operationStatusText) {
				return operationStatusText;
			}

			return error.detail ?? error.title ?? undefined;
		}

		if (false === error instanceof Error) {
			return fallbackText ?? 'An unknown error occurred.';
		}

		// Ignore cancel errors (user cancelled the request)
		if (error.name === 'CancelError') {
			return undefined;
		}

		return error.message;
	}

	async #getErrorText(response: Response): Promise<string> {
		switch (response.status) {
			case 400:
			case 401:
				return this.#localize.term('auth_userFailedLogin');

			case 402:
				return this.#localize.term('auth_mfaText');

			case 403:
				return (
					this.#getOperationStatusText(await this.#getOperationStatus(response)) ??
					this.#localize.term('auth_userLockedOut')
				);

			default:
				return this.#localize.term('auth_receivedErrorFromServer');
		}
	}

	async #getOperationStatus(response: Response): Promise<string | undefined> {
		try {
			const body = await response.json();
			return typeof body?.operationStatus === 'string' ? body.operationStatus : undefined;
		} catch {
			return undefined;
		}
	}

	#getOperationStatusText(operationStatus: string | undefined): string | undefined {
		switch (operationStatus) {
			case 'UserInvitePending':
				return this.#localize.term('auth_userInvitePending');
			case 'UserDisabled':
				return this.#localize.term('auth_userDisabled');
			case 'UserLockedOut':
				return this.#localize.term('auth_userLockedOut');
			case 'InvalidPasswordResetToken':
				return this.#localize.term('auth_resetCodeExpired');
			default:
				return undefined;
		}
	}
}
