import { expect, Locator, Page, Response } from "@playwright/test";
import { ConstantHelper } from "./ConstantHelper";
import { BasePage } from "./BasePage";

export class UiBaseLocators extends BasePage {
  // Core Action Buttons
  public readonly saveBtn: Locator;
  public readonly submitBtn: Locator;
  public readonly confirmBtn: Locator;
  public readonly chooseBtn: Locator;
  public readonly chooseModalBtn: Locator;
  public readonly chooseModalLink: Locator;
  public readonly createBtn: Locator;
  public readonly addBtn: Locator;
  public readonly updateBtn: Locator;
  public readonly changeBtn: Locator;
  public readonly replaceBtn: Locator;
  public readonly deleteBtn: Locator;
  public readonly deleteExactBtn: Locator;
  public readonly removeExactBtn: Locator;
  public readonly insertBtn: Locator;
  public readonly renameBtn: Locator;
  public readonly reloadBtn: Locator;
  public readonly reloadChildrenBtn: Locator;
  public readonly restoreBtn: Locator;
  public readonly disableBtn: Locator;
  public readonly enableBtn: Locator;
  public readonly actionBtn: Locator;
  public readonly nextBtn: Locator;
  public readonly copyBtn: Locator;

  // Confirmation Buttons
  public readonly confirmToDeleteBtn: Locator;
  public readonly confirmCreateFolderBtn: Locator;
  public readonly confirmToRemoveBtn: Locator;
  public readonly confirmToSubmitBtn: Locator;
  public readonly confirmDisableBtn: Locator;
  public readonly confirmEnableBtn: Locator;
  public readonly confirmRenameBtn: Locator;
  public readonly confirmTrashBtn: Locator;

  // Folder Management
  public readonly createFolderBtn: Locator;
  public readonly folderNameTxt: Locator;
  public readonly folderBtn: Locator;
  public readonly newFolderThreeDotsBtn: Locator;
  public readonly renameFolderThreeDotsBtn: Locator;
  public readonly renameFolderBtn: Locator;
  public readonly updateFolderBtn: Locator;
  public readonly deleteFolderThreeDotsBtn: Locator;

  // Navigation & Menu
  public readonly breadcrumbBtn: Locator;
  public readonly leftArrowBtn: Locator;
  public readonly caretBtn: Locator;
  public readonly modalCaretBtn: Locator;
  public readonly backOfficeHeader: Locator;
  public readonly backOfficeMain: Locator;
  public readonly sectionLinks: Locator;
  public readonly activeSectionLink: Locator;
  public readonly sectionSidebar: Locator;
  public readonly menuItem: Locator;
  public readonly actionsMenuContainer: Locator;
  public readonly treeItem: Locator;

  // Three Dots Menu Buttons
  public readonly createThreeDotsBtn: Locator;
  public readonly renameThreeDotsBtn: Locator;
  public readonly deleteThreeDotsBtn: Locator;

  // Modal & Container
  public readonly sidebarModal: Locator;
  public readonly sidebarSaveBtn: Locator;
  public readonly openedModal: Locator;
  public readonly container: Locator;
  public readonly containerChooseBtn: Locator;
  public readonly backofficeModalContainer: Locator;
  public readonly containerSaveAndPublishBtn: Locator;
  public readonly createModalBtn: Locator;
  public readonly copyModalBtn: Locator;
  public readonly restoreModalBtn: Locator;

  // Document Type & Property Editor
  public readonly documentTypeNode: Locator;
  public readonly propertyNameTxt: Locator;
  public readonly selectPropertyEditorBtn: Locator;
  public readonly editorSettingsBtn: Locator;
  public readonly enterPropertyEditorDescriptionTxt: Locator;
  public readonly property: Locator;
  public readonly addPropertyBtn: Locator;
  public readonly labelAboveBtn: Locator;
  public readonly propertyEditorReplaceBtn: Locator;

  // Group & Tab Management
  public readonly addGroupBtn: Locator;
  public readonly groupLabel: Locator;
  public readonly typeGroups: Locator;
  public readonly addTabBtn: Locator;
  public readonly unnamedTabTxt: Locator;
  public readonly structureTabBtn: Locator;

  // Validation & Mandatory
  public readonly mandatoryToggle: Locator;
  public readonly validation: Locator;
  public readonly regexTxt: Locator;
  public readonly regexMessageTxt: Locator;
  public readonly validationMessage: Locator;

  // Composition & Structure
  public readonly compositionsBtn: Locator;
  private readonly contentTypeDesignEditorTab: Locator;
  public readonly allowAtRootBtn: Locator;
  public readonly allowedChildNodesModal: Locator;
  public readonly addCollectionBtn: Locator;
  public readonly allowInLibraryBtn: Locator;

  // Reorder
  public readonly iAmDoneReorderingBtn: Locator;
  public readonly reorderBtn: Locator;

  // Query Builder
  public readonly queryBuilderBtn: Locator;
  public readonly queryBuilderOrderedBy: Locator;
  public readonly queryBuilderCreateDate: Locator;
  public readonly queryBuilderShowCode: Locator;
  public readonly wherePropertyAliasBtn: Locator;
  public readonly whereOperatorBtn: Locator;
  public readonly whereConstrainValueTxt: Locator;
  public readonly orderByPropertyAliasBtn: Locator;
  public readonly ascendingBtn: Locator;
  public readonly chooseRootContentBtn: Locator;
  public readonly returnedItemsCount: Locator;
  public readonly queryResults: Locator;

  // Insert & Template
  public readonly insertValueBtn: Locator;
  public readonly insertPartialViewBtn: Locator;
  public readonly insertDictionaryItemBtn: Locator;
  public readonly chooseFieldDropDown: Locator;
  public readonly systemFieldsOption: Locator;
  public readonly chooseFieldValueDropDown: Locator;
  public readonly breadcrumbsTemplateModal: Locator;
  public readonly pageFieldBuilderSubmitBtn: Locator;

  // Rename
  public readonly newNameTxt: Locator;
  public readonly renameModalBtn: Locator;

  // State & Notification
  public readonly successState: Locator;
  public readonly successStateIcon: Locator;
  public readonly failedStateButton: Locator;
  public readonly successNotification: Locator;
  public readonly errorNotification: Locator;

  // Search & Filter
  public readonly typeToFilterSearchTxt: Locator;
  public readonly filterChooseBtn: Locator;
  public readonly searchTxt: Locator;

  // Text Input
  public readonly textAreaInputArea: Locator;
  public readonly enterAName: Locator;
  public readonly descriptionBtn: Locator;
  public readonly enterDescriptionTxt: Locator;
  public readonly aliasLockBtn: Locator;
  public readonly aliasNameTxt: Locator;

  // Icon
  public readonly iconBtn: Locator;
  public readonly iconPickerModal: Locator;
  public readonly iconPickerSearchTxt: Locator;

  // Create Link
  public readonly createLink: Locator;

  // Recycle Bin
  public readonly recycleBinBtn: Locator;
  public readonly recycleBinMenuItem: Locator;
  public readonly recycleBinMenuItemCaretBtn: Locator;

  // View Options
  public readonly gridBtn: Locator;
  public readonly listBtn: Locator;
  public readonly viewBundleBtn: Locator;

  // Media
  public readonly mediaCardItems: Locator;
  public readonly mediaPickerModalSubmitBtn: Locator;
  public readonly mediaCaptionAltTextModalSubmitBtn: Locator;
  public readonly mediaCaptionAltTextModalPreviewImg: Locator;
  public readonly clickToUploadBtn: Locator;
  public readonly inputDropzone: Locator;
  public readonly imageCropperField: Locator;
  public readonly inputUploadFileName: Locator;
  public readonly chooseMediaInputBtn: Locator;

  // Embedded Media
  public readonly embeddedMediaModal: Locator;
  public readonly embeddedURLTxt: Locator;
  public readonly embeddedRetrieveBtn: Locator;
  public readonly embeddedMediaModalConfirmBtn: Locator;
  public readonly embeddedPreview: Locator;

  // Document & Content
  public readonly chooseDocumentInputBtn: Locator;
  public readonly createDocumentBlueprintBtn: Locator;
  public readonly createDocumentBlueprintModal: Locator;
  public readonly createNewDocumentBlueprintBtn: Locator;

  // User
  public readonly currentUserHeaderApp: Locator;
  public readonly currentUserAvatarBtn: Locator;
  public readonly currentUserModal: Locator;
  public readonly newPasswordTxt: Locator;
  public readonly confirmPasswordTxt: Locator;
  public readonly currentPasswordTxt: Locator;
  public readonly changePhotoBtn: Locator;
  public readonly removePhotoBtn: Locator;
  public readonly languageBtn: Locator;
  public readonly uiCultureInput: Locator;

  // Collection & Table
  public readonly collectionTreeItemTableRow: Locator;
  public readonly createActionButtonCollection: Locator;
  public readonly createActionBtn: Locator;
  public readonly createActionExpandSymbol: Locator;
  public readonly createOptionActionListModal: Locator;
  public readonly clearSelectionBtn: Locator;
  public readonly collectionSelectionActions: Locator;

  // Reference & Entity
  public readonly confirmActionModalEntityReferences: Locator;
  public readonly referenceHeadline: Locator;
  public readonly entityItemRef: Locator;
  public readonly viewDependentItemsBtn: Locator;
  public readonly viewReferencedDescendantsBtn: Locator;
  public readonly entityReferencesModal: Locator;
  public readonly entityReferencesModalCloseBtn: Locator;
  public readonly entityItem: Locator;

  // Workspace & Action
  public readonly workspaceAction: Locator;
  public readonly workspaceActionMenuBtn: Locator;
  public readonly workspaceNameTxt: Locator;
  public readonly entityAction: Locator;
  public readonly openEntityAction: Locator;

  // Pagination
  public readonly firstPaginationBtn: Locator;
  public readonly nextPaginationBtn: Locator;

  // Editor
  public readonly monacoEditor: Locator;

  // Loader
  public readonly uiLoader: Locator;

  // Block
  public readonly blockTypeCard: Locator;

  // User & User Group
  public readonly allowAccessToAllElementsBtn: Locator;
  public readonly elementStartNode: Locator;
  public readonly allowAccessToAllDocumentBlueprintsBtn: Locator;
  public readonly documentBlueprintStartNode: Locator;

