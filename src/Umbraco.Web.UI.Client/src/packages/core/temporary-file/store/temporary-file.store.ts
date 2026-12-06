import type { UmbTemporaryFileModel } from '../types.js';
import { UMB_TEMPORARY_FILE_STORE_CONTEXT } from './temporary-file.store.token.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbArrayState } from '@umbraco-cms/backoffice/observable-api';
import { UmbStoreBase } from '@umbraco-cms/backoffice/store';

export type UmbTemporaryFileStoreItem = Pick<UmbTemporaryFileModel, 'temporaryUnique' | 'file'>;

/**
 * Holds the files uploaded as temporary files, so a pending upload can still be shown when the element that
 * uploaded it has been replaced, for example when the user switches to another culture and back.
 */
export class UmbTemporaryFileStore extends UmbStoreBase<UmbTemporaryFileStoreItem> {
	constructor(host: UmbControllerHost) {
		super(
			host,
			UMB_TEMPORARY_FILE_STORE_CONTEXT,
			new UmbArrayState<UmbTemporaryFileStoreItem>([], (x) => x.temporaryUnique),
		);
	}

	/**
	 * Gets the file uploaded as the given temporary file.
	 * @param {string} temporaryUnique - The unique of the temporary file.
	 * @returns {File | undefined} The file, or undefined when it wasn't uploaded in this session.
	 */
	getFile(temporaryUnique: string): File | undefined {
		return this.getItems([temporaryUnique])[0]?.file;
	}
}

export default UmbTemporaryFileStore;
