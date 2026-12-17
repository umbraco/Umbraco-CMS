export interface UmbElementPermissionMeta {
	/** The element the permission applies to. */
	element: { unique: string };
}

export interface UmbElementFolderPermissionMeta {
	/** The element folder the permission applies to, together with everything below it. */
	elementFolder: { unique: string };
}
