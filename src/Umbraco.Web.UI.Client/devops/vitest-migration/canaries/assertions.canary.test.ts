// Every `CANARY` test asserts something false and must fail in both runners; every `CONTROL` must pass; `SKIPPED` must be reported as skipped.
import { assert, aTimeout, defineCE, expect, fixture, html, oneEvent, waitUntil } from '@open-wc/testing';
import { assert as chaiAssert } from 'chai';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';
import { withDone, type UmbTestRunnerWindow } from '@umbraco-cms/internal/test-utils';

const shadowElement = (markup: string) =>
	defineCE(
		class extends HTMLElement {
			constructor() {
				super();
				this.attachShadow({ mode: 'open' }).innerHTML = markup;
			}
		},
	);

describe('canary: chai property chains', () => {
	it('CANARY to.be.true on false', () => expect(false).to.be.true);
	it('CANARY to.be.false on true', () => expect(true).to.be.false);
	it('CANARY to.be.undefined on a value', () => expect(1).to.be.undefined);
	it('CANARY not.to.be.undefined on undefined', () => expect(undefined).not.to.be.undefined);
	it('CANARY to.be.null on a value', () => expect(1).to.be.null);
	it('CANARY to.be.ok on 0', () => expect(0).to.be.ok);
	it('CANARY to.exist on undefined', () => expect(undefined).to.exist);
	it('CANARY to.be.empty on a filled array', () => expect([1]).to.be.empty);
	it('CANARY to.false without be', () => expect(true).to.false);
	it('CANARY to.true without be', () => expect(false).to.true);
	it('CANARY to.undefined without be', () => expect(1).to.undefined);
	it('CANARY misspelt property', () => (expect(true).to.be as unknown as Record<string, unknown>).ture);
	it('CONTROL property chains pass on the right values', () => {
		expect(true).to.be.true;
		expect(false).to.be.false;
		expect(undefined).to.be.undefined;
		expect(null).to.be.null;
		expect([]).to.be.empty;
	});
});

describe('canary: chai method assertions', () => {
	it('CANARY to.equal is strict', () => expect(1).to.equal('1'));
	it('CANARY to.deep.equal on a nested difference', () =>
		expect({ a: { b: [1, 2] } }).to.deep.equal({ a: { b: [1, 3] } }));
	it('CANARY to.eql on a nested difference', () => expect([{ a: 1 }]).to.eql([{ a: 2 }]));
	it('CANARY to.have.lengthOf', () => expect([1, 2]).to.have.lengthOf(3));
	it('CANARY to.have.property missing', () => expect({ a: 1 }).to.have.property('b'));
	it('CANARY to.have.property with a value', () => expect({ a: 1 }).to.have.property('a', 2));
	it('CANARY to.include', () => expect([1, 2]).to.include(3));
	it('CANARY to.contain on a string', () => expect('umbraco').to.contain('wordpress'));
	it('CANARY to.have.members', () => expect([1, 2]).to.have.members([1, 3]));
	it('CANARY to.be.instanceOf', () => expect({}).to.be.instanceOf(HTMLElement));
	it('CANARY to.be.a', () => expect(1).to.be.a('string'));
	it('CANARY to.be.greaterThan', () => expect(1).to.be.greaterThan(2));
	it('CANARY to.throw on a function that does not throw', () => expect(() => 1).to.throw());
	it('CANARY expect.fail', () => expect.fail('canary'));
	it('CANARY assert.equal', () => assert.equal(1, 2));
	it('CANARY assert.isTrue', () => assert.isTrue(false));
	it('CANARY assert from chai directly', () => chaiAssert.deepEqual({ a: 1 }, { a: 2 }));
	it('CONTROL method assertions pass on the right values', () => {
		expect(1).to.equal(1);
		expect({ a: { b: [1, 2] } }).to.deep.equal({ a: { b: [1, 2] } });
		expect([1, 2]).to.have.lengthOf(2).and.to.have.members([2, 1]);
		expect({ a: 1 }).to.have.property('a', 1);
		expect(() => {
			throw new Error('x');
		}).to.throw('x');
		assert.isTrue(true);
		chaiAssert.equal(1, 1);
	});
});

