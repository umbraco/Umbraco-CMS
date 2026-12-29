export class ConstantHelper {

  public static readonly timeout = {
    short: 1000,
    medium: 5000,
    long: 10000,
    action: 15000,
    veryLong: 20000,
    navigation: 30000,
    pageLoad: 60000,
    installation: 120000
  }

  public static readonly wait = {
    minimal: 100,
    short: 500,
    medium: 1000,
    long: 2000,
    animation: 300,
    debounce: 400,
    networkIdle: 5000
  }

  public static readonly sections = {
    content: "Content",
    media: "Media",
    settings: "Settings",
    library: "Library",
    packages: "Packages",
    members: "Members",
    dictionary: "Translation",
    users: "Users"
  }

  public static readonly testUserCredentials = {
    name: 'Test User',
    email: 'verySecureEmail@123.test',
    password: 'verySecurePassword123'
  }

  public static readonly validationMessages = {
    emptyLinkPicker: 'This field is required',
    invalidValue: 'Value is invalid, it does not match the correct pattern',
    unsupportInvariantContentItemWithVariantBlocks: 'One or more Block Types of this Block Editor is using a Element-Type that is configured to Vary By Culture or Vary By Segment. This is not supported on a Content item that does not vary by Culture or Segment.',
    emptyValue: 'Value cannot be empty',
    nullValue: 'Value cannot be null',
    invalidEmail: 'Invalid email',
    emptyManualLinkPicker: 'Please enter an URL or Anchor.',
    needMoreItems: 'This field needs more items',
    minimumTwoEntriesRequiresOneMore: 'Minimum 2 entries, requires 1 more.',
    invalidObjectType: 'The selected item is of the wrong type.',
    duplicateFieldValue: (field: string, value: string) => `${field} "${value}" is used more than once`,
  }

  public static readonly inputTypes = {
    general: 'input',
    tipTap: 'umb-input-tiptap'
  }

  public static readonly access = {
    denied: 'Access denied'
  }

  public static readonly approvedColorSettings = {
    0: ['Show labels?', 'Shows the label of each color in the color picker, rather than just the color.'],
    1: ['Colors', 'Add, remove or sort colors. Give each color a label so assistive technology can identify it, even when labels are not shown.'],
  }

  public static readonly checkboxListSettings = {
    0: ['Add option', 'Add, remove or sort options for the list.']
  }

  public static readonly contentPickerSettings = {
    0: ['Accepted types', 'Limit to specific types'],
    1: ['Start node', ''],
    2: ['Dynamic root', 'Resolve the start node from the content being edited, when no start node is set'],
    3: ['Ignore user start nodes', 'Selecting this option allows a user to choose nodes that they normally dont have access to.']
  }

  public static readonly datePickerSettings = {
    0: ['Date format', 'If left empty then the format is YYYY-MM-DD'],
    //1: ['Offset time', "When enabled the time displayed will be offset with the server's timezone, this is useful for scenarios like scheduled publishing when an editor is in a different timezone than the hosted server"]
  }

  public static readonly dropdownSettings = {
    0: ['Add options', '']
  }

  public static readonly singleDropdownSettings = {
    0: ['Add options', ''],
    1: ['Placeholder', '']
  }

  public static readonly imageCropperSettings = {
    0: ['Crop options', ''],
  }

  public static readonly mediaPickerSettings = {
    0: ['Accepted types', 'Limit to specific types'],
    1: ['Amount', 'The minimum applies once items have been added. To require a value, mark the property as mandatory.'],
    2: ['Start node', ''],
    3: ['Enable Focal Point', ''],
    4: ['Image Crops', 'Local crops, stored on document'],
    5: ['Ignore User Start Nodes', 'Selecting this option allows a user to choose nodes that they normally dont have access to.'],
  }

  public static readonly singleMediaPickerSettings = {
    0: ['Accepted types', 'Limit to specific types'],
    1: ['Start node', ''],
    2: ['Enable Focal Point', ''],
    3: ['Image Crops', 'Local crops, stored on document'],
    4: ['Ignore User Start Nodes', "Selecting this option allows a user to choose nodes that they normally don't have access to."],
  }

  public static readonly labelSettings = {
    0: ['Label template', 'Enter a template for the label.'],
  }

  public static readonly listViewSettings = {
    0: ['Columns Displayed', 'The properties that will be displayed for each column.'],
    1: ['Layouts', 'The properties that will be displayed for each column.'],
    2: ['Order By', 'The default sort order for the Collection.'],
    3: ['Order Direction', ''],
    4: ['Page Size', 'Number of items per page.'],
    5: ['Workspace View icon', "The icon for the Collection's Workspace View."],
    6: ['Workspace View name', "The name of the Collection's Workspace View (default if empty: Child Items)."],
    7: ['Show Content Workspace View First', "Enable this to show the Content Workspace View by default instead of the Collection's."],
  }

  public static readonly sliderSettings = {
    0: ['Value range', 'Set the minimum and maximum value of the slider.'],
    1: ['Initial value', ''],
    2: ['Step increments', '']
  }

  public static readonly rangeSliderSettings = {
    0: ['Value range', 'Set the minimum and maximum value of the slider.'],
    1: ['Minimum range', ''],
    2: ['Initial low value', ''],
    3: ['Initial high value', ''],
    4: ['Step increments', '']
  }

  public static readonly multipleDocumentPickerSettings = {
    0: ['Accepted types', 'Limit to specific types'],
    1: ['Amount', 'The minimum applies once items have been added. To require a value, mark the property as mandatory.'],
    2: ['Start node', ''],
    3: ['Dynamic root', 'Resolve the start node from the content being edited, when no start node is set'],
    4: ['Ignore user start nodes', "Selecting this option allows a user to choose nodes that they normally don't have access to."]
  }

  public static readonly memberPickerSettings = {
    0: ['Accepted types', 'Limit to specific member types']
  }

  public static readonly multipleMemberPickerSettings = {
    0: ['Accepted types', 'Limit to specific member types'],
    1: ['Amount', 'The minimum applies once items have been added. To require a value, mark the property as mandatory.']
  }

  public static readonly singleUrlPickerSettings = {
    0: ['Ignore user start nodes', "Selecting this option allows a user to choose nodes that they normally don't have access to."],
    1: ['Overlay Size', 'Select the width of the overlay.'],
    2: ['Hide anchor/query string input', 'Selecting this hides the anchor/query string input field in the link picker overlay.'],
    3: ['Culture-specific document links', 'Enable specifying a culture when linking to documents.']
  }

  public static readonly multiURLPickerSettings = {
    0: ['Amount', 'The minimum applies once items have been added. To require a value, mark the property as mandatory.'],
    1: ['Ignore user start nodes', 'Selecting this option allows a user to choose nodes that they normally dont have access to.'],
    2: ['Overlay Size', 'Select the width of the overlay.'],
    3: ['Hide anchor/query string input', 'Selecting this hides the anchor/query string input field in the link picker overlay.'],
    4: ['Culture-specific document links', 'Enable specifying a culture when linking to documents.']
  }

  public static readonly numericSettings = {
    0: ['Value range', 'Set the minimum and maximum value that can be entered'],
    1: ['Step size', 'Enter the intervals amount between each step of number to be entered']
  }

  public static readonly radioboxSettings = {
    0: ['Add option', 'Add, remove or sort options for the list.'],
  }

  public static readonly tagsSettings = {
    0: ['Tag group', ''],
    1: ['Storage Type', 'Select whether to store the tags in cache as JSON (default) or CSV format. Notice that CSV does not support commas in the tag value.']
  }

  public static readonly textareaSettings = {
    0: ['Maximum allowed characters', 'If empty - no character limit'],
    1: ['Number of rows', 'If empty or zero, the textarea is set to auto-height'],
    2: ['Placeholder', 'Placeholder text shown inside the textarea when empty']
  }

  public static readonly textstringSettings = {
    0: ['Maximum allowed characters', 'If empty, 512 character limit'],
  }

  public static readonly trueFalseSettings = {
    0: ['Preset value', ''],
    1: ['Show on/off labels', ''],
    2: ['Label On', 'Displays text when enabled.'],
    3: ['Label Off', 'Displays text when disabled.'],
    4: ['Screen Reader Label', ''],
  }

  public static readonly uploadSettings = {
    0: ['Accepted file extensions', ''],
  }

  public static readonly tipTapSettings = {
    0: ['Capabilities', 'Choose which Tiptap extensions to enable.\nOnce enabled, the related actions will be available for the toolbar and statusbar.'],
    1: ['Toolbar', 'Design the available actions.\nDrag and drop the available actions onto the toolbar.'],
    2: ['Statusbar', 'Design the available statuses.\nDrag and drop the available actions onto the statusbar areas.'],
    3: ['Stylesheets', 'Pick the stylesheets whose editor styles should be available when editing.'],
    4: ['Dimensions', 'Sets the fixed width and height of the editor. This excludes the toolbar and statusbar heights.'],
    5: ['Maximum size for inserted images', 'Maximum width or height - enter 0 to disable resizing.'],
    6: ['Overlay size', 'Select the width of the overlay (link picker).'],
    7: ['Create modal size', ''],
    8: ['Available Blocks', 'Define the available blocks.'],
    9: ['Image Upload Folder', 'Choose the upload location of pasted images.'],
    10: ['Accepted media types', 'Limit to specific media types for the media picker toolbar and drag-and-drop uploads.'],
    11: ['Ignore User Start Nodes', ''],
  }

  public static readonly tinyMCESettings = {
    0: ['Toolbar', 'Pick the toolbar options that should be available when editing'],
    1: ['Stylesheets', 'Pick the stylesheets whose editor styles should be available when editing'],
    2: ['Dimensions', 'Set the editor dimensions'],
    3: ['Maximum size for inserted images', 'Maximum width or height - enter 0 to disable resizing.'],
    4: ['Mode', 'Select the mode for the editor'],
    5: ['Available Blocks', 'Define the available blocks.'],
    6: ['Overlay size', 'Select the width of the overlay (link picker).'],
    7: ['Hide Label', ''],
    8: ['Image Upload Folder', 'Choose the upload location of pasted images.'],
    9: ['Ignore User Start Nodes', ''],
  }

  public static readonly userGroupAssignAccessSettings = {
    0: ['Sections', 'Add sections to give users access'],
    1: ['Languages', 'Limit the languages users have access to edit'],
    2: ['Allow editing shared content', 'Allows editing of content shared across languages. Does not apply to culture-invariant content.'],
    3: ['Select content start node', 'Limit the content tree to a specific start node'],
    4: ['Select media start node', 'Limit the media library to a specific start node']
  }

  public static readonly userGroupDefaultPermissionsSettings = {
    0: ['General', ''],
    1: ['Structure', ''],
    2: ['Administration', ''],
    3: ['Granular permissions', 'Assign permissions to specific documents'],
  }

  public static readonly userGroupGranularPermissionsSettings = {
    0: ['General', ''],
    1: ['Granular permissions', 'Assign permissions to Document property values'],
  }

  public static readonly userGroupDocumentPermissionsSettings = {
    0: ['Read', 'Allow access to read a Document', 'Umb.Document.Read'],
    1: ['Create Document Blueprint', 'Allow access to create a Document Blueprint', 'Umb.Document.CreateBlueprint'],
    2: ['Delete', 'Allow access to delete a Document', 'Umb.Document.Delete'],
    3: ['Create', 'Allow access to create a Document', 'Umb.Document.Create'],
    4: ['Notifications', 'Allow access to setup notifications for Documents', 'Umb.Document.Notifications'],
    5: ['Publish', 'Allow access to publish a Document', 'Umb.Document.Publish'],
    6: ['Unpublish', 'Allow access to unpublish a Document', 'Umb.Document.Unpublish'],
    7: ['Update', 'Allow access to save a Document', 'Umb.Document.Update'],
    8: ['Duplicate', 'Allow access to copy a Document', 'Umb.Document.Duplicate'],
    9: ['Move to', 'Allow access to move a Document', 'Umb.Document.Move'],
    10: ['Sort children', 'Allow access to change the sort order for Documents', 'Umb.Document.Sort'],
    11: ['Culture and Hostnames', 'Allow access to assign culture and hostnames', 'Umb.Document.CultureAndHostnames'],
    12: ['Public Access', 'Allow access to set and change access restrictions for a Document', 'Umb.Document.PublicAccess'],
    13: ['Rollback', 'Allow access to roll back a Document to a previous state', 'Umb.Document.Rollback']
  }

  public static readonly sectionAliases = {
    content: 'Umb.Section.Content',
    library: 'Umb.Section.Library',
    media: 'Umb.Section.Media',
    members: 'Umb.Section.Members',
    packages: 'Umb.Section.Packages',
    settings: 'Umb.Section.Settings',
    translation: 'Umb.Section.Translation',
    users: 'Umb.Section.Users',
  }

  public static readonly userGroupSectionsSettings = {
    0: ['Content', 'Umb.Section.Content'],
    1: ['Forms', 'Umb.Section.Forms'],
    2: ['Library', 'Umb.Section.Library'],
    3: ['Media', 'Umb.Section.Media'],
    4: ['Members', 'Umb.Section.Members'],
    5: ['Packages', 'Umb.Section.Packages'],
    6: ['Settings', 'Umb.Section.Settings'],
    7: ['Translation', 'Umb.Section.Translation'],
    8: ['Users', 'Umb.Section.Users'],
  }

  public static readonly trashDeleteDialogMessage = {
    referenceHeadline: 'The following items depend on this',
    bulkReferenceHeadline: 'The following items are used by other content',
    descendingReferenceHeadline: 'The following descending items have dependencies'
  }

  public static readonly webhookEvents = [
    {
      "eventName": "Content Deleted",
      "eventType": "Content",
      "alias": "Umbraco.ContentDelete"
    },
    {
      "eventName": "Content Published",
      "eventType": "Content",
      "alias": "Umbraco.ContentPublish"
    },
    {
      "eventName": "Content Unpublished",
      "eventType": "Content",
      "alias": "Umbraco.ContentUnpublish"
    },
    {
      "eventName": "Media Deleted",
      "eventType": "Media",
      "alias": "Umbraco.MediaDelete"
    },
    {
      "eventName": "Media Saved",
      "eventType": "Media",
      "alias": "Umbraco.MediaSave"
    }
  ]

  public static readonly dateTimeWithTimeZonePickerSetting = {
    0: ['Time format', ''],
    1: ['Time zones', 'Select the time zones that the editor should be able to pick from.']
  }

  public static readonly statusCodes = {
    ok: 200,
    created: 201,
    forbidden: 403
  }

  public static readonly httpMethods = {
    get: 'GET',
    post: 'POST',
    put: 'PUT',
    delete: 'DELETE'
  }

  public static readonly workspaceActions = {
    dataTypeSave: 'Umb.WorkspaceAction.DataType.Save',
    dictionarySave: 'Umb.WorkspaceAction.Dictionary.Save',
    documentSave: 'Umb.WorkspaceAction.Document.Save',
    documentSaveAndPublish: 'Umb.WorkspaceAction.Document.SaveAndPublish',
    documentBlueprintSave: 'Umb.WorkspaceAction.DocumentBlueprint.Save',
    documentTypeSave: 'Umb.WorkspaceAction.DocumentType.Save',
    elementSave: 'Umb.WorkspaceAction.Element.Save',
    elementSaveAndPublish: 'Umb.WorkspaceAction.Element.SaveAndPublish',
    languageSave: 'Umb.WorkspaceAction.Language.Save',
    mediaSave: 'Umb.WorkspaceAction.Media.Save',
    mediaTypeSave: 'Umb.WorkspaceAction.MediaType.Save',
    memberSave: 'Umb.WorkspaceAction.Member.Save',
    memberGroupSave: 'Umb.WorkspaceAction.MemberGroup.Save',
    memberTypeSave: 'Umb.WorkspaceAction.MemberType.Save',
    partialViewSave: 'Umb.WorkspaceAction.PartialView.Save',
    scriptSave: 'Umb.WorkspaceAction.Script.Save',
    stylesheetSave: 'Umb.WorkspaceAction.Stylesheet.Save',
    templateSave: 'Umb.WorkspaceAction.Template.Save',
    userSave: 'Umb.WorkspaceAction.User.Save',
    userGroupSave: 'Umb.WorkspaceAction.UserGroup.Save',
    webhookSave: 'Umb.WorkspaceAction.Webhook.Save'
  }

  // Matched against response URLs via url().includes(), so entries are either full paths
  // (e.g. '/umbraco/management/api/v1/document') or path fragments.
  public static readonly apiEndpoints = {
    profilingStatus: '/umbraco/management/api/v1/profiling/status',
    document: '/umbraco/management/api/v1/document',
    documentType: '/umbraco/management/api/v1/document-type',
    documentTypeFolder: '/umbraco/management/api/v1/document-type/folder',
    documentBlueprint: '/umbraco/management/api/v1/document-blueprint',
    documentBlueprintFolder: '/umbraco/management/api/v1/document-blueprint/folder',
    dataType: '/umbraco/management/api/v1/data-type',
    dataTypeFolder: '/umbraco/management/api/v1/data-type/folder',
    dictionary: '/umbraco/management/api/v1/dictionary',
    dictionaryImport: '/umbraco/management/api/v1/dictionary/import',
    language: '/umbraco/management/api/v1/language',
    logViewerSavedSearch: '/umbraco/management/api/v1/log-viewer/saved-search',
    media: '/umbraco/management/api/v1/media',
    mediaType: '/umbraco/management/api/v1/media-type',
    memberType: '/umbraco/management/api/v1/member-type',
    memberTypeFolder: '/umbraco/management/api/v1/member-type/folder',
    mediaTypeFolder: '/umbraco/management/api/v1/media-type/folder',
    member: '/umbraco/management/api/v1/member',
    memberGroup: '/umbraco/management/api/v1/member-group',
    partialView: '/umbraco/management/api/v1/partial-view',
    partialViewFolder: '/umbraco/management/api/v1/partial-view/folder',
    script: '/umbraco/management/api/v1/script',
    scriptFolder: '/umbraco/management/api/v1/script/folder',
    stylesheet: '/umbraco/management/api/v1/stylesheet',
    stylesheetFolder: '/umbraco/management/api/v1/stylesheet/folder',
    template: '/umbraco/management/api/v1/template',
    user: '/umbraco/management/api/v1/user',
    userGroup: '/umbraco/management/api/v1/user-group',
    webhook: '/umbraco/management/api/v1/webhook',
    recycleBinDocument: '/umbraco/management/api/v1/recycle-bin/document',
    recycleBinMedia: '/umbraco/management/api/v1/recycle-bin/media',
    recycleBinElement: '/umbraco/management/api/v1/recycle-bin/element',
    domains: '/domains',
    notifications: '/notifications',
    currentUser: '/umbraco/management/api/v1/user/current',
    currentUserConfiguration: '/umbraco/management/api/v1/user/current/configuration',
    backOfficeLogin: '/umbraco/management/api/v1/security/back-office/login',
    backOfficeSignOut: '/umbraco/management/api/v1/security/back-office/signout',
    backOfficeKeepAlive: '/umbraco/management/api/v1/security/back-office/keep-alive',
    installSetup: '/umbraco/management/api/v1/install/setup',
    documentSearch: '/umbraco/management/api/v1/item/document/search',
    mediaSearch: '/umbraco/management/api/v1/item/media/search',
    memberSearch: '/umbraco/management/api/v1/item/member/search',
    memberFilter: '/umbraco/management/api/v1/filter/member',
    elementSearch: '/umbraco/management/api/v1/item/element/search',
    element: '/umbraco/management/api/v1/element',
    elementFolder: '/umbraco/management/api/v1/element/folder',
    treeElementRoot: '/umbraco/management/api/v1/tree/element/root',
    treeElementChildren: '/umbraco/management/api/v1/tree/element/children',
    currentUserProfile: '/umbraco/management/api/v1/user/current/profile',
    currentUserAvatar: '/umbraco/management/api/v1/user/current/avatar',
    searchIndexes: '/umbraco/management/api/v1/search/indexes',
    searchRebuild: '/umbraco/management/api/v1/search/rebuild',
    searchQuery: '/umbraco/management/api/v1/search/search'
  }

  public static readonly userGroupDescriptionValues = {
    'Administrators': 'Users with full access to all sections and functionality',
    'Editors': 'Users with full permission to create, update and publish content',
    'Sensitive data': 'Users with the specific permission to be able to manage properties and data marked as sensitive',
    'Translators': 'Users with permission to manage dictionary entries',
    'Writers': 'Users with permission to create and update but not publish content'
  }

  public static readonly userGroupElementPermissionsSettings = {
    0: ['Read', 'Allow access to read an element', 'Umb.Element.Read'],
    1: ['Create', 'Allow access to create an element', 'Umb.Element.Create'],
    2: ['Delete', 'Allow access to delete an element', 'Umb.Element.Delete'],
    3: ['Publish', 'Allow access to publish an element', 'Umb.Element.Publish'],
    4: ['Unpublish', 'Allow access to unpublish an element', 'Umb.Element.Unpublish'],
    5: ['Update', 'Allow access to save an element', 'Umb.Element.Update'],
    6: ['Duplicate', 'Allow access to duplicate an element', 'Umb.Element.Duplicate'],
    7: ['Move', 'Allow access to move an element', 'Umb.Element.Move'],
    8: ['Rollback', 'Allow access to rollback an element to a previous state', 'Umb.Element.Rollback']
  }

  public static readonly userGroupElementFolderPermissionsSettings = {
    0: ['Read', 'Allow access to read an element folder', 'Umb.ElementContainer.Read'],
    1: ['Create', 'Allow access to create an element folder', 'Umb.ElementContainer.Create'],
    2: ['Delete', 'Allow access to delete an element folder', 'Umb.ElementContainer.Delete'],
    3: ['Update', 'Allow access to save an element folder', 'Umb.ElementContainer.Update'],
    4: ['Move', 'Allow access to move an element folder', 'Umb.ElementContainer.Move']
  }

  public static readonly healthCheckMessages = {
    imagingHMACSecretKeyIsNotConfigured: 'No HMAC secret key is configured for image URL signing. It is recommended to set Umbraco:CMS:Imaging:HMACSecretKey to prevent unauthorized image manipulation requests.',
    imagingHMACSecretKeyIsConfigured: 'The HMAC secret key for image URL signing is configured'
  }

  public static readonly loginErrorMessages = {
    lockedAccount: 'Your account has been locked out. Please try again later.',
    invalidCredentials: "Oops! We couldn't log you in. Please check your credentials and try again.",
    emptyEmail: 'Please fill in an email',
    emptyPassword: 'Please fill in a password'
  }

  public static readonly forgottenPasswordMessages = {
    confirmation: 'We sent an email with password reset instructions, if the email address matches a registered user.',
    notFoundUserError: 'The specified user was not found.'
  }

  public static readonly auditTrailMessages = {
    contentSaved: 'Content saved',
    contentSavedAndPublished: 'Content saved and Published',
    contentUnpublished: 'Content unpublished',
    contentMoved: 'Content moved',
    contentCopied: 'Content copied',
    contentDeleted: 'Content deleted',
    contentRolledBack: 'Content rolled back',
    contentSorted: 'Sort child items performed by user',
    elementSaved: 'Element saved',
    elementSavedAndPublished: 'Element saved and published',
    elementUnpublished: 'Element unpublished',
    elementMoved: 'Element moved',
    elementCopied: 'Element copied',
    elementDeleted: 'Element deleted',
    elementRolledBack: 'Element rolled back'
  }

  public static readonly auditTrailTypes = {
    save: 'Save',
    delete: 'Delete',
    move: 'Move',
    sort: 'Sort',
    publish: 'Publish',
    rollback: 'Rollback',
    copy: 'Copy',
    unpublish: 'Unpublish'
  }

  public static readonly documentUrlInfoMessages = {
    cannotBeRouted: 'This document is published but its URL cannot be routed'
  }

  public static readonly elementTypeChangeMessages = {
    elementHasContent: 'Cannot change to document type because content has already been created with this element type.',
    documentHasContent: 'Cannot change to element type because content has already been created with this document type.',
    elementUsedInBlockEditor: 'Cannot change to document type because this element type is used in the configuration of a data type.',
  }
}
