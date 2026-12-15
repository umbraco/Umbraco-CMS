import type { UmbMockPartialViewModel } from '../../mock-data-set.types.js';

const partialView = (name: string, content: string): UmbMockPartialViewModel => ({
	name,
	path: `/${name}.cshtml`,
	parent: null,
	isFolder: false,
	hasChildren: false,
	content,
});

export const data: Array<UmbMockPartialViewModel> = [
	partialView(
		'Navigation',
		'@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage\n@{\n\tvar root = Model.Root();\n}\n<nav>\n\t<a href="@root.Url()">@root.Name</a>\n\t@foreach (var page in root.Children().Where(x => x.IsVisible()))\n\t{\n\t\t<a href="@page.Url()">@page.Name</a>\n\t}\n</nav>',
	),
	partialView(
		'Footer',
		'@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage\n<footer>\n\t<p>&copy; @DateTime.Now.Year @Model.Root().Name</p>\n</footer>',
	),
	partialView(
		'ProductCard',
		'@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<IPublishedContent>\n<a class="product-card" href="@Model.Url()">\n\t<h3>@Model.Name</h3>\n\t<p>@Model.Value<decimal>("price") DKK</p>\n</a>',
	),
];
