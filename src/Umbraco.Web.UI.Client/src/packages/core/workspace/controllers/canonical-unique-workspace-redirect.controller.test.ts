import { UmbCanonicalUniqueWorkspaceRedirectController } from './canonical-unique-workspace-redirect.controller.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('umb-test-canonical-unique-redirect-controller-host')
class UmbTestCanonicalUniqueRedirectControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const CANONICAL_UNIQUE = '1f387624-fbe5-49e0-9192-36eef6ecc370';
const ALTERNATIVE_UNIQUE = '1f387624fbe549e0919236eef6ecc370';
const WORKSPACE_PATH = '/section/test/workspace/test-entity/edit';

describe('UmbCanonicalUniqueWorkspaceRedirectController', () => {
	let host: UmbTestCanonicalUniqueRedirectControllerHostElement;
	let workspaceContext: { modalContext?: unknown };
	let controller: UmbCanonicalUniqueWorkspaceRedirectController;
	let originalUrl: string;

	beforeEach(() => {
		originalUrl = window.location.href;
		host = new UmbTestCanonicalUniqueRedirectControllerHostElement();
		document.body.appendChild(host);
		workspaceContext = {};
		controller = new UmbCanonicalUniqueWorkspaceRedirectController(host, workspaceContext);
	});

	afterEach(() => {
		controller.destroy();
		document.body.removeChild(host);
		window.history.replaceState(null, '', originalUrl);
	});

	it('replaces the requested unique in the URL with the canonical unique', () => {
		window.history.replaceState(null, '', `${WORKSPACE_PATH}/${ALTERNATIVE_UNIQUE}/view/info?q=1#top`);

		controller.redirect(ALTERNATIVE_UNIQUE, CANONICAL_UNIQUE);

		expect(window.location.pathname).to.equal(`${WORKSPACE_PATH}/${CANONICAL_UNIQUE}/view/info`);
		expect(window.location.search).to.equal('?q=1');
		expect(window.location.hash).to.equal('#top');
	});

	it('leaves the URL unchanged when the requested unique is not a segment of it', () => {
		const path = `${WORKSPACE_PATH}/another-unique/view/info`;
		window.history.replaceState(null, '', path);

		controller.redirect(ALTERNATIVE_UNIQUE, CANONICAL_UNIQUE);

		expect(window.location.pathname).to.equal(path);
	});

	it('leaves the URL unchanged when the workspace is open in a modal', () => {
		const path = `${WORKSPACE_PATH}/${ALTERNATIVE_UNIQUE}`;
		window.history.replaceState(null, '', path);
		workspaceContext.modalContext = {};

		controller.redirect(ALTERNATIVE_UNIQUE, CANONICAL_UNIQUE);

		expect(window.location.pathname).to.equal(path);
	});
});
