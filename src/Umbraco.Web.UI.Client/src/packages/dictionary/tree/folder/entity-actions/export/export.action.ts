import { UmbDictionaryFolderExportRepository } from './repository/dictionary-folder-export.repository.js';
import { blobDownload } from '@umbraco-cms/backoffice/utils';
import { UmbEntityActionBase } from '@umbraco-cms/backoffice/entity-action';

export class UmbExportDictionaryFolderEntityAction extends UmbEntityActionBase<object> {
	override async execute() {
		if (!this.args.unique) throw new Error('Unique is not available');

		const repository = new UmbDictionaryFolderExportRepository(this);
		const { data, error } = await repository.requestExport(this.args.unique);

		if (error) {
			throw error;
		}

		blobDownload(data, `${this.args.unique}.udt`, 'text/xml');
	}
}

export { UmbExportDictionaryFolderEntityAction as api };
