// Stands in for `@open-wc/testing` under Vitest, so test files run unchanged in both runners while they are converted.
export { chai, expect, assert } from 'vitest';
export {
	html,
	unsafeStatic,
	triggerBlurFor,
	triggerFocusFor,
	oneEvent,
	oneDefaultPreventedEvent,
	defineCE,
	aTimeout,
	nextFrame,
	litFixture,
	litFixtureSync,
	fixture,
	fixtureSync,
	fixtureCleanup,
	elementUpdated,
	waitUntil,
} from '@open-wc/testing-helpers';