  constructor(page: Page) {
    super(page);

    // Core Action Buttons
    this.saveBtn = page.getByLabel("Save", { exact: true });
    this.submitBtn = page.getByLabel("Submit");
    this.confirmBtn = page.getByLabel("Confirm");
    // The element/entity pickers render two "Choose" controls (a modal-opening link and a button)
    // with the same accessible name; .first() keeps this unambiguous (a no-op for single-Choose pickers).
    this.chooseBtn = page.getByLabel("Choose", { exact: true }).first();
    // The tree-picker modal's primary confirm button is labelled by its action: "Choose" for entity
    // pickers, "Move" for a move, "Copy" for a duplicate. Match any so one helper covers all three.
    this.chooseModalBtn = page
      .locator("uui-modal-sidebar")
      .locator('[look="primary"]')
      .getByLabel(/^(Choose|Move|Copy)$/);
    // The element/entity picker renders both a "Choose" link (opens the tree-picker modal) and a button;
    // target the link specifically so the shared chooseModalBtn's strict-mode match isn't tripped.
    this.chooseModalLink = page.getByRole("link", { name: "Choose", exact: true });
    this.createBtn = page.getByRole("button", { name: /^Create(…)?$/ });
    this.addBtn = page.getByRole("button", { name: "Add", exact: true });
    this.updateBtn = page.getByLabel("Update");
    this.changeBtn = page.getByLabel("Change", { exact: true });
    this.replaceBtn = page.getByLabel("Replace", { exact: true });
    this.deleteBtn = page.getByRole("button", { name: /^Delete(…)?$/ });
    this.deleteExactBtn = page.getByRole("button", {
      name: "Delete",
      exact: true,
    });
    this.removeExactBtn = page.getByLabel("Remove", { exact: true });
    this.insertBtn = page
      .locator("uui-box uui-button")
      .filter({ hasText: "Insert" });
    this.renameBtn = page.getByRole("button", { name: /^Rename(…)?$/ });
    this.reloadBtn = page.getByRole("button", { name: "Reload", exact: true });
    this.reloadChildrenBtn = page.getByRole("button", {
      name: "Reload children",
    });
    this.restoreBtn = page.getByLabel("Restore", { exact: true });
    this.disableBtn = page.getByLabel("Disable", { exact: true });
    this.enableBtn = page.getByLabel("Enable");
    this.actionBtn = page.getByTestId("workspace:action-menu-button");
    this.nextBtn = page.getByLabel("Next");
    this.copyBtn = page.getByLabel("Copy", { exact: true });

    // Confirmation Buttons
    this.confirmToDeleteBtn = page.locator("#confirm").getByLabel("Delete");
    this.confirmCreateFolderBtn = page
      .locator("#confirm")
      .getByLabel("Create Folder");
    this.confirmToRemoveBtn = page.locator("#confirm").getByLabel("Remove");
    this.confirmToSubmitBtn = page.locator("#confirm").getByLabel("Submit");
    this.confirmDisableBtn = page.locator("#confirm").getByLabel("Disable");
    this.confirmEnableBtn = page.locator("#confirm").getByLabel("Enable");
    this.confirmRenameBtn = page.locator("#confirm").getByLabel("Rename");
    this.confirmTrashBtn = page.locator("#confirm").getByLabel("Trash");

    // Folder Management
    this.createFolderBtn = page.getByLabel("Create folder");
    this.folderNameTxt = page.getByLabel("Enter a folder name");
    this.folderBtn = page
      .locator("umb-entity-create-option-action-list-modal")
      .locator("umb-ref-item", { hasText: "Folder" });
    this.newFolderThreeDotsBtn = page.getByLabel("New Folder…");
    this.renameFolderThreeDotsBtn = page.getByRole("button", {
      name: "Rename folder…",
    });
    this.renameFolderBtn = page.getByLabel("Rename folder");
    this.updateFolderBtn = page.getByLabel("Update folder");
    this.deleteFolderThreeDotsBtn = page
      .locator("#action-modal")
      .getByLabel("Delete Folder...");

    // Navigation & Menu
    this.breadcrumbBtn = page.getByLabel("Breadcrumb");
    this.leftArrowBtn = page.locator('[name="icon-arrow-left"] svg');
    this.caretBtn = page.locator("#caret-button");
    this.modalCaretBtn = page
      .locator("uui-modal-sidebar")
      .locator("#caret-button");
    this.backOfficeHeader = page.locator("umb-backoffice-header");
    this.backOfficeMain = page.locator("umb-backoffice-main");
    this.sectionLinks = page.getByTestId("section-links");
    this.activeSectionLink = this.sectionLinks.locator("[active]");
    this.sectionSidebar = page.locator("umb-section-sidebar");
    this.menuItem = page.locator("uui-menu-item");
    this.actionsMenuContainer = page.locator("uui-scroll-container");
    this.treeItem = page.locator("umb-tree-item");

    // Three Dots Menu Buttons
    this.createThreeDotsBtn = page.getByText("Create…", { exact: true });
    this.renameThreeDotsBtn = page.getByLabel("Rename…", { exact: true });
    this.deleteThreeDotsBtn = page.getByLabel("Delete…");

    // Modal & Container
    this.sidebarModal = page.locator("uui-modal-sidebar");
    this.sidebarSaveBtn = this.sidebarModal.getByLabel("Save", { exact: true });
    this.openedModal = page.locator("uui-modal-container[backdrop]");
    this.container = page.locator("#container");
    // Like chooseModalBtn: the confirm button in a #container picker is labelled by its action -
    // "Choose" for a destination picker, "Move"/"Copy" for a move/duplicate. Match any of them.
    this.containerChooseBtn = page.locator("#container").getByLabel(/^(Choose|Move|Copy)$/);
    this.backofficeModalContainer = page.locator('umb-backoffice-modal-container');
    this.containerSaveAndPublishBtn = page
      .locator("#container")
      .getByLabel("Save and Publish");
    this.createModalBtn = this.sidebarModal.getByLabel("Create", {
      exact: true,
    });
    this.copyModalBtn = this.sidebarModal.getByLabel("Copy", { exact: true });
    this.restoreModalBtn = this.sidebarModal.getByLabel("Restore", { exact: true });

    // Document Type & Property Editor
    this.documentTypeNode = page.locator("uui-ref-node-document-type");
    this.propertyNameTxt = page
      .getByTestId("input:propertytype-name")
      .locator("#input")
      .first();
    this.selectPropertyEditorBtn = page.getByLabel("Select Property Editor");
    this.editorSettingsBtn = page.getByLabel("Editor settings");
    this.enterPropertyEditorDescriptionTxt = page
      .locator("uui-modal-sidebar")
      .getByTestId("input:propertytype-description")
      .locator("#textarea");
    this.propertyEditorReplaceBtn = page.locator('[label="Property editor"]').getByLabel('Replace', { exact: true });
    this.property = page.locator("umb-property");
    this.addPropertyBtn = page.getByLabel("Add property", { exact: true });
    this.labelAboveBtn = page
      .locator(".appearance-option")
      .filter({ hasText: "Label above" });

    // Group & Tab Management
    this.addGroupBtn = page.getByLabel("Add group", { exact: true });
    this.groupLabel = page.getByLabel("Group", { exact: true });
    this.typeGroups = page.locator("umb-content-type-design-editor-group");
    this.addTabBtn = page.getByTestId("add-tab-button");
    this.unnamedTabTxt = page
      .getByTestId("tab:")
      .getByTestId("tab:name-input")
      .locator("#input");
    this.structureTabBtn = page
      .locator("uui-tab")
      .filter({ hasText: "Structure" })
      .locator("svg");

    // Validation & Mandatory
    this.mandatoryToggle = page.locator("#mandatory #toggle");
    this.validation = page.locator("#native");
    this.regexTxt = page.locator('input[name="pattern"]');
    this.regexMessageTxt = page.locator('textarea[name="pattern-message"]');
    this.validationMessage = page
      .locator("umb-form-validation-message")
      .locator("#messages");

    // Composition & Structure
    this.compositionsBtn = page.getByTestId("edit-compositions");
    this.contentTypeDesignEditorTab = page.locator("umb-content-type-design-editor-tab").first();
    this.allowAtRootBtn = page
      .locator("label")
      .filter({ hasText: "Allow at root" });
    this.allowedChildNodesModal = page.locator("umb-tree-picker-modal");
    this.addCollectionBtn = page.locator(
      "umb-input-content-type-collection-configuration #create-button",
    );
    this.allowInLibraryBtn = page.locator("label").filter({ hasText: "Allow in library" });

    // Reorder
    this.iAmDoneReorderingBtn = page.getByLabel("I am done reordering");
    this.reorderBtn = page.getByLabel("Reorder");

    // Query Builder
    this.queryBuilderBtn = page.locator("#query-builder-button");
    this.queryBuilderOrderedBy = page
      .locator("#property-alias-dropdown")
      .getByLabel("Property alias");
    this.queryBuilderCreateDate = page
      .locator("#property-alias-dropdown")
      .getByText("CreateDate")
      .locator("..");
    this.queryBuilderShowCode = page.locator("umb-code-block");
    this.wherePropertyAliasBtn = page.locator("#property-alias-dropdown");
    this.whereOperatorBtn = page.locator("#operator-dropdown");
    this.whereConstrainValueTxt = page.getByLabel("constrain value");
    this.orderByPropertyAliasBtn = page.locator("#sort-dropdown");
    this.ascendingBtn = page.locator('[key="template_ascending"]');
    this.chooseRootContentBtn = page.getByLabel("Choose root document");
    this.returnedItemsCount = page.locator("#results-count");
    this.queryResults = page.locator(".query-results");

    // Insert & Template
    this.insertValueBtn = page
      .locator("uui-card")
      .filter({ has: page.locator('[key="template_insertPageField"]') });
    this.insertPartialViewBtn = page
      .locator("uui-card")
      .filter({ has: page.locator('[key="template_insertPartialView"]') });
    this.insertDictionaryItemBtn = page.locator('uui-card[label="Dictionary item"]');
    this.chooseFieldDropDown = page.locator("#preview #expand-symbol-wrapper");
    this.systemFieldsOption = page.getByText("System fields");
    this.chooseFieldValueDropDown = page.locator(
      "#value #expand-symbol-wrapper",
    );
    this.breadcrumbsTemplateModal = page
      .locator("uui-modal-sidebar")
      .locator("umb-template-workspace-editor uui-breadcrumbs");
    this.pageFieldBuilderSubmitBtn = page.locator('umb-templating-page-field-builder-modal').getByRole('button', {name: 'Submit'});

    // Rename
    this.newNameTxt = page.getByRole("textbox", { name: "Enter new name..." });
    this.renameModalBtn = page.locator("umb-rename-modal").getByLabel("Rename");

    // State & Notification
    this.successState = page.locator('[state="success"]');
    this.successStateIcon = page.locator('[state="success"]').locator("#state");
    this.failedStateButton = page.locator('uui-button[state="failed"]');
    this.successNotification = page.locator(
      'uui-toast-notification[open][color="positive"]',
    );
    this.errorNotification = page.locator(
      'uui-toast-notification[open][color="danger"]',
    );

    // Search & Filter
    this.typeToFilterSearchTxt = page.locator('[type="search"] #input');
    this.filterChooseBtn = page.locator("button").filter({ hasText: "Choose" });
    this.searchTxt = this.page
      .locator("umb-collection-filter-field")
      .locator("#input");

    // Text Input
    this.textAreaInputArea = page.locator("textarea.ime-text-area");
    this.enterAName = page.getByLabel("Enter a name...", { exact: true });
    this.descriptionBtn = page.getByLabel("Description");
    this.enterDescriptionTxt = page.getByLabel("Enter a description...");
    this.aliasLockBtn = page.locator("#name").getByLabel("Unlock input");
    this.aliasNameTxt = page.locator("#name").getByLabel("alias");

    // Icon
    this.iconBtn = page.getByLabel("icon");
    this.iconPickerModal = page.locator("umb-icon-picker-modal");
    this.iconPickerSearchTxt = this.iconPickerModal.locator("#search #input");

    // Create Link
    this.createLink = page.getByRole("link", { name: "Create", exact: true });

    // Recycle Bin
    this.recycleBinBtn = page.getByLabel("Recycle Bin", { exact: true });
    this.recycleBinMenuItem = page.locator(
      'uui-menu-item[label="Recycle Bin"]',
    );
    this.recycleBinMenuItemCaretBtn = page
      .locator('uui-menu-item[label="Recycle Bin"]')
      .locator("#caret-button");

    // View Options
    // The alias suffix (Grid/Table) is stable across entity types, but the entity segment isn't
    // (e.g. Umb.CollectionView.Document.Grid vs Umb.CollectionView.Media.Grid), so match on suffix only.
    this.gridBtn = page.locator('[data-mark^="collection:switch-view:"][data-mark$=".Grid"]');
    this.listBtn = page.locator('[data-mark^="collection:switch-view:"][data-mark$=".Table"]');
    this.viewBundleBtn = page.locator('[data-mark="collection:switch-view"]');

    // Media
    this.mediaCardItems = page.locator("uui-card-media");
    this.mediaPickerModalSubmitBtn = page
      .locator("umb-media-picker-modal")
      .getByLabel("Submit");
    this.mediaCaptionAltTextModalSubmitBtn = page
      .locator("umb-media-caption-alt-text-modal")
      .getByLabel("Submit");
    this.mediaCaptionAltTextModalPreviewImg = page.locator(
      "umb-media-caption-alt-text-modal #mainobject img",
    );
    this.clickToUploadBtn = page
      .locator("#splitViews")
      .getByRole("button", { name: "Click to upload" });
    this.inputDropzone = page.locator("umb-input-dropzone");
    this.imageCropperField = page.locator("umb-image-cropper-field");
    this.inputUploadFileName = page
      .locator("umb-input-upload-field")
      .locator("#file-name");
    this.chooseMediaInputBtn = page
      .locator("umb-input-media")
      .getByLabel("Choose");

    // Embedded Media
    this.embeddedMediaModal = page.locator("umb-embedded-media-modal");
    this.embeddedURLTxt = page
      .locator("umb-embedded-media-modal")
      .locator('[label="URL"] #input');
    this.embeddedRetrieveBtn = page
      .locator("umb-embedded-media-modal")
      .locator('[label="Retrieve"]');
    this.embeddedMediaModalConfirmBtn = page
      .locator("umb-embedded-media-modal")
      .getByLabel("Confirm");
    this.embeddedPreview = page
      .locator("umb-embedded-media-modal")
      .locator('[label="Preview"]');

    // Document & Content
    this.chooseDocumentInputBtn = page
      .locator("umb-input-document")
      .getByLabel("Choose");
    this.createDocumentBlueprintBtn = page.getByLabel(
      /^Create Document Blueprint(…)?$/,
    );
    this.createDocumentBlueprintModal = page.locator(
      "umb-entity-create-option-action-list-modal",
    );
    this.createNewDocumentBlueprintBtn = page
      .locator("umb-entity-create-option-action-list-modal")
      .locator("umb-ref-item", { hasText: "Document Blueprint for" });

    // User
    this.currentUserHeaderApp = page.getByTestId("header-app:Umb.HeaderApp.CurrentUser");
    this.currentUserAvatarBtn = this.currentUserHeaderApp.locator("uui-avatar");
    this.currentUserModal = page.locator("umb-current-user-modal");
    this.currentPasswordTxt = page.locator('input[name="oldPassword"]');
    this.newPasswordTxt = page.locator('input[name="newPassword"]');
    this.confirmPasswordTxt = page.locator('input[name="confirmPassword"]');
    this.changePhotoBtn = page.getByLabel('Change photo');
    this.removePhotoBtn = page.getByLabel('Remove photo');
    this.languageBtn = page.locator('[label="UI Culture"] select');
    this.uiCultureInput = page.locator('umb-ui-culture-input');

    // Collection & Table
    this.collectionTreeItemTableRow = page.locator(
      "umb-collection-workspace-view umb-table uui-table-row",
    );
    this.createActionButtonCollection = page.locator(
      "umb-collection-create-action-button",
    );
    this.createActionBtn = page
      .locator("umb-collection-create-action-button")
      .locator('[label="Create"]');
    this.createActionExpandSymbol = page
      .locator("umb-collection-create-action-button")
      .locator("uui-symbol-expand");
    this.createOptionActionListModal = page.locator(
      "umb-entity-create-option-action-list-modal",
    );
    this.clearSelectionBtn = page.locator('umb-collection-selection-actions').getByLabel('Clear selection');
    this.collectionSelectionActions = page.locator('umb-collection-selection-actions');

    // Reference & Entity
    this.confirmActionModalEntityReferences = page.locator(
      "umb-confirm-action-modal-entity-references,umb-confirm-bulk-action-modal-entity-references",
    );
    // Single-entity confirm dialogs summarise references behind a "View items that depend on this…" button that
    // opens umb-entity-references-modal; bulk dialogs and the workspace info app still list them inline.
    this.entityReferencesModal = page.locator('umb-entity-references-modal');
    // Target the uui-button host: its inner native button sits behind the slotted label, which intercepts clicks.
    this.viewDependentItemsBtn = page.locator('umb-entity-references-summary uui-button').filter({hasText: 'View items that depend on this'});
    this.viewReferencedDescendantsBtn = page.locator('umb-entity-references-summary uui-button').filter({hasText: 'View referenced descendants'});
    this.entityReferencesModalCloseBtn = this.entityReferencesModal.getByLabel('Close');
    this.entityItemRef = page.locator('umb-confirm-action-modal-entity-references,umb-confirm-bulk-action-modal-entity-references,umb-entity-references-workspace-info-app,umb-entity-references-modal').locator('uui-ref-list').first().getByTestId('entity-item-ref');
    this.referenceHeadline = page
      .locator(
        'umb-confirm-action-modal-entity-references #reference-headline, umb-confirm-bulk-action-modal-entity-references #reference-headline, umb-entity-references-modal umb-localize[key="references_labelDependsOnThis"], umb-entity-references-modal umb-localize[key="references_labelDependentDescendants"]',
      )
      .first();
    this.entityItem = page.locator("umb-entity-item-ref");

    // Workspace & Action
    this.workspaceAction = page.locator("umb-workspace-action");
    this.workspaceActionMenuBtn = page.getByTestId(
      "workspace:action-menu-button",
    );
    this.workspaceNameTxt = page.locator("#name-input #input");
    this.entityAction = page.locator(
      "umb-entity-action-list umb-entity-action",
    );
    this.openEntityAction = page
      .locator("#action-modal[open]")
      .locator(page.locator("umb-entity-action-list umb-entity-action"));

    // Pagination
    this.firstPaginationBtn = page
      .locator("umb-collection-pagination")
      .getByLabel("First");
    this.nextPaginationBtn = page
      .locator("umb-collection-pagination")
      .getByLabel("Next");

    // Editor
    this.monacoEditor = page.locator(".monaco-editor");

    // Loader (excludes the global app-level loader at #loader)
    this.uiLoader = page.locator(
      "uui-loader:not([data-mark='app-router-loader'])",
    );

    // Block
    this.blockTypeCard = page.locator("umb-block-type-card");

    // User & User Group
    this.allowAccessToAllElementsBtn = page.getByText('Allow access to all elements');
    this.elementStartNode = page.locator('[label="Select element start node"]').locator('umb-input-entity-data');
    this.allowAccessToAllDocumentBlueprintsBtn = page.getByText('Allow access to all document blueprints');
    this.documentBlueprintStartNode = page.locator('umb-input-document-blueprint');
  }

