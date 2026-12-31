import type { UmbMediaValueType } from '../../property-editors/upload-field/types.js';
import { ensureMediaNameFromFile } from '../../utils/ensure-media-name-from-file.function.js';
import type { ManifestFileUploadPreview } from './file-upload-preview.extension.js';
import { getMimeTypeFromExtension } from './utils.js';
import { css, customElement, html, ifDefined, nothing, property, state } from '@umbraco-cms/backoffice/external/lit';
import { stringOrStringArrayContains } from '@umbraco-cms/backoffice/utils';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import { UmbExtensionsManifestInitializer } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbFileDropzoneItemStatus } from '@umbraco-cms/backoffice/dropzone';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UMB_SERVER_CONTEXT } from '@umbraco-cms/backoffice/server';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { UMB_TEMPORARY_FILE_STORE_CONTEXT } from '@umbraco-cms/backoffice/temporary-file';
import { UmbFormControlMixin } from '@umbraco-cms/backoffice/validation';
import type {
	UmbDropzoneChangeEvent,
	UmbInputDropzoneElement,
	UmbUploadableFile,
} from '@umbraco-cms/backoffice/dropzone';
import type { UmbTemporaryFileModel } from '@umbraco-cms/backoffice/temporary-file';

@customElement('umb-input-upload-field')
export class UmbInputUploadFieldElement extends UmbFormControlMixin<UmbMediaValueType, typeof UmbLitElement>(
	UmbLitElement,
) {
	@property({ type: Object, attribute: false })
	override set value(value: UmbMediaValueType | undefined) {
		super.value = value;
		this.#src = value?.src ?? '';
		this.#pendingTemporaryFileId = value?.temporaryFileId ?? undefined;
		this.#restorePendingFile();
		this.#setPreviewAlias();
	}
	override get value(): UmbMediaValueType | undefined {
		if (this.#src || this.temporaryFile?.temporaryUnique) {
			return {
				src: this.#src,
				temporaryFileId: this.temporaryFile?.temporaryUnique,
			};
		}
		return undefined;
	}
	#src = '';
	#pendingTemporaryFileId?: string;
	#temporaryFileStore?: typeof UMB_TEMPORARY_FILE_STORE_CONTEXT.TYPE;

	/**
	 * @description Allowed file extensions. Allow all if empty.
	 * @type {Array<string>}
	 * @default
	 */
	@property({ type: Array, attribute: 'allowed-file-extensions' })
	allowedFileExtensions?: Array<string>;

	@state()
	public temporaryFile?: UmbTemporaryFileModel;

	@state()
	private _previewAlias?: string;

	@state()
	private _serverUrl = '';

	#manifests: Array<ManifestFileUploadPreview> = [];

	constructor() {
		super();

		this.consumeContext(UMB_SERVER_CONTEXT, (context) => {
			this._serverUrl = context?.getServerUrl() ?? '';
		});

		this.consumeContext(UMB_TEMPORARY_FILE_STORE_CONTEXT, (store) => {
			this.#temporaryFileStore = store;
			if (this.#restorePendingFile()) {
				this.#setPreviewAlias();
			}
		});
	}

	// A pending upload made by an earlier instance of this element, for example before the user switched culture
	// and back, is only referenced by its temporary file, and its preview URL was revoked when that instance was
	// removed. So its file is looked up to show it again.
	#restorePendingFile(): boolean {
		const temporaryUnique = this.#pendingTemporaryFileId;
		if (!temporaryUnique || this.temporaryFile?.temporaryUnique === temporaryUnique) return false;

		const file = this.#temporaryFileStore?.getFile(temporaryUnique);
		if (!file) return false;

		this.temporaryFile = { temporaryUnique, file };
		this.#src = URL.createObjectURL(file);
		return true;
	}

	override disconnectedCallback(): void {
		super.disconnectedCallback();
		this.#clearObjectUrl();
	}

	async #getManifests() {
		if (this.#manifests.length) return this.#manifests;

		await new UmbExtensionsManifestInitializer(this, umbExtensionsRegistry, 'fileUploadPreview', null, (exts) => {
			this.#manifests = exts.map((exts) => exts.manifest);
		}).asPromise();

		return this.#manifests;
	}

	async #setPreviewAlias(): Promise<void> {
		// Store current src to detect changes during async operation
		const currentSrc = this.#src;
		const alias = await this.#getPreviewElementAlias();

		// Only update if src hasn't changed in the meantime (prevents race conditions)
		if (this.#src === currentSrc) {
			this._previewAlias = alias;
		}
	}

	async #getPreviewElementAlias() {
		if (!this.value?.src) return;
		const manifests = await this.#getManifests();
		const fallbackAlias = manifests.find((manifest) =>
			stringOrStringArrayContains(manifest.forMimeTypes, '*/*'),
		)?.alias;

		let mimeType: string | null = null;
		if (this.temporaryFile?.file) {
			mimeType = this.temporaryFile.file.type;
		} else {
			mimeType = this.#getMimeTypeFromPath(this.value.src);
		}

		if (!mimeType) return fallbackAlias;

		// Check for an exact match
		const exactMatch = manifests.find((manifest) => stringOrStringArrayContains(manifest.forMimeTypes, mimeType));
		if (exactMatch) return exactMatch.alias;

		// Check for wildcard match (e.g. image/*)
		const wildcardMatch = manifests.find((manifest) => {
			const forMimeTypes = Array.isArray(manifest.forMimeTypes) ? manifest.forMimeTypes : [manifest.forMimeTypes];
			return forMimeTypes.find((type) => {
				const snippet = type.replace(/\*/g, '');
				if (mimeType.startsWith(snippet)) return manifest.alias;
				if (mimeType.endsWith(snippet)) return manifest.alias;
				return undefined;
			});
		});
		if (wildcardMatch) return wildcardMatch.alias;

		// Use fallbackAlias.
		return fallbackAlias;
	}

	#getMimeTypeFromPath(path: string) {
		// Extract the the MIME type from the data url
		if (path.startsWith('data:')) {
			const mimeType = path.substring(5, path.indexOf(';'));
			return mimeType;
		}

		// Extract the file extension from the path
		const extension = path.split('.').pop()?.toLowerCase();
		if (!extension) return null;
		return getMimeTypeFromExtension('.' + extension);
	}

	async #onUpload(e: UmbDropzoneChangeEvent) {
		e.stopImmediatePropagation();

		const target = e.target as UmbInputDropzoneElement;
		const file = target.value?.[0];

		if (file?.status !== UmbFileDropzoneItemStatus.COMPLETE) return;

		this.temporaryFile = (file as UmbUploadableFile).temporaryFile;

		if (!this.temporaryFile?.file) {
			console.error('No file available for upload');
			return;
		}

		this.#clearObjectUrl();

		const blobUrl = URL.createObjectURL(this.temporaryFile.file);
		this.value = { src: blobUrl };

		void ensureMediaNameFromFile(this, this.temporaryFile.file);

		this.dispatchEvent(new UmbChangeEvent());
	}

	override render() {
		if (!this.temporaryFile && !this.value?.src) {
			return this.#renderDropzone();
		}

		if (this.value?.src && this._previewAlias) {
			return this.#renderFile(this.value.src);
		}

		return nothing;
	}

	#renderDropzone() {
		return html`
			<umb-input-dropzone
				standalone
				disable-folder-upload
				accept=${ifDefined(this.allowedFileExtensions ? this.allowedFileExtensions.join(',') : undefined)}
				@change=${this.#onUpload}></umb-input-dropzone>
		`;
	}

	#renderFile(src: string) {
		const isBlob = src.startsWith('blob:');
		const fullUrl = isBlob ? src : this._serverUrl + src;
		const fileName = isBlob ? this.temporaryFile?.file?.name : src.split('/').pop();

		return html`
			<div id="wrapper">
				<umb-extension-slot
					type="fileUploadPreview"
					.props=${{ path: fullUrl, file: this.temporaryFile?.file }}
					.filter=${(manifest: ManifestFileUploadPreview) => manifest.alias === this._previewAlias}>
				</umb-extension-slot>
				<div id="file-info" class="uui-text">
					${this.#renderFileName(fileName, isBlob, fullUrl)}
					<uui-button @click=${this.#handleRemove} label=${this.localize.term('content_uploadClear')}>
						<uui-icon name="icon-trash"></uui-icon>
						${this.localize.term('content_uploadClear')}
					</uui-button>
				</div>
			</div>
		`;
	}

	#renderFileName(fileName: string | undefined, isBlob: boolean, fullUrl: string) {
		if (!fileName) {
			return nothing;
		}
		if (isBlob) {
			return html`<span id="file-name" title=${fileName}>${fileName}</span>`;
		}
		return html`<a id="file-name" href=${fullUrl} target="_blank" title=${fileName}>${fileName}</a>`;
	}

	#handleRemove() {
		// If the upload promise happens to be in progress, cancel it.
		this.temporaryFile?.abortController?.abort();

		this.#clearObjectUrl();

		this.value = { src: undefined };
		this.temporaryFile = undefined;
		this.dispatchEvent(new UmbChangeEvent());
	}

	/**
	 * If there is a former File, revoke the object URL.
	 */
	#clearObjectUrl(): void {
		if (this.value?.src?.startsWith('blob:')) {
			URL.revokeObjectURL(this.value.src);
		}
	}

	static override readonly styles = [
		UmbTextStyles,
		css`
			:host {
				position: relative;
			}

			#wrapper {
				display: flex;
				flex-direction: column;
				width: fit-content;
				min-width: 400px;
				max-width: 100%;
			}

			#file-info {
				display: flex;
				justify-content: space-between;
				align-items: center;
				border: 1px solid var(--uui-color-border);
				border-radius: var(--uui-border-radius);
				padding-left: var(--uui-size-space-4);
				margin-top: var(--uui-size-space-2);
			}

			#file-name {
				flex: 1;
				overflow: hidden;
				text-overflow: ellipsis;
				white-space: nowrap;
				min-width: 0;
			}

			a#file-name:not(:hover) {
				text-decoration: none;
			}
		`,
	];
}

export default UmbInputUploadFieldElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-input-upload-field': UmbInputUploadFieldElement;
	}
}
