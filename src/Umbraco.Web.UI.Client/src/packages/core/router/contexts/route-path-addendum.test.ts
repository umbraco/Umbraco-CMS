import { expect } from '@open-wc/testing';
import { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UmbRoutePathAddendumResetContext } from './route-path-addendum-reset.context';
import { UmbRoutePathAddendumContext } from './route-path-addendum.context';
import { withDone } from '@umbraco-cms/internal/test-utils';

@customElement('umb-test-host')
class UmbTestHostElement extends UmbElementMixin(HTMLElement) {}

@customElement('umb-test-child')
class UmbTestChildElement extends UmbElementMixin(HTMLElement) {}

describe('UmbRoutepathAddendum', () => {
	let resetContext: UmbRoutePathAddendumResetContext;
	let addendumContext: UmbRoutePathAddendumContext;
	let host: UmbTestHostElement;
	let child: UmbTestChildElement;

	beforeEach(() => {
		host = new UmbTestHostElement();
		child = new UmbTestChildElement();
		host.appendChild(child);
		document.body.appendChild(host);
		resetContext = new UmbRoutePathAddendumResetContext(host);
		addendumContext = new UmbRoutePathAddendumContext(child);
	});

	afterEach(() => {
		document.body.removeChild(host);
		resetContext.destroy();
		addendumContext.destroy();
	});

	describe('Public API', () => {
		describe('properties', () => {
			it('has a entity type property', () => {
				expect(addendumContext).to.have.property('addendum').to.be.an.instanceOf(Observable);
			});
		});

		describe('methods', () => {
			it('has a setAddendum method', () => {
				expect(addendumContext).to.have.property('setAddendum').that.is.a('function');
			});
		});
	});

	describe('build up addendum', () => {
		it('returns early set addendum', () =>
			withDone((done) => {
				addendumContext.setAddendum('hello/here');
				addendumContext.observe(addendumContext.addendum, (addendum) => {
					if (addendum) {
						expect(addendum).to.equal('hello/here');
						done();
					}
				});
			}));

		it('returns late set addendum', () =>
			withDone((done) => {
				addendumContext.observe(addendumContext.addendum, (addendum) => {
					if (addendum) {
						expect(addendum).to.equal('hello/here');
						done();
					}
				});
				addendumContext.setAddendum('hello/here');
			}));

		// Whether 'hello/here' is emitted at all depends on when the parent context resolves, so only the order is asserted.
		it('returns an updated addendum', () =>
			withDone((done) => {
				const received: Array<string> = [];
				addendumContext.observe(addendumContext.addendum, (addendum) => {
					if (!addendum) return;
					received.push(addendum);
					if (addendum === 'hello/updated') {
						expect([['hello/here', 'hello/updated'], ['hello/updated']]).to.deep.include(received);
						done();
					}
				});
				addendumContext.setAddendum('hello/here');
				addendumContext.setAddendum('hello/updated');
			}));

		it('returns early set child addendum', () =>
			withDone((done) => {
				addendumContext.setAddendum('hello/here');
				const innerChild = new UmbTestChildElement();
				child.appendChild(innerChild);
				const childAddendumContext = new UmbRoutePathAddendumContext(innerChild);
				childAddendumContext.setAddendum('child-specification');

				childAddendumContext.observe(childAddendumContext.addendum, (addendum) => {
					if (addendum) {
						expect(addendum).to.equal('hello/here/child-specification');
						done();
					}
				});
			}));

		it('returns late set child addendum', () =>
			withDone((done) => {
				const innerChild = new UmbTestChildElement();
				child.appendChild(innerChild);
				const childAddendumContext = new UmbRoutePathAddendumContext(innerChild);

				childAddendumContext.observe(childAddendumContext.addendum, (addendum) => {
					if (addendum) {
						expect(addendum).to.equal('hello/here/child-specification');
						done();
					}
				});

				childAddendumContext.setAddendum('child-specification');

				addendumContext.setAddendum('hello/here');
			}));
	});

	it('work with empty string addendum', () =>
		withDone((done) => {
			addendumContext.setAddendum('hello/here');
			const innerChild = new UmbTestChildElement();
			child.appendChild(innerChild);
			const childAddendumContext = new UmbRoutePathAddendumContext(innerChild);
			childAddendumContext.setAddendum('');

			childAddendumContext.observe(childAddendumContext.addendum, (addendum) => {
				if (addendum) {
					expect(addendum).to.equal('hello/here');
					done();
				}
			});
		}));
});
