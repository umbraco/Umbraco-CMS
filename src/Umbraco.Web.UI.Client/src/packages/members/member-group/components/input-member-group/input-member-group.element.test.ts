import { resetMockHandlers, useMockHandlers } from '../../../../../../mocks/index.js';
import { UMB_EDIT_MEMBER_GROUP_WORKSPACE_PATH_PATTERN } from '../../paths.js';
import { manifests as itemRepositoryManifests } from '../../repository/item/manifests.js';
import { UmbMemberGroupItemStore } from '../../repository/item/member-group-item.store.js';
import type { UmbMemberGroupItemModel } from '../../types.js';
import type { UmbMemberGroupPickerModalData } from '../member-group-picker-modal/member-group-picker-modal.token.js';
import { UmbInputMemberGroupElement } from './input-member-group.element.js';
import { expect } from 'vitest';
import { fixture, html, nextFrame, waitUntil } from '@open-wc/testing-helpers';
import { UmbContextProvider } from '@umbraco-cms/backoffice/context-api';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UMB_MODAL_MANAGER_CONTEXT } from '@umbraco-cms/backoffice/modal';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import type { MemberGroupItemResponseModel } from '@umbraco-cms/backoffice/external/backend-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

const { http, HttpResponse } = window.MockServiceWorker;

// Stands in for a non-routable host, such as a modal opened without a router, where no route context is
// available. It provides the item store the input's repository waits for.
@customElement('umb-test-input-member-group-host')
class UmbTestInputMemberGroupHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbMemberGroupItemStore(this);
	}
}

const memberGroupItem = (unique: string): MemberGroupItemResponseModel => ({
	id: unique,
	name: `Name of ${unique}`,
	flags: [],
});

describe('UmbInputMemberGroupElement', () => {
	let element: UmbInputMemberGroupElement;
	let openedWith: Array<UmbMemberGroupPickerModalData>;
	let submitValue: unknown;

	const openPicker = async () => {
		element.shadowRoot!.querySelector<HTMLElement>('#btn-add')!.click();
		await waitUntil(() => openedWith.length === 1, 'the picker modal was opened');
		return openedWith[0];
	};

	const refNodes = () => Array.from(element.shadowRoot?.querySelectorAll('uui-ref-node') ?? []);

	const renderWith = async (selection: Array<string>, max?: number) => {
		if (max !== undefined) {
			element.max = max;
		}
		element.selection = selection;
		await waitUntil(() => refNodes().length === selection.length, 'every member group was rendered');
		// The sorter sets up its items on the next animation frame.
		await nextFrame();
	};

	const isDraggableAfterMouseDown = (refNode: Element) => {
		refNode.dispatchEvent(new MouseEvent('mousedown', { button: 0, bubbles: true, composed: true }));
		return (refNode as HTMLElement).draggable;
	};

	beforeAll(() => {
		umbExtensionsRegistry.registerMany(itemRepositoryManifests);
	});

	afterAll(() => {
		umbExtensionsRegistry.unregisterMany(itemRepositoryManifests.map((manifest) => manifest.alias));
	});

	beforeEach(async () => {
		useMockHandlers(
			http.get(umbracoPath('/item/member-group'), ({ request }) =>
				HttpResponse.json(new URL(request.url).searchParams.getAll('id').map(memberGroupItem)),
			),
		);

		const host = await fixture<UmbTestInputMemberGroupHostElement>(
			html`<umb-test-input-member-group-host>
				<umb-input-member-group></umb-input-member-group>
			</umb-test-input-member-group-host>`,
		);
		element = host.querySelector<UmbInputMemberGroupElement>('umb-input-member-group')!;
		await element.updateComplete;

		openedWith = [];
		submitValue = undefined;
		const modalManager = {
			getHostElement: () => host,
			open: (_host: unknown, _token: unknown, args: { data: UmbMemberGroupPickerModalData }) => {
				openedWith.push(args.data);
				return {
					onSubmit: () => (submitValue ? Promise.resolve(submitValue) : Promise.reject(new Error('Cancelled'))),
				};
			},
		};
		new UmbContextProvider(
			host,
			UMB_MODAL_MANAGER_CONTEXT,
			modalManager as unknown as typeof UMB_MODAL_MANAGER_CONTEXT.TYPE,
		).hostConnected();
	});

	afterEach(() => {
		resetMockHandlers();
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbInputMemberGroupElement);
	});

	it('links to the member group workspace in a new tab when no route context is available', async () => {
		await renderWith(['group-a']);

		const [refNode] = refNodes();
		expect(refNode.getAttribute('href')).to.equal(
			UMB_EDIT_MEMBER_GROUP_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: 'group-a' }),
		);
		expect(refNode.getAttribute('target')).to.equal('_blank');
	});

	it('lets items be dragged when it can hold more than one item', async () => {
		await renderWith(['group-a', 'group-b']);

		expect(isDraggableAfterMouseDown(refNodes()[0])).to.be.true;
	});

	it('does not let items be dragged when it can hold at most one item', async () => {
		await renderWith(['group-a'], 1);

		expect(isDraggableAfterMouseDown(refNodes()[0])).to.be.false;
	});

	it('does not let items be dragged when it is readonly', async () => {
		element.readonly = true;
		await renderWith(['group-a', 'group-b']);

		expect(isDraggableAfterMouseDown(refNodes()[0])).to.be.false;
	});

	describe('replace action', () => {
		const replaceButton = () =>
			element.shadowRoot!.querySelector<HTMLElement>(
				`uui-action-bar uui-button[label="${element.localize.term('actions_replace')}"]`,
			);

		it('replaces the only item with the one picked, when a single item is allowed', async () => {
			submitValue = { selection: ['group-b'] };
			await renderWith(['group-a'], 1);
			expect(replaceButton(), 'replace button').to.exist;

			replaceButton()!.click();
			await waitUntil(() => element.selection[0] === 'group-b', 'the item was not changed');

			expect(openedWith).to.have.lengthOf(1);
			expect(element.selection).to.deep.equal(['group-b']);
		});

		it('does not offer replace when more than one item is allowed', async () => {
			await renderWith(['group-a'], 2);
			expect(replaceButton()).to.be.null;
		});
	});

	describe('pickable filters', () => {
		const memberGroup = (name: string) => ({ unique: name, name }) as UmbMemberGroupItemModel;

		it('prevents member groups rejected by the browse pickable filter from being picked', async () => {
			element.browsePickableFilter = (item) => item.name !== 'Rejected';

			const { pickableFilter } = await openPicker();

			expect(pickableFilter!(memberGroup('Accepted'))).to.be.true;
			expect(pickableFilter!(memberGroup('Rejected'))).to.be.false;
		});

		it('passes the deprecated filter to the picker', async () => {
			const filter = () => true;
			// eslint-disable-next-line @typescript-eslint/no-deprecated
			element.filter = filter;

			// eslint-disable-next-line @typescript-eslint/no-deprecated
			expect((await openPicker()).filter).to.equal(filter);
		});

		it('does not pass a filter to the picker when none is set', async () => {
			// eslint-disable-next-line @typescript-eslint/no-deprecated
			expect((await openPicker()).filter).to.be.undefined;
		});
	});
});
