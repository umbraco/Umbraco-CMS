import { UmbBlockGridManagerContext } from './block-grid-manager.context.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin, type UmbControllerHostElement } from '@umbraco-cms/backoffice/controller-api';
import { UmbPropertyEditorConfigCollection } from '@umbraco-cms/backoffice/property-editor';
import { UmbServerContext, type UmbServerContextConfig } from '@umbraco-cms/backoffice/server';

@customElement('umb-test-block-grid-manager-host')
// eslint-disable-next-line @typescript-eslint/no-unused-vars
class UmbTestBlockGridManagerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbBlockGridManagerContext', () => {
	describe('gridColumns', () => {
		let host: UmbControllerHostElement;
		let manager: UmbBlockGridManagerContext;
		let emitted: Array<number | undefined>;

		beforeEach(async () => {
			host = await fixture(html`<umb-test-block-grid-manager-host></umb-test-block-grid-manager-host>`);
			manager = new UmbBlockGridManagerContext(host);
			emitted = [];
			manager.observe(manager.gridColumns, (value) => emitted.push(value));
		});

		afterEach(() => {
			manager.destroy();
		});

		const provideServerContext = () =>
			new UmbServerContext(host, {
				serverUrl: 'http://localhost',
				backofficePath: '/umbraco',
				serverConnection: {} as UmbServerContextConfig['serverConnection'],
			});

		const waitForGridColumns = (expected: number) =>
			new Promise<void>((resolve) => {
				manager.observe(manager.gridColumns, (value) => {
					if (value === expected) resolve();
				});
			});

		it('does not emit a column count before the editor configuration is applied', () => {
			manager.setEditorConfiguration(new UmbPropertyEditorConfigCollection([{ alias: 'gridColumns', value: '60' }]));

			expect(emitted.every((value) => value === undefined)).to.be.true;
		});

		it('emits only the configured column count once the editor configuration is applied', async () => {
			manager.setEditorConfiguration(new UmbPropertyEditorConfigCollection([{ alias: 'gridColumns', value: '60' }]));
			provideServerContext();

			await waitForGridColumns(60);

			expect(emitted.filter((value) => value !== undefined)).to.deep.equal([60]);
		});

		it('emits the default column count when the editor configuration does not define one', async () => {
			manager.setEditorConfiguration(new UmbPropertyEditorConfigCollection([]));
			provideServerContext();

			await waitForGridColumns(12);

			expect(emitted.filter((value) => value !== undefined)).to.deep.equal([12]);
		});
	});
});
