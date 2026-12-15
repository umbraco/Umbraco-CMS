import type { UmbMockStylesheetModel } from '../../mock-data-set.types.js';

export const data: Array<UmbMockStylesheetModel> = [
	{
		name: 'site',
		path: '/site.css',
		parent: null,
		isFolder: false,
		hasChildren: false,
		content: `body {
	font-family: system-ui, sans-serif;
	color: #1b1b1b;
}

.product-grid {
	display: grid;
	grid-template-columns: repeat(auto-fill, minmax(14rem, 1fr));
	gap: 1.5rem;
}

.product-card {
	display: block;
	padding: 1rem;
	border: 1px solid #e5e5e5;
	text-decoration: none;
	color: inherit;
}
`,
	},
];
