import { UmbUserCollectionContext } from './user-collection.context.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('test-user-collection-context-host')
class UmbTestUserCollectionContextHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbUserCollectionContext', () => {
	it('restores the user filters when the collection is created again', () => {
		const firstContext = new UmbUserCollectionContext(new UmbTestUserCollectionContextHostElement());
		firstContext.setConfig({});
		firstContext.setStateFilter(['Active']);
		firstContext.setKindFilter(['Default']);
		firstContext.setUserGroupFilter(['group-1']);

		const memories = firstContext.interactionMemory.getAllMemories();

		const secondContext = new UmbUserCollectionContext(new UmbTestUserCollectionContextHostElement());
		secondContext.interactionMemory.setMemories(memories);
		secondContext.setConfig({});

		const filter = secondContext.getFilter() as Record<string, unknown>;
		expect(filter.userStates).to.eql(['Active']);
		expect(filter.userKinds).to.eql(['Default']);
		expect(filter.userGroupIds).to.eql(['group-1']);
	});
});
