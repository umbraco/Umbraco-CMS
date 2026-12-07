import { useMockHandlers, resetMockHandlers } from '../../../../../mocks/index.js';
import { UmbMemberSearchServerDataSource } from './member-search.server.data-source.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbApiError } from '@umbraco-cms/backoffice/resources';
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

const { http, HttpResponse } = window.MockServiceWorker;

@customElement('test-member-search-data-source-host')
class UmbTestMemberSearchDataSourceHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const member = (id: string, memberTypeId: string) => ({
	id,
	email: `${id}@example.test`,
	username: id,
	kind: 'Default',
	memberType: { id: memberTypeId, icon: `icon-${memberTypeId}` },
	variants: [{ name: `Member ${id}`, culture: null }],
	values: [],
	flags: [],
	isApproved: true,
	isLockedOut: false,
	isTwoFactorEnabled: false,
	failedPasswordAttempts: 0,
	groups: [],
});

const memberType = (unique: string) => ({ unique, entityType: 'member-type' as const });

describe('UmbMemberSearchServerDataSource', () => {
	let host: UmbTestMemberSearchDataSourceHostElement;
	let dataSource: UmbMemberSearchServerDataSource;
	let requests: Array<URL>;

	beforeEach(() => {
		host = new UmbTestMemberSearchDataSourceHostElement();
		document.body.appendChild(host);
		dataSource = new UmbMemberSearchServerDataSource(host);
		requests = [];
		useMockHandlers(
			http.get(umbracoPath('/filter/member'), ({ request }) => {
				requests.push(new URL(request.url));
				return HttpResponse.json({ items: [member('a', 'type-1'), member('b', 'type-2')], total: 2 });
			}),
		);
	});

	afterEach(() => {
		resetMockHandlers();
		document.body.removeChild(host);
	});

	it('searches the member collection with the query', async () => {
		const { data } = await dataSource.search({ query: 'Matrix' });

		expect(requests.length).to.equal(1);
		expect(requests[0].searchParams.get('filter')).to.equal('Matrix');
		expect(data?.items.map((item) => item.unique)).to.deep.equal(['a', 'b']);
	});

	it('maps each member with its member type icon', async () => {
		const { data } = await dataSource.search({ query: 'Matrix' });

		const item = data?.items[0];
		expect(item?.name).to.equal('Member a');
		expect(item?.memberType.icon).to.equal('icon-type-1');
		expect(item?.href).to.equal('section/member-management/workspace/member/edit/a');
	});

	it('narrows the request to the allowed member type when there is exactly one', async () => {
		await dataSource.search({ query: 'Matrix', allowedContentTypes: [memberType('type-1')] });

		expect(requests[0].searchParams.get('memberTypeId')).to.equal('type-1');
	});

	it('returns the whole page when there are several allowed member types, as the request cannot narrow to them', async () => {
		const { data } = await dataSource.search({
			query: 'Matrix',
			allowedContentTypes: [memberType('type-1'), memberType('type-3')],
		});

		expect(requests[0].searchParams.has('memberTypeId')).to.be.false;
		expect(data?.items.map((item) => item.unique)).to.deep.equal(['a', 'b']);
	});

	it('returns a page without members of the allowed member types as it is, so later pages stay reachable', async () => {
		resetMockHandlers();
		useMockHandlers(
			http.get(umbracoPath('/filter/member'), () =>
				HttpResponse.json({ items: [member('a', 'type-2'), member('b', 'type-2')], total: 50 }),
			),
		);

		const { data } = await dataSource.search({
			query: 'Matrix',
			allowedContentTypes: [memberType('type-1'), memberType('type-3')],
			paging: { skip: 0, take: 2 },
		});

		expect(data?.items.map((item) => item.unique)).to.deep.equal(['a', 'b']);
		expect(data?.total).to.equal(50);
	});

	it('returns the error when the user may not list members', async () => {
		resetMockHandlers();
		useMockHandlers(
			http.get(umbracoPath('/filter/member'), () =>
				// Shaped like the problem details the backoffice's API interceptor turns every error response into.
				HttpResponse.json({ status: 403, title: 'Forbidden', type: 'Error' }, { status: 403 }),
			),
		);

		const { data, error } = await dataSource.search({ query: 'Matrix' });

		expect(data).to.be.undefined;
		expect(UmbApiError.isUmbApiError(error) && error.status === 403).to.be.true;
	});
});
