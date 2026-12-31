import type { UmbStateReason } from '@umbraco-cms/backoffice/utils';

export type UmbPermissionDenyReason = UmbStateReason;

/**
 * Allows or denies permission verbs, such as `Umb.Document.Update`, within the scope its type defines.
 */
export interface UmbPermission<MetaType = unknown> {
	/** The kind of permission. Defines `meta` and which evaluator interprets the permission. */
	type: string;
	meta?: MetaType;
	allow?: Array<string>;
	deny?: Array<string>;
	/** Why the verbs in `deny` are denied. */
	denyReason?: UmbPermissionDenyReason;
}

export interface UmbPermissionConfig {
	/** Every verb must be permitted. */
	allOf?: Array<string>;
	/** At least one verb must be permitted. */
	oneOf?: Array<string>;
}

export interface UmbPermissionDecision {
	/**
	 * `undefined` until every source has set its permissions, and until every evaluator involved has answered unless a
	 * denied verb decides it.
	 */
	permitted: boolean | undefined;
	/**
	 * Why the verbs were denied. Also empty when a verb is denied only because nothing allows it, so decide on
	 * `permitted`.
	 */
	denyReasons: Array<UmbPermissionDenyReason>;
}
