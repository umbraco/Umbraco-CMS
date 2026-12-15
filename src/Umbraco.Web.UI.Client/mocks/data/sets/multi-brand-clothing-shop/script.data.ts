import type { UmbMockScriptModel } from '../../mock-data-set.types.js';

export const data: Array<UmbMockScriptModel> = [
	{
		name: 'site',
		path: '/site.js',
		parent: null,
		isFolder: false,
		hasChildren: false,
		content: `document.querySelectorAll('[data-size-guide]').forEach((button) => {
	button.addEventListener('click', () => {
		document.querySelector('#size-guide')?.toggleAttribute('hidden');
	});
});
`,
	},
];