  // Helper Methods
  getMenuItemByLabel(name: string): Locator {
    return this.page.locator(`uui-menu-item[label="${name}"]`);
  }

  // Actions Menu Methods
  async clickActionsMenuForNameInSectionSidebar(name: string) {
    await this.sectionSidebar.locator('[label="' + name + '"]').hover();
    await this.click(
      this.sectionSidebar
        .locator('[label="' + name + '"] >> [label="Open actions menu"]')
        .first(),
    );
  }

  async clickActionsMenuForName(name: string) {
    const menuItem = this.getMenuItemByLabel(name);
    await this.page.waitForTimeout(ConstantHelper.wait.medium);
    const menuItemFirstLocator = menuItem.locator("#menu-item").first();
    const actionModalLocator = menuItem.locator("#action-modal").first();
    await this.hover(menuItemFirstLocator, { force: true });
    await this.click(actionModalLocator, { force: true });
  }

  async isActionsMenuForNameVisible(name: string, isVisible = true) {
    const menuItems = this.getMenuItemByLabel(name);
    await this.click(menuItems.first());
    await this.isAnyVisible(menuItems.locator("#action-modal"), isVisible);
  }

  // Caret Button Methods
  async clickCaretButtonForName(name: string) {
    await this.isCaretButtonWithNameVisible(name);
    await this.click(
      this.getMenuItemByLabel(name).locator("#caret-button").first(),
    );
  }

  async isCaretButtonWithNameVisible(name: string, isVisible = true) {
    const caretButton = this.getMenuItemByLabel(name)
      .locator("#caret-button")
      .first();
    await this.isVisible(caretButton, isVisible);
  }

  async clickCaretButton() {
    await this.click(this.caretBtn);
  }

  /** @param isInModal - @deprecated use {@link clickModalCaretButtonForName} instead; kept for backwards compatibility. */
  async openCaretButtonForName(name: string, isInModal: boolean = false) {
    if (isInModal) {
      await this.clickModalCaretButtonForName(name);
      return;
    }
    const menuItem = this.getMenuItemByLabel(name).first();
    await this.waitForVisible(menuItem, ConstantHelper.timeout.long);
    // The caret toggles, so acting on a single read can collapse a node that was still expanding.
    await expect(async () => {
      await this.clickCaretButtonIfCollapsed(menuItem);
      expect(await menuItem.getAttribute("show-children")).not.toBeNull();
    }).toPass({timeout: ConstantHelper.timeout.medium});
  }

  // A picker browses into the node rather than expanding it in place, so there is no expanded state to assert.
  async clickModalCaretButtonForName(name: string) {
    const menuItem = this.sidebarModal.locator(`uui-menu-item[label="${name}"]`).first();
    await this.waitForVisible(menuItem, ConstantHelper.timeout.long);
    await this.clickCaretButtonIfCollapsed(menuItem);
  }

  private async clickCaretButtonIfCollapsed(menuItem: Locator) {
    if (await menuItem.getAttribute("show-children") === null) {
      await this.click(menuItem.locator("#caret-button").first());
    }
  }

  // Tree Methods
  async reloadTree(treeName: string) {
    await this.isVisible(this.page.getByLabel(treeName, { exact: true }));
    await this.page.waitForTimeout(ConstantHelper.wait.short);
    await this.clickActionsMenuForName(treeName);
    await this.clickReloadChildrenActionMenuOption();
    await this.openCaretButtonForName(treeName);
  }

