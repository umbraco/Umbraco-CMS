import { UMB_DATA_TYPE_PERMISSION_CREATE } from '../../permissions/constants.js';
import { UmbDataTypeItemStore } from '../../repository/item/data-type-item.store.js';
import { UmbDataTypePickerFlowModalElement } from './data-type-picker-flow-modal.element.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UMB_GLOBAL_PERMISSION_TYPE, umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';

const SOURCE = 'Test.DataTypePickerFlowModal';
const EDITOR_UI_ALIAS = 'Test.PropertyEditorUi.Zebra';

@customElement('umb-test-data-type-picker-flow-modal-host')
class UmbTestDataTypePickerFlowModalHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbDataTypeItemStore(this);
	}
}

describe('UmbDataTypePickerFlowModalElement', () => {
	let element: UmbDataTypePickerFlowModalElement;

	beforeAll(() => {
		umbExtensionsRegistry.register({
			type: 'propertyEditorUi',
			alias: EDITOR_UI_ALIAS,
			name: 'Test Zebra Property Editor UI',
			meta: {
				label: 'Zebra Editor',
				icon: 'icon-autofill',
				group: 'common',
				propertyEditorSchemaAlias: 'Umbraco.Plain.String',
			},
		});
	});

	afterAll(() => {
		umbExtensionsRegistry.unregister(EDITOR_UI_ALIAS);
	});

	afterEach(() => {
		umbPermissionRegistry.removeSource(SOURCE);
		document.body.innerHTML = '';
	});

	async function searchFor(query: string, createPermission: 'allow' | 'deny') {
		umbPermissionRegistry.setSource(SOURCE, [
			createPermission === 'allow'
				? { type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UMB_DATA_TYPE_PERMISSION_CREATE] }
				: { type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UMB_DATA_TYPE_PERMISSION_CREATE] },
		]);
		element = new UmbDataTypePickerFlowModalElement();
		const host = new UmbTestDataTypePickerFlowModalHostElement();
		host.appendChild(element);
		document.body.appendChild(host);
		await waitUntil(() => element.shadowRoot?.querySelector('#filter'), 'the filter did not render');
		const input = element.shadowRoot!.querySelector('#filter') as HTMLInputElement;
		input.value = query;
		input.dispatchEvent(new Event('input'));
	}

	const text = () => element.shadowRoot?.textContent ?? '';

	it('offers to create a new configuration from a matching editor when creating data types is permitted', async () => {
		await searchFor('zebra', 'allow');

		await waitUntil(() => text().includes('Create a new configuration'), 'the create section did not render');
	});

	it('does not offer to create a new configuration when creating data types is denied', async () => {
		await searchFor('zebra', 'deny');

		await waitUntil(() => text().includes('Nothing matches your search'), 'the empty result did not render');
		expect(text()).to.not.include('Create a new configuration');
	});
});
