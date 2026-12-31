const forBlockEditor = 'block-grid';
const forBlockEditorWithRte = ['block-grid', 'block-rte'];

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.Layout',
		name: 'Multi Brand Layout Block View',
		element: () => import('./layout-block-view.element.js'),
		forContentTypeAlias: ['oneColumnLayout', 'twoColumnLayout'],
		forBlockEditor,
	},
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.Hero',
		name: 'Multi Brand Hero Block View',
		element: () => import('./hero-block-view.element.js'),
		forContentTypeAlias: 'heroBlock',
		forBlockEditor,
	},
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.Image',
		name: 'Multi Brand Image Block View',
		element: () => import('./image-block-view.element.js'),
		forContentTypeAlias: 'imageBlock',
		forBlockEditor,
	},
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.Text',
		name: 'Multi Brand Text Block View',
		element: () => import('./text-block-view.element.js'),
		forContentTypeAlias: 'textBlock',
		forBlockEditor,
	},
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.ProductTeaser',
		name: 'Multi Brand Product Teaser Block View',
		element: () => import('./product-teaser-block-view.element.js'),
		forContentTypeAlias: 'productTeaserBlock',
		forBlockEditor: forBlockEditorWithRte,
	},
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.ArticleTeaser',
		name: 'Multi Brand Article Teaser Block View',
		element: () => import('./article-teaser-block-view.element.js'),
		forContentTypeAlias: 'articleTeaserBlock',
		forBlockEditor: forBlockEditorWithRte,
	},
	{
		type: 'blockEditorCustomView',
		alias: 'Umb.Mock.MultiBrand.BlockEditorCustomView.MaterialShowcase',
		name: 'Multi Brand Material Showcase Block View',
		element: () => import('./material-showcase-block-view.element.js'),
		forContentTypeAlias: 'materialShowcaseBlock',
		forBlockEditor,
	},
];