describe('canary: async', () => {
	it('CANARY awaited rejection', async () => {
		await Promise.reject(new Error('canary'));
	});
	it('CANARY throw after an await', async () => {
		await aTimeout(1);
		throw new Error('canary');
	});
	it('CANARY assertion after an await', async () => {
		await aTimeout(1);
		expect(1).to.equal(2);
	});
	it('CANARY waitUntil that never holds', async () => {
		await waitUntil(() => false, 'never holds', { timeout: 200 });
	});
	it('CANARY withDone given an error', () => withDone((done) => setTimeout(() => done(new Error('canary')))));
	it('CANARY withDone body throws', () =>
		withDone(() => {
			throw new Error('canary');
		}));
	it('CANARY withDone assertion before done', () =>
		withDone((done) => {
			expect(1).to.equal(2);
			done();
		}));
	it('CONTROL withDone resolves on done', () => withDone((done) => setTimeout(() => done())));
	it('CONTROL oneEvent and waitUntil', async () => {
		const target = new EventTarget();
		setTimeout(() => target.dispatchEvent(new Event('canary')));
		await oneEvent(target, 'canary');
		let ready = false;
		setTimeout(() => (ready = true), 10);
		await waitUntil(() => ready, 'ready');
	});
	it.skip('SKIPPED is reported as skipped', () => expect(1).to.equal(2));
});

describe('canary: elements and accessibility', () => {
	it('CONTROL setup registered UUI and backoffice elements', () => {
		expect(customElements.get('uui-button')).to.not.be.undefined;
		expect(customElements.get('umb-body-layout')).to.not.be.undefined;
	});
	it('CONTROL a11y tests are switched on', () => {
		expect((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST).to.be.true;
	});
	it('CANARY fixture text', async () => {
		const element = await fixture(html`<p>a</p>`);
		expect(element.textContent).to.equal('b');
	});
	it('CANARY shadowDom.to.equal', async () => {
		const element = await fixture(`<${shadowElement('<p>a</p>')}></${shadowElement('<p>a</p>')}>`);
		expect(element).shadowDom.to.equal('<p>b</p>');
	});
	it('CANARY image without alt is not accessible', async () => {
		const element = await fixture(html`<div><img src="data:image/gif;base64,R0lGODlhAQABAAAAACw=" /></div>`);
		await expect(element).to.be.accessible();
	});
	it('CANARY shadow button without a name is not accessible', async () => {
		const tag = shadowElement('<button></button>');
		const element = await fixture(`<${tag}></${tag}>`);
		await expect(element).shadowDom.to.be.accessible();
	});
	it('CANARY uui-button without a label is not accessible', async () => {
		const element = await fixture(html`<uui-button></uui-button>`);
		await expect(element).to.be.accessible();
	});
	it('CONTROL accessible markup passes', async () => {
		const tag = shadowElement('<button>Save</button>');
		const element = await fixture(`<${tag}></${tag}>`);
		await expect(element).shadowDom.to.be.accessible();
		expect(element).shadowDom.to.equal('<button>Save</button>');
		await expect(await fixture(html`<uui-button label="Save"></uui-button>`)).to.be.accessible();
	});
});

describe('canary: mock service worker', () => {
	const serverStatus = async () => {
		const response = await fetch(umbracoPath('/server/status'));
		expect(response.headers.get('content-type')).to.contain('json');
		return (await response.json()).serverStatus;
	};
	it('CONTROL the mock answers /server/status', async () => expect(await serverStatus()).to.equal('Run'));
	it('CANARY a wrong expectation about the mock', async () => expect(await serverStatus()).to.equal('Install'));
});
