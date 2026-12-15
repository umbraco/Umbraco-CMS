import type { UmbMockDataSet, UmbMockSetManifest } from '../../mock-data-set.types.js';

export const manifest: UmbMockSetManifest = {
	alias: 'default',
	label: 'Default (Legacy)',
	icon: 'icon-home',
	visible: true,
	userSwitcher: true,
	loader: () => import('./index.js') as Promise<UmbMockDataSet>,
};
