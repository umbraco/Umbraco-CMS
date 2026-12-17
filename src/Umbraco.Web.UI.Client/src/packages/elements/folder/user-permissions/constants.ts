import {
	UMB_ELEMENT_FOLDER_PERMISSION_CREATE,
	UMB_ELEMENT_FOLDER_PERMISSION_DELETE,
	UMB_ELEMENT_FOLDER_PERMISSION_MOVE,
	UMB_ELEMENT_FOLDER_PERMISSION_READ,
	UMB_ELEMENT_FOLDER_PERMISSION_UPDATE,
} from '../../permissions/constants.js';

/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_FOLDER_PERMISSION_CREATE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_FOLDER_CREATE = UMB_ELEMENT_FOLDER_PERMISSION_CREATE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_FOLDER_PERMISSION_DELETE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_FOLDER_DELETE = UMB_ELEMENT_FOLDER_PERMISSION_DELETE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_FOLDER_PERMISSION_MOVE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_FOLDER_MOVE = UMB_ELEMENT_FOLDER_PERMISSION_MOVE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_FOLDER_PERMISSION_READ` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_FOLDER_READ = UMB_ELEMENT_FOLDER_PERMISSION_READ;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_FOLDER_PERMISSION_UPDATE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_FOLDER_UPDATE = UMB_ELEMENT_FOLDER_PERMISSION_UPDATE;

export * from './conditions/constants.js';
