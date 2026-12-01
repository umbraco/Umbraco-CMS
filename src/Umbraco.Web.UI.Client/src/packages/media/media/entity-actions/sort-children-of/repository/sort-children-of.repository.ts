import type { UmbSortChildrenOfMediaByFieldArgs } from '../types.js';
import { UmbSortChildrenOfMediaServerDataSource } from './sort-children-of.server.data.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { ContentSortFieldModel } from '@umbraco-cms/backoffice/external/backend-api';
import { UMB_APP_LANGUAGE_CONTEXT } from '@umbraco-cms/backoffice/language';
import type {
	UmbSortChildrenByFieldOption,
	UmbSortChildrenOfArgs,
	UmbSortChildrenOfRepository,
} from '@umbraco-cms/backoffice/tree';

export class UmbSortChildrenOfMediaRepository extends UmbControllerBase implements UmbSortChildrenOfRepository {
	#dataSource = new UmbSortChildrenOfMediaServerDataSource(this);

	async sortChildrenOf(args: UmbSortChildrenOfArgs) {
		if (args.unique === undefined) throw new Error('Unique is missing');
		if (!args.sorting) throw new Error('Sorting details are missing');

		return this.#dataSource.sortChildrenOf(args);
	}

	async sortChildrenOfByField(args: UmbSortChildrenOfMediaByFieldArgs) {
		if (args.unique === undefined) throw new Error('Unique is missing');

		// culture variant media is sorted by its name in the given culture, or else the language the user is viewing
		const culture = args.culture ?? (await this.getContext(UMB_APP_LANGUAGE_CONTEXT))?.getAppCulture();
		return this.#dataSource.sortChildrenOfByField({ ...args, culture });
	}

	async requestSortByFieldOptions(): Promise<Array<UmbSortChildrenByFieldOption>> {
		return [
			{ value: ContentSortFieldModel.NAME, label: '#sort_sortByFieldNameOption' },
			{ value: ContentSortFieldModel.CREATE_DATE, label: '#sort_sortByFieldCreateDateOption' },
			{ value: ContentSortFieldModel.UPDATE_DATE, label: '#sort_sortByFieldUpdateDateOption' },
		];
	}
}

export { UmbSortChildrenOfMediaRepository as api };
