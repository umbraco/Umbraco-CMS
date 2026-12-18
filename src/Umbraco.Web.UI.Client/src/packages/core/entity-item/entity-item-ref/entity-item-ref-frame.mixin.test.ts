import { UmbEntityItemRefFrameMixin } from './entity-item-ref-frame.mixin.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { css, customElement, property } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

@customElement('umb-test-entity-item-ref-frame')
class UmbTestEntityItemRefFrameElement extends UmbEntityItemRefFrameMixin(UmbLitElement) {
	@property({ type: Boolean })
	navigable = false;

	protected override get isEntityFrameNavigable() {
		return this.navigable;
	}

	override render() {
		return this.renderEntityFrame();
	}
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-test-entity-item-ref-frame': UmbTestEntityItemRefFrameElement;
	}
}

@customElement('umb-test-entity-item-ref-frame-base-styles')
class UmbTestEntityItemRefFrameBaseStylesElement extends UmbLitElement {
	static override readonly styles = [
		css`
			:host {
				color: rgb(1, 2, 3);
			}
		`,
	];
}

@customElement('umb-test-entity-item-ref-frame-with-base-styles')
class UmbTestEntityItemRefFrameWithBaseStylesElement extends UmbEntityItemRefFrameMixin(
	UmbTestEntityItemRefFrameBaseStylesElement,
) {}

declare global {
	interface HTMLElementTagNameMap {
		'umb-test-entity-item-ref-frame-with-base-styles': UmbTestEntityItemRefFrameWithBaseStylesElement;
	}
}

describe('UmbEntityItemRefFrameMixin', () => {
	let element: UmbTestEntityItemRefFrameElement;

	beforeEach(async () => {
		element = await fixture<UmbTestEntityItemRefFrameElement>(
			html`<umb-test-entity-item-ref-frame></umb-test-entity-item-ref-frame>`,
		);
	});

	it('renders no entity frame when not navigable', () => {
		const frame = element.shadowRoot!.querySelector('umb-entity-frame');
		expect(frame).to.be.null;
	});

	it('renders a hidden, icon-only entity frame when navigable', async () => {
		element.navigable = true;
		await element.updateComplete;

		const frame = element.shadowRoot!.querySelector('umb-entity-frame');
		expect(frame).to.not.be.null;
		expect(frame!.getAttribute('aria-hidden')).to.equal('true');
		expect(frame!.querySelector('uui-icon[name="link"]')).to.not.be.null;
		expect(frame!.textContent?.trim()).to.equal('');
	});

	it('applies the frame host styles', () => {
		const style = getComputedStyle(element);
		expect(style.position).to.equal('relative');
		expect(style.display).to.equal('block');
	});

	it('keeps the styles of the class it is mixed into', async () => {
		const withBase = await fixture<UmbTestEntityItemRefFrameWithBaseStylesElement>(
			html`<umb-test-entity-item-ref-frame-with-base-styles></umb-test-entity-item-ref-frame-with-base-styles>`,
		);
		const style = getComputedStyle(withBase);
		expect(style.color).to.equal('rgb(1, 2, 3)');
		expect(style.position).to.equal('relative');
	});
});
