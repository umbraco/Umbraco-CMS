import { UMB_DATA_TYPE_PERMISSION_CREATE } from '../../permissions/constants.js';
import { UmbDataTypePickerFlowDataTypePickerModalElement } from './data-type-picker-flow-data-type-picker-modal.element.js';
import { UmbDataTypeItemStore } from '../../repository/item/data-type-item.store.js';
import { expect } from 'vitest';
import { waitUntil } from '@open-wc/testing-helpers';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UMB_GLOBAL_PERMISSION_TYPE, umbPermissionRegistry } from '@umbraco-cms/backoffice/permission';

const SOURCE = 'Test.DataTypePickerModal';

@customElement('umb-test-data-type-picker-modal-host')
class UmbTestDataTypePickerModalHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbDataTypeItemStore(this);
	}
}

describe('UmbDataTypePickerFlowDataTypePickerModalElement', () => {
	let element: UmbDataTypePickerFlowDataTypePickerModalElement;

	afterEach(() => {
		umbPermissionRegistry.removeSource(SOURCE);
		document.body.innerHTML = '';
	});

	async function render(createPermission: 'allow' | 'deny') {
		umbPermissionRegistry.setSource(SOURCE, [
			createPermission === 'allow'
				? { type: UMB_GLOBAL_PERMISSION_TYPE, allow: [UMB_DATA_TYPE_PERMISSION_CREATE] }
				: { type: UMB_GLOBAL_PERMISSION_TYPE, deny: [UMB_DATA_TYPE_PERMISSION_CREATE] },
		]);
		element = new UmbDataTypePickerFlowDataTypePickerModalElement();
		element.data = { propertyEditorUiAlias: 'Test.PropertyEditorUi.WithoutDataTypes' };
		const host = new UmbTestDataTypePickerModalHostElement();
		host.appendChild(element);
		document.body.appendChild(host);
		await waitUntil(() => element.shadowRoot?.querySelector('uui-box'), 'the modal did not render');
		await element.updateComplete;
	}

	const createButton = () => element.shadowRoot?.querySelector('#create-button');
	const text = () => element.shadowRoot?.textContent ?? '';

	it('offers to create a new configuration when creating data types is permitted', async () => {
		await render('allow');

		await waitUntil(() => createButton(), 'the create button did not render');
		expect(text()).to.not.contain('selectEditorConfigurationEmptyMessage');
	});

	it('does not offer to create a new configuration when creating data types is denied', async () => {
		await render('deny');

		await waitUntil(() => text().includes('selectEditorConfigurationEmptyMessage'), 'the empty message did not render');
		expect(createButton()).to.be.null;
	});
});
