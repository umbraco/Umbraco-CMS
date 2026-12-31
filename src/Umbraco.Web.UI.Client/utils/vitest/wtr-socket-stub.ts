// `@open-wc/semantic-dom-diff` and `@web/test-runner-commands` reach for WTR's socket; under Vitest any command must fail loudly.
export const sendMessageWaitForResponse = (message: { type: string }) => {
	throw new Error(`Web Test Runner command "${message?.type}" is not available in Vitest; use vitest/browser instead.`);
};
