import type { JsLoaderProperty } from '@umbraco-cms/backoffice/extension-api';

export type * from './extensions/icons.extension.js';

export interface UmbIconDefinition<JsType = any> {
	name: string;
	path: JsLoaderProperty<JsType>;
	hidden?: boolean;
	keywords?: Array<string>;
	groups?: Array<string>;
	related?: Array<string>;
	/**
	 * Mirror the icon horizontally when it renders in a right-to-left context.
	 * Set it for icons that point along the reading direction, such as back and forward arrows.
	 * Leave it off for icons that show a physical direction, objects, logos, numerals or text.
	 */
	mirrorInRtl?: boolean;
}

export type UmbIconDictionary = Array<UmbIconDefinition>;

export interface UmbIconModule {
	default: string;
}
