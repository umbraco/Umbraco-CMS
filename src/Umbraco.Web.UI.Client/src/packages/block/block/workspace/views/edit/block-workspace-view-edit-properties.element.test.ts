import { UMB_BLOCK_WORKSPACE_CONTEXT } from '../../block-workspace.context-token.js';
import type { UmbBlockWorkspaceViewEditPropertyElement } from './block-workspace-view-edit-property.element.js';
import { UmbBlockWorkspaceViewEditPropertiesElement } from './block-workspace-view-edit-properties.element.js';
import { expect } from 'vitest';
import { fixture, html } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbPropertyTypeModel } from '@umbraco-cms/backoffice/content-type';
import { UmbArrayState, UmbBasicState } from '@umbraco-cms/backoffice/observable-api';
import { UmbVariantPropertyGuardManager } from '@umbraco-cms/backoffice/property';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';

class UmbBlockElementManagerStub {
	readonly #rootProperties = new UmbArrayState<UmbPropertyTypeModel>([], (x) => x.unique);
	public readonly propertyViewGuard: UmbVariantPropertyGuardManager;
	public readonly propertyWriteGuard = { isPermittedForVariantAndProperty: () => undefined };
	public readonly structure = {
		rootPropertyStructures: () => this.#rootProperties.asObservable(),
		contentTypeDataTypeDetailOf: () => undefined,
	};

	constructor(host: UmbControllerHost) {
		this.propertyViewGuard = new UmbVariantPropertyGuardManager(host);
		this.propertyViewGuard.fallbackToPermitted();
	}

	setRootProperties(properties: Array<UmbPropertyTypeModel>) {
		this.#rootProperties.setValue(properties);
	}
}

class UmbBlockWorkspaceContextStub extends UmbContextBase {
	public readonly IS_BLOCK_WORKSPACE_CONTEXT = true;
	readonly #variantId = new UmbBasicState<UmbVariantId | undefined>(UmbVariantId.CreateInvariant());
	readonly variantId = this.#variantId.asObservable();
	public readonly content: UmbBlockElementManagerStub;

	constructor(host: UmbControllerHost) {
		super(host, UMB_BLOCK_WORKSPACE_CONTEXT.toString());
		this.content = new UmbBlockElementManagerStub(this);
	}

	getEntityType() {
		return 'block';
	}

	setVariantId(variantId: UmbVariantId) {
		this.#variantId.setValue(variantId);
	}
}

@customElement('umb-test-block-workspace-view-edit-properties-host')
class UmbTestBlockWorkspaceViewEditPropertiesHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	workspaceContext = new UmbBlockWorkspaceContextStub(this);
}

const createProperty = (unique: string, sortOrder: number): UmbPropertyTypeModel =>
	({
		unique,
		alias: unique,
		name: unique,
		sortOrder,
		container: null,
		dataType: { unique: '' },
		variesByCulture: false,
		variesBySegment: false,
	}) as unknown as UmbPropertyTypeModel;

describe('UmbBlockWorkspaceViewEditPropertiesElement', () => {
	let host: UmbTestBlockWorkspaceViewEditPropertiesHostElement;
	let element: UmbBlockWorkspaceViewEditPropertiesElement;

	const ownProperty = createProperty('own-property', 0);
	const compositionProperty = createProperty('composition-property', 1);

	const renderedUniques = async () => {
		await element.updateComplete;
		return Array.from(
			element.shadowRoot!.querySelectorAll<UmbBlockWorkspaceViewEditPropertyElement>(
				'umb-block-workspace-view-edit-property',
			),
		).map((x) => x.property?.unique);
	};

	beforeEach(async () => {
		host = await fixture(
			html`<umb-test-block-workspace-view-edit-properties-host></umb-test-block-workspace-view-edit-properties-host>`,
		);
		element = await fixture(
			html`<umb-block-workspace-view-edit-properties
				.managerName=${'content'}></umb-block-workspace-view-edit-properties>`,
			{ parentNode: host },
		);
		element.containerId = null;
	});

	it('is defined with its own instance', () => {
		expect(element).to.be.instanceOf(UmbBlockWorkspaceViewEditPropertiesElement);
	});

	it('passes the a11y audit', async () => {
		await expect(element).to.be.accessible();
	});

	it('hides a denied property after the property structure has emitted more than once', async () => {
		const content = host.workspaceContext.content;
		content.setRootProperties([ownProperty]);
		content.setRootProperties([ownProperty, compositionProperty]);
		expect(await renderedUniques()).to.deep.equal([ownProperty.unique, compositionProperty.unique]);

		content.propertyViewGuard.addRule({
			unique: 'deny',
			permitted: false,
			propertyType: { unique: ownProperty.unique },
		});

		expect(await renderedUniques()).to.deep.equal([compositionProperty.unique]);
	});

	it('hides a denied property after the variant has changed', async () => {
		const content = host.workspaceContext.content;
		content.setRootProperties([ownProperty]);
		host.workspaceContext.setVariantId(UmbVariantId.Create({ culture: 'en-US', segment: null }));
		expect(await renderedUniques()).to.deep.equal([ownProperty.unique]);

		content.propertyViewGuard.addRule({
			unique: 'deny',
			permitted: false,
			propertyType: { unique: ownProperty.unique },
		});

		expect(await renderedUniques()).to.deep.equal([]);
	});

	it('shows a property again once its deny rule is removed', async () => {
		const content = host.workspaceContext.content;
		content.setRootProperties([ownProperty]);
		content.propertyViewGuard.addRule({
			unique: 'deny',
			permitted: false,
			propertyType: { unique: ownProperty.unique },
		});
		expect(await renderedUniques()).to.deep.equal([]);

		content.propertyViewGuard.removeRule('deny');

		expect(await renderedUniques()).to.deep.equal([ownProperty.unique]);
	});
});
