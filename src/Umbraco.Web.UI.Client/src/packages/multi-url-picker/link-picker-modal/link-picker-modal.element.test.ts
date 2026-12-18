import type {
	UmbLinkPickerConfig,
	UmbLinkPickerModalData,
	UmbLinkPickerModalValue,
} from './link-picker-modal.token.js';
import { UmbLinkPickerModalElement } from './link-picker-modal.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbObjectState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import { UMB_INTERACTION_MEMORY_SCOPE_CONTEXT } from '@umbraco-cms/backoffice/interaction-memory';
import { UmbPickerContext, UmbPickerModalBaseElement } from '@umbraco-cms/backoffice/picker';
import type { ManifestModal } from '@umbraco-cms/backoffice/modal';
import { UmbMediaItemRepository, UmbMediaUrlRepository } from '@umbraco-cms/backoffice/media';
import type { UmbInputMediaElement } from '@umbraco-cms/backoffice/media';
import type { UmbModalContext } from '@umbraco-cms/backoffice/modal';
import type { UmbInputMultiUrlElement } from '../components/input-multi-url/index.js';

import '../components/input-multi-url/index.js';

// Stands in for the document link picker modal, which this modal opens. Real modals live in the
// modal portal; nesting gives the same context resolution the modal context proxy arranges.
@customElement('test-nested-picker-modal')
class UmbTestNestedPickerModalElement extends UmbPickerModalBaseElement {
	protected override _pickerContext = new UmbPickerContext(this);
	public get pickerContext() {
		return this._pickerContext;
	}
}

const NESTED_MANIFEST: ManifestModal = {
	type: 'modal',
	alias: 'Umb.MultiUrlLinkPicker.Document',
	name: 'Test Document Link Picker Modal',
};

