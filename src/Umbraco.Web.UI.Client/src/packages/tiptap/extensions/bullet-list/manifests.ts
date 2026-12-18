export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'tiptapExtension',
		alias: 'Umb.Tiptap.BulletList',
		name: 'Bullet List Tiptap Extension',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapBulletListExtensionApi })),
		meta: {
			icon: 'icon-bulleted-list',
			label: 'Bullet List',
			group: '#tiptap_extGroup_formatting',
		},
	},
	{
		type: 'tiptapToolbarExtension',
		kind: 'button',
		alias: 'Umb.Tiptap.Toolbar.BulletList',
		name: 'Bullet List Tiptap Toolbar Extension',
		api: () =>
			import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapToolbarBulletListExtensionApi })),
		forExtensions: ['Umb.Tiptap.BulletList'],
		meta: {
			alias: 'bulletList',
			icon: 'icon-bulleted-list',
			label: '#buttons_listBullet',
		},
	},
	{
		type: 'tiptapToolbarExtension',
		kind: 'menu',
		alias: 'Umb.Tiptap.Toolbar.BulletListStyles',
		name: 'Bullet List Styles Tiptap Toolbar Extension',
		api: () =>
			import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapToolbarListStyleExtensionApi })),
		forExtensions: ['Umb.Tiptap.BulletList', 'Umb.Tiptap.HtmlAttributeStyle'],
		items: [
			{ label: 'Default', data: '' },
			{ label: 'Disc', data: 'disc' },
			{ label: 'Circle', data: 'circle' },
			{ label: 'Square', data: 'square' },
		],
		meta: {
			alias: 'bulletListStyles',
			icon: 'icon-bulleted-list',
			label: 'Bullet List styles',
			look: 'icon',
		},
	},
];
