import type { UmbDocumentAuditLogModel } from '../types.js';
import type { UmbDocumentAuditLogType } from '../utils/index.js';
import { getDocumentHistoryTagStyleAndText } from '../info-app/utils.js';
import { UmbDocumentAuditLogServerDataSource } from './document-audit-log.server.data-source.js';
import type {
	UmbAuditLogRepository,
	UmbAuditLogRequestArgs,
	UmbAuditLogTagData,
} from '@umbraco-cms/backoffice/audit-log';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbRepositoryBase } from '@umbraco-cms/backoffice/repository';
import type { UmbPagedModel, UmbRepositoryResponse } from '@umbraco-cms/backoffice/repository';

/**
 * Repository for the document audit log
 * @class UmbDocumentAuditLogRepository
 * @augments {UmbRepositoryBase}
 */
export class UmbDocumentAuditLogRepository
	extends UmbRepositoryBase
	implements UmbAuditLogRepository<UmbDocumentAuditLogModel>
{
	#dataSource: UmbDocumentAuditLogServerDataSource;

	/**
	 * Creates an instance of UmbDocumentAuditLogRepository.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbDocumentAuditLogRepository
	 */
	constructor(host: UmbControllerHost) {
		super(host);
		this.#dataSource = new UmbDocumentAuditLogServerDataSource(host);
	}

	/**
	 * Request the audit log for a document
	 * @param {UmbAuditLogRequestArgs} args - The request arguments
	 * @returns {Promise<UmbRepositoryResponse<UmbPagedModel<UmbDocumentAuditLogModel>>>} The audit log data
	 * @memberof UmbDocumentAuditLogRepository
	 */
	async requestAuditLog(
		args: UmbAuditLogRequestArgs,
	): Promise<UmbRepositoryResponse<UmbPagedModel<UmbDocumentAuditLogModel>>> {
		return this.#dataSource.getAuditLog(args);
	}

	/**
	 * Get the tag style and localization data for a given audit log type
	 * @param {string} logType - The audit log type
	 * @returns {UmbAuditLogTagData} The tag style and localization data
	 * @memberof UmbDocumentAuditLogRepository
	 * @deprecated Scheduled for removal in Umbraco 19. Register an `auditLogType` extension manifest for the log type instead.
	 */
	getTagStyleAndText(logType: string): UmbAuditLogTagData {
		return getDocumentHistoryTagStyleAndText(logType as UmbDocumentAuditLogType);
	}
}

export { UmbDocumentAuditLogRepository as api };
