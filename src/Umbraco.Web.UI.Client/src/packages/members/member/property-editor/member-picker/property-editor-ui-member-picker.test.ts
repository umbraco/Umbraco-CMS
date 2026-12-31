import { UmbPropertyEditorUIMemberPickerElement } from './property-editor-ui-member-picker.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { type UmbTestRunnerWindow, defaultA11yConfig } from '@umbraco-cms/internal/test-utils';

// TODO: figure out why this is not imported by the tests as it should be globally available.
import '../../components/input-member/input-member.element.js';

describe('UmbPropertyEditorUIMemberPickerElement', () => {
	let element: UmbPropertyEditorUIMemberPickerElement;

	beforeEach(async () => {
		element = await fixture(html` <umb-property-editor-ui-member-picker></umb-property-editor-ui-member-picker> `);
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbPropertyEditorUIMemberPickerElement);
	});

	if ((window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST) {
		it('passes the a11y audit', async () => {
			await expect(element).shadowDom.to.be.accessible(defaultA11yConfig);
		});
	}
});
