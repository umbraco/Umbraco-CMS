import type { UmbMockAuditLogModel } from '../../mock-data-set.types.js';
import { AuditTypeModel } from '@umbraco-cms/backoffice/external/backend-api';
import { data as userData } from './user.data.js';

const [admin, littleOnesEditor, outdoorShopEditor] = userData.map((user) => ({ id: user.id }));

export const data: Array<UmbMockAuditLogModel> = [
	{
		user: admin,
		timestamp: '2026-01-15T10:00:00.0000000Z',
		logType: AuditTypeModel.SAVE,
		comment: null,
		parameters: null,
	},
	{
		user: admin,
		timestamp: '2026-01-15T10:30:00.0000000Z',
		logType: AuditTypeModel.PUBLISH,
		comment: null,
		parameters: null,
	},
	{
		user: littleOnesEditor,
		timestamp: '2026-02-03T09:15:00.0000000Z',
		logType: AuditTypeModel.SAVE,
		comment: null,
		parameters: null,
	},
	{
		user: littleOnesEditor,
		timestamp: '2026-02-03T09:40:00.0000000Z',
		logType: AuditTypeModel.PUBLISH,
		comment: null,
		parameters: null,
	},
	{
		user: outdoorShopEditor,
		timestamp: '2026-02-10T13:05:00.0000000Z',
		logType: AuditTypeModel.SAVE,
		comment: null,
		parameters: null,
	},
	{
		user: outdoorShopEditor,
		timestamp: '2026-02-10T13:20:00.0000000Z',
		logType: AuditTypeModel.PUBLISH,
		comment: null,
		parameters: null,
	},
];
