import { UmbDocumentTypeWorkspaceViewSettingsElement } from './document-type-workspace-view-settings.element.js';
import type { UmbDocumentTypeHistoryCleanupElement } from './document-type-history-cleanup.element.js';
import { UmbDocumentTypeConfigurationRepository } from '../../../../configuration/configuration.repository.js';
import type { UmbDocumentTypeCleanupConfigurationModel } from '../../../../configuration/types.js';
import { UMB_DOCUMENT_TYPE_WORKSPACE_CONTEXT } from '../../document-type-workspace.context-token.js';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { fixture, html, waitUntil } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbContextProviderController } from '@umbraco-cms/backoffice/context-api';
import { UmbBooleanState, UmbObjectState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';

const alias = new UmbStringState<string | undefined>(undefined);
const flag = new UmbBooleanState(false).asObservable();

const workspaceContext = {
	IS_CONTENT_TYPE_WORKSPACE_CONTEXT: true,
	getEntityType: () => 'document-type',
	getHostElement: () => undefined,
	alias: alias.asObservable(),
	cleanup: new UmbObjectState({ preventCleanup: false }).asObservable(),
	variesByCulture: flag,
	variesBySegment: flag,
	isElement: flag,
	allowedInLibrary: flag,
	readOnlyGuard: { permitted: flag },
};

@customElement('umb-test-document-type-settings-host')
class UmbTestDocumentTypeSettingsHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	constructor() {
		super();
		new UmbContextProviderController(this, UMB_DOCUMENT_TYPE_WORKSPACE_CONTEXT, workspaceContext as never);
	}
}

const configuration: UmbDocumentTypeCleanupConfigurationModel = {
	enableCleanup: true,
	inherited: { keepLast: 4 },
	configured: {},
};

describe('UmbDocumentTypeWorkspaceViewSettingsElement', () => {
	let element: UmbDocumentTypeWorkspaceViewSettingsElement;
	const requests: Array<{ alias: string; respond: (data?: UmbDocumentTypeCleanupConfigurationModel) => void }> = [];

	beforeEach(async () => {
		requests.length = 0;
		vi.spyOn(UmbDocumentTypeConfigurationRepository.prototype, 'requestConfiguration').mockResolvedValue({});
		vi.spyOn(UmbDocumentTypeConfigurationRepository.prototype, 'requestCleanupConfiguration').mockImplementation(
			(alias) => new Promise((resolve) => requests.push({ alias, respond: (data) => resolve({ data }) })),
		);
		alias.setValue('article');
		const host = await fixture<UmbTestDocumentTypeSettingsHostElement>(
			html`<umb-test-document-type-settings-host>
				<umb-document-type-workspace-view-settings></umb-document-type-workspace-view-settings>
			</umb-test-document-type-settings-host>`,
		);
		element = host.querySelector('umb-document-type-workspace-view-settings')!;
		await waitUntil(() => requests.length === 1);
	});

	afterEach(() => {
		vi.restoreAllMocks();
	});

	function cleanup() {
		return element.shadowRoot!.querySelector<UmbDocumentTypeHistoryCleanupElement>(
			'umb-document-type-history-cleanup',
		)!;
	}

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbDocumentTypeWorkspaceViewSettingsElement);
	});

	it('keeps the history cleanup settings read-only until their configuration has loaded', async () => {
		expect(cleanup().readonly).to.be.true;

		requests[0].respond(configuration);
		await waitUntil(() => cleanup().configuration !== undefined);

		expect(cleanup().readonly).to.be.false;
	});

	it('keeps the history cleanup settings read-only when their configuration fails to load', async () => {
		requests[0].respond(undefined);
		await new Promise((resolve) => setTimeout(resolve));
		await element.updateComplete;

		expect(cleanup().readonly).to.be.true;
	});

	it('is read-only again until the configuration for a changed alias has loaded', async () => {
		requests[0].respond(configuration);
		await waitUntil(() => cleanup().readonly === false);

		alias.setValue('news');
		await element.updateComplete;
		expect(cleanup().readonly).to.be.true;

		await waitUntil(() => requests.length === 2);
		requests[1].respond(configuration);
		await waitUntil(() => cleanup().readonly === false);
		expect(requests[1].alias).to.equal('news');
	});

	it('loads the configuration for a document type without an alias', async () => {
		alias.setValue('');
		await waitUntil(() => requests.length === 2);
		requests[1].respond(configuration);

		await waitUntil(() => cleanup().readonly === false);
		expect(requests[1].alias).to.equal('');
	});
});
