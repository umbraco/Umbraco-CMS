// Must fail in both runners: an assertion that throws in a callback after the test body returned.
import { expect } from '@open-wc/testing';
import { withDone } from '@umbraco-cms/internal/test-utils';

it('CANARY assertion in a later callback', () =>
	withDone((done) => {
		setTimeout(() => {
			expect(1).to.equal(2);
			done();
		});
	}));
