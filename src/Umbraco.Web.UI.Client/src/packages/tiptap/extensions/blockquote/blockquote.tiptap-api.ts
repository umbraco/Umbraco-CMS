import { Blockquote } from '../../externals.js';
import { UmbTiptapExtensionApiBase } from '../tiptap-extension-api-base.js';
import { css } from '@umbraco-cms/backoffice/external/lit';

export default class UmbTiptapBlockquoteExtensionApi extends UmbTiptapExtensionApiBase {
	getTiptapExtensions = () => [Blockquote];

	override getStyles = () => css`
		blockquote {
			border-inline-start: var(--uui-size-1) solid var(--uui-color-border);
			margin-inline-start: 0;
			padding-inline-start: var(--uui-size-space-4);
		}
	`;
}
