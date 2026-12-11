import { expect } from '@open-wc/testing';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';
import { UMB_DEFAULT_LOCALIZATION_CULTURE, umbLocalizationManager } from '@umbraco-cms/backoffice/localization-api';
import type { UmbLocalizationSet } from '@umbraco-cms/backoffice/localization-api';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import { UmbPreviewController } from '../../../../preview/controllers/preview.controller.js';
import type { UmbPreviewControllerArgs } from '../../../../preview/controllers/preview.controller.js';
import { UmbDocumentWorkspaceContext } from './document-workspace.context.js';
import { TEST_MANIFESTS, UmbTestDocumentWorkspaceHostElement } from './document-workspace-context.test-utils.js';

const VARIANT_DOCUMENT_ID = 'variant-documents-variant-document-id';
const EN_US = UmbVariantId.Create({ culture: 'en-US', segment: null });
const DA = UmbVariantId.Create({ culture: 'da', segment: null });

const EN_US_ORIGINAL = 'This is the English variant text.';

const SAVED_MESSAGES: UmbLocalizationSet = {
	$code: UMB_DEFAULT_LOCALIZATION_CULTURE,
	$dir: 'ltr',
	speechBubbles_editContentSavedHeader: 'Document saved',
	speechBubbles_editVariantSavedText: '%0% saved',
};

describe('UmbDocumentWorkspaceContext (save and preview)', () => {
	let hostElement: UmbTestDocumentWorkspaceHostElement;
	let context: UmbDocumentWorkspaceContext;
	let previewCalls: Array<UmbPreviewControllerArgs>;
	let peekMessages: Array<string | undefined>;
	let previousFallback: ReturnType<typeof umbLocalizationManager.localizations.get>;
	const originalPreview = UmbPreviewController.prototype.preview;
	const originalPeek = UmbNotificationContext.prototype.peek;

	before(() => {
		umbExtensionsRegistry.registerMany(TEST_MANIFESTS);
	});

	after(() => {
		umbExtensionsRegistry.unregisterMany(TEST_MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		previewCalls = [];
		peekMessages = [];
		previousFallback = umbLocalizationManager.localizations.get(UMB_DEFAULT_LOCALIZATION_CULTURE);
		umbLocalizationManager.registerLocalization(SAVED_MESSAGES);
		UmbPreviewController.prototype.preview = async (args) => {
			previewCalls.push(args);
		};
		UmbNotificationContext.prototype.peek = function (color, options) {
			peekMessages.push(options?.data?.message);
			return originalPeek.call(this, color, options);
		};

		await useMockSet('documents');
		hostElement = new UmbTestDocumentWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentWorkspaceContext(hostElement);
		await context.load(VARIANT_DOCUMENT_ID);
		context.splitView.setActiveVariant(0, 'en-US', null);
	});

	afterEach(() => {
		UmbPreviewController.prototype.preview = originalPreview;
		UmbNotificationContext.prototype.peek = originalPeek;
		if (previousFallback) {
			umbLocalizationManager.localizations.set(UMB_DEFAULT_LOCALIZATION_CULTURE, previousFallback);
		} else {
			umbLocalizationManager.localizations.delete(UMB_DEFAULT_LOCALIZATION_CULTURE);
		}
		document.body.innerHTML = '';
	});

	async function loadFromServer() {
		const freshContext = new UmbDocumentWorkspaceContext(hostElement);
		await freshContext.load(VARIANT_DOCUMENT_ID);
		return freshContext;
	}

	it('saves every changed variant, not only the active one', async () => {
		await context.setPropertyValue('variantText', 'Redigeret dansk', DA);
		await context.setPropertyValue('variantText', 'Edited English', EN_US);

		await context.saveAndPreview();

		expect(context.getChangedVariants(), 'no variant is left dirty').to.have.lengthOf(0);
		const persisted = await loadFromServer();
		expect(persisted.getPropertyValue('variantText', EN_US), 'en-US saved on server').to.equal('Edited English');
		expect(persisted.getPropertyValue('variantText', DA), 'da saved on server').to.equal('Redigeret dansk');
	});

	it('saves a changed variant that is not the active one', async () => {
		await context.setPropertyValue('variantText', 'Redigeret dansk', DA);

		await context.saveAndPreview();

		const persisted = await loadFromServer();
		expect(persisted.getPropertyValue('variantText', DA), 'da saved on server').to.equal('Redigeret dansk');
		expect(persisted.getPropertyValue('variantText', EN_US), 'en-US unchanged').to.equal(EN_US_ORIGINAL);
	});

	it('previews the active variant', async () => {
		await context.setPropertyValue('variantText', 'Redigeret dansk', DA);

		await context.saveAndPreview();

		expect(previewCalls).to.have.lengthOf(1);
		expect(previewCalls[0].culture).to.equal('en-US');
	});

	it('names the saved languages in the notification', async () => {
		await context.setPropertyValue('variantText', 'Redigeret dansk', DA);
		await context.setPropertyValue('variantText', 'Edited English', EN_US);

		await context.saveAndPreview();

		expect(peekMessages).to.have.lengthOf(1);
		expect(peekMessages[0]).to.equal('English and Danish saved');
	});
});
