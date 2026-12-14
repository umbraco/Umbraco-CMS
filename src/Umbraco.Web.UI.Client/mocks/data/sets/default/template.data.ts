import type { UmbMockTemplateModel } from '../../mock-data-set.types.js';

export const data: Array<UmbMockTemplateModel> = [
	{
		id: '2bf464b6-3aca-4388-b043-4eb439cc2643',
		parent: null,
		name: 'Doc 1',
		hasChildren: false,
		alias: 'Doc1',
		flags: [],
		content: `@using Umbraco.Extensions
		@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<Umbraco.Cms.Core.Models.Blocks.BlockGridItem>
		@{
			if (Model?.Areas.Any() != true) { return; }
		}

		<div class="umb-block-grid__area-container"
			 style="--umb-block-grid--area-grid-columns: @(Model.AreaGridColumns?.ToString() ?? Model.GridColumns?.ToString() ?? "12");">
			@foreach (var area in Model.Areas)
			{
				@await Html.GetBlockGridItemAreaHtmlAsync(area)
			}
		</div>`,
	},
	{
		id: '9a84c0b3-03b4-4dd4-84ac-706740ac0f71',
		parent: null,
		name: 'Test',
		hasChildren: true,
		alias: 'Test',
		flags: [],
		content:
			'@using Umbraco.Cms.Web.Common.PublishedModels;\n@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<ContentModels.Test>\r\n@using ContentModels = Umbraco.Cms.Web.Common.PublishedModels;\r\n@{\r\n\tLayout = null;\r\n}',
	},
	{
		id: '9a84c0b3-03b4-4dd4-84ac-706740ac0f72',
		parent: { id: '9a84c0b3-03b4-4dd4-84ac-706740ac0f71' },
		layoutTemplate: { id: '9a84c0b3-03b4-4dd4-84ac-706740ac0f71' },
		name: 'Child',
		hasChildren: false,
		alias: 'Test',
		flags: [],
		content:
			'@using Umbraco.Cms.Web.Common.PublishedModels;\n@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<ContentModels.Test>\r\n@using ContentModels = Umbraco.Cms.Web.Common.PublishedModels;\r\n@{\r\n\tLayout = "Test.cshtml";\r\n}',
	},
	{
		id: '9a84c0b3-03b4-4dd4-84ac-706740acwerer0f72',
		parent: { id: '9a84c0b3-03b4-4dd4-84ac-706740ac0f71' },
		name: 'Has Layout Template',
		layoutTemplate: { id: '9a84c0b3-03b4-4dd4-84ac-706740ac0f71' },
		hasChildren: false,
		alias: 'hasLayoutTemplate',
		flags: [],
		content:
			'@using Umbraco.Cms.Web.Common.PublishedModels;\n@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage<ContentModels.Test>\r\n@using ContentModels = Umbraco.Cms.Web.Common.PublishedModels;\r\n@{\r\n\tLayout = "Test.cshtml";\r\n}',
	},
	{
		id: 'forbidden',
		parent: null,
		name: 'Forbidden',
		hasChildren: false,
		alias: 'Forbidden',
		flags: [],
		content: `console.log('You are not allowed to see this template!');`,
	},
];

export const createTemplateScaffold = (layoutTemplateAlias: string) => {
	return `@using Umbraco.Cms.Web.Common.PublishedModels;
@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage
@{
	Layout = ${layoutTemplateAlias};
}`;
};
