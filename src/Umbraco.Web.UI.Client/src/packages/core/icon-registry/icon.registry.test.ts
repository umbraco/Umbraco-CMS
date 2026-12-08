import { UmbIconRegistry } from './icon.registry.js';
import type { UmbIconDefinition } from './types.js';
import { expect, fixture, html, waitUntil } from '@open-wc/testing';
import type { UUIIconElement } from '@umbraco-cms/backoffice/external/uui';

const SVG = '<svg viewBox="0 0 24 24"><path d="M19 12H5"></path></svg>';
const MIRRORED = 'matrix(-1, 0, 0, 1, 0, 0)';

const TEST_ICONS: Array<UmbIconDefinition> = [
	{ name: 'icon-test-directional', mirrorInRtl: true, path: () => Promise.resolve({ default: SVG }) },
	{ name: 'icon-test-plain', path: () => Promise.resolve({ default: SVG }) },
];

async function renderedTransform(name: string, containerDir: 'ltr' | 'rtl', iconDir?: 'ltr' | 'rtl') {
	const container = await fixture<HTMLDivElement>(html`<div dir=${containerDir}></div>`);
	const registry = new UmbIconRegistry();
	registry.setIcons(TEST_ICONS);
	registry.attach(container);

	const icon = document.createElement('uui-icon') as UUIIconElement;
	if (iconDir) icon.dir = iconDir;
	icon.name = name;
	container.appendChild(icon);

	await waitUntil(() => icon.shadowRoot?.querySelector('svg'), `${name} did not render`);
	return getComputedStyle(icon.shadowRoot!.querySelector('svg')!).transform;
}

describe('UmbIconRegistry', () => {
	describe('mirrorInRtl', () => {
		it('mirrors a flagged icon in a right-to-left context', async () => {
			expect(await renderedTransform('icon-test-directional', 'rtl')).to.equal(MIRRORED);
		});

		it('does not mirror a flagged icon in a left-to-right context', async () => {
			expect(await renderedTransform('icon-test-directional', 'ltr')).to.equal('none');
		});

		it('does not mirror an unflagged icon in a right-to-left context', async () => {
			expect(await renderedTransform('icon-test-plain', 'rtl')).to.equal('none');
		});

		it('does not mirror a flagged icon whose element is set to left-to-right', async () => {
			expect(await renderedTransform('icon-test-directional', 'rtl', 'ltr')).to.equal('none');
		});
	});
});