describe('UmbLinkPickerModalElement', () => {
	// The element only reads `value` and `size` off its modal context, and `UmbModalContext` is a
	// type-only export, so a stand-in covers what the memory relay needs.
	const createModalContext = () =>
		({
			value: new UmbObjectState<UmbLinkPickerModalValue>({ link: {} }).asObservable(),
			size: new UmbStringState('small').asObservable(),
		}) as unknown as UmbModalContext<UmbLinkPickerModalData, UmbLinkPickerModalValue>;

	// `<umb-input-multi-url>` is the element that provides the memory scope the modal writes to. At
	// runtime the modal reaches it through the modal context proxy rather than the DOM; nesting it
	// here gives the same context resolution.
	const setup = async () => {
		const input = await fixture<UmbInputMultiUrlElement>(html`<umb-input-multi-url></umb-input-multi-url>`);

		const modal = document.createElement('umb-link-picker-modal');
		modal.modalContext = createModalContext();
		input.appendChild(modal);
		await modal.updateComplete;

		const mediaInput = modal.shadowRoot!.querySelector<UmbInputMediaElement>('umb-input-media')!;
		await mediaInput.updateComplete;
		const mediaScope = (await mediaInput.getContext(UMB_INTERACTION_MEMORY_SCOPE_CONTEXT))!.memory;

		return { input, modal, mediaInput, mediaScope };
	};

	// What the media picker modal itself stores, keyed the way `UmbPickerModalBaseElement` keys it.
	const mediaPickerMemory = {
		unique: 'UmbPickerModal:Umb.Modal.MediaPicker',
		memories: [{ unique: 'UmbMediaPickerLocation', value: { unique: 'folder-1' } }],
	};

	const nested = [
		{
			unique: 'UmbLinkPickerModal',
			memories: [{ unique: 'UmbLinkPickerMedia', memories: [mediaPickerMemory] }],
		},
	];

	it('is defined with its own instance', async () => {
		const { modal } = await setup();
		expect(modal).to.be.instanceOf(UmbLinkPickerModalElement);
	});

	describe('name autofill', () => {
		const setupWithConfig = async (config: UmbLinkPickerConfig) => {
			const state = new UmbObjectState<UmbLinkPickerModalValue>({ link: { type: 'external' } });
			const modalContext = {
				value: state.asObservable(),
				size: new UmbStringState('small').asObservable(),
				getValue: () => state.getValue(),
				updateValue: (partial: Partial<UmbLinkPickerModalValue>) => state.update(partial),
			} as unknown as UmbModalContext<UmbLinkPickerModalData, UmbLinkPickerModalValue>;

			const modal = await fixture<UmbLinkPickerModalElement>(
				html`<umb-link-picker-modal
					.modalContext=${modalContext}
					.data=${{ config, index: null, isNew: true }}></umb-link-picker-modal>`,
			);

			const enterUrl = async (url: string) => {
				const input = modal.shadowRoot!.querySelector<HTMLInputElement>('[data-mark="input:url"]')!;
				input.value = url;
				input.dispatchEvent(new Event('input'));
				await modal.updateComplete;
			};

			const pickMedia = async (unique: string) => {
				const mediaInput = modal.shadowRoot!.querySelector<UmbInputMediaElement>('umb-input-media')!;
				Object.defineProperty(mediaInput, 'value', { value: unique, configurable: true, writable: true });
				mediaInput.dispatchEvent(new CustomEvent('change'));
				await new Promise((resolve) => setTimeout(resolve, 0));
			};

			return { state, enterUrl, pickMedia };
		};

		type UmbStubbedRepository = { prototype: { requestItems?: unknown } };

		beforeEach(() => {
			(UmbMediaItemRepository as unknown as UmbStubbedRepository).prototype.requestItems = async () => ({
				data: [{ mediaType: { icon: 'icon-picture' }, variants: [{ name: 'Hero image' }] }],
			});
			(UmbMediaUrlRepository as unknown as UmbStubbedRepository).prototype.requestItems = async () => ({
				data: [{ url: '/media/hero.jpg' }],
			});
		});

		afterEach(() => {
			delete (UmbMediaItemRepository as unknown as UmbStubbedRepository).prototype.requestItems;
			delete (UmbMediaUrlRepository as unknown as UmbStubbedRepository).prototype.requestItems;
		});

		it('suggests a name from the entered URL', async () => {
			const { state, enterUrl } = await setupWithConfig({});

			await enterUrl('https://example.com/page');

			expect(state.getValue().link.name).to.equal('example.com');
		});

		it('leaves the name empty when name autofill is disabled', async () => {
			const { state, enterUrl } = await setupWithConfig({ disableNameAutofill: true });

			await enterUrl('https://example.com/page');

			expect(state.getValue().link.url).to.equal('https://example.com/page');
			expect(state.getValue().link.name).to.not.be.ok;
		});

		it('suggests the name of a picked item', async () => {
			const { state, pickMedia } = await setupWithConfig({});

			await pickMedia('media-1');

			expect(state.getValue().link.name).to.equal('Hero image');
		});

		it('leaves the name empty when a picked item is selected and name autofill is disabled', async () => {
			const { state, pickMedia } = await setupWithConfig({ disableNameAutofill: true });

			await pickMedia('media-1');

			expect(state.getValue().link.unique).to.equal('media-1');
			expect(state.getValue().link.url).to.equal('/media/hero.jpg');
			expect(state.getValue().link.name).to.not.be.ok;
		});
	});

	describe('interaction memory', () => {
		it('collects the media input memories under its own key and publishes one entry to the scope', async () => {
			const { input, mediaScope } = await setup();

			mediaScope.setMemory(mediaPickerMemory);
			await new Promise((resolve) => setTimeout(resolve, 0));

			expect(input.interactionMemories).to.deep.equal(nested);
		});

		it('seeds the media input from memories already held by the scope', async () => {
			const { input, mediaInput } = await setup();

			input.interactionMemories = nested;
			await new Promise((resolve) => setTimeout(resolve, 0));

			expect(mediaInput.interactionMemories).to.deep.equal([mediaPickerMemory]);
		});

		it('keeps what it holds when its entry disappears from the scope', async () => {
			const { input, mediaInput, mediaScope } = await setup();

			mediaScope.setMemory(mediaPickerMemory);
			await new Promise((resolve) => setTimeout(resolve, 0));

			// Simulates the scope being emptied from above (e.g. the app-root store dropping the
			// property editor's entry) while this modal is still open.
			input.interactionMemories = [];
			await new Promise((resolve) => setTimeout(resolve, 0));

			expect(mediaInput.interactionMemories).to.deep.equal([mediaPickerMemory]);
		});

		it('nests memories from a modal it opened inside its own entry', async () => {
			const { input, modal } = await setup();

			const nested = new UmbTestNestedPickerModalElement();
			nested.manifest = NESTED_MANIFEST;
			modal.appendChild(nested);
			await new Promise((resolve) => setTimeout(resolve, 0));

			nested.pickerContext.interactionMemory.setMemory({ unique: 'UmbTreeItemPickerExpansion', value: { a: 1 } });
			await new Promise((resolve) => setTimeout(resolve, 0));

			expect(input.interactionMemories).to.deep.equal([
				{
					unique: 'UmbLinkPickerModal',
					memories: [
						{
							unique: 'UmbPickerModal:Umb.MultiUrlLinkPicker.Document',
							memories: [{ unique: 'UmbTreeItemPickerExpansion', value: { a: 1 } }],
						},
					],
				},
			]);
		});

		it('removes its entry from the scope when the media input has no memories left', async () => {
			const { input, mediaScope } = await setup();

			mediaScope.setMemory(mediaPickerMemory);
			await new Promise((resolve) => setTimeout(resolve, 0));
			expect(input.interactionMemories).to.have.lengthOf(1);

			mediaScope.deleteMemory(mediaPickerMemory.unique);
			await new Promise((resolve) => setTimeout(resolve, 0));

			expect(input.interactionMemories).to.deep.equal([]);
		});
	});
});
