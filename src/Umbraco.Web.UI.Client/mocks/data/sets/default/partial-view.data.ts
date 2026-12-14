import type { UmbMockPartialViewModel } from '../../mock-data-set.types.js';

export const data: Array<UmbMockPartialViewModel> = [
	{
		name: 'Forbidden',
		path: '/forbidden',
		parent: null,
		isFolder: false,
		hasChildren: false,
		content: '',
	},
	{
		name: 'blockgrid',
		path: '/blockgrid',
		parent: null,
		isFolder: true,
		hasChildren: true,
		content: '',
	},
	{
		name: 'blocklist',
		path: '/blocklist',
		parent: null,
		isFolder: true,
		hasChildren: true,
		content: '',
	},
	{
		name: 'grid',
		path: '/grid',
		parent: null,
		isFolder: true,
		hasChildren: true,
		content: '',
	},
	{
		name: 'area.cshtml',
		path: '/blockgrid/area.cshtml',
		parent: {
			path: '/blockgrid',
		},
		isFolder: false,
		hasChildren: false,
		content: `@using Umbraco.Extensions
		@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<Umbraco.Cms.Core.Models.Blocks.BlockGridArea>

		<div class="umb-block-grid__area"
			 data-area-col-span="@Model.ColumnSpan"
			 data-area-row-span="@Model.RowSpan"
			 data-area-alias="@Model.Alias"
			 style="--umb-block-grid--grid-columns: @Model.ColumnSpan;--umb-block-grid--area-column-span: @Model.ColumnSpan; --umb-block-grid--area-row-span: @Model.RowSpan;">
			@await Html.GetBlockGridItemsHtmlAsync(Model)
		</div>
		`,
	},
	{
		name: 'items.cshtml',
		path: '/blockgrid/items.cshtml',
		parent: {
			path: '/blockgrid',
		},
		isFolder: false,
		hasChildren: false,
		content: '@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage',
	},
	{
		name: 'default.cshtml',
		path: '/blocklist/default.cshtml',
		parent: {
			path: '/blocklist',
		},
		isFolder: false,
		hasChildren: false,
		content: `@using Umbraco.Extensions
		@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<Umbraco.Cms.Core.Models.Blocks.BlockGridModel>
		@{
			if (Model?.Any() != true) { return; }
		}

		<div class="umb-block-grid"
			 data-grid-columns="@(Model.GridColumns?.ToString() ?? "12");"
			 style="--umb-block-grid--grid-columns: @(Model.GridColumns?.ToString() ?? "12");">
			@await Html.GetBlockGridItemsHtmlAsync(Model)
		</div>
		`,
	},
	{
		name: 'embed.cshtml',
		path: '/grid/embed.cshtml',
		parent: {
			path: '/grid',
		},
		isFolder: false,
		hasChildren: false,
		content: `@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<dynamic>

		@if (Model is not null)
		{
		  string embedValue = Convert.ToString(Model.value);
		  embedValue = embedValue.DetectIsJson() ? Model.value.preview : Model.value;

		  <div class="video-wrapper">
			@Html.Raw(embedValue)
		  </div>
		}
		`,
	},
	{
		name: 'default.cshtml',
		path: '/grid/default.cshtml',
		parent: {
			path: '/grid',
		},
		isFolder: false,
		hasChildren: false,
		content: '@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage',
	},
];
