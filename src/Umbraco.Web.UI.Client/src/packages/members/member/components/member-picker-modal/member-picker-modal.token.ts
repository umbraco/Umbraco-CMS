import type { UmbMemberDetailModel } from '../../types.js';
import type { UmbMemberSearchItemModel } from '../../search/types.js';
import { UMB_MEMBER_SEARCH_PROVIDER_ALIAS } from '../../search/constants.js';
import { UMB_MEMBER_COLLECTION_ALIAS } from '../../collection/manifests.js';
import type { UmbCollectionItemPickerModalCollectionConfig } from '@umbraco-cms/backoffice/collection';
import type { UmbPickerModalData, UmbPickerModalValue } from '@umbraco-cms/backoffice/modal';
import { UmbModalToken } from '@umbraco-cms/backoffice/modal';

export type UmbMemberPickerModalData = UmbPickerModalData<UmbMemberDetailModel, UmbMemberSearchItemModel> & {
	/**
	 * The collection the members are picked from. Defaults to the member collection.
	 */
	collection?: UmbCollectionItemPickerModalCollectionConfig;
};
export type UmbMemberPickerModalValue = UmbPickerModalValue;

export const UMB_MEMBER_PICKER_MODAL = new UmbModalToken<UmbMemberPickerModalData, UmbMemberPickerModalValue>(
	/* TODO: use constant. The string is used directly, like the user picker, to avoid a circular dependency. */
	'Umb.Modal.CollectionItemPicker',
	{
		modal: {
			type: 'sidebar',
			size: 'medium',
		},
		data: {
			collection: {
				alias: UMB_MEMBER_COLLECTION_ALIAS,
			},
			search: {
				providerAlias: UMB_MEMBER_SEARCH_PROVIDER_ALIAS,
			},
		},
	},
);
