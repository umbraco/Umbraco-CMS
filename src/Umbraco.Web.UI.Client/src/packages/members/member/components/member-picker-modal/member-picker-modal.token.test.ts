import { UMB_MEMBER_PICKER_MODAL } from './member-picker-modal.token.js';
import { UMB_MEMBER_COLLECTION_ALIAS } from '../../collection/manifests.js';
import { UMB_MEMBER_SEARCH_PROVIDER_ALIAS } from '../../search/constants.js';
import { expect } from '@open-wc/testing';

describe('UMB_MEMBER_PICKER_MODAL', () => {
	it('opens the collection item picker', () => {
		expect(UMB_MEMBER_PICKER_MODAL.toString()).to.equal('Umb.Modal.CollectionItemPicker');
	});

	it('picks from the member collection and searches members', () => {
		const data = UMB_MEMBER_PICKER_MODAL.getDefaultData();

		expect(data?.collection?.alias).to.equal(UMB_MEMBER_COLLECTION_ALIAS);
		expect(data?.search?.providerAlias).to.equal(UMB_MEMBER_SEARCH_PROVIDER_ALIAS);
	});
});
