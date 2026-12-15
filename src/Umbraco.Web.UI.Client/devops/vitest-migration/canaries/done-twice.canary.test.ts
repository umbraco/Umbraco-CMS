// Must fail in both runners: calling `done` twice is an error in Mocha, and `withDone` keeps that.
import { withDone } from '@umbraco-cms/internal/test-utils';

it('CANARY done called twice', () =>
	withDone((done) => {
		setTimeout(() => done());
		setTimeout(() => done(), 20);
	}));

it('CONTROL a later test still runs', () => new Promise((resolve) => setTimeout(resolve, 100)));
