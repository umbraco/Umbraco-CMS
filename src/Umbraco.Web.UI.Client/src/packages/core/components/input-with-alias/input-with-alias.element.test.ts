import { UmbInputWithAliasElement } from './input-with-alias.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { UUIInputEvent } from '@umbraco-cms/backoffice/external/uui';
import type { UUIInputElement } from '@umbraco-cms/backoffice/external/uui';

describe('UmbInputWithAliasElement', () => {
	let element: UmbInputWithAliasElement;

	beforeEach(async () => {
		element = await fixture(html`<umb-input-with-alias label="Name" value="My Name"></umb-input-with-alias>`);
	});

	it('is defined with its own class', () => {
		expect(element).to.be.instanceOf(UmbInputWithAliasElement);
	});

	describe('alias validation', () => {
		it('accepts a valid alias', async () => {
			element.alias = 'myAlias_2';
			await element.updateComplete;
			expect(element.checkValidity()).to.be.true;
		});

		for (const alias of ['my-alias', '-myAlias', 'myAlias-', 'my--alias', 'my-alias-two']) {
			it(`rejects a hyphen in "${alias}" by default`, async () => {
				element.alias = alias;
				await element.updateComplete;
				expect(element.checkValidity()).to.be.false;
			});
		}

		it('accepts a hyphen when the alias pattern allows it', async () => {
			element.aliasPattern = '^[A-Za-z][A-Za-z0-9_-]*$';
			element.alias = 'my-alias';
			await element.updateComplete;
			expect(element.checkValidity()).to.be.true;
		});
	});

	describe('alias generation', () => {
		const typeName = async (name: string) => {
			const input = element.shadowRoot!.querySelector<UUIInputElement>('#name')!;
			input.value = name;
			input.dispatchEvent(new UUIInputEvent(UUIInputEvent.INPUT));
			await element.updateComplete;
		};

		beforeEach(() => {
			element.autoGenerateAlias = true;
		});

		it('generates the alias with generateAlias by default', async () => {
			await typeName('404 Page');
			expect(element.alias).to.equal('page');
		});

		it('generates the alias with the given alias generator', async () => {
			element.aliasGenerator = (text) => `custom${text.length}`;
			await typeName('404 Page');
			expect(element.alias).to.equal('custom8');
		});
	});
});
