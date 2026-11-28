/** The permission type for documents. A permission with `meta.document` applies to that document and its descendants. */
export const UMB_DOCUMENT_PERMISSION_TYPE = 'document';

export const UMB_DOCUMENT_PERMISSION_CREATE = 'Umb.Document.Create';
export const UMB_DOCUMENT_PERMISSION_READ = 'Umb.Document.Read';
export const UMB_DOCUMENT_PERMISSION_UPDATE = 'Umb.Document.Update';
export const UMB_DOCUMENT_PERMISSION_DELETE = 'Umb.Document.Delete';
export const UMB_DOCUMENT_PERMISSION_CREATE_BLUEPRINT = 'Umb.Document.CreateBlueprint';
export const UMB_DOCUMENT_PERMISSION_NOTIFICATIONS = 'Umb.Document.Notifications';
export const UMB_DOCUMENT_PERMISSION_PUBLISH = 'Umb.Document.Publish';
export const UMB_DOCUMENT_PERMISSION_PERMISSIONS = 'Umb.Document.Permissions';
export const UMB_DOCUMENT_PERMISSION_UNPUBLISH = 'Umb.Document.Unpublish';
export const UMB_DOCUMENT_PERMISSION_DUPLICATE = 'Umb.Document.Duplicate';
export const UMB_DOCUMENT_PERMISSION_MOVE = 'Umb.Document.Move';
export const UMB_DOCUMENT_PERMISSION_SORT = 'Umb.Document.Sort';
export const UMB_DOCUMENT_PERMISSION_CULTURE_AND_HOSTNAMES = 'Umb.Document.CultureAndHostnames';
export const UMB_DOCUMENT_PERMISSION_PUBLIC_ACCESS = 'Umb.Document.PublicAccess';
export const UMB_DOCUMENT_PERMISSION_ROLLBACK = 'Umb.Document.Rollback';

/** Every document permission verb. The document permission type decides these verbs wherever a document is in context. */
export const UMB_DOCUMENT_PERMISSIONS = [
	UMB_DOCUMENT_PERMISSION_CREATE,
	UMB_DOCUMENT_PERMISSION_READ,
	UMB_DOCUMENT_PERMISSION_UPDATE,
	UMB_DOCUMENT_PERMISSION_DELETE,
	UMB_DOCUMENT_PERMISSION_CREATE_BLUEPRINT,
	UMB_DOCUMENT_PERMISSION_NOTIFICATIONS,
	UMB_DOCUMENT_PERMISSION_PUBLISH,
	UMB_DOCUMENT_PERMISSION_PERMISSIONS,
	UMB_DOCUMENT_PERMISSION_UNPUBLISH,
	UMB_DOCUMENT_PERMISSION_DUPLICATE,
	UMB_DOCUMENT_PERMISSION_MOVE,
	UMB_DOCUMENT_PERMISSION_SORT,
	UMB_DOCUMENT_PERMISSION_CULTURE_AND_HOSTNAMES,
	UMB_DOCUMENT_PERMISSION_PUBLIC_ACCESS,
	UMB_DOCUMENT_PERMISSION_ROLLBACK,
];
