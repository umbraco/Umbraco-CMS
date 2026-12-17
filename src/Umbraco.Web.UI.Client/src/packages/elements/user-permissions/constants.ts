import {
	UMB_ELEMENT_PERMISSION_CREATE,
	UMB_ELEMENT_PERMISSION_DELETE,
	UMB_ELEMENT_PERMISSION_DUPLICATE,
	UMB_ELEMENT_PERMISSION_MOVE,
	UMB_ELEMENT_PERMISSION_PUBLISH,
	UMB_ELEMENT_PERMISSION_READ,
	UMB_ELEMENT_PERMISSION_ROLLBACK,
	UMB_ELEMENT_PERMISSION_UNPUBLISH,
	UMB_ELEMENT_PERMISSION_UPDATE,
} from '../permissions/constants.js';

/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_CREATE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_CREATE = UMB_ELEMENT_PERMISSION_CREATE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_DELETE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_DELETE = UMB_ELEMENT_PERMISSION_DELETE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_DUPLICATE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_DUPLICATE = UMB_ELEMENT_PERMISSION_DUPLICATE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_MOVE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_MOVE = UMB_ELEMENT_PERMISSION_MOVE;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_PUBLISH` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_PUBLISH = UMB_ELEMENT_PERMISSION_PUBLISH;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_READ` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_READ = UMB_ELEMENT_PERMISSION_READ;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_ROLLBACK` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_ROLLBACK = UMB_ELEMENT_PERMISSION_ROLLBACK;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_UNPUBLISH` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_UNPUBLISH = UMB_ELEMENT_PERMISSION_UNPUBLISH;
/**
 * @deprecated Deprecated since v18. Use `UMB_ELEMENT_PERMISSION_UPDATE` instead. Scheduled for removal in Umbraco 22.
 */
export const UMB_USER_PERMISSION_ELEMENT_UPDATE = UMB_ELEMENT_PERMISSION_UPDATE;

export * from './conditions/constants.js';
export * from './repository/constants.js';
