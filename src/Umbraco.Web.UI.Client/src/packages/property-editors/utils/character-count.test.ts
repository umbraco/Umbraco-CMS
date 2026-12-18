import { expect } from 'vitest';
import { getCharacterCountState, isCharacterLimitExceeded } from './character-count.js';

describe('getCharacterCountState', () => {
	it.each([
		{ name: 'is not visible when far from limit', maxChars: 100, length: 50, visible: false, remaining: 50 },
		{ name: 'is visible at exactly 20% remaining', maxChars: 100, length: 80, visible: true, remaining: 20 },
		{ name: 'is visible when within 20% of limit', maxChars: 100, length: 90, visible: true, remaining: 10 },
		{ name: 'is visible at exactly 0 remaining', maxChars: 100, length: 100, visible: true, remaining: 0 },
		{ name: 'is not visible when limit is exceeded', maxChars: 100, length: 105, visible: false, remaining: -5 },
		{ name: 'handles small maxChars correctly', maxChars: 5, length: 4, visible: true, remaining: 1 },
	])('$name', ({ maxChars, length, visible, remaining }) => {
		const state = getCharacterCountState(maxChars, length);
		expect(state.visible).to.equal(visible);
		expect(state.remaining).to.equal(remaining);
	});
});

describe('isCharacterLimitExceeded', () => {
	it('returns false when no maxChars', () => {
		expect(isCharacterLimitExceeded(undefined, 50)).to.be.false;
	});

	it('returns false when under limit', () => {
		expect(isCharacterLimitExceeded(100, 50)).to.be.false;
	});

	it('returns false when at exact limit', () => {
		expect(isCharacterLimitExceeded(100, 100)).to.be.false;
	});

	it('returns true when over limit', () => {
		expect(isCharacterLimitExceeded(100, 101)).to.be.true;
	});
});
