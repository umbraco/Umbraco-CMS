import { UmbDocumentBlueprintWorkspaceContext } from './document-blueprint-workspace.context.js';
import { UMB_DOCUMENT_BLUEPRINT_ROOT_ENTITY_TYPE } from '../entity.js';
import { UmbDocumentBlueprintDetailStore } from '../repository/detail/document-blueprint-detail.store.js';
import { manifests as documentBlueprintDetailRepositoryManifests } from '../repository/detail/manifests.js';
import {
	TEST_MANIFESTS,
	UmbTestDocumentWorkspaceHostElement,
} from '../../documents/workspace/context/document-workspace-context.test-utils.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { useMockSet } from '@umbraco-cms/internal/mock-manager';
import {
	UMB_VALIDATION_CONTEXT,
	UmbDataPathVariantQuery,
	type UmbValidationController,
} from '@umbraco-cms/backoffice/validation';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';

const INVARIANT_DOCUMENT_TYPE_ID = 'the-simplest-document-type-id';
const VARIANT_DOCUMENT_TYPE_ID = 'all-property-editors-document-type-id';
const INVARIANT = UmbVariantId.CreateInvariant();
const EN_US = new UmbVariantId('en-US');
const DA = new UmbVariantId('da');
const MANIFESTS = [...TEST_MANIFESTS, ...documentBlueprintDetailRepositoryManifests];

@customElement('umb-test-document-blueprint-workspace-host')
class UmbTestDocumentBlueprintWorkspaceHostElement extends UmbTestDocumentWorkspaceHostElement {
	constructor() {
		super();
		new UmbDocumentBlueprintDetailStore(this);
	}
}

class UmbTestValidationContextConsumerController extends UmbControllerBase {}

describe('UmbDocumentBlueprintWorkspaceContext (missing name)', () => {
	let hostElement: UmbTestDocumentBlueprintWorkspaceHostElement;
	let context: UmbDocumentBlueprintWorkspaceContext;
	let validation: UmbValidationController;

	before(() => {
		umbExtensionsRegistry.registerMany(MANIFESTS);
	});

	after(() => {
		umbExtensionsRegistry.unregisterMany(MANIFESTS.map((m) => m.alias));
	});

	beforeEach(async () => {
		await useMockSet('default');
		hostElement = new UmbTestDocumentBlueprintWorkspaceHostElement();
		document.body.appendChild(hostElement);
		await hostElement.init();
		context = new UmbDocumentBlueprintWorkspaceContext(hostElement);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	async function createBlueprint(documentTypeId: string) {
		await context.create({ entityType: UMB_DOCUMENT_BLUEPRINT_ROOT_ENTITY_TYPE, unique: null }, documentTypeId);

		const consumedValidation = await new UmbTestValidationContextConsumerController(hostElement)
			.consumeContext(UMB_VALIDATION_CONTEXT, () => {})
			.asPromise();
		if (!consumedValidation) throw new Error('Could not resolve the Validation Context of the workspace.');
		validation = consumedValidation;
	}

	async function runMandatoryValidation(variantIds: Array<UmbVariantId>): Promise<boolean> {
		const saveData = await context.constructSaveData(variantIds);
		return context.runMandatoryValidationForSaveData(saveData, variantIds).then(
			() => true,
			() => false,
		);
	}

	function nameMessages(variantId: UmbVariantId) {
		const path = `$.variants[${UmbDataPathVariantQuery(variantId)}].name`;
		return validation.messages.getMessages().filter((x) => x.path === path);
	}

	describe('invariant Document Type', () => {
		beforeEach(async () => {
			await createBlueprint(INVARIANT_DOCUMENT_TYPE_ID);
		});

		it('marks the name as required when the new blueprint has no name', async () => {
			context.setName('', INVARIANT);

			expect(await runMandatoryValidation([INVARIANT])).to.be.false;
			expect(nameMessages(INVARIANT).length).to.equal(1);
		});

		it('passes when the variant has a name', async () => {
			context.setName('Named', INVARIANT);

			expect(await runMandatoryValidation([INVARIANT])).to.be.true;
			expect(nameMessages(INVARIANT).length).to.equal(0);
		});
	});

	describe('culture-variant Document Type', () => {
		beforeEach(async () => {
			await createBlueprint(VARIANT_DOCUMENT_TYPE_ID);
		});

		it('passes when only the saved culture has a name', async () => {
			context.setName('Named', EN_US);

			expect(await runMandatoryValidation([EN_US])).to.be.true;
			expect(nameMessages(EN_US).length).to.equal(0);
		});

		it('marks the name as required for a saved culture without a name, even when another culture has one', async () => {
			context.setName('Named', EN_US);
			context.setName('', DA);

			expect(await runMandatoryValidation([EN_US, DA])).to.be.false;
			expect(nameMessages(DA).length).to.equal(1);
			expect(nameMessages(EN_US).length).to.equal(0);
		});
	});
});
