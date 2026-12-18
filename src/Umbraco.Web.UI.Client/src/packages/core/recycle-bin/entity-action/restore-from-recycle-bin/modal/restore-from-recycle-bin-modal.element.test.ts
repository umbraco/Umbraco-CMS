import type { UmbRestoreFromRecycleBinModalElement } from './restore-from-recycle-bin-modal.element.js';
import './restore-from-recycle-bin-modal.element.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import type { UmbRestoreFromRecycleBinModalValue } from './restore-from-recycle-bin-modal.token.js';
import { UmbObjectState } from '@umbraco-cms/backoffice/observable-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbApiError } from '@umbraco-cms/backoffice/resources';
import type { UUIButtonElement } from '@umbraco-cms/backoffice/external/uui';

const RECYCLE_BIN_REPOSITORY_ALIAS = 'Umb.Test.Repository.RecycleBin';
const ITEM_REPOSITORY_ALIAS = 'Umb.Test.Repository.Item';

const items: Record<string, { unique: string; entityType: string; name: string }> = {
	trashed: { unique: 'trashed', entityType: 'test', name: 'Trashed Page' },
	parent: { unique: 'parent', entityType: 'test', name: 'Original Parent' },
};

let restoreError: unknown;
let restoreRequests: number;

class UmbTestRecycleBinRepository {
	async requestOriginalParent() {
		return { data: { unique: 'parent' } };
	}

	async requestRestore() {
		restoreRequests++;
		return restoreError ? { error: restoreError } : {};
	}

	destroy() {}
}

class UmbTestItemRepository {
	async requestItems(uniques: Array<string>) {
		return { data: uniques.map((unique) => items[unique]).filter(Boolean) };
	}

	destroy() {}
}

const apiError = (status: number) =>
	new UmbApiError('Request failed', status, undefined, { title: 'Request failed', type: 'Error', status });

describe('UmbRestoreFromRecycleBinModalElement', () => {
	let element: UmbRestoreFromRecycleBinModalElement;
	let submitted: boolean;

	const box = () => element.shadowRoot?.querySelector('uui-box') ?? null;
	const restoreButton = () => element.shadowRoot!.querySelector<UUIButtonElement>('uui-button[color="positive"]')!;

	const render = async () => {
		const data = {
			unique: 'trashed',
			entityType: 'test',
			recycleBinRepositoryAlias: RECYCLE_BIN_REPOSITORY_ALIAS,
			itemRepositoryAlias: ITEM_REPOSITORY_ALIAS,
			pickerModal: 'Umb.Test.Modal.Picker',
		};
		const value = new UmbObjectState<UmbRestoreFromRecycleBinModalValue>({} as UmbRestoreFromRecycleBinModalValue);
		element = document.createElement('umb-restore-from-recycle-bin-modal');
		element.modalContext = {
			value: value.asObservable(),
			setValue: (next: UmbRestoreFromRecycleBinModalValue) => value.setValue(next),
			updateValue: (partial: Partial<UmbRestoreFromRecycleBinModalValue>) => value.update(partial),
			submit: () => (submitted = true),
			reject: () => {},
		} as any;
		element.data = data;
		document.body.appendChild(element);
		await waitUntil(() => element.value?.destination?.unique === 'parent', 'the original parent was never chosen');
		await element.updateComplete;
	};

	const restore = async () => {
		const requestsBefore = restoreRequests;
		restoreButton().click();
		await waitUntil(() => restoreRequests > requestsBefore, 'the restore was never requested');
		await element.updateComplete;
	};

	beforeEach(() => {
		restoreError = undefined;
		restoreRequests = 0;
		submitted = false;
		umbExtensionsRegistry.register({
			type: 'repository',
			alias: RECYCLE_BIN_REPOSITORY_ALIAS,
			name: 'Test Recycle Bin Repository',
			api: UmbTestRecycleBinRepository,
		});
		umbExtensionsRegistry.register({
			type: 'repository',
			alias: ITEM_REPOSITORY_ALIAS,
			name: 'Test Item Repository',
			api: UmbTestItemRepository,
		});
	});

	afterEach(() => {
		element.remove();
		umbExtensionsRegistry.unregister(RECYCLE_BIN_REPOSITORY_ALIAS);
		umbExtensionsRegistry.unregister(ITEM_REPOSITORY_ALIAS);
	});

	it('closes when the restore succeeds', async () => {
		await render();

		await restore();

		expect(submitted).to.be.true;
	});

	it('explains a forbidden restore and asks for another location', async () => {
		restoreError = apiError(403);
		await render();

		await restore();

		expect(box()!.textContent).to.contain(element.localize.term('recycleBin_restoreNotAllowed'));
		expect(box()!.textContent).to.contain(
			element.localize.term('recycleBin_restoreNotAllowedHelpText', 'Original Parent'),
		);
		expect(box()!.querySelector('#placeholder')).to.exist;
		expect(element.value?.destination).to.be.undefined;
		expect(submitted).to.be.false;
	});

	it('keeps the destination when a restore fails for another reason', async () => {
		restoreError = apiError(500);
		await render();

		await restore();

		expect(box()!.textContent).to.not.contain(element.localize.term('recycleBin_restoreNotAllowed'));
		expect(box()!.querySelector('#placeholder')).to.not.exist;
		expect(element.value?.destination?.unique).to.equal('parent');
		expect(submitted).to.be.false;
	});
});
