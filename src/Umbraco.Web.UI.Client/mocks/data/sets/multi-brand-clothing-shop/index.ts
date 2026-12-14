import type { UmbMockDataSet } from '../../mock-data-set.types.js';
import { DataTypeChangeModeModel } from '@umbraco-cms/backoffice/external/backend-api';

import { data as auditLogs } from './audit-log.data.js';
import { data as dataType } from './data-type.data.js';
import { data as dictionary } from './dictionary.data.js';
import { data as documentBlueprint } from './document-blueprint.data.js';
import { data as document } from './document.data.js';
import { data as documentType } from './document-type.data.js';
import { data as element } from './element.data.js';
import { data as language } from './language.data.js';
import { data as media } from './media.data.js';
import { data as mediaType } from './media-type.data.js';
import { data as member } from './member.data.js';
import { data as memberGroup } from './member-group.data.js';
import { data as memberType } from './member-type.data.js';
import { data as news } from './umbraco-news.data.js';
import { data as partialView } from './partial-view.data.js';
import { data as script } from './script.data.js';
import { data as stylesheet } from './stylesheet.data.js';
import { data as template } from './template.data.js';
import { data as user } from './user.data.js';
import { data as userGroup } from './user-group.data.js';
import { buildReferencedByMap } from '../../utils/build-referenced-by-map.js';

export {
	auditLogs,
	dataType,
	dictionary,
	document,
	documentBlueprint,
	documentType,
	element,
	language,
	media,
	mediaType,
	member,
	memberGroup,
	memberType,
	news,
	partialView,
	script,
	stylesheet,
	template,
	user,
	userGroup,
};

export const referencedBy = buildReferencedByMap({ document, element, media, documentType, mediaType });

export const documentTypeConfiguration = {
	dataTypesCanBeChanged: DataTypeChangeModeModel.TRUE,
	disableTemplates: false,
	useSegments: false,
	reservedFieldNames: [],
};

// Type assertion to ensure this module satisfies UmbMockDataSet
({
	auditLogs,
	dataType,
	document,
	documentType,
	documentTypeConfiguration,
	element,
	language,
	media,
	mediaType,
	member,
	memberGroup,
	memberType,
	news,
	partialView,
	referencedBy,
	script,
	stylesheet,
	template,
	user,
	userGroup,
}) satisfies UmbMockDataSet;
