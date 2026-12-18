import { UmbBlockGridEntryContext } from './block-grid-entry.context.js';
import { UmbBlockGridEntriesContext } from '../block-grid-entries/block-grid-entries.context.js';
import { UmbBlockGridManagerContext } from '../../block-grid-manager/block-grid-manager.context.js';
import type { UmbBlockGridLayoutModel, UmbBlockGridTypeModel } from '../../types.js';
import { expect } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin, type UmbControllerHostElement } from '@umbraco-cms/backoffice/controller-api';

@customElement('umb-test-block-grid-entry-host')
// eslint-disable-next-line @typescript-eslint/no-unused-vars
class UmbTestBlockGridEntryHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const contentTypeKey = 'test-content-type';
const contentKey = 'test-content';

describe('UmbBlockGridEntryContext', () => {
	describe('column span', () => {
		let manager: UmbBlockGridManagerContext;
		let entries: UmbBlockGridEntriesContext;
		let entry: UmbBlockGridEntryContext;

		const setup = async (columnSpanOptions: Array<number>, columnSpan: number) => {
			const entriesHost = await fixture<UmbControllerHostElement>(
				html`<umb-test-block-grid-entry-host
					><umb-test-block-grid-entry-host></umb-test-block-grid-entry-host
				></umb-test-block-grid-entry-host>`,
			);
			const entryHost = entriesHost.firstElementChild as UmbControllerHostElement;

			manager = new UmbBlockGridManagerContext(entriesHost);
			const blockType: UmbBlockGridTypeModel = {
				contentElementTypeKey: contentTypeKey,
				forceHideContentEditorInOverlay: false,
				columnSpanOptions: columnSpanOptions.map((x) => ({ columnSpan: x })),
				allowAtRoot: true,
				allowInAreas: true,
				rowMinSpan: 1,
				rowMaxSpan: 1,
				areas: [],
			};
			manager.setBlockTypes([blockType]);
			manager.setContents([{ key: contentKey, contentTypeKey, values: [] }]);
			manager.setLayouts([{ contentKey, columnSpan, rowSpan: 1, areas: [] } as UmbBlockGridLayoutModel]);

			entries = new UmbBlockGridEntriesContext(entriesHost);
			entries.setAreaKey(null);

			entry = new UmbBlockGridEntryContext(entryHost);
			entry.setContentKey(contentKey);
		};

		const waitForBlockType = () => waitUntil(() => entry.getMinMaxRowSpan() !== undefined);

		afterEach(async () => {
			// The content type request only settles once the manager is destroyed, so handle it before destroying.
			const contentTypesLoaded = manager.contentTypesLoaded.catch(() => {});
			entry.destroy();
			entries.destroy();
			manager.destroy();
			await contentTypesLoaded;
		});

		it('keeps a stored column span that is an option when the layout columns are known before the entry', async () => {
			await setup([10, 15, 20, 30, 40, 45, 50, 60], 30);
			entries.setLayoutColumns(60);
			await waitForBlockType();

			expect(entry.getColumnSpan()).to.equal(30);
			expect(manager.getLayouts()[0].columnSpan).to.equal(30);
		});

		it('keeps a stored column span that is an option when the layout columns are known after the entry', async () => {
			await setup([10, 15, 20, 30, 40, 45, 50, 60], 30);
			await waitForBlockType();

			entries.setLayoutColumns(60);

			expect(entry.getColumnSpan()).to.equal(30);
			expect(manager.getLayouts()[0].columnSpan).to.equal(30);
		});

		it('corrects a stored column span that is not an option to the closest option', async () => {
			await setup([20, 60], 25);
			await waitForBlockType();

			entries.setLayoutColumns(60);

			expect(entry.getColumnSpan()).to.equal(20);
		});

		it('uses the full layout columns when the block type has no column span options', async () => {
			await setup([], 30);
			await waitForBlockType();

			entries.setLayoutColumns(60);

			expect(entry.getColumnSpan()).to.equal(60);
		});
	});
});
