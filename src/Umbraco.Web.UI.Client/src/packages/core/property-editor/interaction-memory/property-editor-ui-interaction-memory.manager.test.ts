import { UmbPropertyEditorUiInteractionMemoryManager } from './property-editor-ui-interaction-memory.manager.js';
import { UmbPropertyEditorConfigCollection } from '../config/index.js';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { expect } from '@open-wc/testing';
import { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { UmbInteractionMemoryContext } from '@umbraco-cms/backoffice/interaction-memory';
import type { UmbInteractionMemoryModel } from '@umbraco-cms/backoffice/interaction-memory';

@customElement('test-my-controller-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	public interactionMemoryContext: UmbInteractionMemoryContext;
	constructor() {
		super();
		this.interactionMemoryContext = new UmbInteractionMemoryContext(this);
	}
}

describe('UmbPropertyEditorUiInteractionMemoryManager', () => {
	let manager: UmbPropertyEditorUiInteractionMemoryManager;
	let hostElement: UmbTestControllerHostElement;
	let interactionMemoryContext: UmbInteractionMemoryContext;
	let childMemories = [
		{ unique: '1', value: 'Value 1' },
		{ unique: '2', value: 'Value 2' },
	];

	beforeEach(() => {
		hostElement = new UmbTestControllerHostElement();
		document.body.appendChild(hostElement);
		interactionMemoryContext = hostElement.interactionMemoryContext;

		manager = new UmbPropertyEditorUiInteractionMemoryManager(hostElement, {
			memoryUniquePrefix: 'TestPrefix',
		});

		// A random config to generate a hash code from
		const config = new UmbPropertyEditorConfigCollection([
			{
				alias: 'someAlias',
				value: 'someValue',
			},
		]);

		manager.setPropertyEditorConfig(config);
	});

	describe('Public API', () => {
		describe('properties', () => {
			it('has a memoriesForPropertyEditor property', () => {
				expect(manager).to.have.property('memoriesForPropertyEditor').to.be.an.instanceOf(Observable);
			});
		});

		describe('methods', () => {
			it('has a setPropertyEditorConfig method', () => {
				expect(manager).to.have.property('setPropertyEditorConfig').that.is.a('function');
			});

			it('has a saveMemoriesForPropertyEditor method', () => {
				expect(manager).to.have.property('saveMemoriesForPropertyEditor').that.is.a('function');
			});

			it('has a deleteMemoriesForPropertyEditor method', () => {
				expect(manager).to.have.property('deleteMemoriesForPropertyEditor').that.is.a('function');
			});
		});

		describe('saveMemoriesForPropertyEditor', () => {
			it('creates a property editor memory based on the provided data', (done) => {
				manager.memoriesForPropertyEditor.subscribe((memories) => {
					if (memories.length > 0) {
						expect(memories).to.have.lengthOf(2);
						expect(memories).to.deep.equal(childMemories);
						done();
					}
				});

				manager.saveMemoriesForPropertyEditor(childMemories);
			});

			it('updates the property editor memory based on the provided data', (done) => {
				const updatedChildMemories = [
					{ unique: '1', value: 'Updated Value 1' },
					{ unique: '2', value: 'Updated Value 2' },
					{ unique: '3', value: 'New Value 3' },
				];

				// We start at -1 because the first call is the initial empty array
				let callCount = -1;
				manager.memoriesForPropertyEditor.subscribe((memories) => {
					callCount++;
					if (callCount === 1) {
						// First call, after initial save
						expect(memories).to.have.lengthOf(2);
						expect(memories).to.deep.equal(childMemories);
					} else if (callCount === 2) {
						// Second call, after update
						expect(memories).to.have.lengthOf(3);
						expect(memories).to.deep.equal(updatedChildMemories);
						done();
					}
				});

				manager.saveMemoriesForPropertyEditor(childMemories);
				manager.saveMemoriesForPropertyEditor(updatedChildMemories);
			});
		});

		describe('observes the interactionMemoryContext', () => {
			it('reflects memory updates made directly on the context', async () => {
				// Seed via the manager so the context owns an entry whose unique we can discover.
				await manager.saveMemoriesForPropertyEditor(childMemories);

				const storedMemories = interactionMemoryContext.memory.getAllMemories();
				expect(storedMemories).to.have.lengthOf(1);
				const memoryUnique = storedMemories[0].unique;

				const externalMemories = [
					{ unique: 'external-1', value: 'External Value 1' },
					{ unique: 'external-2', value: 'External Value 2' },
					{ unique: 'external-3', value: 'External Value 3' },
				];

				const updatePropagated = new Promise<void>((resolve) => {
					manager.memoriesForPropertyEditor.subscribe((memories) => {
						if (memories.length === externalMemories.length) {
							expect(memories).to.deep.equal(externalMemories);
							resolve();
						}
					});
				});

				interactionMemoryContext.memory.setMemory({
					unique: memoryUnique,
					memories: externalMemories,
				});

				await updatePropagated;
			});

			it('shares memories between differently configured property editors with the same explicit memory key', async () => {
				const secondManager = new UmbPropertyEditorUiInteractionMemoryManager(hostElement, {
					memoryUniquePrefix: 'TestPrefix',
				});
				const firstConfig = new UmbPropertyEditorConfigCollection([
					{
						alias: 'firstAlias',
						value: 'firstValue',
					},
				]);
				const secondConfig = new UmbPropertyEditorConfigCollection([
					{
						alias: 'differentAlias',
						value: 'differentValue',
					},
				]);
				manager.setPropertyEditorConfig(firstConfig);
				manager.setMemoryKey('shared');
				secondManager.setPropertyEditorConfig(secondConfig);
				secondManager.setMemoryKey('shared');

				const receivedMemories = new Promise((resolve) => {
					secondManager.memoriesForPropertyEditor.subscribe((memories) => {
						if (memories.length > 0) resolve(memories);
					});
				});

				await manager.saveMemoriesForPropertyEditor(childMemories);

				expect(await receivedMemories).to.deep.equal(childMemories);
			});

			it('keeps memories isolated when property editors have different explicit memory keys', async () => {
				const secondManager = new UmbPropertyEditorUiInteractionMemoryManager(hostElement, {
					memoryUniquePrefix: 'TestPrefix',
				});
				const config = new UmbPropertyEditorConfigCollection([
					{
						alias: 'differentAlias',
						value: 'differentValue',
					},
				]);
				manager.setPropertyEditorConfig(config);
				manager.setMemoryKey('start-node-a');
				secondManager.setPropertyEditorConfig(config);
				secondManager.setMemoryKey('start-node-b');
				const observedMemories: Array<Array<UmbInteractionMemoryModel>> = [];
				secondManager.memoriesForPropertyEditor.subscribe((memories) => observedMemories.push(memories));

				await manager.saveMemoriesForPropertyEditor(childMemories);

				expect(observedMemories.some((memories) => memories.length > 0)).to.be.false;
				expect(interactionMemoryContext.memory.getAllMemories().map((memory) => memory.unique)).to.eql([
					'TestPrefixPropertyEditorUi-start-node-a',
				]);
			});

			it('keeps an explicit memory key when the config is set afterwards', async () => {
				const updatedConfig = new UmbPropertyEditorConfigCollection([
					{
						alias: 'updatedAlias',
						value: 'updatedValue',
					},
				]);
				manager.setMemoryKey('shared');
				manager.setPropertyEditorConfig(updatedConfig);

				await manager.saveMemoriesForPropertyEditor(childMemories);

				expect(interactionMemoryContext.memory.getAllMemories().map((memory) => memory.unique)).to.eql([
					'TestPrefixPropertyEditorUi-shared',
				]);
			});

			it('falls back to the config when the explicit memory key is cleared', async () => {
				manager.setMemoryKey('shared');
				manager.setMemoryKey(undefined);

				await manager.saveMemoriesForPropertyEditor(childMemories);

				expect(interactionMemoryContext.memory.getAllMemories().map((memory) => memory.unique)).to.not.eql([
					'TestPrefixPropertyEditorUi-shared',
				]);
			});

			it('clears its memories when the context deletes the entry', async () => {
				await manager.saveMemoriesForPropertyEditor(childMemories);

				const storedMemories = interactionMemoryContext.memory.getAllMemories();
				expect(storedMemories).to.have.lengthOf(1);
				const memoryUnique = storedMemories[0].unique;

				const deletionPropagated = new Promise<void>((resolve) => {
					let sawSeededValue = false;
					manager.memoriesForPropertyEditor.subscribe((memories) => {
						if (!sawSeededValue && memories.length === childMemories.length) {
							sawSeededValue = true;
							return;
						}
						if (sawSeededValue && memories.length === 0) {
							resolve();
						}
					});
				});

				interactionMemoryContext.memory.deleteMemory(memoryUnique);

				await deletionPropagated;
			});
		});

		describe('deleteMemoriesForPropertyEditor', () => {
			it('deletes all memories for this property editor', (done) => {
				// We start at -1 because the first call is the initial empty array
				let callCount = -1;
				manager.memoriesForPropertyEditor.subscribe((memories) => {
					callCount++;
					if (callCount === 1) {
						// First call, after initial save
						expect(memories).to.have.lengthOf(2);
						expect(memories).to.deep.equal(childMemories);
					} else if (callCount === 2) {
						// Second call, after delete
						expect(memories).to.have.lengthOf(0);
						expect(memories).to.deep.equal([]);
						done();
					}
				});

				manager.saveMemoriesForPropertyEditor(childMemories);
				manager.deleteMemoriesForPropertyEditor();
			});
		});
	});
});
