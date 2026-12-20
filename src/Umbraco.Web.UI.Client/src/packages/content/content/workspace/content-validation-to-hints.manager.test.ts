import { expect, aTimeout } from '@open-wc/testing';
import { UmbContentValidationToHintsManager } from './content-validation-to-hints.manager.js';
import type {
	UmbContentTypeStructureManager,
	UmbPropertyTypeContainerMergedModel,
	UmbPropertyTypeModel,
} from '@umbraco-cms/backoffice/content-type';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbHintController, type UmbVariantHint } from '@umbraco-cms/backoffice/hint';
import { UmbArrayState } from '@umbraco-cms/backoffice/observable-api';
import { UmbDataPathPropertyValueQuery, UmbValidationController } from '@umbraco-cms/backoffice/validation';

@customElement('umb-test-content-validation-to-hints-host')
export class UmbTestContentValidationToHintsHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const PREFIX = 'Umb.WorkspaceView.Document.Edit';
const valuePath = (alias: string) =>
	`$.values[${UmbDataPathPropertyValueQuery({ alias, culture: null, segment: null })}].value`;

const seoGroup: UmbPropertyTypeContainerMergedModel = {
	key: 'seo-group',
	ids: ['seo-group-id'],
	parentIds: new Set(['seo-tab-id']),
	path: ['tab/seo', 'group/meta'],
	name: 'Meta',
	type: 'Group',
	sortOrder: 0,
};

const property = (alias: string, containerId: string | null) =>
	({ alias, container: containerId ? { id: containerId } : null }) as UmbPropertyTypeModel;

describe('UmbContentValidationToHintsManager', () => {
	let host: UmbTestContentValidationToHintsHostElement;
	let validation: UmbValidationController;
	let hints: UmbHintController<UmbVariantHint>;

	beforeEach(() => {
		host = new UmbTestContentValidationToHintsHostElement();
		validation = new UmbValidationController(host);
		hints = new UmbHintController<UmbVariantHint>(host);
		const properties = [
			property('metaTitle', 'seo-group-id'),
			property('rootTitle', null),
			// Its group is not in the merged containers, as after structure.removeContainer(..., { preventRemovingProperties: true }).
			property('hiddenTitle', 'removed-group-id'),
		];
		const structure = {
			contentTypeMergedContainers: new UmbArrayState([seoGroup], (x) => x.key).asObservable(),
			getPropertyStructureByAlias: async (alias: string) => properties.find((x) => x.alias === alias),
		} as unknown as UmbContentTypeStructureManager;
		new UmbContentValidationToHintsManager(host, structure, validation, hints);
	});

	afterEach(() => {
		host.destroy();
	});

	it('adds the hint to the tab and group of the property', async () => {
		validation.messages.addMessage('server', valuePath('metaTitle'), 'error', 'msg-1');
		await aTimeout(0);

		const all = hints.getAll();
		expect(all).to.have.length(1);
		expect(all[0].unique).to.equal('msg-1');
		expect(all[0].path).to.deep.equal([PREFIX, 'tab/seo', 'group/meta']);
	});

	it('adds the hint to the workspace view for a property without a container', async () => {
		validation.messages.addMessage('server', valuePath('rootTitle'), 'error', 'msg-1');
		await aTimeout(0);

		const all = hints.getAll();
		expect(all).to.have.length(1);
		expect(all[0].path).to.deep.equal([PREFIX]);
	});

	it('adds the hint to the workspace view when the container of the property is not in the structure', async () => {
		validation.messages.addMessage('server', valuePath('hiddenTitle'), 'error', 'msg-1');
		await aTimeout(0);

		const all = hints.getAll();
		expect(all).to.have.length(1);
		expect(all[0].path).to.deep.equal([PREFIX]);
	});

	it('removes the hint when the validation message is removed', async () => {
		validation.messages.addMessage('server', valuePath('metaTitle'), 'error', 'msg-1');
		await aTimeout(0);

		validation.messages.removeMessageByKey('msg-1');

		expect(hints.getAll()).to.be.empty;
	});
});
