import { UmbApiError, UmbCancelError } from '../umb-error.js';

/**
 * Codes that are ignored for notifications.
 * These are typically non-fatal errors that the UI can handle gracefully,
 * such as 401 (Unauthorized), 403 (Forbidden), and 404 (Not Found).
 * The UI should handle these cases without showing a notification.
 */
const IGNORED_ERROR_CODES = new Set([401, 403, 404]);

/**
 * Operation statuses that are ignored for notifications when the server notified about them itself.
 * A notification handler that cancels an operation can explain why in the Umb-Notifications response header,
 * which makes the ProblemDetails body a duplicate. Without that explanation, the ProblemDetails body is all
 * the user gets.
 */
const IGNORED_OPERATION_STATUSES = new Set(['CancelledByNotification']);

/**
 * Whether `tryExecute` surfaces a notification for this error.
 *
 * This is the single definition of that rule: `tryExecute` uses it to decide whether to notify. Callers that add
 * their own fallback messaging should use {@link apiErrorUserWasInformed} instead, which also covers a cancellation
 * the server already explained to the user.
 * @param {unknown} error The error to inspect, typically the `error` of an `UmbApiResponse` or the `cause` of a wrapping error.
 * @returns {boolean} True when a notification is shown for this error, false when it is suppressed.
 */
export function apiErrorWasNotified(error: unknown): boolean {
	// Anything that is not an object cannot have come from tryExecute, so nothing was notified for it.
	if (error === null || typeof error !== 'object') {
		return false;
	}

	if (UmbCancelError.isUmbCancelError(error)) {
		return false;
	}

	if (!UmbApiError.isUmbApiError(error) || !error.problemDetails) {
		// Falls through to the generic "unknown error" notification.
		return true;
	}

	if (IGNORED_ERROR_CODES.has(error.problemDetails.status)) {
		return false;
	}

	return !(
		error.problemDetails.operationStatus &&
		IGNORED_OPERATION_STATUSES.has(error.problemDetails.operationStatus) &&
		error.problemDetails.notifiedByServer
	);
}

/**
 * Whether the user has been told about this error, by `tryExecute` or by the server itself.
 *
 * Differs from {@link apiErrorWasNotified} for an operation cancelled by a notification handler that explained
 * why in the Umb-Notifications response header: `tryExecute` stays quiet, but the user has seen the server's message.
 * Callers that add their own fallback messaging should use this to avoid repeating or contradicting it.
 * @param {unknown} error The error to inspect, typically the `error` of an `UmbApiResponse` or the `cause` of a wrapping error.
 * @returns {boolean} True when the user has been told about this error, false when a fallback message is still needed.
 */
export function apiErrorUserWasInformed(error: unknown): boolean {
	if (apiErrorWasNotified(error)) {
		return true;
	}

	return (
		UmbApiError.isUmbApiError(error) &&
		!!error.problemDetails?.operationStatus &&
		IGNORED_OPERATION_STATUSES.has(error.problemDetails.operationStatus) &&
		!!error.problemDetails.notifiedByServer
	);
}
