import { UMB_CONTENT_SECTION_ALIAS } from '@umbraco-cms/backoffice/content';
import { UMB_SECTION_ALIAS_CONDITION_ALIAS } from '@umbraco-cms/backoffice/section';

// Inlined rather than imported from the media package, which depends on this package.
const UMB_MEDIA_SECTION_ALIAS = 'Umb.Section.Media';

export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'sectionSidebarApp',
		alias: 'Umb.SectionSidebarItem.LanguageSelect',
		name: 'App Language Select Section Sidebar Item',
		js: () => import('./app-language-select.element.js'),
		weight: 900,
		conditions: [
			{
				alias: UMB_SECTION_ALIAS_CONDITION_ALIAS,
				match: UMB_CONTENT_SECTION_ALIAS,
			},
			{
				alias: 'Umb.Condition.MultipleAppLanguages',
			},
		],
	},
	{
		type: 'sectionSidebarApp',
		alias: 'Umb.SectionSidebarItem.LanguageSelect.Media',
		name: 'App Language Select Media Section Sidebar Item',
		js: () => import('./app-language-select.element.js'),
		weight: 900,
		conditions: [
			{
				alias: UMB_SECTION_ALIAS_CONDITION_ALIAS,
				match: UMB_MEDIA_SECTION_ALIAS,
			},
			{
				alias: 'Umb.Condition.MultipleAppLanguages',
			},
		],
	},
];
