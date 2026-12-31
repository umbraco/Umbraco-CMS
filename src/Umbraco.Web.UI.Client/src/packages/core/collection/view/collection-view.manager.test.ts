import type { ManifestCollectionView } from './collection-view.extension.js';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import { UmbCollectionViewManager } from './collection-view.manager.js';
import { expect } from 'vitest';
import { aTimeout } from '@open-wc/testing-helpers';
import { Observable } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbInteractionMemoryManager } from '@umbraco-cms/backoffice/interaction-memory';
import { withDone } from '@umbraco-cms/internal/test-utils';

const CURRENT_VIEW_MEMORY_UNIQUE = 'UmbCollectionCurrentView';

@customElement('test-my-controller-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

const VIEW_1_ALIAS = 'UmbTest.CollectionView.1';
const VIEW_2_ALIAS = 'UmbTest.CollectionView.2';

const views: Array<ManifestCollectionView> = [
	{
		type: 'collectionView',
		alias: VIEW_1_ALIAS,
		name: '1',
		meta: {
			label: '1',
			icon: 'icon-list',
			pathName: '1',
		},
	},
	{
		type: 'collectionView',
		alias: VIEW_2_ALIAS,
		name: '2',
		meta: {
			label: '2',
			icon: 'icon-list',
			pathName: '2',
		},
	},
];

umbExtensionsRegistry.registerMany(views);

describe('UmbCollectionViewManager', () => {
	let manager: UmbCollectionViewManager;
	const config = { defaultViewAlias: VIEW_2_ALIAS };

	beforeEach(() => {
		const hostElement = new UmbTestControllerHostElement();
		manager = new UmbCollectionViewManager(hostElement);
		manager.setConfig(config);
	});

	describe('Public API', () => {
		describe('properties', () => {
			it('has a views property', () => {
				expect(manager).to.have.property('views').to.be.an.instanceOf(Observable);
			});

			it('has a currentView property', () => {
				expect(manager).to.have.property('currentView').to.be.an.instanceOf(Observable);
			});
		});

		describe('deprecated properties', () => {
			it('still has a routes property', () => {
				expect(manager).to.have.property('routes').to.be.an.instanceOf(Observable);
			});

			it('still has a rootPathName property', () => {
				expect(manager).to.have.property('rootPathName').to.be.an.instanceOf(Observable);
			});
		});

		describe('methods', () => {
			it('has a setCurrentView method', () => {
				expect(manager).to.have.property('setCurrentView').that.is.a('function');
			});

			it('has a getCurrentView method', () => {
				expect(manager).to.have.property('getCurrentView').that.is.a('function');
			});
		});
	});

	describe('Current view', () => {
		it('sets and gets the current view value', () => {
			manager.setCurrentView(views[0]);
			expect(manager.getCurrentView()?.alias).to.equal(views[0].alias);
		});

		it('updates the observable', () =>
			withDone((done) => {
				manager.setCurrentView(views[0]);

				manager.currentView.subscribe((value) => {
					setTimeout(() => {
						expect(value).to.deep.equal(views[0]);
						done();
					}, 60);
				});
			}));
	});

	describe('Interaction memory', () => {
		let hostElement: UmbTestControllerHostElement;
		let interactionMemory: UmbInteractionMemoryManager;

		const getMemorizedViewAlias = () => interactionMemory.getMemory(CURRENT_VIEW_MEMORY_UNIQUE)?.value?.alias;

		const createManager = () => {
			const memorizingManager = new UmbCollectionViewManager(hostElement, {
				interactionMemoryManager: interactionMemory,
			});
			memorizingManager.setConfig(config);
			return memorizingManager;
		};

		const getLandingViewAlias = async (memorizingManager: UmbCollectionViewManager) => {
			await aTimeout(100);
			return memorizingManager.getCurrentView()?.alias;
		};

		beforeEach(() => {
			hostElement = new UmbTestControllerHostElement();
			interactionMemory = new UmbInteractionMemoryManager(hostElement);
		});

		it('remembers the current view', () => {
			createManager().setCurrentView(views[0]);
			expect(getMemorizedViewAlias()).to.equal(VIEW_1_ALIAS);
		});

		it('lands on the remembered view instead of the configured default view', async () => {
			interactionMemory.setMemory({
				unique: CURRENT_VIEW_MEMORY_UNIQUE,
				value: { alias: VIEW_1_ALIAS },
			});
			expect(await getLandingViewAlias(createManager())).to.equal(VIEW_1_ALIAS);
		});

		it('lands on the configured default view when nothing is remembered', async () => {
			expect(await getLandingViewAlias(createManager())).to.equal(VIEW_2_ALIAS);
		});

		it('lands on the remembered view when it is remembered after the views have loaded', async () => {
			const memorizingManager = createManager();
			await aTimeout(100);
			interactionMemory.setMemory({
				unique: CURRENT_VIEW_MEMORY_UNIQUE,
				value: { alias: VIEW_1_ALIAS },
			});
			expect(await getLandingViewAlias(memorizingManager)).to.equal(VIEW_1_ALIAS);
		});

		it('does not remember a view when no interaction memory is given', () => {
			manager.setCurrentView(views[0]);
			expect(getMemorizedViewAlias()).to.be.undefined;
		});
	});

	describe('Landing view', () => {
		it('lands on the configured default view once the views have loaded', async () => {
			await aTimeout(100);
			expect(manager.getCurrentView()?.alias).to.equal(VIEW_2_ALIAS);
		});

		it('keeps the current view when the available views change', async () => {
			await aTimeout(100);
			manager.setCurrentView(views[0]);
			manager.setConfig(config);
			await aTimeout(100);
			expect(manager.getCurrentView()?.alias).to.equal(VIEW_1_ALIAS);
		});
	});

	describe('Configured layouts', () => {
		const getViewAliases = async (layoutAliases: Array<string>) => {
			manager.setConfig({
				...config,
				viewsOverride: layoutAliases.map((collectionView) => ({ name: collectionView, icon: '', collectionView })),
			});
			await aTimeout(100);
			let aliases: Array<string> = [];
			manager.views.subscribe((value) => (aliases = value.map((view) => view.alias))).unsubscribe();
			return aliases;
		};

		it('only offers the configured views, in the configured order', async () => {
			expect(await getViewAliases([VIEW_2_ALIAS, VIEW_1_ALIAS])).to.deep.equal([VIEW_2_ALIAS, VIEW_1_ALIAS]);
			expect(await getViewAliases([VIEW_1_ALIAS])).to.deep.equal([VIEW_1_ALIAS]);
		});

		it('leaves out configured views that are not available', async () => {
			expect(await getViewAliases(['UmbTest.CollectionView.Unavailable', VIEW_1_ALIAS])).to.deep.equal([VIEW_1_ALIAS]);
		});

		it('falls back to the available views when none of the configured views are available', async () => {
			expect(await getViewAliases(['UmbTest.CollectionView.Unavailable'])).to.have.members([
				VIEW_1_ALIAS,
				VIEW_2_ALIAS,
			]);
			expect(manager.getCurrentView()?.alias).to.equal(VIEW_2_ALIAS);
		});

		it('keeps the remembered view when the configured views become available after the fallback', async () => {
			const lateViews = ['UmbTest.CollectionView.Late1', 'UmbTest.CollectionView.Late2'].map((alias) => ({
				...views[0],
				alias,
			}));
			const memoryManager = new UmbInteractionMemoryManager(new UmbTestControllerHostElement());
			memoryManager.setMemory({ unique: CURRENT_VIEW_MEMORY_UNIQUE, value: { alias: lateViews[1].alias } });
			manager = new UmbCollectionViewManager(new UmbTestControllerHostElement(), {
				interactionMemoryManager: memoryManager,
			});

			expect(await getViewAliases(lateViews.map((view) => view.alias))).to.have.members([VIEW_1_ALIAS, VIEW_2_ALIAS]);

			umbExtensionsRegistry.registerMany(lateViews);
			await aTimeout(100);
			const currentViewAlias = manager.getCurrentView()?.alias;
			umbExtensionsRegistry.unregisterMany(lateViews.map((view) => view.alias));

			expect(currentViewAlias).to.equal(lateViews[1].alias);
		});
	});

	/* TODO: look into why these test dosn't wait for the observable to update
	describe('Views', () => {
		it('updates the observable', (done) => {
			manager.views.subscribe((value) => {
				setTimeout(() => {
					expect(value).to.have.lengthOf(2);
					done();
				}, 60);
			});
		});
	});
	*/
});
