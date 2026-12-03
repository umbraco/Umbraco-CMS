import type { ManifestPropertyValueDiff, UmbPropertyValueDiffApi, UmbPropertyValueDiffModel } from './types.js';
import { UmbPropertyValueDiffController } from './property-value-diff.controller.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';

@customElement('umb-test-property-value-diff-host')
class UmbTestPropertyValueDiffHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const ENTRIES: UmbPropertyValueDiffModel = { type: 'entries', changed: true, entries: [] };

class UmbTestPropertyValueDiffApi implements UmbPropertyValueDiffApi {
	static instances = 0;
	static destroyed = 0;
	constructor() {
		UmbTestPropertyValueDiffApi.instances++;
	}
	async diff(): Promise<UmbPropertyValueDiffModel> {
		return ENTRIES;
	}
	async toText(value: unknown): Promise<string> {
		return `text of ${value}`;
	}
	destroy(): void {
		UmbTestPropertyValueDiffApi.destroyed++;
	}
}

class UmbTestFailingPropertyValueDiffApi implements UmbPropertyValueDiffApi {
	async diff(): Promise<UmbPropertyValueDiffModel> {
		throw new Error('Unreadable value');
	}
	destroy(): void {}
}

const manifest = (
	alias: string,
	editorAlias: string,
	api: ManifestPropertyValueDiff['api'],
): ManifestPropertyValueDiff => ({
	type: 'propertyValueDiff',
	name: alias,
	alias,
	api,
	forEditorAlias: editorAlias,
});

describe('UmbPropertyValueDiffController', () => {
	let host: UmbTestPropertyValueDiffHostElement;
	let controller: UmbPropertyValueDiffController;

	beforeEach(() => {
		UmbTestPropertyValueDiffApi.instances = 0;
		UmbTestPropertyValueDiffApi.destroyed = 0;
		host = new UmbTestPropertyValueDiffHostElement();
		controller = new UmbPropertyValueDiffController(host);
	});

	afterEach(() => {
		controller.destroy();
		umbExtensionsRegistry.unregister('Umb.Test.Diff');
		umbExtensionsRegistry.unregister('Umb.Test.Diff.Failing');
	});

	it('compares as text when the editor has no comparison', async () => {
		const result = await controller.diff({ before: 'one', after: 'two', editorAlias: 'Umb.Test.None' });
		expect(result.type).to.equal('text');
		expect(result.changed).to.be.true;
	});

	it('uses the comparison registered for the editor, and creates it once', async () => {
		umbExtensionsRegistry.register(manifest('Umb.Test.Diff', 'Umb.Test.Editor', UmbTestPropertyValueDiffApi));
		expect(await controller.diff({ before: 1, after: 2, editorAlias: 'Umb.Test.Editor' })).to.equal(ENTRIES);
		expect(await controller.toText(1, { editorAlias: 'Umb.Test.Editor' })).to.equal('text of 1');
		expect(UmbTestPropertyValueDiffApi.instances).to.equal(1);
	});

	it('finds a comparison registered after a first miss', async () => {
		await controller.diff({ before: 1, after: 2, editorAlias: 'Umb.Test.Editor' });
		umbExtensionsRegistry.register(manifest('Umb.Test.Diff', 'Umb.Test.Editor', UmbTestPropertyValueDiffApi));
		expect(await controller.diff({ before: 1, after: 2, editorAlias: 'Umb.Test.Editor' })).to.equal(ENTRIES);
	});

	it('compares as text when the comparison fails', async () => {
		umbExtensionsRegistry.register(
			manifest('Umb.Test.Diff.Failing', 'Umb.Test.Failing', UmbTestFailingPropertyValueDiffApi),
		);
		const result = await controller.diff({ before: 'one', after: 'two', editorAlias: 'Umb.Test.Failing' });
		expect(result.type).to.equal('text');
	});

	it('destroys the comparisons it created', async () => {
		umbExtensionsRegistry.register(manifest('Umb.Test.Diff', 'Umb.Test.Editor', UmbTestPropertyValueDiffApi));
		await controller.diff({ before: 1, after: 2, editorAlias: 'Umb.Test.Editor' });
		controller.destroy();
		await Promise.resolve();
		expect(UmbTestPropertyValueDiffApi.destroyed).to.equal(1);
	});
});
