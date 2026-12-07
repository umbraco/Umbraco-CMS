import { manifests as dataTypeManifests } from './packages/data-type/umbraco-package.js';
import { manifests as dictionaryManifests } from './packages/dictionary/umbraco-package.js';
import { manifests as documentTypeManifests } from './packages/documents/document-types/manifests.js';
import { manifests as languageManifests } from './packages/language/umbraco-package.js';
import { manifests as mediaTypeManifests } from './packages/media/media-types/manifests.js';
import { manifests as memberGroupManifests } from './packages/members/member-group/manifests.js';
import { manifests as memberTypeManifests } from './packages/members/member-type/manifests.js';
import { manifests as partialViewManifests } from './packages/templating/partial-views/manifests.js';
import { manifests as scriptManifests } from './packages/templating/scripts/manifests.js';
import { manifests as stylesheetManifests } from './packages/templating/stylesheets/manifests.js';
import { manifests as templateManifests } from './packages/templating/templates/manifests.js';
import { manifests as webhookManifests } from './packages/webhook/webhook/manifests.js';
import { expect } from '@open-wc/testing';
import { UMB_PERMISSION_CONDITION_ALIAS } from '@umbraco-cms/backoffice/permission';

type UmbTestManifest = {
	type?: string;
	meta?: { allow?: Array<string> };
	conditions?: Array<{ alias: string; allOf?: Array<string>; oneOf?: Array<string> }>;
};

// The packages whose verbs the server's environment permissions can deny.
const manifests = [
	...dataTypeManifests,
	...dictionaryManifests,
	...documentTypeManifests,
	...languageManifests,
	...mediaTypeManifests,
	...memberGroupManifests,
	...memberTypeManifests,
	...partialViewManifests,
	...scriptManifests,
	...stylesheetManifests,
	...templateManifests,
	...webhookManifests,
] as Array<UmbTestManifest>;

describe('Environment permission gates', () => {
	it('allows every verb these packages check with the permission condition', () => {
		const checked = new Set(
			manifests
				.flatMap((manifest) => manifest.conditions ?? [])
				.filter((condition) => condition.alias === UMB_PERMISSION_CONDITION_ALIAS)
				.flatMap((condition) => [...(condition.allOf ?? []), ...(condition.oneOf ?? [])]),
		);
		const allowed = new Set(
			manifests
				.filter((manifest) => manifest.type === 'globalPermission')
				.flatMap((manifest) => manifest.meta?.allow ?? []),
		);

		expect(checked.size, 'no verbs are checked').to.be.greaterThan(0);
		expect([...checked].filter((verb) => !allowed.has(verb))).to.deep.equal([]);
	});
});