  /**
   * Expands a tree root and makes sure it stays expanded.
   * After a save, the Backoffice expands the tree by itself to reveal the saved item. If that happens between
   * reading `show-children` and clicking the caret, the click collapses the tree again, so retry until it is open.
   * @param treeRoot - The `uui-menu-item` of the tree root
   */
  async expandTreeRoot(treeRoot: Locator) {
    await expect(async () => {
      if ((await treeRoot.getAttribute('show-children')) === null) {
        await treeRoot.locator(this.caretBtn).first().click();
      }
      await expect(treeRoot).toHaveAttribute('show-children', {timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.long});
  }

  async isTreeItemVisible(name: string, isVisible = true) {
    await this.isAnyVisible(
      this.treeItem.locator('[label="' + name + '"]'),
      isVisible,
    );
  }

  async doesTreeItemHaveTheCorrectIcon(name: string, icon: string) {
    // Exact-label match, unlike a text-content filter which would also match ancestors.
    // Scoped to #icon-container so the item's own icon is checked, not one rendered by its children.
    return await this.isVisible(
      this.getMenuItemByLabel(name)
        .first()
        .locator("#icon-container umb-icon")
        .first()
        .and(this.page.locator(`[name="${icon}"]`)),
    );
  }

  // Core Button Click Methods
  async clickReloadButton() {
    await this.click(this.reloadBtn);
  }

  async clickReloadChildrenButton() {
    await this.click(this.reloadChildrenBtn, { force: true });
  }

  async clickSaveButton() {
    await this.click(this.saveBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async clickChooseButton() {
    await this.click(this.chooseBtn);
  }

  async clickChooseContainerButton() {
    await this.click(this.containerChooseBtn);
  }

  async clickSubmitButton() {
    await this.click(this.submitBtn);
  }

  async clickConfirmButton() {
    await this.click(this.confirmBtn);
  }

  async clickCreateButton() {
    await this.click(this.createBtn);
  }

  async clickAddButton() {
    await this.click(this.addBtn);
  }

  async clickUpdateButton() {
    await this.click(this.updateBtn);
  }

  async clickChangeButton() {
    await this.click(this.changeBtn);
  }

  async clickReplaceButton() {
    await this.click(this.replaceBtn);
  }

  async clickDeleteButton() {
    await this.click(this.deleteBtn);
  }

  async clickDeleteExactButton() {
    await this.click(this.deleteExactBtn);
  }

  async clickRemoveExactButton() {
    await this.click(this.removeExactBtn);
  }

  async clickInsertButton() {
    await this.click(this.insertBtn);
  }

  async clickRenameButton() {
    await this.click(this.renameBtn);
  }

  async clickRestoreButton() {
    await this.click(this.restoreBtn);
  }

  async clickDisableButton() {
    await this.click(this.disableBtn);
  }

  async clickEnableButton() {
    await this.click(this.enableBtn);
  }

  async clickActionButton() {
    // Sometimes this button is clicked before it is visible, resulting in flaky tests
    await this.waitForTimeout(ConstantHelper.wait.short);
    await this.click(this.actionBtn);
  }

  async clickNextButton() {
    await this.click(this.nextBtn);
  }

  async clickBreadcrumbButton() {
    await this.click(this.breadcrumbBtn);
    await this.waitForTimeout(ConstantHelper.wait.short);
  }

  async clickLeftArrowButton() {
    await this.click(this.leftArrowBtn);
  }

  async clickCopyButton() {
    await this.click(this.copyBtn);
  }

  // Confirmation Button Methods
  async clickConfirmToDeleteButton() {
    await this.click(this.confirmToDeleteBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async clickConfirmCreateFolderButton() {
    await this.submitFolderModal(this.confirmCreateFolderBtn);
  }

  async clickConfirmRemoveButton() {
    await this.click(this.confirmToRemoveBtn);
  }

  async clickConfirmToSubmitButton() {
    await this.click(this.confirmToSubmitBtn);
  }

  async clickConfirmDisableButton() {
    await this.click(this.confirmDisableBtn);
  }

  async clickConfirmEnableButton() {
    await this.click(this.confirmEnableBtn);
  }

  async clickConfirmRenameButton() {
    await this.click(this.confirmRenameBtn);
  }

  async clickConfirmTrashButton() {
    await this.click(this.confirmTrashBtn);
  }

  async clickDeleteAndConfirmButton() {
    await this.clickDeleteActionMenuOption();
    await this.clickConfirmToDeleteButton();
  }

  async isConfirmTrashButtonDisabled() {
    await this.isDisabled(this.confirmTrashBtn);
  }

  // Folder Methods
  async clickCreateFolderButton() {
    await this.submitFolderModal(this.createFolderBtn);
  }

  // The folder modal loads its repository lazily and drops a submit made before that has arrived,
  // so the submit is repeated until the modal closes.
  // TODO: replace with a single click once #23789 is fixed.
  protected async submitFolderModal(submitButton: Locator) {
    await this.waitForVisible(submitButton);
    await expect(async () => {
      if (await submitButton.isVisible()) {
        await this.click(submitButton);
      }
      await expect(submitButton).toBeHidden({timeout: ConstantHelper.timeout.medium});
    }).toPass({timeout: ConstantHelper.timeout.veryLong});
  }

  async enterFolderName(folderName: string) {
    await this.enterText(this.folderNameTxt, folderName, { verify: true });
  }

  async enterRenameFolderName(folderName: string) {
    await expect(this.folderNameTxt).toBeVisible();
    await expect(this.folderNameTxt).not.toHaveValue("");
    await this.enterText(this.folderNameTxt, folderName, { verify: true });
  }

  async createFolder(folderName: string) {
    await this.clickCreateActionMenuOption();
    await this.clickNewFolderThreeDotsButton();
    await this.enterFolderName(folderName);
    await this.clickConfirmCreateFolderButton();
  }

  async deleteFolder() {
    await this.clickDeleteActionMenuOption();
    await this.clickConfirmToDeleteButton();
  }

  async clickFolderButton() {
    await this.click(this.folderBtn);
  }

  async clickNewFolderThreeDotsButton() {
    await this.click(this.newFolderThreeDotsBtn);
  }

  async clickRenameFolderThreeDotsButton() {
    await this.click(this.renameFolderThreeDotsBtn);
  }

  async clickRenameFolderButton() {
    await this.clickRenameButton();
  }

  async clickUpdateFolderButton() {
    await this.click(this.updateFolderBtn);
  }

  // Three Dots Menu Methods
  async clickCreateThreeDotsButton() {
    await this.click(this.createThreeDotsBtn);
  }

  async clickFilterChooseButton() {
    await this.click(this.filterChooseBtn);
  }

  // Read-only Workspace Methods
  async isSaveButtonEnabled(isEnabled: boolean = true) {
    const saveButton = this.page.getByTestId(/^workspace-action:.*Save$/);
    await this.isVisible(saveButton);
    if (isEnabled) {
      await expect(saveButton).not.toHaveAttribute("disabled", { timeout: ConstantHelper.timeout.medium });
    } else {
      await expect(saveButton).toHaveAttribute("disabled", { timeout: ConstantHelper.timeout.medium });
    }
  }

  async isWorkspaceNameEditable(isEditable: boolean = true) {
    await expect(this.enterAName).toBeEditable({ editable: isEditable, timeout: ConstantHelper.timeout.medium });
  }

  async isPropertyTypeEditable(name: string, isEditable: boolean = true) {
    const propertyType = this.page.getByTestId(`property-type:${name}`);
    await this.isVisible(propertyType);
    await this.isVisible(propertyType.getByTestId("action:editor-settings"), isEditable);
    await this.isVisible(propertyType.getByTestId("action:delete"), isEditable);
  }

  async isAddPropertyButtonVisible(isVisible: boolean = true) {
    await this.isVisible(this.addPropertyBtn, isVisible);
  }

  async isReadOnlyTagVisible(isVisible: boolean = true) {
    await this.isVisible(this.page.locator("#read-only-tag"), isVisible);
  }

  async isEntityDetailForbiddenVisible(isVisible: boolean = true) {
    await this.isVisible(this.page.locator("umb-entity-detail-forbidden"), isVisible);
  }

  async doesEntityDetailForbiddenHaveText(text: string) {
    await this.containsText(this.page.locator("umb-entity-detail-forbidden"), text);
  }

  // Success State Methods
  async isSuccessStateVisibleForSaveButton(isVisible: boolean = true) {
    const regex = new RegExp(`^workspace-action:.*Save$`);
    const saveButtonLocator = this.page.getByTestId(regex);
    const saveBtn = this.workspaceAction.filter({ has: saveButtonLocator });
    await this.isVisible(
      saveBtn.locator(this.successState),
      isVisible,
      ConstantHelper.timeout.long,
    );
  }

  // timeout is overridable because the success state can follow a slow server operation (e.g. rebuilding the
  // database cache) that exceeds the default timeout under load; most callers can use the default.
  async isSuccessButtonWithTextVisible(text: string, timeout?: number) {
    return await this.isVisible(this.successState.filter({ hasText: text }), true, timeout);
  }

  async isSuccessStateIconVisible() {
    await this.isVisible(this.successStateIcon);
  }

  async isFailedStateButtonVisible() {
    await this.isVisible(this.failedStateButton);
  }

  // Notification Methods
  async isSuccessNotificationVisible(isVisible: boolean = true) {
    return await this.isVisible(
      this.successNotification.first(),
      isVisible,
      ConstantHelper.timeout.long,
    );
  }

  async doesSuccessNotificationsHaveCount(count: number) {
    await this.hasCount(this.successNotification, count);
  }

  async doesSuccessNotificationHaveText(
    text: string,
    isVisible: boolean = true,
    deleteNotification = false,
    timeout = 5000,
  ) {
    const response = await this.isVisible(
      this.successNotification.filter({ hasText: text }),
      isVisible,
      timeout,
    );
    if (deleteNotification) {
      await this.click(
        this.successNotification.filter({ hasText: text }).getByLabel("close"),
        { force: true },
      );
    }
    return response;
  }

  async isErrorNotificationVisible(isVisible: boolean = true) {
    return await this.isVisible(this.errorNotification.first(), isVisible);
  }

  async doesErrorNotificationHaveText(
    text: string,
    isVisible: boolean = true,
    deleteNotification: boolean = false,
  ) {
    const response = await this.isVisible(
      this.errorNotification.filter({ hasText: text }),
      isVisible,
    );
    if (deleteNotification) {
      await this.click(
        this.errorNotification.filter({ hasText: text }).locator("svg"),
      );
    }
    return response;
  }

  // Modal Methods
  async clickChooseModalButton() {
    await this.click(this.chooseModalBtn);
  }

  async clickCreateModalButton() {
    await this.click(this.createModalBtn);
  }

  async clickModalMenuItemWithName(name: string) {
    await this.click(
      this.openedModal.locator(`uui-menu-item[label="${name}"]`),
      { timeout: ConstantHelper.timeout.long },
    );
  }

  async isModalMenuItemWithNameDisabled(name: string) {
    await this.hasAttribute(
      this.sidebarModal.locator(`uui-menu-item[label="${name}"]`),
      "disabled",
      "",
    );
  }

  async isModalMenuItemWithNameVisible(
    name: string,
    isVisible: boolean = true,
  ) {
    await this.isVisible(
      this.sidebarModal.locator(`uui-menu-item[label="${name}"]`),
      isVisible,
    );
  }

  async clickCaretButtonForModalMenuItemWithName(name: string) {
    await this.click(this.sidebarModal.locator(`uui-menu-item[label="${name}"] #caret-button`).last());
  }

  async doesModalHaveText(text: string) {
    await this.containsText(this.openedModal, text);
  }

  async clickCopyModalButton() {
    await this.click(this.copyModalBtn);
  }

  async clickRestoreModalButton() {
    await this.click(this.restoreModalBtn);
  }

  // Container Methods
  async clickContainerSaveAndPublishButton() {
    await this.click(this.containerSaveAndPublishBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  // Navigation Methods
  async goToSection(
    sectionName: string,
    checkSections = true,
    skipReload = false,
  ) {
    if (checkSections) {
      for (let section in ConstantHelper.sections) {
        await this.isVisible(
          this.sectionLinks.getByRole("tab", {
            name: ConstantHelper.sections[section],
          }),
          true,
          ConstantHelper.timeout.navigation,
        );
      }
    } else {
      // Without the check of all sections, nothing else waits for the back office to boot.
      await this.isVisible(
        this.backOfficeHeader.getByRole("tab", { name: sectionName }),
        true,
        ConstantHelper.timeout.navigation,
      );
    }
    const alreadySelected = await this.activeSectionLink
      .getByText(sectionName)
      .isVisible();
    if (alreadySelected && !skipReload) {
      await this.page.reload();
    } else {
      await this.click(
        this.backOfficeHeader.getByRole("tab", { name: sectionName }),
      );
    }
  }

  /**
   * Opens a workspace route of the current section directly, as a bookmark would.
   * @param route - The route after `workspace/`, for example `language/create`.
   */
  async goToWorkspaceRoute(route: string) {
    const sectionUrl = this.page.url().match(/^.*?\/section\/[^/?#]+/)?.[0];
    if (!sectionUrl) {
      throw new Error(`Cannot open the workspace route '${route}' outside a section: ${this.page.url()}`);
    }
    await this.page.goto(`${sectionUrl}/workspace/${route}`);
  }

  async goToSettingsTreeItem(settingsTreeItemName: string) {
    await this.goToSection(ConstantHelper.sections.settings);
    await this.clickTreeItemWithName(settingsTreeItemName);
  }

  async goToWorkspacePath(path: string) {
    await this.page.goto(`${this.page.url()}${path}`);
  }

  async isSectionWithNameVisible(
    sectionName: string,
    isVisible: boolean = true,
  ) {
    // A section that should be visible is only there once the back office has booted.
    await this.isVisible(
      this.page.getByRole("tab", { name: sectionName }),
      isVisible,
      isVisible ? ConstantHelper.timeout.navigation : undefined,
    );
  }

  async isSectionActive(sectionName: string) {
    await expect(this.activeSectionLink.getByText(sectionName)).toBeVisible();
  }

  async isBackOfficeMainVisible(isVisible: boolean = true) {
    await this.isVisible(this.backOfficeMain, isVisible, ConstantHelper.timeout.navigation);
  }

  // Link & Button Click by Name Methods
  async clickExactLinkWithName(name: string, toForce: boolean = false) {
    const exactLinkWithNameLocator = this.page.getByRole("link", {
      name: name,
      exact: true,
    });
    await this.click(exactLinkWithNameLocator, { force: toForce });
  }

  async clickLinkWithName(name: string, isExact: boolean = false) {
    await this.click(
      this.page.getByRole("link", { name: name, exact: isExact }),
    );
  }

  async clickLabelWithName(
    name: string,
    isExact: boolean = true,
    toForce: boolean = false,
  ) {
    await this.click(this.page.getByLabel(name, { exact: isExact }), {
      force: toForce,
    });
  }

  // Clicks a tree item by its visible label text, like the content/media tree helpers do. We target the
  // rendered text rather than the menu item's accessible name (its <a> lives in uui-menu-item's shadow), so
  // the click keeps working regardless of how the tree item renders its label HTML. Scope defaults to the
  // section sidebar; pass a modal/other root for trees rendered elsewhere (e.g. pickers).
  async clickTreeItemWithName(name: string, scope?: Locator | Page) {
    await this.click((scope ?? this.sectionSidebar).getByText(name, { exact: true }).first());
  }

  async clickButtonWithName(name: string, isExact: boolean = false) {
    const exactButtonWithNameLocator = this.page.getByRole("button", {
      name: name,
      exact: isExact,
    });
    // In scrollable pickers (e.g. the user-group modal) the target button can render below the fold,
    // where a force click fails with "element is outside of the viewport". Scroll it in first.
    await this.scrollIntoView(exactButtonWithNameLocator);
    await this.click(exactButtonWithNameLocator, { force: true });
  }

  async clickTextButtonWithName(name: string) {
    await this.click(this.page.getByText(name, { exact: true }));
  }

  async isButtonWithNameVisible(name: string) {
    await this.isVisible(this.page.getByRole("button", { name: name }));
  }

  async getButtonWithName(name: string) {
    await this.waitForVisible(this.page.getByRole("button", { name: name }));
    return this.page.getByRole("button", { name: name });
  }

  // Remove Button Methods
  async clickRemoveButtonForName(name: string) {
    const removeButtonWithNameLocator = this.page.locator(
      '[name="' + name + '"] [label="Remove"]',
    );
    await this.click(removeButtonWithNameLocator);
  }

  async clickTrashIconButtonForName(name: string) {
    const trashIconButtonWithNameLocator = this.page.locator(
      '[name="' + name + '"] [name="icon-trash"]',
    );
    await this.click(trashIconButtonWithNameLocator);
  }

  async clickRemoveWithName(name: string) {
    const removeLabelWithNameLocator = this.page.locator(
      '[label="Remove ' + name + '"]',
    );
    await this.click(removeLabelWithNameLocator);
  }

  // Alias & Icon Methods
  async enterAliasName(aliasName: string) {
    // Retry unlocking until the field is editable (an early toggle click can be lost). The toggle only
    // shows while locked, so the visibility guard avoids re-locking it.
    await expect(async () => {
      if (await this.aliasLockBtn.isVisible()) {
        await this.click(this.aliasLockBtn, { force: true });
      }
      await expect(this.aliasNameTxt).toBeEditable({ timeout: ConstantHelper.timeout.short });
    }).toPass({ timeout: ConstantHelper.timeout.medium });
    await this.enterText(this.aliasNameTxt, aliasName);
  }

  async updateIcon(iconName: string) {
    await this.waitForContentTypeDesignViewToBeRendered();
    // The icon button never passes Playwright's actionability checks, so it is clicked with force.
    // Click only while no picker is open, so a slow picker is not opened twice.
    await expect(async () => {
      if ((await this.iconPickerModal.count()) === 0) {
        await this.click(this.iconBtn, {force: true});
      }
      await expect(this.iconPickerSearchTxt).toBeVisible({timeout: ConstantHelper.timeout.medium});
    }).toPass({timeout: ConstantHelper.timeout.veryLong});
    await this.enterText(this.iconPickerSearchTxt, iconName);
    const iconOption = this.iconPickerModal.locator(`uui-button[label="${iconName}"]`);
    // The list re-renders once the debounced filter applies, which can swallow a click.
    // Clicking a selected icon can clear it, so only click while it isn't selected.
    await expect(async () => {
      if (!(await iconOption.getAttribute("class", {timeout: ConstantHelper.timeout.short}))?.includes("selected")) {
        await this.click(iconOption, {timeout: ConstantHelper.timeout.medium});
      }
      await expect(iconOption).toHaveClass(/selected/, {timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.long});
    await this.clickSubmitButton();
  }

  // Property Editor Methods
  async clickSelectPropertyEditorButton() {
    await this.click(this.selectPropertyEditorBtn);
  }

  async enterAPropertyName(name: string) {
    await this.enterText(this.propertyNameTxt, name, { clearFirst: false });
  }

  async clickEditorSettingsButton(index: number = 0) {
    await this.click(this.editorSettingsBtn.nth(index));
  }

  async addPropertyEditor(propertyEditorName: string, index: number = 0) {
    await this.click(this.addPropertyBtn.nth(index));
    await this.enterAPropertyName(propertyEditorName);
    await this.hasValue(this.propertyNameTxt, propertyEditorName);
    await this.clickSelectPropertyEditorButton();
    await this.searchForTypeToFilterValue(propertyEditorName);
    await this.click(this.page.getByText(propertyEditorName, { exact: true }));
    await this.clickSubmitButton();
  }

  async updatePropertyEditor(propertyEditorName: string) {
    await this.clickEditorSettingsButton();
    await this.click(this.propertyEditorReplaceBtn);
    await this.searchForTypeToFilterValue(propertyEditorName);
    await this.click(this.page.getByText(propertyEditorName, { exact: true }));
    await this.enterAPropertyName(propertyEditorName);
    await this.clickSubmitButton();
  }

  async deletePropertyEditor(propertyEditorName: string) {
    await this.page
      .locator("uui-button")
      .filter({ hasText: propertyEditorName })
      .getByLabel("Editor settings")
      .hover();
    await this.click(this.deleteBtn);
  }

  async deletePropertyEditorWithName(name: string) {
    const propertyEditor = this.page.locator(
      "umb-content-type-design-editor-property",
      { hasText: name },
    );
    await this.hoverAndClick(
      propertyEditor,
      propertyEditor.getByLabel("Delete"),
      { force: true },
    );
    await this.clickConfirmToDeleteButton();
  }

  async enterPropertyEditorDescription(description: string) {
    await this.enterText(this.enterPropertyEditorDescriptionTxt, description);
  }

  async isPropertyEditorUiWithNameReadOnly(name: string, isReadOnly: boolean = true) {
    const propertyEditorUiLocator = this.page.locator(
      "umb-property-editor-ui-" + name,
    );
    if (isReadOnly) {
      await this.hasAttribute(propertyEditorUiLocator, "readonly", "");
    } else {
      await this.isVisible(propertyEditorUiLocator);
      await expect(propertyEditorUiLocator).not.toHaveAttribute("readonly");
    }
  }

  async isPropertyEditorUiWithNameVisible(
    name: string,
    isVisible: boolean = true,
  ) {
    const propertyEditorUiLocator = this.page.locator(
      "umb-property-editor-ui-" + name,
    );
    await this.isVisible(propertyEditorUiLocator, isVisible);
  }

  async doesPropertyHaveInvalidBadge(propertyName: string) {
    await this.isVisible(
      this.page
        .locator("umb-property-layout")
        .filter({ hasText: propertyName })
        .locator("#invalid-badge uui-badge"),
    );
  }

  // Group Methods
  async clickAddGroupButton() {
    await this.click(this.addGroupBtn);
  }

  async enterGroupName(groupName: string, index: number = 0) {
    const groupNameTxt = this.groupLabel.nth(index);
    await this.enterText(groupNameTxt, groupName);
  }

  async isGroupVisible(groupName: string, isVisible = true) {
    await this.isVisible(
      this.groupLabel.filter({ hasText: groupName }),
      isVisible,
    );
  }

  async doesGroupHaveValue(value: string) {
    await this.waitForVisible(this.groupLabel);
    return await this.hasValue(this.groupLabel, value);
  }

  async isInheritedGroupVisible(groupName: string, compositionName: string) {
    const groupLocator = this.page.getByTestId("group:" + groupName);
    await this.isVisible(groupLocator);
    await expect(groupLocator).toHaveAttribute("inherited", "");
    await expect(groupLocator.locator("uui-tag.inherited")).toContainText(
      compositionName,
    );
    await expect(groupLocator.getByTestId("input:group-name")).toHaveAttribute(
      "disabled",
      "",
    );
  }

  async deleteGroup(groupName: string) {
    await this.page.waitForTimeout(ConstantHelper.wait.medium);
    const groups = this.page
      .locator("umb-content-type-design-editor-group")
      .all();
    for (const group of await groups) {
      if (
        (await group.getByLabel("Group", { exact: true }).inputValue()) ===
        groupName
      ) {
        const headerActionsDeleteLocator = group
          .locator('[slot="header-actions"]')
          .getByLabel("Delete");
        await this.click(headerActionsDeleteLocator, { force: true });
        return;
      }
    }
  }

  async reorderTwoGroups(firstGroupName: string, secondGroupName: string) {
    const firstGroup = this.page.getByTestId("group:" + firstGroupName);
    const secondGroup = this.page.getByTestId("group:" + secondGroupName);
    const firstGroupValue = await firstGroup.getByLabel("Group").inputValue();
    const secondGroupValue = await secondGroup.getByLabel("Group").inputValue();
    const dragToLocator = firstGroup.locator('[slot="header"]').first();
    const dragFromLocator = secondGroup.locator('[slot="header"]').first();
    await this.dragAndDrop(dragFromLocator, dragToLocator, 0, 0, 20);
    return { firstGroupValue, secondGroupValue };
  }

  // Tab Methods
  async clickAddTabButton() {
    await this.click(this.addTabBtn);
  }

  async enterTabName(tabName: string) {
    await this.waitForVisible(this.unnamedTabTxt);
    await this.page.waitForTimeout(ConstantHelper.wait.debounce);
    await this.enterText(this.unnamedTabTxt, tabName);
    await this.click(this.page.getByRole("tab", { name: "Design" }));
    await this.click(this.page.getByTestId("tab:" + tabName));
  }

  async clickRemoveTabWithName(name: string) {
    const tab = this.page.locator("uui-tab").filter({ hasText: name });
    await this.hoverAndClick(tab, tab.locator('[label="Remove"]'));
  }

  async clickStructureTab() {
    await this.page.waitForTimeout(ConstantHelper.wait.medium);
    await this.click(this.structureTabBtn);
  }

  getTabLocatorWithName(name: string) {
    return this.page.getByRole("tab", { name: name });
  }

  // Validation Methods
  async clickMandatoryToggle() {
    await this.click(this.mandatoryToggle);
  }

  async selectValidationOption(option: string) {
    await this.selectByValue(this.validation, option);
  }

  async enterRegEx(regEx: string) {
    await this.enterText(this.regexTxt, regEx, { clearFirst: false });
  }

  async enterRegExMessage(regExMessage: string) {
    await this.enterText(this.regexMessageTxt, regExMessage, {
      clearFirst: false,
    });
  }

  async isValidationMessageVisible(message: string, isVisible: boolean = true) {
    await this.isVisible(
      this.validationMessage.filter({ hasText: message }),
      isVisible,
    );
  }

  async doesSelectedValidationOptionHaveValue(value: string) {
    await this.hasValue(this.validation, value);
  }

  // Composition & Structure Methods
  async clickCompositionsButton() {
    await this.waitForContentTypeDesignViewToBeRendered();
    await this.click(this.compositionsBtn);
  }

  // The content type workspace is still routing until the tab content of its design view is rendered,
  // and a route change that completes closes any modal opened in the meantime.
  private async waitForContentTypeDesignViewToBeRendered() {
    await this.isVisible(this.contentTypeDesignEditorTab);
  }

  async clickAllowAtRootButton() {
    await this.click(this.allowAtRootBtn);
  }

  async clickAllowInLibraryButton() {
    await this.click(this.allowInLibraryBtn);
  }

  async clickAllowedChildNodesButton() {
    await this.click(this.allowedChildNodesModal.locator(this.chooseBtn));
  }

  async clickAddCollectionButton() {
    await this.click(this.addCollectionBtn);
  }

  // Reorder Methods
  async clickIAmDoneReorderingButton() {
    await this.click(this.iAmDoneReorderingBtn);
  }

  async clickReorderButton() {
    await this.click(this.reorderBtn);
  }

  async clickLabelAboveButton() {
    await this.click(this.labelAboveBtn);
  }

  // Query Builder Methods
  // TODO: remove the waitForCodeEditorToLoad calls once #25097 is fixed.
  async clickQueryBuilderButton() {
    await this.waitForCodeEditorToLoad();
    await this.click(this.queryBuilderBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async addQueryBuilderWithOrderByStatement(
    propertyAlias: string,
    isAscending: boolean,
  ) {
    await this.waitForCodeEditorToLoad();
    await this.click(this.queryBuilderBtn, {
      timeout: ConstantHelper.timeout.long,
    });
    await this.click(this.orderByPropertyAliasBtn);
    await this.waitAndSelectQueryBuilderDropDownList(propertyAlias);
    await this.click(this.orderByPropertyAliasBtn);
    if (!isAscending) {
      await this.click(this.ascendingBtn);
    }
  }

  async addQueryBuilderWithWhereStatement(
    propertyAlias: string,
    operator: string,
    constrainValue: string,
  ) {
    await this.waitForCodeEditorToLoad();
    await this.click(this.queryBuilderBtn, {
      timeout: ConstantHelper.timeout.long,
    });
    await this.click(this.wherePropertyAliasBtn);
    await this.waitAndSelectQueryBuilderDropDownList(propertyAlias);
    await this.click(this.whereOperatorBtn);
    await this.waitAndSelectQueryBuilderDropDownList(operator);
    await this.enterText(this.whereConstrainValueTxt, constrainValue);
    await this.pressKey(this.whereConstrainValueTxt, "Enter");
  }

  async waitAndSelectQueryBuilderDropDownList(option: string) {
    const ddlOption = this.page
      .locator("[open]")
      .locator("uui-combobox-list-option")
      .filter({ hasText: option })
      .first();
    await this.click(ddlOption, { timeout: ConstantHelper.timeout.long });
  }

  async chooseRootContentInQueryBuilder(contentName: string) {
    await this.click(this.chooseRootContentBtn);
    await this.clickModalMenuItemWithName(contentName);
    await this.clickChooseButton();
  }

  async isQueryBuilderCodeShown(code: string) {
    await this.click(this.queryBuilderShowCode);
    await this.containsText(
      this.queryBuilderShowCode,
      code,
      ConstantHelper.timeout.long,
    );
  }

  async doesReturnedItemsHaveCount(itemCount: number) {
    await this.containsText(
      this.returnedItemsCount,
      itemCount.toString() + " published items returned",
    );
  }

  async doesQueryResultHaveContentName(contentName: string) {
    await this.containsText(this.queryResults, contentName);
  }

  // Insert Methods
  async insertDictionaryItem(dictionaryName: string) {
    await this.clickInsertButton();
    await this.click(this.insertDictionaryItemBtn);
    await this.clickSubmitButton();
    await this.clickTreeItemWithName(dictionaryName, this.page);
    await this.click(this.chooseBtn);
    // Wait for the snippet to land in the editor before returning, so a following save can't race the insert.
    await this.containsText(this.monacoEditor, dictionaryName);
  }

  async insertSystemFieldValue(fieldValue: string) {
    await this.clickInsertButton();
    await this.click(this.insertValueBtn);
    await this.clickSubmitButton();
    await this.click(this.chooseFieldDropDown);
    await this.click(this.systemFieldsOption);
    await this.click(this.chooseFieldValueDropDown);
    await this.click(this.page.getByText(fieldValue));
    await this.click(this.pageFieldBuilderSubmitBtn);
  }

  async insertPartialView(partialViewName: string) {
    await this.clickInsertButton();
    await this.click(this.insertPartialViewBtn);
    await this.clickSubmitButton();
    await this.clickTreeItemWithName(partialViewName, this.page);
    await this.clickChooseButton();
  }

  // Rename Methods
  async rename(newName: string) {
    await this.clickRenameActionMenuOption();
    await this.click(this.newNameTxt);
    await this.enterText(this.newNameTxt, newName);
    await this.click(this.renameModalBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  // Search & Filter Methods
  async searchForTypeToFilterValue(searchValue: string) {
    await this.enterText(this.typeToFilterSearchTxt, searchValue, {
      clearFirst: false,
    });
  }

  // Description Methods
  async enterDescription(description: string) {
    await this.enterText(this.enterDescriptionTxt, description);
  }

  async doesDescriptionHaveValue(value: string, index: number = 0) {
    return await this.hasValue(this.descriptionBtn.nth(index), value);
  }

  // Drag and Drop Methods
  async dragAndDrop(
    dragFromSelector: Locator,
    dragToSelector: Locator,
    verticalOffset: number = 0,
    horizontalOffset: number = 0,
    steps: number = 5,
  ) {
    await this.waitForVisible(dragFromSelector);
    await this.waitForVisible(dragToSelector);
    const targetLocation = await dragToSelector.boundingBox();
    const elementCenterX = targetLocation!.x + targetLocation!.width / 2;
    const elementCenterY = targetLocation!.y + targetLocation!.height / 2;
    await this.hover(dragFromSelector);
    await this.page.mouse.move(10, 10);
    await this.hover(dragFromSelector);
    await this.page.mouse.down();
    await this.page.waitForTimeout(ConstantHelper.wait.debounce);
    const startLocation = await dragFromSelector.boundingBox();
    await this.page.mouse.move(
      (startLocation!.x + startLocation!.width / 2 + elementCenterX + horizontalOffset) / 2,
      (startLocation!.y + startLocation!.height / 2 + elementCenterY + verticalOffset) / 2,
    );
    await this.page.evaluate(() => new Promise(requestAnimationFrame));
    await this.page.mouse.move(
      elementCenterX + horizontalOffset,
      elementCenterY + verticalOffset,
      { steps: steps },
    );
    await this.page.waitForTimeout(ConstantHelper.wait.debounce);
    await this.page.mouse.move(elementCenterX + horizontalOffset, elementCenterY + verticalOffset);
    await this.page.mouse.up();
  }

  // Create Link Methods
  async clickCreateLink() {
    await this.click(this.createLink);
  }

  // Recycle Bin Methods
  async clickRecycleBinButton() {
    await this.click(this.recycleBinBtn);
  }

  async reloadRecycleBin(containsItems = true) {
    await this.waitForVisible(this.recycleBinMenuItem);
    if (!containsItems) {
      await this.clickReloadChildrenActionMenuOption();
      await this.isVisible(this.recycleBinMenuItemCaretBtn, false);
      return;
    }
    await this.clickActionsMenuForName("Recycle Bin");
    await this.clickReloadChildrenActionMenuOption();
    await this.openCaretButtonForName("Recycle Bin");
  }

  async isItemVisibleInRecycleBin(
    item: string,
    isVisible: boolean = true,
    isReload: boolean = true,
  ) {
    if (isReload) {
      await this.reloadRecycleBin(isVisible);
    }
    return await this.isVisible(
      this.page.locator('[label="Recycle Bin"] [label="' + item + '"]'),
      isVisible,
    );
  }

  // View Methods
  async changeToGridView() {
    await this.click(this.viewBundleBtn);
    await this.click(this.gridBtn);
  }

  async changeToListView() {
    await this.click(this.viewBundleBtn);
    await this.click(this.listBtn);
  }

  async isViewBundleButtonVisible(isVisible: boolean = true) {
    return this.isVisible(this.viewBundleBtn, isVisible);
  }

  // Media Methods
  async clickMediaWithName(name: string) {
    await this.click(this.mediaCardItems.filter({ hasText: name }));
  }

  async selectMediaWithName(mediaName: string) {
    const mediaLocator = this.mediaCardItems.filter({hasText: mediaName});
    await this.waitForVisible(mediaLocator);
    await this.hover(mediaLocator);
    await this.click(mediaLocator.locator("#select-checkbox"), {force: true});
  }

  async selectMediaWithTestId(mediaKey: string) {
    const mediaLocator = this.page.getByTestId("media:" + mediaKey);
    await this.waitForVisible(mediaLocator);
    await this.hover(mediaLocator);
    await this.click(mediaLocator.locator("#select-checkbox"), {force: true});
  }

  async clickMediaPickerModalSubmitButton() {
    await this.click(this.mediaPickerModalSubmitBtn);
  }

  /**
   * Submits the caption and alt text modal once its preview image is showing.
   * The media must have a URL: without one the modal renders no preview and this times out.
   * The preview shows before the modal has filled in the image's width and height.
   */
  async clickMediaCaptionAltTextModalSubmitButton() {
    // TODO: remove the wait once #25098 is fixed - the modal loads the media after it opens, and submitting before the preview shows returns no image.
    await this.waitForVisible(
      this.mediaCaptionAltTextModalPreviewImg,
      ConstantHelper.timeout.long,
    );
    await this.click(this.mediaCaptionAltTextModalSubmitBtn);
  }

  async clickChooseMediaStartNodeButton() {
    await this.click(this.chooseMediaInputBtn);
  }

  async isMediaCardItemWithNameDisabled(itemName: string) {
    await this.hasAttribute(
      this.mediaCardItems.filter({ hasText: itemName }),
      "class",
      "not-allowed",
    );
  }

  async isMediaCardItemWithNameVisible(
    itemName: string,
    isVisible: boolean = true,
  ) {
    await this.isVisible(
      this.mediaCardItems.filter({ hasText: itemName }),
      isVisible,
    );
  }

  async doesMediaHaveThumbnail(
    mediaId: string,
    thumbnailIconName: string,
    thumbnailImage: string,
  ) {
    const mediaThumbnailLocator = this.page.getByTestId("media:" + mediaId);
    if (thumbnailIconName === "image") {
      const regexImageSrc = new RegExp(`^${thumbnailImage}.*`);
      await this.hasAttribute(
        mediaThumbnailLocator.locator("umb-imaging-thumbnail img"),
        "src",
        regexImageSrc.toString(),
      );
    } else {
      await this.hasAttribute(
        mediaThumbnailLocator.locator("umb-imaging-thumbnail umb-icon"),
        "name",
        thumbnailIconName,
      );
    }
  }

  async isInputDropzoneVisible(isVisible: boolean = true) {
    await this.isVisible(this.inputDropzone, isVisible);
  }

  async isImageCropperFieldVisible(isVisible: boolean = true) {
    await this.isVisible(this.imageCropperField, isVisible);
  }

  async doesInputUploadFileHaveName(name: string) {
    await this.hasText(this.inputUploadFileName, name);
  }

  // Upload Methods
  async clickToUploadButton() {
    await this.click(this.clickToUploadBtn);
  }

  async uploadFile(filePath: string) {
    const [fileChooser] = await Promise.all([
      this.page.waitForEvent("filechooser"),
      this.clickToUploadButton(),
    ]);
    await fileChooser.setFiles(filePath);
  }

  // Embedded Media Methods
  async enterEmbeddedURL(value: string) {
    await this.enterText(this.embeddedURLTxt, value);
  }

  async clickEmbeddedRetrieveButton() {
    await this.click(this.embeddedRetrieveBtn);
  }

  async clickEmbeddedMediaModalConfirmButton() {
    await this.click(this.embeddedMediaModalConfirmBtn);
  }

  async waitForEmbeddedPreviewVisible() {
    await this.waitForVisible(this.embeddedPreview);
  }

  // Document Methods
  async clickChooseContentStartNodeButton() {
    await this.click(this.chooseDocumentInputBtn);
  }

  // User Methods
  async clickCurrentUserAvatarButton() {
    // Wait for the backoffice to finish loading; clicking before the current-user extension bundle is ready
    // no-ops, so the modal never opens.
    await this.waitForPageLoad();
    // Only click while the modal is closed: a click with the modal open closes it.
    await expect(async () => {
      if (!(await this.currentUserModal.isVisible())) {
        await this.click(this.currentUserAvatarBtn);
      }
      await expect(this.currentUserModal).toBeVisible({timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.long});
  }

  // Collection Methods
  async clickClearSelectionButton() {
    await this.click(this.clearSelectionBtn);
  }

  async isCollectionSelectionActionsVisible(isVisible: boolean = true) {
    await this.isVisible(this.collectionSelectionActions, isVisible);
  }

  async clickCreateActionButton() {
    await this.click(this.createActionBtn);
  }

  async clickCreateActionWithOptionName(optionName: string) {
    // Before its options load the button renders a single-option variant whose click
    // executes that option directly instead of opening a menu. Wait for the multi-option
    // dropdown (its expand chevron) so the click opens the options menu.
    await this.waitForVisible(this.createActionExpandSymbol);
    await this.clickCreateActionButton();
    const createOptionLocator = this.createActionButtonCollection.locator(
      '[label="' + optionName + '"], [label="' + optionName + '..."]',
    );
    await this.click(createOptionLocator);
  }

  async doesCollectionTreeItemTableRowHaveName(name: string) {
    await this.waitForVisible(this.collectionTreeItemTableRow.first());
    await this.isVisible(
      this.collectionTreeItemTableRow.locator('[label="' + name + '"]'),
    );
  }

  async doesCollectionTreeItemTableRowHaveIcon(name: string, icon: string, exact: boolean = false) {
    await this.waitForVisible(this.collectionTreeItemTableRow.first());
    await this.isVisible(
      this.collectionTreeItemTableRow
        .filter(exact ? { has: this.page.getByText(name, { exact: true }) } : { hasText: name })
        .locator("umb-icon")
        .locator('[name="' + icon + '"]'),
    );
  }

  // Reference Methods
  async clickReferenceNodeLinkWithName(name: string) {
    await this.click(this.page.locator('[name="' + name + '"] a#open-part'));
  }

  async doesReferenceHeadlineHaveText(text: string) {
    await this.containsText(this.referenceHeadline, text);
  }

  async isReferenceHeadlineVisible(isVisible: boolean) {
    await this.isVisible(this.referenceHeadline, isVisible);
  }

  async doesReferenceItemsHaveCount(count: number) {
    await this.hasCount(this.entityItemRef, count);
  }

  async isReferenceItemNameVisible(itemName: string) {
    await this.isVisible(
      this.entityItemRef.locator('uui-ref-node[name="' + itemName + '"]'),
    );
  }

  async doesReferencesContainText(text: string) {
    await this.containsText(this.confirmActionModalEntityReferences, text);
  }

  async clickViewItemsThatDependOnThisButton() {
    await this.click(this.viewDependentItemsBtn);
  }

  async clickViewReferencedDescendantsButton() {
    await this.click(this.viewReferencedDescendantsBtn);
  }

  async clickCloseEntityReferencesModalButton() {
    await this.click(this.entityReferencesModalCloseBtn);
    await this.isVisible(this.entityReferencesModal, false);
  }

  // Entity Action Methods
  async clickEntityActionWithName(name: string) {
    const regex = new RegExp(`^entity-action:.*${name}$`);
    await this.click(
      this.openEntityAction
        .getByTestId(regex)
        .filter({ has: this.page.locator(":visible") }),
    );
  }

  async isEntityActionWithNameVisible(name: string, isVisible = true) {
    const regex = new RegExp(`^entity-action:.*${name}$`);
    await this.isVisible(this.openEntityAction.getByTestId(regex), isVisible);
  }

  // A menu item with a single action shows it inline. Scoped to the sidebar, as a workspace can list the same item.
  async isInlineEntityActionVisibleForName(name: string, actionName: string, isVisible = true) {
    const menuItem = this.sectionSidebar.locator(`uui-menu-item[label="${name}"]`);
    await this.hover(menuItem.locator("#menu-item").first(), { force: true });
    await this.isVisible(menuItem.getByTestId(new RegExp(`^entity-action:.*${actionName}$`)), isVisible);
  }

  // Check an item before expanding it, as the actions menus of its children would match too.
  async isSidebarActionsMenuVisibleForName(name: string, isVisible = true) {
    const menuItem = this.sectionSidebar.locator(`uui-menu-item[label="${name}"]`);
    await this.hover(menuItem.locator("#menu-item").first(), { force: true });
    await this.isVisible(menuItem.locator("#action-modal").first(), isVisible);
  }

  async isEntityActionVisibleInCollectionRowForName(rowName: string, actionName: string, isVisible = true) {
    const row = this.page.locator("uui-table-row").filter({ has: this.page.getByText(rowName, { exact: true }) });
    await this.isVisible(row);
    await this.isVisible(row.getByTestId(new RegExp(`^entity-action:.*${actionName}$`)), isVisible);
  }

  async isCollectionActionWithNameVisible(name: string, isVisible = true) {
    await this.isVisible(this.page.getByTestId(new RegExp(`^collection-action:.*${name}$`)), isVisible);
  }

  async clickCreateActionMenuOption() {
    await this.clickEntityActionWithName("Create");
  }

  // Action Group Methods
  /**
   * Asserts the registered action groups of the open actions menu, in render order.
   * The count must match exactly, so list every rendered group. The Other group has no alias and isn't counted.
   * @param groupAliases - The aliases of the groups, for example `Umb.EntityActionGroup.Create`
   */
  async doesOpenActionMenuHaveActionGroups(groupAliases: string[]) {
    const groups = this.page.locator("#action-modal[open]").getByTestId(/^action-group:/);
    await this.hasCount(groups, groupAliases.length);
    for (const [index, alias] of groupAliases.entries()) {
      await this.hasAttribute(groups.nth(index), "data-mark", "action-group:" + alias);
    }
  }

  /**
   * Asserts whether an entity action of the open actions menu renders inside a group.
   * @param actionName - The end of the action's manifest alias, for example `MoveTo` for `Umb.EntityAction.Document.MoveTo`
   * @param groupLabel - The group's accessible name: its localized label (for example `Structure`, or `Other`), not its alias
   * @param isInGroup - Whether the action is expected inside that group
   */
  async isEntityActionInActionGroup(actionName: string, groupLabel: string, isInGroup: boolean = true) {
    const action = this.page
      .locator("#action-modal[open]")
      .getByRole("group", { name: groupLabel, exact: true })
      .getByTestId(new RegExp(`^entity-action:.*${actionName}$`));
    await this.isVisible(action, isInGroup);
  }

  /**
   * Asserts whether an entity action renders anywhere in the open actions menu, whatever its group.
   * @param actionName - The end of the action's manifest alias, for example `Trash` for `Umb.EntityAction.Document.RecycleBin.Trash`
   * @param isVisible - Whether the action is expected in the menu
   */
  async isEntityActionInOpenActionMenuVisible(actionName: string, isVisible: boolean = true) {
    const action = this.page
      .locator("#action-modal[open]")
      .getByTestId(new RegExp(`^entity-action:.*${actionName}$`));
    await this.isVisible(action, isVisible);
  }

  async clickTrashActionMenuOption() {
    await this.clickEntityActionWithName("Trash");
  }

  async clickMoveToActionMenuOption() {
    await this.clickEntityActionWithName("MoveTo");
  }

  async moveToFolder(folderName: string) {
    await this.clickMoveToActionMenuOption();
    await this.click(this.sidebarModal.getByText(folderName, {exact: true}));
    await this.click(this.chooseModalBtn);
  }

  async clickCreateBlueprintActionMenuOption() {
    await this.clickEntityActionWithName("CreateBlueprint");
  }

  async clickDuplicateToActionMenuOption() {
    await this.clickEntityActionWithName("DuplicateTo");
  }

  async clickPublishActionMenuOption() {
    await this.clickEntityActionWithName("Publish");
  }

  async clickUnpublishActionMenuOption() {
    await this.clickEntityActionWithName("Unpublish");
  }

  async clickRollbackActionMenuOption() {
    await this.clickEntityActionWithName("Rollback");
  }

  async clickCultureAndHostnamesActionMenuOption() {
    await this.clickEntityActionWithName("CultureAndHostnames");
  }

  async clickPublicAccessActionMenuOption() {
    await this.clickEntityActionWithName("PublicAccess");
  }

  async clickSortChildrenActionMenuOption() {
    await this.clickEntityActionWithName("SortChildrenOf");
  }

  async clickNotificationsActionMenuOption() {
    await this.clickEntityActionWithName("Notifications");
  }

  async clickReloadChildrenActionMenuOption() {
    await this.clickEntityActionWithName("ReloadChildrenOf");
  }

  async clickDeleteActionMenuOption() {
    await this.clickEntityActionWithName("Delete");
  }

  async clickRestoreActionMenuOption() {
    await this.clickEntityActionWithName("Restore");
  }

  async clickRenameActionMenuOption() {
    await this.clickEntityActionWithName("Rename");
  }

  async clickCreateOptionsActionMenuOption() {
    await this.clickEntityActionWithName("CreateOptions");
  }

  async clickExportActionMenuOption() {
    await this.clickEntityActionWithName("Export");
  }

  async clickImportActionMenuOption() {
    await this.clickEntityActionWithName("Import");
  }

  async clickUpdateActionMenuOption() {
    await this.clickEntityActionWithName("Update");
  }

  async clickLockActionMenuOption() {
    await this.clickEntityActionWithName("Lock");
  }

  // Entity Item Methods
  async clickEntityItemByName(itemName: string) {
    await this.click(
      this.page.locator('uui-ref-node,umb-ref-item[name="' + itemName + '"]'),
    );
  }

  // Workspace Action Methods
  async clickWorkspaceActionMenuButton() {
    await this.click(this.workspaceActionMenuBtn);
  }

  // TODO: remove this method and its calls once #25175 is fixed.
  async waitForWorkspaceNameToBeFocused() {
    await this.waitForFocused(this.workspaceNameTxt, ConstantHelper.timeout.long);
  }

  // Pagination Methods
  async clickNextPaginationButton() {
    await this.click(this.nextPaginationBtn);
  }

  // Editor Methods
  /**
   * Waits for the lazily loaded code editor to finish loading.
   * Call it before acting on the editor: text inserted before it has loaded (for example from the query builder) is dropped.
   */
  async waitForCodeEditorToLoad() {
    await this.waitForVisible(this.monacoEditor, ConstantHelper.timeout.long);
  }

  async enterMonacoEditorValue(value: string) {
    await this.click(this.monacoEditor);
    await this.pressKey(this.monacoEditor, "Control+A");
    await this.pressKey(this.monacoEditor, "Backspace");
    await this.page.keyboard.insertText(value);
  }

  // Monaco doesn't mark its input read-only, so these type into the editor without saving and check whether the text
  // was accepted.
  async isMonacoEditorEditable() {
    const typedText = "editable-check";
    await expect(async () => {
      await this.monacoEditor.click();
      await this.page.keyboard.type(typedText);
      await expect(this.monacoEditor).toContainText(typedText, { timeout: ConstantHelper.wait.medium });
    }).toPass({ timeout: ConstantHelper.timeout.long });
  }

  async isMonacoEditorReadOnly() {
    const typedText = "read-only-check";
    const readOnlyMessage = this.monacoEditor.getByText("Cannot edit in read-only editor");
    await expect(async () => {
      await this.monacoEditor.click();
      await this.page.keyboard.type(typedText);
      await expect(readOnlyMessage).toBeVisible({ timeout: ConstantHelper.wait.medium });
    }).toPass({ timeout: ConstantHelper.timeout.long });
    await expect(this.monacoEditor).not.toContainText(typedText);
  }

  // Loader Methods
  async waitUntilUiLoaderIsNoLongerVisible() {
    await this.isAnyVisible(this.uiLoader, false, ConstantHelper.timeout.navigation);
  }

  // Dashboard Methods
  async isDashboardTabWithNameVisible(name: string, isVisible: boolean = true) {
    await this.isVisible(
      this.page.locator('uui-tab[label="' + name + '"]'),
      isVisible,
    );
  }

  async isWorkspaceViewTabWithAliasVisible(
    alias: string,
    isVisible: boolean = true,
  ) {
    await this.isVisible(
      this.page.getByTestId("workspace:view-link:" + alias),
      isVisible,
    );
  }

  // Submit Button Methods
  async isSubmitButtonDisabled() {
    await this.isVisible(this.submitBtn);
    await this.isDisabled(this.submitBtn);
  }

  // Data Element Methods
  async clickDataElement(elementName: string, options: any = null) {
    await this.click(
      this.page.locator(`[data-element="${elementName}"]`),
      options,
    );
  }

  async getDataElement(elementName: string) {
    return this.page.locator(`[data-element="${elementName}"]`);
  }

  getLocatorWithDataMark(dataMark: string) {
    return this.page.getByTestId(dataMark);
  }

  // Text Visibility Methods
  async isTextWithExactNameVisible(name: string, isVisible = true) {
    return await this.isVisible(
      this.page.getByText(name, { exact: true }),
      isVisible,
    );
  }

  async isTextWithMessageVisible(message: string, isVisible: boolean = true) {
    return await this.isVisible(this.page.getByText(message), isVisible);
  }

  async isDiscardChangesModalVisible(isVisible: boolean = true) {
    return await this.isVisible(this.page.getByTestId('discard-changes-modal'), isVisible);
  }

  async clickDiscardChangesButton() {
    await this.click(this.page.getByTestId('discard-changes-modal').getByTestId('action:discard-changes'));
  }

  async clickStayOnPageButton() {
    await this.click(this.page.getByTestId('discard-changes-modal').getByTestId('action:stay'));
  }

  /**
   * Runs an action and resolves on the first response whose URL contains `url`
   * and whose status matches.
   *
   * `url` is matched with `includes`, so endpoint constants are prefixes of each
   * other (e.g. `.../document` also matches `.../document-type` and `.../document/{id}/publish`).
   * When more than one such call is in flight, pass `method` and/or a more specific
   * `url` fragment to disambiguate, or `excludeUrl` to skip responses whose URL contains it.
   *
   * @returns the trailing path segment of the response URL (the created/affected id),
   *          or the `Location` header's last segment for 201 responses.
   */
  async waitForResponseAfterExecutingPromise(
    url: string,
    action: Promise<void> | (() => Promise<void>),
    statusCode: number,
    method?: string,
    excludeUrl?: string,
  ) {
    // Prefer the callback form: an already-started promise can complete before the listener attaches.
    // An explicit timeout makes a missing response fail as such, rather than as the test timeout.
    const responsePromise = this.page.waitForResponse(
      (resp) =>
        resp.url().includes(url) &&
        (excludeUrl === undefined || !resp.url().includes(excludeUrl)) &&
        resp.status() === statusCode &&
        (method === undefined || resp.request().method() === method),
      {timeout: ConstantHelper.timeout.navigation},
    );
    const [response] = await Promise.all([responsePromise, typeof action === "function" ? action() : action]);

    if (statusCode === 201) {
      return response.headers()["location"]?.split("/").pop();
    }
    return response.url().split("?")[0].split("/").pop();
  }

  /**
   * Waits until the workspace has re-routed from .../{entityType}/create/... to .../{entityType}/edit/{id}.
   * A create isn't finished until this reload lands: a follow-up variant/segment switch started beforehand
   * is discarded (the workspace reverts to the default culture), losing its edits so the awaited update
   * response never fires.
   */
  async waitForWorkspaceEditRoute(entityType: 'document' | 'element') {
    await expect(this.page).toHaveURL(new RegExp(`/workspace/${entityType}/edit/`), {timeout: ConstantHelper.timeout.long});
  }

  /**
   * Waits until the workspace action with the given alias has completed successfully.
   * Its button only shows the success state once the whole action has finished - for a save, after the
   * workspace has re-read and applied the saved entity - so the workspace no longer reports unsaved changes.
   */
  async waitForWorkspaceActionToSucceed(actionAlias: string) {
    await this.isVisible(this.workspaceActionSuccessState(actionAlias), true, ConstantHelper.timeout.veryLong);
  }

  private workspaceActionSuccessState(actionAlias: string) {
    return this.page.getByTestId(`workspace-action:${actionAlias}`).and(this.successState);
  }

  /**
   * Runs a save in an entity workspace and waits until it has finished: the update response, then the workspace
   * re-reading the entity. Until that re-read lands the workspace still reports unsaved changes.
   * @param save - The action that saves, e.g. clicking Save or confirming a save modal
   * @param updateEndpoint - The endpoint the update is sent to (PUT)
   * @param saveActionAlias - The alias of the workspace action that performs the save
   * @returns the trailing segment of the update request URL (the entity id or path).
   */
  async waitForWorkspaceToBeSaved(save: () => Promise<void>, updateEndpoint: string, saveActionAlias: string) {
    // Some workspaces validate first with a PUT to .../{id}/validate, which shares the update endpoint's prefix.
    const updatedId = await this.waitForResponseAfterExecutingPromise(updateEndpoint, save, ConstantHelper.statusCodes.ok, ConstantHelper.httpMethods.put, '/validate');
    await this.waitForWorkspaceActionToSucceed(saveActionAlias);
    return updatedId;
  }

  async clickSaveButtonAndWaitForWorkspaceToBeSaved(updateEndpoint: string, saveActionAlias: string) {
    return await this.waitForWorkspaceToBeSaved(() => this.click(this.saveBtn), updateEndpoint, saveActionAlias);
  }

  /**
   * Runs a publish in a document or element workspace and waits until the workspace has finished it.
   * New and existing entities publish through different endpoints, so this waits on the action rather than a response.
   * @param publish - The action that publishes, e.g. clicking Save and publish or confirming the publish modal
   * @param entityType - The workspace's entity type
   * @param publishActionAlias - The alias of the workspace action that performs the publish
   * @returns the id of the published entity, read from the workspace URL.
   */
  async waitForWorkspaceToBePublished(publish: () => Promise<void>, entityType: 'document' | 'element', publishActionAlias: string) {
    // The button keeps showing a previous action's success for a moment, which would satisfy the wait below at once.
    await this.isVisible(this.workspaceActionSuccessState(publishActionAlias), false);
    await publish();
    await this.waitForWorkspaceActionToSucceed(publishActionAlias);
    await this.waitForWorkspaceEditRoute(entityType);
    return this.page.url().match(new RegExp(`/workspace/${entityType}/edit/([^/]+)`))?.[1];
  }

  /**
   * Runs an action that triggers several matching API calls (e.g. moving multiple
   * items) and resolves once `expectedCount` responses matching `url` + `statusCode` (+ `method`, when given)
   * have arrived. Uses the same loose `includes` URL matching as
   * {@link waitForResponseAfterExecutingPromise}.
   *
   * @returns the ids extracted from each collected response, in arrival order.
   */
  async waitForMultipleResponsesAfterExecutingPromise(
    url: string,
    promise: Promise<void>,
    statusCode: number,
    expectedCount: number,
    method?: string,
  ) {
    const responses: Response[] = [];

    let resolveResponses!: () => void;
    const responsePromise = new Promise<void>((resolve) => {
      resolveResponses = resolve;
    });
    // Named handler so it can be removed afterwards — otherwise every call leaks a
    // listener that keeps mutating this (and prior calls') response arrays.
    const onResponse = (resp) => {
      if (resp.url().includes(url) && resp.status() === statusCode && (method === undefined || resp.request().method() === method)) {
        responses.push(resp);
        if (responses.length >= expectedCount) {
          resolveResponses();
        }
      }
    };
    this.page.on("response", onResponse);

    try {
      await Promise.all([responsePromise, promise]);
    } finally {
      this.page.off("response", onResponse);
    }

    // Extract IDs from responses
    return responses.map((resp) => {
      if (statusCode === 201) {
        return resp.headers()["location"]?.split("/").pop();
      }
      return resp.url().split("?")[0].split("/").pop();
    });
  }

  /**
   * Runs an action and waits for one 201 Created response per entry in `urlEndings`.
   * Unlike the sibling helpers this matches with `endsWith` (exact URL suffix), so
   * prefix-overlapping endpoints do not collide.
   *
   * @returns the created ids from each `Location` header, in the order of `urlEndings`.
   */
  async waitForCreatedResponsesAfterExecutingPromise(
    urlEndings: string[],
    promise: Promise<void>,
  ): Promise<(string | undefined)[]> {
    const responsePromises = urlEndings.map((ending) =>
      this.page.waitForResponse(
        (resp) => resp.url().endsWith(ending) && resp.status() === 201,
        {timeout: ConstantHelper.timeout.navigation},
      ),
    );

    const [, ...responses] = await Promise.all([promise, ...responsePromises]);

    return responses.map((resp) =>
      resp.headers()["location"]?.split("/").pop(),
    );
  }

  getTextLocatorWithName(name: string) {
    return this.page.getByText(name, { exact: true });
  }

  async doesPropertyWithNameContainValidationMessage(
    propertyName: string,
    validationMessage: string,
    isContained: boolean = true,
  ) {
    const validationMessageLocator = this.page
      .locator('umb-property-layout[label="' + propertyName + '"]')
      .locator(this.validationMessage);
    if (!isContained) {
      await expect(validationMessageLocator).not.toContainText(
        validationMessage,
      );
    } else {
      await expect(validationMessageLocator).toContainText(validationMessage);
    }
  }

  async removeNotFoundItem(itemName?: string) {
    const hasText = itemName ? itemName : "Not found";
    const notFoundItemLocator = this.entityItem.filter({ hasText: hasText });
    const removeButton = notFoundItemLocator.getByLabel("Remove");
    await this.hoverAndClick(notFoundItemLocator, removeButton);
    await this.clickConfirmRemoveButton();
  }

  async searchByKeywordInCollection(keyword: string) {
    await this.enterText(this.searchTxt, keyword);
    await this.pressKey(this.searchTxt, "Enter");
    await this.page.waitForTimeout(ConstantHelper.wait.medium);
  }

  async clickAllowAccessToAllElements() {
    await this.click(this.allowAccessToAllElementsBtn);
  }

  async clickChooseElementStartNodeButton() {
    await this.click(this.elementStartNode.getByLabel('Choose'));
  }

  async clickRemoveButtonForElementNodeWithName(elementStartNodeName: string) {
    await this.click(this.elementStartNode.filter({hasText: elementStartNodeName}).getByLabel('Remove'));
  }

  async clickAllowAccessToAllDocumentBlueprints() {
    await this.click(this.allowAccessToAllDocumentBlueprintsBtn);
  }

  async clickChooseDocumentBlueprintStartNodeButton() {
    await this.click(this.documentBlueprintStartNode.getByLabel('Choose'));
  }

  async clickRemoveButtonForDocumentBlueprintNodeWithName(documentBlueprintStartNodeName: string) {
    await this.click(this.documentBlueprintStartNode.filter({hasText: documentBlueprintStartNodeName}).getByLabel('Remove'));
  }

  async isDocumentBlueprintStartNodeWithNameVisible(documentBlueprintStartNodeName: string, isVisible: boolean = true) {
    return this.isVisible(this.documentBlueprintStartNode.filter({hasText: documentBlueprintStartNodeName}), isVisible);
  }

  async isRestoreFromRecycleBinMessageVisible(restoreItem: string, targetFolderName: string) {
    const message = 'Restore ' + restoreItem + ' to ' + targetFolderName;
    return await this.doesModalHaveText(message);
  }

  async isSelectCheckboxVisibleForMediaName(mediaName: string, isVisible: boolean = true) {
    const selectCheckboxLocator = this.mediaCardItems.filter({hasText: mediaName}).locator('#select-checkbox');
    await this.isVisible(selectCheckboxLocator, isVisible);
  }

  async clickChangePhotoButton() {
    await this.click(this.changePhotoBtn);
  }

  async clickRemovePhotoButton() {
    await this.click(this.removePhotoBtn);
  }

  async changePhotoWithFileChooser(filePath: string) {
    const fileChooserPromise = this.page.waitForEvent('filechooser');
    await this.clickChangePhotoButton();
    const fileChooser = await fileChooserPromise;
    await fileChooser.setFiles(filePath);
  }

  async selectUserLanguage(language: string) {
    await expect(async () => {
      await this.languageBtn.selectOption(language, {force: true});
      await expect(this.uiCultureInput).toHaveAttribute('value', language.toLowerCase(), {timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.medium});
  }

  async clickSegmentVariantButton(segmentName: string) {
    const segmentVariant = this.page.locator('.variant.segment-variant').filter({has: this.page.locator('.variant-name', {hasText: segmentName})});
    await this.click(segmentVariant.locator('button.switch-button'));
    await expect(segmentVariant).toContainClass('selected');
  }
}
