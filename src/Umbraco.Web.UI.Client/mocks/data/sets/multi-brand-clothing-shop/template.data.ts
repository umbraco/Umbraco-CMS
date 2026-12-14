import type { UmbMockTemplateModel } from '../../mock-data-set.types.js';
import { DOCUMENT_TYPE_IDS } from './ids.js';

const LAYOUT_TEMPLATE_ID = 'mbcs-template-layout-id';

const PAGE_TEMPLATES: Array<{ documentTypeId: string; name: string; alias: string; body: string }> = [
	{
		documentTypeId: DOCUMENT_TYPE_IDS.siteRoot,
		name: 'Site Root',
		alias: 'siteRoot',
		body: '@await Html.GetBlockGridHtmlAsync(Model, "pageContent")',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.contentPage,
		name: 'Content Page',
		alias: 'contentPage',
		body: '<h1>@Model.Name</h1>\n@await Html.GetBlockGridHtmlAsync(Model, "pageContent")',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.products,
		name: 'Products',
		alias: 'products',
		body: '<h1>@Model.Name</h1>\n<div class="product-grid">\n\t@foreach (var product in Model.Children())\n\t{\n\t\t@await Html.PartialAsync("ProductCard", product)\n\t}\n</div>',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.product,
		name: 'Product',
		alias: 'product',
		body: '<h1>@Model.Name</h1>\n<p>@Model.Value<string>("description")</p>\n<p>@Model.Value<decimal>("price") DKK</p>',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.articles,
		name: 'Articles',
		alias: 'articles',
		body: '<h1>@Model.Name</h1>\n<ul>\n\t@foreach (var article in Model.Children())\n\t{\n\t\t<li><a href="@article.Url()">@article.Name</a></li>\n\t}\n</ul>',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.article,
		name: 'Article',
		alias: 'article',
		body: '<article>\n\t<h1>@Model.Name</h1>\n\t@Model.Value("body")\n</article>',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.stores,
		name: 'Stores',
		alias: 'stores',
		body: '<h1>@Model.Name</h1>\n<ul>\n\t@foreach (var store in Model.Children())\n\t{\n\t\t<li>@store.Name</li>\n\t}\n</ul>',
	},
	{
		documentTypeId: DOCUMENT_TYPE_IDS.store,
		name: 'Store',
		alias: 'store',
		body: '<h1>@Model.Name</h1>\n<address>@Model.Value("address")</address>',
	},
];

const razor = (body: string, layout: string | null) =>
	`@using Umbraco.Cms.Web.Common.PublishedModels;\n@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage\n@{\n\tLayout = ${layout ? `"${layout}"` : 'null'};\n}\n\n${body}`;

/** The default (and only allowed) template of each page document type, keyed by document type id. */
export const PAGE_TEMPLATE_IDS: Record<string, string> = Object.fromEntries(
	PAGE_TEMPLATES.map(({ documentTypeId, alias }) => [documentTypeId, `mbcs-template-${alias}-id`]),
);

export const data: Array<UmbMockTemplateModel> = [
	{
		id: LAYOUT_TEMPLATE_ID,
		parent: null,
		name: 'Layout',
		alias: 'layout',
		hasChildren: true,
		flags: [],
		content: razor(
			'<header>\n\t@await Html.PartialAsync("Navigation")\n</header>\n<main>\n\t@RenderBody()\n</main>\n@await Html.PartialAsync("Footer")',
			null,
		),
	},
	...PAGE_TEMPLATES.map(
		({ documentTypeId, name, alias, body }): UmbMockTemplateModel => ({
			id: PAGE_TEMPLATE_IDS[documentTypeId],
			parent: { id: LAYOUT_TEMPLATE_ID },
			layoutTemplate: { id: LAYOUT_TEMPLATE_ID },
			name,
			alias,
			hasChildren: false,
			flags: [],
			content: razor(body, 'Layout.cshtml'),
		}),
	),
];
