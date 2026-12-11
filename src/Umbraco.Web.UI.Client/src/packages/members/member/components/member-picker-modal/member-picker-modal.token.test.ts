import { UMB_MEMBER_PICKER_MODAL } from './member-picker-modal.token.js';
import { UMB_MEMBER_COLLECTION_ALIAS } from '../../collection/manifests.js';
import { expect } from '@open-wc/testing';

describe('UMB_MEMBER_PICKER_MODAL', () => {
	it('opens the collection item picker', () => {
		expect(UMB_MEMBER_PICKER_MODAL.toString()).to.equal('Umb.Modal.CollectionItemPicker');
	});

	it('picks from the member collection, which has its own filter, without a search', () => {
		const data = UMB_MEMBER_PICKER_MODAL.getDefaultData();

		expect(data?.collection?.alias).to.equal(UMB_MEMBER_COLLECTION_ALIAS);
		expect(data?.search).to.be.undefined;
	});
});
