import { UmbIconRegistry } from './icon.registry.js';
import icons from './icons.js';
import type { UmbIconDefinition } from './types.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import type { UUIIconElement } from '@umbraco-cms/backoffice/external/uui';

const SVG = '<svg viewBox="0 0 24 24"><path d="M19 12H5"></path></svg>';
const MIRRORED = 'matrix(-1, 0, 0, 1, 0, 0)';

const TEST_ICONS: Array<UmbIconDefinition> = [
	{ name: 'icon-test-directional', mirrorInRtl: true, path: () => Promise.resolve({ default: SVG }) },
	{ name: 'icon-test-plain', path: () => Promise.resolve({ default: SVG }) },
];

async function renderIcon(name: string, containerDir: 'ltr' | 'rtl', iconDir?: 'ltr' | 'rtl') {
	const container = await fixture<HTMLDivElement>(html`<div dir=${containerDir}></div>`);
	const registry = new UmbIconRegistry();
	registry.setIcons(TEST_ICONS);
	registry.attach(container);

	const icon = document.createElement('uui-icon') as UUIIconElement;
	if (iconDir) icon.dir = iconDir;
	icon.name = name;
	container.appendChild(icon);

	await waitUntil(() => icon.shadowRoot?.querySelector('svg'), `${name} did not render`);
	return { container, svg: icon.shadowRoot!.querySelector('svg')! };
}

async function renderedTransform(name: string, containerDir: 'ltr' | 'rtl', iconDir?: 'ltr' | 'rtl') {
	const { svg } = await renderIcon(name, containerDir, iconDir);
	return getComputedStyle(svg).transform;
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

		it('follows a change of direction after the icon has rendered', async () => {
			const { container, svg } = await renderIcon('icon-test-directional', 'ltr');
			container.dir = 'rtl';
			expect(getComputedStyle(svg).transform).to.equal(MIRRORED);
		});
	});

	describe('icon set', () => {
		const isMirrored = (name: string) => icons.find((icon) => icon.name === name)?.mirrorInRtl === true;

		it('mirrors the back and forward arrows', () => {
			expect(isMirrored('icon-arrow-back')).to.be.true;
			expect(isMirrored('icon-arrow-forward')).to.be.true;
		});

		it('does not mirror icons named after a physical direction', () => {
			for (const name of [
				'icon-arrow-left',
				'icon-arrow-right',
				'icon-left-double-arrow',
				'icon-right-double-arrow',
				'icon-navigation-left',
				'icon-navigation-right',
			]) {
				expect(isMirrored(name), name).to.be.false;
			}
		});
	});
});
