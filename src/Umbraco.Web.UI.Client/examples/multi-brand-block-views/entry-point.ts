/**
 * Switches the mock server to the "Multi Brand Clothing Shop" data set.
 */
export async function onInit() {
	if (import.meta.env.VITE_UMBRACO_USE_MSW !== 'on') return;

	const { umbMockManager, useMockSet } = await import('@umbraco-cms/internal/mock-manager');
	if (umbMockManager.currentSetName === 'multiBrandClothingShop') return;

	await useMockSet('multiBrandClothingShop');
}

/**
 *
 */
export function onUnload() {}
