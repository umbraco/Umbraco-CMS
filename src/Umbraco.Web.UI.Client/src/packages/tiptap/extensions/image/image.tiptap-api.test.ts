import { Document, Editor, Paragraph, Text } from '../../externals.js';
import UmbTiptapImageExtensionApi from './image.tiptap-api.js';
import { expect } from 'vitest';
import { aTimeout, fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import type { UmbElement } from '@umbraco-cms/backoffice/element-api';
import { UmbImagingRepository } from '@umbraco-cms/backoffice/imaging';
import type { UmbImagingResizeModel } from '@umbraco-cms/backoffice/imaging';
import { UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import { UMB_VARIANT_CONTEXT } from '@umbraco-cms/backoffice/variant';

@customElement('umb-test-tiptap-image-api-host')
// eslint-disable-next-line @typescript-eslint/no-unused-vars
class UmbTestHostElement extends UmbElementMixin(HTMLElement) {}

const MEDIA_UDI = 'umb://media/11b7c10da9ea44319933bebe52a85269';
const STORED_SRC = '?rmode=max&width=192&height=192';

describe('UmbTiptapImageExtensionApi', () => {
	const originalRequestResizedItems = UmbImagingRepository.prototype.requestResizedItems;
	let host: UmbElement;
	let displayCulture: UmbStringState<string | undefined>;
	let editor: Editor;
	let changes: number;

	beforeAll(() => {
		UmbImagingRepository.prototype.requestResizedItems = async (
			uniques: Array<string>,
			model?: UmbImagingResizeModel,
		) => ({
			data: uniques.map((unique) => ({
				unique,
				url: `/media/${model?.culture}/image.png?width=${model?.width}&height=${model?.height}`,
			})),
		});
	});

	afterAll(() => {
		UmbImagingRepository.prototype.requestResizedItems = originalRequestResizedItems;
	});

	beforeEach(async () => {
		host = await fixture(html`<umb-test-tiptap-image-api-host></umb-test-tiptap-image-api-host>`);
		displayCulture = new UmbStringState<string | undefined>('en-US');
		host.provideContext(UMB_VARIANT_CONTEXT, {
			getHostElement: () => host,
			displayCulture: displayCulture.asObservable(),
		} as never);

		const api = new UmbTiptapImageExtensionApi(host);
		const element = document.createElement('div');
		host.appendChild(element);
		changes = 0;
		editor = new Editor({
			element,
			extensions: [Document, Paragraph, Text, ...api.getTiptapExtensions()],
			content: `<p><img src="${STORED_SRC}" data-udi="${MEDIA_UDI}" width="192" height="192"></p>`,
			onBeforeCreate: ({ editor }) => api.setEditor(editor),
			onUpdate: ({ transaction }) => {
				if (transaction.docChanged) changes++;
			},
		});
	});

	afterEach(() => {
		editor.destroy();
	});

	const shownSrc = () => editor.view.dom.querySelector('img[data-udi]')?.getAttribute('src');

	it('shows a media image with the file of the culture being displayed', async () => {
		await waitUntil(() => shownSrc()?.startsWith('/media/en-US/'), 'The image was not shown for en-US.');

		displayCulture.setValue('da-DK');

		await waitUntil(() => shownSrc()?.startsWith('/media/da-DK/'), 'The image was not shown for da-DK.');
		expect(shownSrc()).to.equal('/media/da-DK/image.png?width=192&height=192');
	});

	it('does not change the value of the editor', async () => {
		displayCulture.setValue('da-DK');
		await waitUntil(() => shownSrc()?.startsWith('/media/da-DK/'), 'The image was not shown for da-DK.');
		await aTimeout(0);

		expect(editor.getHTML()).to.contain(`src="${STORED_SRC.replace(/&/g, '&amp;')}"`);
		expect(changes).to.equal(0);
	});
});
