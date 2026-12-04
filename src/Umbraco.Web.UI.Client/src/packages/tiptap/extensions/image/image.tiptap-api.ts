import { UmbTiptapExtensionApiBase } from '../tiptap-extension-api-base.js';
import type { Editor } from '../../externals.js';
import { UmbImage } from './image.tiptap-extension.js';
import {
	UmbImageSourcesExtension,
	umbGetImageSourceKey,
	umbGetImageSources,
	umbSetImageSources,
} from './image-sources.tiptap-extension.js';
import { css } from '@umbraco-cms/backoffice/external/lit';
import { ImageCropModeModel } from '@umbraco-cms/backoffice/external/backend-api';
import { UmbImagingRepository } from '@umbraco-cms/backoffice/imaging';
import { UmbMediaUrlRepository, umbGetMediaUrl } from '@umbraco-cms/backoffice/media';
import { getGuidFromUdi } from '@umbraco-cms/backoffice/utils';
import { UMB_VARIANT_CONTEXT } from '@umbraco-cms/backoffice/variant';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

interface UmbMediaImage {
	key: string;
	unique: string;
	width?: number;
	height?: number;
	src?: string;
}

export default class UmbTiptapImageExtensionApi extends UmbTiptapExtensionApiBase {
	readonly #imagingRepository = new UmbImagingRepository(this);
	readonly #mediaUrlRepository = new UmbMediaUrlRepository(this);

	#displayCulture?: string | null;
	#editorCreated = false;

	constructor(host: UmbControllerHost) {
		super(host);

		// The value of an editor that doesn't vary by culture is shared by the cultures of a culture variant document,
		// so its media images are shown with the file of the culture being displayed, as they are rendered.
		this.consumeContext(UMB_VARIANT_CONTEXT, (context) => {
			this.observe(
				context?.displayCulture,
				(displayCulture) => {
					this.#displayCulture = displayCulture;
					void this.#showImagesForDisplayCulture();
				},
				'_observeDisplayCulture',
			);
		});
	}

	getTiptapExtensions = () => [UmbImage.configure({ inline: true }), UmbImageSourcesExtension];

	override setEditor(editor: Editor): void {
		super.setEditor(editor);
		editor.on('create', () => {
			this.#editorCreated = true;
			void this.#showImagesForDisplayCulture();
		});
		editor.on('update', ({ transaction }) => {
			if (transaction.docChanged && this.#hasImagesWithoutSource(editor)) {
				void this.#showImagesForDisplayCulture();
			}
		});
	}

	#getMediaImages(editor: Editor): Array<UmbMediaImage> {
		const images = new Map<string, UmbMediaImage>();
		editor.state.doc.descendants((node) => {
			if (node.type.name !== 'image') return true;
			const key = umbGetImageSourceKey(node.attrs);
			if (key && !images.has(key)) {
				const width = parseInt(node.attrs.width, 10);
				const height = parseInt(node.attrs.height, 10);
				images.set(key, {
					key,
					unique: getGuidFromUdi(node.attrs['data-udi']),
					width: isNaN(width) ? undefined : width,
					height: isNaN(height) ? undefined : height,
					src: node.attrs.src ?? undefined,
				});
			}
			return false;
		});
		return [...images.values()];
	}

	#hasImagesWithoutSource(editor: Editor) {
		const sources = umbGetImageSources(editor);
		return this.#getMediaImages(editor).some((image) => !sources.has(image.key));
	}

	async #showImagesForDisplayCulture() {
		const editor = this._editor;
		const culture = this.#displayCulture;
		if (!editor || !this.#editorCreated || editor.isDestroyed || !culture) return;

		const images = this.#getMediaImages(editor);
		if (!images.length) return;

		const sources = new Map<string, string>();
		await Promise.all([
			...this.#groupBySize(images.filter((image) => image.width && image.height)).map(async (group) => {
				const { data } = await this.#imagingRepository.requestResizedItems(
					group.map((image) => image.unique),
					{ width: group[0].width, height: group[0].height, mode: ImageCropModeModel.MAX, culture },
				);
				for (const image of group) {
					const url = data?.find((item) => item.unique === image.unique)?.url;
					if (url) sources.set(image.key, url);
				}
			}),
			(async () => {
				const unsized = images.filter((image) => !image.width || !image.height);
				if (!unsized.length) return;
				const { data } = await this.#mediaUrlRepository.requestItems(unsized.map((image) => image.unique));
				for (const image of unsized) {
					const url = umbGetMediaUrl(
						data?.find((item) => item.unique === image.unique),
						culture,
					);
					if (url) sources.set(image.key, url);
				}
			})(),
		]);

		if (culture !== this.#displayCulture || editor.isDestroyed) return;

		// An image keeps the source the document has when its culture's source can't be found, so it isn't left without one.
		for (const image of images) {
			if (!sources.has(image.key) && image.src) sources.set(image.key, image.src);
		}

		umbSetImageSources(editor, sources);
	}

	#groupBySize(images: Array<UmbMediaImage>): Array<Array<UmbMediaImage>> {
		const groups = new Map<string, Array<UmbMediaImage>>();
		for (const image of images) {
			const size = `${image.width}x${image.height}`;
			groups.set(size, [...(groups.get(size) ?? []), image]);
		}
		return [...groups.values()];
	}

	override getStyles = () => css`
		figure {
			> p,
			img {
				pointer-events: none;
				margin: 0;
				padding: 0;
			}

			&.ProseMirror-selectednode {
				outline: 3px solid var(--uui-color-focus);
			}
		}

		img {
			&.ProseMirror-selectednode {
				outline: 3px solid var(--uui-color-focus);
			}
		}
	`;
}
