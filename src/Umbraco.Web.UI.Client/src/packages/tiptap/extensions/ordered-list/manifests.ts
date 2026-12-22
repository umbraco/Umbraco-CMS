export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'tiptapExtension',
		alias: 'Umb.Tiptap.OrderedList',
		name: 'Ordered List Tiptap Extension',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapOrderedListExtensionApi })),
		meta: {
			icon: 'icon-ordered-list',
			label: 'Ordered List',
			group: '#tiptap_extGroup_formatting',
		},
	},
	{
		type: 'tiptapToolbarExtension',
		kind: 'button',
		alias: 'Umb.Tiptap.Toolbar.OrderedList',
		name: 'Ordered List Tiptap Toolbar Extension',
		api: () =>
			import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapToolbarOrderedListExtensionApi })),
		forExtensions: ['Umb.Tiptap.OrderedList'],
		meta: {
			alias: 'orderedList',
			icon: 'icon-ordered-list',
			label: 'Ordered List',
		},
	},
	{
		type: 'tiptapToolbarExtension',
		kind: 'menu',
		alias: 'Umb.Tiptap.Toolbar.OrderedListStyles',
		name: 'Ordered List Styles Tiptap Toolbar Extension',
		api: () =>
			import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapToolbarListStyleExtensionApi })),
		forExtensions: ['Umb.Tiptap.OrderedList', 'Umb.Tiptap.HtmlAttributeStyle'],
		items: [
			{ label: 'Default', data: '' },
			{ label: '1, 2, 3', data: 'decimal' },
			{ label: '01, 02, 03', data: 'decimal-leading-zero' },
			{ label: 'a, b, c', data: 'lower-alpha' },
			{ label: 'A, B, C', data: 'upper-alpha' },
			{ label: 'i, ii, iii', data: 'lower-roman' },
			{ label: 'I, II, III', data: 'upper-roman' },
		],
		meta: {
			alias: 'orderedListStyles',
			icon: 'icon-ordered-list',
			label: 'Ordered List styles',
			look: 'icon',
		},
	},
];
