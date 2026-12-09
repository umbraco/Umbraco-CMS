import { DOMPurify } from '@umbraco-cms/backoffice/external/dompurify';
import type { Config as DOMPurifyConfig } from '@umbraco-cms/backoffice/external/dompurify';

const UmbDomPurify = DOMPurify(window);
const UmbDomPurifyConfig: DOMPurifyConfig = {
	USE_PROFILES: { html: true },
	CUSTOM_ELEMENT_HANDLING: {
		tagNameCheck: /^(?:ufm|umb|uui)-.*$/,
		attributeNameCheck: /^(?!on)/,
		allowCustomizedBuiltInElements: false,
	},
};

UmbDomPurify.addHook('afterSanitizeAttributes', function (node) {
	// set all elements owning target to target=_blank
	if ('target' in node && node instanceof HTMLElement) {
		node.setAttribute('target', '_blank');
	}
});

export function umbUfmSanitize(markup: string, config?: DOMPurifyConfig): string {
	return UmbDomPurify.sanitize(markup, { ...UmbDomPurifyConfig, ...config });
}
