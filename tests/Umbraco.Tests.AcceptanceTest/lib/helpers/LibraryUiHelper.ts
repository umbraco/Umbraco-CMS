import {Page, Locator, expect} from "@playwright/test";
import {UiBaseLocators} from "./UiBaseLocators";
import {ConstantHelper} from "./ConstantHelper";

export class LibraryUiHelper extends UiBaseLocators {
  private readonly elementNameTxt: Locator;
  private readonly saveAndPublishBtn: Locator;
  private readonly publishBtn: Locator;
  private readonly unpublishBtn: Locator;
  private readonly actionMenuForElementBtn: Locator;
  private readonly elementSidebarHeader: Locator;
  private readonly textstringTxt: Locator;
  private readonly infoTab: Locator;
  private readonly linkElement: Locator;
  private readonly historyItems: Locator;
  private readonly historyItemTag: Locator;
  private readonly historyItemDescription: Locator;
  private readonly generalItem: Locator;
  private readonly elementState: Locator;
  private readonly createdDate: Locator;
  private readonly editElementTypeBtn: Locator;
  private readonly addTemplateBtn: Locator;
  private readonly id: Locator;
  private readonly cultureAndHostnamesBtn: Locator;
  private readonly cultureLanguageDropdownBox: Locator;
  private readonly addNewHostnameBtn: Locator;
  private readonly hostnameTxt: Locator;
  private readonly hostnameLanguageDropdownBox: Locator;
  private readonly deleteHostnameBtn: Locator;
  private readonly reloadChildrenThreeDotsBtn: Locator;
  private readonly elementTree: Locator;
  private readonly richTextAreaTxt: Locator;
  private readonly textAreaTxt: Locator;
  private readonly plusIconBtn: Locator;
  private readonly enterTagTxt: Locator;
  private readonly menuItemTree: Locator;
  private readonly hostnameComboBox: Locator;
  private readonly confirmToUnpublishBtn: Locator;
  private readonly saveModalBtn: Locator;
  private readonly dropdown: Locator;
  private readonly setADateTxt: Locator;
  private readonly chooseMediaPickerBtn: Locator;
  private readonly chooseMemberPickerBtn: Locator;
  private readonly numericTxt: Locator;
  private readonly resetFocalPointBtn: Locator;
  private readonly addMultiURLPickerBtn: Locator;
  private readonly linkTxt: Locator;
  private readonly anchorQuerystringTxt: Locator;
  private readonly linkTitleTxt: Locator;
  private readonly tagItems: Locator;
  private readonly removeFilesBtn: Locator;
  private readonly toggleBtn: Locator;
  private readonly toggleInput: Locator;
  private readonly elementTypeWorkspace: Locator;
  private readonly addMultipleTextStringBtn: Locator;
  private readonly multipleTextStringValueTxt: Locator;
  private readonly sliderInput: Locator;
  private readonly tabItems: Locator;
  private readonly elementWorkspace: Locator;
  private readonly selectAVariantBtn: Locator;
  private readonly variantAddModeBtn: Locator;
  private readonly cultureVariant: Locator;
  private readonly saveAndCloseBtn: Locator;
  private readonly enterNameInContainerTxt: Locator;
  private readonly elementCollectionView: Locator;
  private readonly nameBtn: Locator;
  private readonly elementCollectionViewTableRow: Locator;
  private readonly publishSelectedListItems: Locator;
  private readonly unpublishSelectedListItems: Locator;
  private readonly duplicateToSelectedListItems: Locator;
  private readonly moveToSelectedListItems: Locator;
  private readonly trashSelectedListItems: Locator;
  private readonly modalElement: Locator;
  private readonly trashBtn: Locator;
  private readonly elementElementCollectionView: Locator;
  private readonly elementGridView: Locator;
  private readonly elementFolderCollectionView: Locator;
  private readonly elementTreeItem: Locator;
  private readonly elementLanguageSelect: Locator;
  private readonly elementLanguageSelectPopover: Locator;
  private readonly elementReadOnly: Locator;
  private readonly elementWorkspaceEditor: Locator;
  private readonly exactTrashBtn: Locator;
  private readonly emptyRecycleBinBtn: Locator;
  private readonly confirmEmptyRecycleBinBtn: Locator;
  private readonly duplicateToBtn: Locator;
  private readonly moveToBtn: Locator;
  private readonly duplicateBtn: Locator;
  private readonly elementTreeRefreshBtn: Locator;
  private readonly sortChildrenBtn: Locator;
  private readonly rollbackBtn: Locator;
  private readonly rollbackContainerBtn: Locator;
  private readonly publicAccessBtn: Locator;
  private readonly uuiCheckbox: Locator;
  private readonly sortBtn: Locator;
  private readonly containerSaveBtn: Locator
  private readonly groupBasedProtectionBtn: Locator;
  private readonly chooseMemberGroupBtn: Locator;
  private readonly selectLoginPageElement: Locator;
  private readonly selectErrorPageElement: Locator;
  private readonly rollbackItem: Locator;
  private readonly activeRollbackItem: Locator;
  private readonly actionsMenu: Locator;
  private readonly linkToElementBtn: Locator;
  private readonly linkToMediaBtn: Locator;
  private readonly linkToManualBtn: Locator;
  private readonly umbElementCollection: Locator;
  private readonly elementTableColumnName: Locator;
  private readonly addBlockElementBtn: Locator;
  private readonly formValidationMessage: Locator;
  private readonly blockName: Locator;
  private readonly addBlockSettingsTabBtn: Locator;
  private readonly editBlockEntryBtn: Locator;
  private readonly copyBlockEntryBtn: Locator;
  private readonly deleteBlockEntryBtn: Locator;
  private readonly blockGridEntry: Locator;
  private readonly blockListEntry: Locator;
  private readonly tipTapPropertyEditor: Locator;
  private readonly tipTapEditor: Locator;
  private readonly uploadedSvgThumbnail: Locator;
  private readonly linkPickerModal: Locator;
  private readonly pasteFromClipboardBtn: Locator;
  private readonly pasteBtn: Locator;
  private readonly closeBtn: Locator;
  private readonly workspaceEditTab: Locator;
  private readonly workspaceEditProperties: Locator;
  private readonly exactCopyBtn: Locator;
  private readonly openActionsMenu: Locator;
  private readonly replaceExactBtn: Locator;
  private readonly clipboardEntryPicker: Locator;
  private readonly blockWorkspaceEditTab: Locator;
  private readonly insertBlockBtn: Locator;
  private readonly blockWorkspace: Locator;
  private readonly saveElementBtn: Locator;
  private readonly splitView: Locator;
  private readonly tiptapInput: Locator;
  private readonly rteBlockInline: Locator;
  private readonly modalCreateBtn: Locator;
  private readonly modalUpdateBtn: Locator;
  private readonly rteBlock: Locator;
  private readonly workspaceActionMenu: Locator;
  private readonly workspaceActionMenuItem: Locator;
  private readonly viewMoreOptionsBtn: Locator;
  private readonly schedulePublishBtn: Locator;
  private readonly schedulePublishModalBtn: Locator;
  private readonly elementScheduleModal: Locator;
  private readonly publishAtFormLayout: Locator;
  private readonly unpublishAtFormLayout: Locator;
  private readonly publishAtValidationMessage: Locator;
  private readonly unpublishAtValidationMessage: Locator;
  private readonly lastPublished: Locator;
  private readonly publishAt: Locator;
  private readonly blockGridAreasContainer: Locator;
  private readonly blockGridBlock: Locator;
  private readonly blockGridEntries: Locator;
  private readonly inlineCreateBtn: Locator;
  private readonly removeAt: Locator;
  private readonly selectAllCheckbox: Locator;
  private readonly confirmToPublishBtn: Locator;
  private readonly tiptapStatusbarWordCount: Locator;
  private readonly tiptapStatusbarElementPath: Locator;
  private readonly publishWithDescendantsBtn: Locator;
  private readonly elementPublishWithDescendantsModal: Locator;
  private readonly includeUnpublishedDescendantsToggle: Locator;
  private readonly publishWithDescendantsModalBtn: Locator;
  private readonly elementVariantLanguagePicker: Locator;
  private readonly elementVariantLanguageItem: Locator;
  private readonly styleSelectBtn: Locator;
  private readonly cascadingMenuContainer: Locator;
  private readonly modalFormValidationMessage: Locator;
  private readonly treePickerSearchTxt: Locator;
  private readonly treePickerSearchTabBtn: Locator;
  private readonly mediaPickerSearchTxt: Locator;
  private readonly memberPickerSearchTxt: Locator;
  private readonly elementCreateOptionsModal: Locator;
  private readonly refListBlock: Locator;
  private readonly propertyActionMenu: Locator;
  private readonly elementCollectionViewCustomRows: Locator;
  private readonly collectionMenu: Locator;
  private readonly entityPickerTree: Locator;
  private readonly hostNameItem: Locator;
  private readonly languageToggle: Locator;
  private readonly elementVariantDropdown: Locator;
  private readonly blockProperty: Locator;
  private readonly linkPickerAddBtn: Locator;
  private readonly linkPickerCloseBtn: Locator;
  private readonly linkPickerTargetToggle: Locator;
  private readonly confirmToResetBtn: Locator;
  private readonly saveModal: Locator;
  private readonly expandSegmentBtn: Locator;
  private readonly elementBtn: Locator;
  private readonly elementFolderBtn: Locator;
  private readonly entityActionsBundle: Locator;
  private readonly referencesWorkspaceInfoApp: Locator;
  private readonly noReferencesText: Locator;
  private readonly referencesItemsInInfoTab: Locator;

  constructor(page: Page) {
    super(page);
    this.saveElementBtn = page.getByTestId('workspace-action:Umb.WorkspaceAction.Element.Save');
    this.saveAndPublishBtn = page.getByTestId('workspace-action:Umb.WorkspaceAction.Element.SaveAndPublish');
    this.closeBtn = page.getByRole('button', {name: 'Close', exact: true});
    this.linkPickerModal = page.locator('umb-link-picker-modal');
    this.elementNameTxt = page.locator('#name-input input');
    this.publishBtn = page.getByLabel(/^Publish(…)?$/);
    this.unpublishBtn = page.getByLabel(/^Unpublish(…)?$/);
    this.elementSidebarHeader = page.locator('[data-mark="section-sidebar-app:Umb.SidebarMenu.Element"]');
    this.actionMenuForElementBtn = this.elementSidebarHeader.getByTestId('open-dropdown');
    this.textstringTxt = page.locator('umb-property-editor-ui-text-box #input');
    this.reloadChildrenThreeDotsBtn = page.getByRole('button', {name: 'Reload children…'});
    this.elementTree = page.locator('umb-tree[alias="Umb.Tree.Element"]');
    this.richTextAreaTxt = page.frameLocator('iframe[title="Rich Text Area"]').locator('#tinymce');
    this.textAreaTxt = page.locator('umb-property-editor-ui-textarea textarea');
    this.plusIconBtn = page.locator('#icon-add svg');
    this.enterTagTxt = page.getByPlaceholder('Enter tag');
    this.menuItemTree = page.locator('umb-menu-item-tree-default');
    this.confirmToUnpublishBtn = this.backofficeModalContainer.getByLabel('Unpublish');
    this.dropdown = page.locator('select#native');
    this.splitView = page.locator('#splitViews');
    this.setADateTxt = page.getByLabel('Set a date…');
    // The single and multiple media pickers are separate elements, and a property can be either.
    this.chooseMediaPickerBtn = page.locator(
      'umb-property-editor-ui-media-picker #btn-add, umb-property-editor-ui-single-media-picker #btn-add',
    );
    this.chooseMemberPickerBtn = page.locator('umb-property-editor-ui-member-picker #btn-add');
    this.numericTxt = page.locator('umb-property-editor-ui-number input');
    this.addMultiURLPickerBtn = page.locator('umb-property-editor-ui-multi-url-picker #btn-add');
    this.linkTxt = page.getByTestId('input:url').locator('#input');
    this.anchorQuerystringTxt = page.getByLabel('#value or ?key=value');
    this.linkTitleTxt = this.linkPickerModal.getByLabel('Title');
    this.tagItems = page.locator('uui-tag');
    this.removeFilesBtn = page.locator('umb-input-upload-field [label="Clear file(s)"]');
    this.toggleBtn = page.locator('umb-property-editor-ui-toggle #toggle');
    this.toggleInput = page.locator('umb-property-editor-ui-toggle span');
    this.elementTypeWorkspace = this.sidebarModal.locator('umb-element-type-workspace-editor');
    this.addMultipleTextStringBtn = page.locator('umb-input-multiple-text-string').getByLabel('Add');
    this.multipleTextStringValueTxt = page.locator('umb-input-multiple-text-string').getByLabel('Value');
    this.sliderInput = page.locator('umb-property-editor-ui-slider #input');
    this.tabItems = page.locator('uui-tab');
    this.elementWorkspace = page.locator('umb-element-workspace-editor');
    this.selectAVariantBtn = page.getByRole('button', {name: 'Open version selector'});
    this.variantAddModeBtn = page.locator('.switch-button.add-mode').locator('.variant-name');
    this.cultureVariant = page.locator('.variant.culture-variant');
    this.saveAndCloseBtn = page.getByLabel('Save and close');
    this.elementTreeItem = page.locator('umb-tree-item');
    this.elementLanguageSelect = page.locator('umb-app-language-select');
    this.elementLanguageSelectPopover = page.locator('umb-popover-layout');
    this.elementReadOnly = this.elementWorkspace.locator('#name-input').getByText('Read-only');
    // Info tab
    this.infoTab = page.getByTestId('workspace:view-link:Umb.WorkspaceView.Element.Info');
    this.linkElement = page.locator('umb-element-links-workspace-info-app');
    this.historyItems = page.locator('umb-history-item');
    this.historyItemTag = page.locator('umb-history-item .log-type uui-tag');
    this.historyItemDescription = page.locator('umb-history-item .log-type span');
    this.generalItem = page.locator('.general-item');
    this.elementState = this.generalItem.locator('uui-tag');
    this.createdDate = this.generalItem.filter({hasText: 'Created'}).locator('umb-localize-date');
    this.editElementTypeBtn = this.generalItem.filter({hasText: 'Element Type'}).locator('#button');
    this.addTemplateBtn = this.generalItem.filter({hasText: 'Template'}).locator('#button');
    this.id = this.generalItem.filter({hasText: 'Id'}).locator('span');
    this.elementCreateOptionsModal = page.locator('umb-element-create-options-modal');
    // Culture and Hostname
    this.cultureAndHostnamesBtn = page.getByLabel(/^Culture and Hostnames(…)?$/);
    this.hostNameItem = page.locator('.hostname-item');
    this.cultureLanguageDropdownBox = this.page.locator('[label="Culture"]').getByLabel('combobox-input');
    this.hostnameTxt = page.getByLabel('Hostname', {exact: true});
    this.hostnameLanguageDropdownBox = this.hostNameItem.locator('[label="Culture"]').getByLabel('combobox-input');
    this.deleteHostnameBtn = this.hostNameItem.locator('[name="icon-trash"] svg');
    this.hostnameComboBox = this.hostNameItem.locator('[label="Culture"]').locator('uui-combobox-list-option');
    this.saveModal = page.locator('umb-element-save-modal');
    this.saveModalBtn = this.saveModal.getByLabel('Save', {exact: true});
    this.resetFocalPointBtn = page.getByLabel('Reset focal point');
    this.addNewHostnameBtn = page.locator('umb-property-layout[label="Hostnames"]').locator('[label="Add new hostname"]');
    // List View
    this.enterNameInContainerTxt = this.container.getByTestId('input:entity-name').locator('#input');
    this.elementCollectionView = page.locator('umb-collection-workspace-view');
    this.nameBtn = page.getByRole('button', { name: 'Name', exact: true });
    this.elementCollectionViewTableRow = this.elementCollectionView.locator('uui-table-row');
    this.publishSelectedListItems = page.locator('umb-entity-bulk-action').getByText('Publish', {exact: true});
    this.unpublishSelectedListItems = page.locator('umb-entity-bulk-action').getByText('Unpublish', {exact: true});
    this.duplicateToSelectedListItems = page.locator('umb-entity-bulk-action').getByText('Duplicate to', {exact: true});
    this.moveToSelectedListItems = page.locator('umb-entity-bulk-action').getByText('Move to', {exact: true});
    this.trashSelectedListItems = page.locator('umb-entity-bulk-action').getByText('Trash', {exact: true});
    this.modalElement = page.locator('umb-tree-picker-modal');
    this.trashBtn = page.getByLabel(/^Trash(…)?$/);
    this.exactTrashBtn = page.getByRole('button', {name: 'Trash', exact: true});
    this.elementElementCollectionView = page.locator('umb-element-table-collection-view');
    this.elementGridView = page.locator('umb-element-grid-collection-view');
    this.elementFolderCollectionView = page.locator('umb-element-folder-workspace-view-collection');
    this.elementWorkspaceEditor = page.locator('umb-workspace-editor');
    this.emptyRecycleBinBtn = page.getByTestId('entity-action:Umb.EntityAction.Element.RecycleBin.Empty').locator('#button');
    this.confirmEmptyRecycleBinBtn = page.locator('#confirm').getByLabel('Empty recycle bin', {exact: true});
    this.duplicateToBtn = page.getByRole('button', {name: 'Duplicate to'});
    this.moveToBtn = page.getByRole('button', {name: 'Move to'});
    this.duplicateBtn = page.getByLabel('Duplicate', {exact: true});
    this.elementTreeRefreshBtn = page.locator('[data-mark="section-sidebar-app:Umb.SidebarMenu.Element"]').getByLabel('#actions_refreshNode');
    this.sortChildrenBtn = page.getByRole('button', {name: 'Sort children'});
    this.rollbackBtn = page.getByTestId('audit-log-action:Umb.AuditLogAction.Element.Rollback');
    this.rollbackContainerBtn = this.container.getByLabel('Rollback');
    this.publicAccessBtn = page.getByRole('button', {name: 'Public Access'});
    this.uuiCheckbox = page.locator('uui-checkbox');
    this.sortBtn = page.getByLabel('Sort', {exact: true});
    this.containerSaveBtn = this.container.getByLabel('Save');
    this.groupBasedProtectionBtn = page.locator('span').filter({hasText: 'Group based protection'});
    this.chooseMemberGroupBtn = page.locator('umb-input-member-group').getByLabel('Choose');
    this.selectLoginPageElement = page.locator('.select-item').filter({hasText: 'Login Page'}).locator('umb-input-element').locator('#button');
    this.selectErrorPageElement = page.locator('.select-item').filter({hasText: 'Error Page'}).locator('umb-input-element').locator('#button');
    this.rollbackItem = page.locator('.rollback-item');
    this.activeRollbackItem = page.locator('.rollback-item.active');
    this.actionsMenu = page.locator('umb-entity-action-list');
    this.linkToElementBtn = this.linkPickerModal.getByTestId('action:element').locator('#button');
    this.linkToMediaBtn = this.linkPickerModal.getByTestId('action:media').locator('#button');
    this.linkToManualBtn = this.linkPickerModal.getByTestId('action:external').locator('#button');
    this.umbElementCollection = page.locator('umb-element-collection');
    this.elementTableColumnName = this.elementCollectionView.locator('umb-element-table-column-name');
    //Block Grid - Block List
    this.addBlockElementBtn = page.locator('uui-button-group > uui-button').first().filter({has: page.locator('a#button')});
    this.formValidationMessage = page.locator('#splitViews umb-form-validation-message #messages');
    this.blockName = page.locator('#editor [slot="name"]');
    this.addBlockSettingsTabBtn = page.locator('umb-body-layout').getByRole('tab', {name: 'Settings'});
    this.editBlockEntryBtn = page.locator('[label="edit"] svg');
    this.copyBlockEntryBtn = page.getByLabel('Copy to clipboard');
    this.exactCopyBtn = page.getByRole('button', {name: 'Copy', exact: true});
    this.deleteBlockEntryBtn = page.locator('[label="delete"] svg');
    this.blockGridEntry = page.locator('umb-block-grid-entry');
    this.blockGridBlock = page.locator('umb-block-grid-block');
    this.blockListEntry = page.locator('umb-block-list-entry');
    this.pasteFromClipboardBtn = page.getByLabel('Paste from clipboard');
    this.pasteBtn = page.getByRole('button', {name: 'Paste', exact: true});
    this.workspaceEditTab = page.locator('umb-element-workspace-view-edit-tab');
    this.blockWorkspaceEditTab = page.locator('umb-block-workspace-view-edit-tab');
    this.workspaceEditProperties = page.locator('umb-element-workspace-view-edit-properties');
    this.openActionsMenu = page.locator('#action-menu');
    this.replaceExactBtn = page.getByRole('button', {name: 'Replace', exact: true});
    this.clipboardEntryPicker = page.locator('umb-clipboard-entry-picker');
    this.blockGridAreasContainer = page.locator('umb-block-grid-areas-container');
    this.blockGridEntries = page.locator('umb-block-grid-entries');
    this.inlineCreateBtn = page.locator('uui-button-inline-create');
    this.refListBlock = page.locator('umb-ref-list-block');
    // TipTap
    this.tipTapPropertyEditor = page.locator('umb-property-editor-ui-tiptap');
    this.tipTapEditor = this.tipTapPropertyEditor.locator('#editor .tiptap');
    this.uploadedSvgThumbnail = page.locator('umb-input-upload-field-svg img');
    this.insertBlockBtn = page.getByTestId('action:tiptap-toolbar:Umb.Tiptap.Toolbar.BlockPicker');
    this.blockWorkspace = page.locator('umb-block-workspace-editor');
    this.tiptapInput = page.locator('umb-input-tiptap');
    this.rteBlockInline = page.locator('umb-rte-block-inline');
    this.modalCreateBtn = this.backofficeModalContainer.getByLabel('Create', {exact: true});
    this.modalUpdateBtn = this.backofficeModalContainer.getByLabel('Update', {exact: true});
    this.rteBlock = page.locator('umb-rte-block');
    this.tiptapStatusbarWordCount = page.locator('umb-tiptap-statusbar-word-count');
    this.tiptapStatusbarElementPath = page.locator('umb-tiptap-statusbar-element-path');
    // Scheduled Publishing
    this.workspaceActionMenu = page.locator('umb-workspace-action-menu');
    this.workspaceActionMenuItem = page.locator('umb-workspace-action-menu-item');
    this.viewMoreOptionsBtn = this.workspaceActionMenu.locator('#popover-trigger');
    this.schedulePublishBtn = this.workspaceActionMenuItem.getByLabel('Schedule publish', {exact: true});
    this.elementScheduleModal = page.locator('umb-element-schedule-modal');
    this.schedulePublishModalBtn = this.elementScheduleModal.getByLabel('Schedule publish', {exact: true});
    this.publishAtFormLayout = this.elementScheduleModal.locator('uui-form-layout-item').first();
    this.unpublishAtFormLayout = this.elementScheduleModal.locator('uui-form-layout-item').last();
    this.publishAtValidationMessage = this.publishAtFormLayout.locator('#messages');
    this.unpublishAtValidationMessage = this.unpublishAtFormLayout.locator('#messages');
    this.lastPublished = this.generalItem.filter({hasText: 'Last published'}).locator('umb-localize-date');
    this.publishAt = this.generalItem.filter({hasText: 'Publish at'}).locator('umb-localize-date');
    this.removeAt = this.generalItem.filter({hasText: 'Remove at'}).locator('umb-localize-date');
    this.selectAllCheckbox = page.locator('[label="Select all"]');
    this.confirmToPublishBtn = this.backofficeModalContainer.getByLabel('Publish');
    // Publish with descendants
    this.elementPublishWithDescendantsModal = page.locator('umb-element-publish-with-descendants-modal');
    this.publishWithDescendantsBtn = this.workspaceActionMenuItem.getByLabel('Publish with descendants', {exact: true});
    this.includeUnpublishedDescendantsToggle = this.elementPublishWithDescendantsModal.locator('#includeUnpublishedDescendants');
    this.publishWithDescendantsModalBtn = this.elementPublishWithDescendantsModal.getByLabel('Publish with descendants', {exact: true});
    this.elementVariantLanguagePicker = page.locator('umb-element-variant-language-picker');
    this.elementVariantLanguageItem = this.elementVariantLanguagePicker.locator('uui-menu-item');
    // Tiptap - Style Select
    this.styleSelectBtn = page.locator('uui-button[label="Style Select"]');
    this.cascadingMenuContainer = page.locator('umb-cascading-menu-popover uui-scroll-container');
    this.modalFormValidationMessage = this.sidebarModal.locator('umb-form-validation-message #messages');
    this.treePickerSearchTxt = this.page.locator('umb-tree-picker-modal #input');
    this.treePickerSearchTabBtn = this.page.locator('umb-tree-picker-modal').locator('uui-tab[data-mark="picker:tab:search"]');
    this.mediaPickerSearchTxt = this.page.locator('umb-media-picker-modal #search #input');
    this.memberPickerSearchTxt = this.page.locator('umb-member-picker-modal #input');
    // Property Actions
    this.propertyActionMenu = page.locator('#property-action-popover umb-popover-layout');
    // List view custom
    this.elementCollectionViewCustomRows = page.locator('table tbody tr');
    // Entity Data Picker
    this.collectionMenu = page.locator('umb-collection-menu');
    this.entityPickerTree = page.locator('umb-tree[alias="Umb.Tree.EntityDataPicker"]');
    this.languageToggle = page.getByTestId('input:entity-name').locator('#toggle');
    this.elementVariantDropdown = page.locator('umb-element-workspace-split-view-variant-selector uui-popover-container #dropdown');
    this.blockProperty = page.locator('umb-block-workspace-view-edit-property');
    // Multi URL Picker
    this.linkPickerAddBtn = this.linkPickerModal.getByRole('button', {name: 'Add', exact: true});
    this.linkPickerCloseBtn = this.linkPickerModal.getByRole('button', {name: 'Close', exact: true});
    this.linkPickerTargetToggle = this.linkPickerModal.locator('[label="Opens the link in a new window or tab"]').locator('#toggle');
    this.confirmToResetBtn = page.locator('#confirm').getByLabel('Reset', {exact: true});
    // Segment
    this.expandSegmentBtn = page.locator('.expand-area uui-button');
    // Element
    this.elementBtn = this.createOptionActionListModal.locator('[name="Element"]');
    this.elementFolderBtn = this.createOptionActionListModal.locator('[name="Folder..."]');
    this.entityActionsBundle = page.locator('umb-entity-actions-bundle');
    // References
    this.referencesWorkspaceInfoApp = page.locator('umb-entity-references-workspace-info-app');
    this.noReferencesText = this.referencesWorkspaceInfoApp.locator('umb-localize[key="references_itemHasNoReferences"]');
    this.referencesItemsInInfoTab = this.referencesWorkspaceInfoApp.locator('uui-ref-list umb-entity-item-ref');
  }

  async enterElementName(name: string) {
    await this.enterText(this.elementNameTxt, name, {verify: true});
  }

  async clickSaveAndPublishButton() {
    await this.click(this.saveAndPublishBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async isElementSidebarHeaderVisible(isVisible: boolean = true) {
    return this.isVisible(this.elementSidebarHeader, isVisible);
  }

  async isSuccessStateVisibleForSaveAndPublishButton (isVisible: boolean = true){
    const saveAndPublishBtn = this.workspaceAction.filter({has: this.saveAndPublishBtn});
    await this.isVisible(saveAndPublishBtn.locator(this.successState), isVisible, ConstantHelper.timeout.long);
  }

  async clickPublishButton() {
    await this.click(this.publishBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async clickUnpublishButton() {
    await this.click(this.unpublishBtn);
  }

  async clickReloadChildrenThreeDotsButton() {
    await this.click(this.reloadChildrenThreeDotsBtn);
  }

  async clickActionsMenuAtRoot() {
    await this.click(this.actionMenuForElementBtn, {force: true});
  }

  async goToElementWithName(elementName: string) {
    const elementWithNameLocator = this.menuItemTree.getByText(elementName, {exact: true});
    await this.click(elementWithNameLocator, {timeout: ConstantHelper.timeout.long});
  }

  async clickActionsMenuForElement(name: string) {
    await this.clickActionsMenuForName(name);
  }

  async openElementCaretButtonForName(name: string) {
    const menuItem = this.menuItemTree.filter({hasText: name}).last()
    const isCaretButtonOpen = await menuItem.getAttribute('show-children');

    if (isCaretButtonOpen === null) {
      await this.clickCaretButtonForElementName(name);
    }
  }

  async clickCaretButtonForElementName(name: string) {
    await this.click(this.menuItemTree.filter({hasText: name}).last().locator('#caret-button').last());
  }

  async waitForModalVisible() {
    await this.openedModal.waitFor({state: 'attached'});
  }

  async waitForModalHidden() {
    await this.openedModal.waitFor({state: 'hidden'});
  }

  async clickSaveButtonForElement() {
    await this.click(this.saveElementBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async enterTextstring(text: string) {
    await this.enterText(this.textstringTxt, text);
  }

  async isTextstringPropertyVisible(isVisible: boolean = true) {
    if (isVisible) {
      await expect(this.textstringTxt).toBeVisible();
    } else {
      await expect(this.textstringTxt).not.toBeVisible();
    }
  }

  async doesElementTreeHaveName(elementName: string) {
    await this.containsText(this.elementTree, elementName);
  }

  async enterRichTextArea(value: string) {
    await this.waitForVisible(this.richTextAreaTxt);
    await this.richTextAreaTxt.fill(value);
  }

  async enterTextArea(value: string) {
    await this.page.waitForTimeout(ConstantHelper.wait.minimal);
    await this.enterText(this.textAreaTxt, value);
  }

  async clickConfirmToUnpublishButton() {
    await this.click(this.confirmToUnpublishBtn);
  }

  // Info Tab
  async clickInfoTab() {
    await this.click(this.infoTab);
  }

  async doesElementHaveLink(link: string) {
    await this.containsText(this.linkElement, link);
  }

  async doesHistoryHaveText(text: string) {
    await this.hasText(this.historyItems, text);
  }

  async doesHistoryItemHaveTag(tagText: string, index: number = 0) {
    await this.containsText(this.historyItemTag.nth(index), tagText);
  }

  // Position-independent variants: some operations log more than one entry (e.g. a move records a save
  // above it), so asserting at a fixed index is brittle.
  async doesAnyHistoryItemHaveTag(tagText: string) {
    await expect(this.historyItemTag.filter({hasText: tagText}).first()).toBeVisible();
  }

  async doesAnyHistoryItemHaveDescription(descriptionText: string) {
    await expect(this.historyItemDescription.filter({hasText: descriptionText}).first()).toBeVisible();
  }

  async doesHistoryItemHaveDescription(descriptionText: string, index: number = 0) {
    // Substring: some audit descriptions carry a dynamic suffix (e.g. "Element unpublished for languages: en-US").
    await this.containsText(this.historyItemDescription.nth(index), descriptionText);
  }

  async doesHistoryItemHaveUsername(usernameText: string, index: number = 0) {
    const username = this.historyItems.nth(index).locator('.user-info .name');
    await this.containsText(username, usernameText);
  }

  async doesHistoryHaveCount(count: number) {
    await this.hasCount(this.historyItems, count);
  }

  async doesElementStateHaveText(text: string) {
    await this.hasText(this.elementState, text);
  }

  async doesCreatedDateHaveText(text: string) {
    await this.hasText(this.createdDate, text);
  }

  async doesIdHaveText(text: string) {
    await this.hasText(this.id, text);
  }

  async clickEditElementTypeButton() {
    await this.click(this.editElementTypeBtn);
  }

  async clickAddTemplateButton() {
    await this.click(this.addTemplateBtn);
  }

  async clickSaveButtonAndWaitForElementToBeCreated(){
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickSaveButtonForElement(), ConstantHelper.statusCodes.created);
  }

  async clickSaveModalButtonAndWaitForElementToBeCreated(){
    const elementId = await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickSaveModalButton(), ConstantHelper.statusCodes.created);
    await this.waitForWorkspaceEditRoute('element');
    return elementId;
  }

  private async waitForElementToBeUpdated(save: () => Promise<void>) {
    return await this.waitForWorkspaceToBeSaved(save, ConstantHelper.apiEndpoints.element, ConstantHelper.workspaceActions.elementSave);
  }

  private async waitForElementToBePublished(publish: () => Promise<void>) {
    return await this.waitForWorkspaceToBePublished(publish, "element", ConstantHelper.workspaceActions.elementSaveAndPublish);
  }

  async clickSaveModalButtonAndWaitForElementToBeUpdated(){
    return await this.waitForElementToBeUpdated(() => this.click(this.saveModalBtn));
  }

  async clickSaveAndPublishButtonAndWaitForElementToBeCreated(){
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickSaveAndPublishButton(), ConstantHelper.statusCodes.created);
  }

  async clickConfirmToPublishButtonAndWaitForElementToBeCreated() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickConfirmToPublishButton(), ConstantHelper.statusCodes.created);
  }

  async clickSaveButtonAndWaitForElementToBeUpdated() {
    return await this.waitForElementToBeUpdated(() => this.click(this.saveElementBtn));
  }

  async clickSaveAndPublishButtonAndWaitForElementToBeUpdated() {
    return await this.waitForElementToBePublished(() => this.click(this.saveAndPublishBtn));
  }

  async clickSaveAndPublishButtonAndWaitForElementToBePublished() {
    return await this.waitForElementToBePublished(() => this.click(this.saveAndPublishBtn));
  }

  private async clickContainerSaveButton() {
    await this.click(this.containerSaveBtn);
  }

  async clickContainerSaveButtonAndWaitForElementToBeUpdated() {
    return await this.waitForElementToBeUpdated(() => this.clickContainerSaveButton());
  }

  async clickContainerSaveAndPublishButtonAndWaitForElementToBePublished() {
    return await this.waitForElementToBePublished(() => this.click(this.containerSaveAndPublishBtn));
  }

  async clickElementTypeByName(elementTypeName: string) {
    await this.click(this.page.locator(`uui-ref-node-element-type[name="${elementTypeName}"]`));
  }

  async clickTemplateByName(templateName: string) {
    await this.click(this.page.locator(`uui-ref-node[name="${templateName}"]`));
  }

  async isElementTypeModalVisible(elementTypeName: string) {
    await this.isVisible(this.elementTypeWorkspace.filter({hasText: elementTypeName}));
  }

  async isTemplateModalVisible(templateName: string) {
    await this.isVisible(this.breadcrumbsTemplateModal.getByText(templateName));
  }

  async clickEditTemplateByName(templateName: string) {
    await this.click(this.page.locator(`uui-ref-node[name="${templateName}"]`).getByLabel('Choose'));
  }

  async changeTemplate(oldTemplate: string, newTemplate: string) {
    await this.clickEditTemplateByName(oldTemplate);
    await this.click(this.sidebarModal.getByLabel(newTemplate));
    await this.clickChooseModalButton();
  }

  async isTemplateNameDisabled(templateName: string) {
    await this.isVisible(this.sidebarModal.getByLabel(templateName));
    await this.isDisabled(this.sidebarModal.getByLabel(templateName));
  }

  // Culture and Hostnames
  async clickCultureAndHostnamesButton() {
    await this.click(this.cultureAndHostnamesBtn);
  }

  async clickAddNewHostnameButton(){
    await this.click(this.addNewHostnameBtn);
  }

  async selectCultureLanguageOption(option: string) {
    await this.click(this.cultureLanguageDropdownBox);
    await this.click(this.page.getByText(option, {exact: true}));
  }

  async selectHostnameLanguageOption(option: string, index: number = 0) {
    await this.click(this.hostnameLanguageDropdownBox.nth(index));
    await this.click(this.hostnameComboBox.getByText(option).nth(index));
  }

  async enterDomain(value: string, index: number = 0) {
    await this.enterText(this.hostnameTxt.nth(index), value, {verify: true});
  }

  async clickDeleteHostnameButton() {
    await this.click(this.deleteHostnameBtn.first());
  }

  async clickSaveModalButton() {
    await this.click(this.saveModalBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async chooseElementType(elementTypeName: string) {
    await this.click(this.documentTypeNode.filter({hasText: elementTypeName}));
  }

  // Approved Color
  async clickApprovedColorByValue(value: string) {
    await this.click(this.page.locator(`uui-color-swatch[value="#${value}"] #swatch`));
  }

  // Checkbox list
  async chooseCheckboxListOption(optionValue: string) {
    await this.click(this.page.locator(`uui-checkbox[value="${optionValue}"] svg`));
  }

  // Element Picker
  async addElementPicker(elementName: string) {
    await this.click(this.chooseModalLink);
    await this.click(this.sidebarModal.getByText(elementName));
    await this.click(this.chooseModalBtn);
    // Wait for the picked row so a follow-up add doesn't race the closing modal.
    await this.isVisible(this.entityItem.filter({has: this.page.locator(`[name="${elementName}"]`)}));
  }

  async isOpenButtonVisibleInElementPicker(elementPickerName: string, isVisible: boolean = true) {
    return await this.isVisible(this.page.getByLabel('Open ' + elementPickerName), isVisible);
  }

  async clickElementPickerOpenButton(elementPickerName: string) {
    await this.click(this.page.getByLabel('Open ' + elementPickerName));
  }

  async isNodeOpenForElementPicker(elementPickerName: string) {
    return await this.isVisible(this.openedModal.getByText(elementPickerName));
  }

  async isElementNameVisible(elementName: string, isVisible: boolean = true) {
    return await this.isVisible(this.sidebarModal.getByText(elementName), isVisible);
  }

  async isElementInTreeVisible(name: string, isVisible: boolean = true) {
    // A collapsed folder keeps its children in the DOM, so a same-named child can precede the item that is shown.
    await this.isVisible(this.elementTreeItem.getByLabel(name, {exact: true}).filter({visible: true}).first(), isVisible);
  }

  async isChildElementInTreeVisible(parentName: string, childName: string, isVisible: boolean = true) {
    await this.isVisible(this.elementTreeItem.locator('[label="' + parentName + '"]').locator('uui-menu-item[label="' + childName + '"]'), isVisible);
  }

  async removeElementPicker(elementPickerName: string) {
    const elementPickerLocator = this.entityItem.filter({has: this.page.locator(`[name="${elementPickerName}"]`)});
    await this.hoverAndClick(elementPickerLocator, elementPickerLocator.getByLabel('Remove'));
    await this.clickConfirmRemoveButton();
  }

  // Dropdown
  async chooseDropdownOption(optionValues: string[]) {
    await this.selectMultiple(this.dropdown, optionValues);
  }

  // Date Picker
  async enterADate(date: string) {
    await this.setADateTxt.fill(date);
  }

  // Media Picker
  async clickChooseMediaPickerButton() {
    await this.click(this.chooseMediaPickerBtn);
  }

  async clickChooseButtonAndSelectMediaWithName(mediaName: string) {
    await this.clickChooseMediaPickerButton();
    await this.selectMediaWithName(mediaName);
  }

  async clickChooseButtonAndSelectMediaWithKey(mediaKey: string) {
    await this.clickChooseMediaPickerButton();
    await this.selectMediaWithTestId(mediaKey);
  }

  async removeMediaPickerByName(mediaPickerName: string) {
    await this.click(this.page.locator(`[name="${mediaPickerName}"] [label="Remove"] svg`));
    await this.clickConfirmRemoveButton();
  }

  async isMediaNameVisible(mediaName: string, isVisible: boolean = true) {
    return await this.isVisible(this.mediaCardItems.filter({hasText: mediaName}), isVisible);
  }

  async clickResetFocalPointButton() {
    await this.click(this.resetFocalPointBtn);
  }

  async setFocalPoint(widthPercentage: number = 50, heightPercentage: number = 50) {
    await this.page.waitForTimeout(ConstantHelper.wait.medium);
    const element = await this.page.locator('#image').boundingBox();
    if (!element) {
      throw new Error('Element not found');
    }

    const centerX = element.x + element.width / 2;
    const centerY = element.y + element.height / 2;

    const x = element.x + (element.width * widthPercentage) / 100;
    const y = element.y + (element.height * heightPercentage) / 100;

    await this.page.waitForTimeout(ConstantHelper.wait.minimal);
    await this.page.mouse.move(centerX, centerY, {steps: 5});
    await this.page.waitForTimeout(ConstantHelper.wait.minimal);
    await this.page.mouse.down();
    await this.page.waitForTimeout(ConstantHelper.wait.minimal);
    await this.page.mouse.move(x, y);
    await this.page.waitForTimeout(ConstantHelper.wait.minimal);
    await this.page.mouse.up();
  }

  // Member Picker
  async clickChooseMemberPickerButton() {
    await this.click(this.chooseMemberPickerBtn);
  }

  async selectMemberByName(memberName: string) {
    await this.click(this.sidebarModal.getByText(memberName, {exact: true}));
  }

  async removeMemberPickerByName(memberName: string) {
    const mediaPickerLocator = this.entityItem.filter({has: this.page.locator(`[name="${memberName}"]`)});
    await this.hoverAndClick(mediaPickerLocator, mediaPickerLocator.getByLabel('Remove'));
    await this.clickConfirmRemoveButton();
  }

  // Numeric
  async enterNumeric(number: number) {
    await this.enterText(this.numericTxt, number.toString());
  }

  // Radiobox
  async chooseRadioboxOption(optionValue: string) {
    await this.click(this.page.locator(`uui-radio[value="${optionValue}"] #button`));
  }

  // Tags
  async clickPlusIconButton() {
    await this.click(this.plusIconBtn);
  }

  async enterTag(tagName: string) {
    await this.enterText(this.enterTagTxt, tagName);
    await this.pressKey(this.enterTagTxt, 'Enter');
  }

  async removeTagByName(tagName: string) {
    await this.click(this.tagItems.filter({hasText: tagName}).locator('svg'));
  }

  // Multi URL Picker
  async clickAddMultiURLPickerButton() {
    await this.click(this.addMultiURLPickerBtn);
  }

  async selectLinkByName(linkName: string) {
    await this.click(this.sidebarModal.getByText(linkName, {exact: true}));
  }

  async enterLink(value: string, toPress: boolean = false) {
    if (toPress) {
      await this.enterText(this.linkTxt, '');
      await this.pressKey(this.linkTxt, value);
    } else {
      await this.enterText(this.linkTxt, value);
    }
  }

  async enterAnchorOrQuerystring(value: string, toPress: boolean = false) {
    if (toPress) {
      await this.enterText(this.anchorQuerystringTxt, '');
      await this.pressKey(this.anchorQuerystringTxt, value);
    } else {
      await this.enterText(this.anchorQuerystringTxt, value);
    }
  }

  async enterLinkTitle(value: string, toPress: boolean = false) {
    if (toPress) {
      await this.enterText(this.linkTitleTxt, '');
      await this.pressKey(this.linkTitleTxt, value);
    } else {
      await this.enterText(this.linkTitleTxt, value);
    }
  }

  async removeUrlPickerByName(linkName: string) {
    await this.click(this.page.locator(`[name="${linkName}"]`).getByLabel('Remove'));
    await this.clickConfirmRemoveButton();
  }

  async clickEditUrlPickerButtonByName(linkName: string) {
    await this.click(this.page.locator(`[name="${linkName}"]`).getByLabel('Edit'));
  }

  // Upload
  async clickRemoveFilesButton() {
    await this.click(this.removeFilesBtn);
  }

  // True/false
  async clickToggleButton() {
    await this.click(this.toggleBtn, {force: true});
  }

  async doesToggleHaveLabel(label: string) {
    await this.hasText(this.toggleInput, label);
  }

  // Multiple Text String
  async clickAddMultipleTextStringButton() {
    await this.click(this.addMultipleTextStringBtn);
  }

  async enterMultipleTextStringValue(value: string) {
    await this.enterText(this.multipleTextStringValueTxt, value);
  }

  async addMultipleTextStringItem(value: string) {
    await this.clickAddMultipleTextStringButton();
    await this.enterMultipleTextStringValue(value);
  }

  // Code Editor
  async enterCodeEditorValue(value: string) {
    await this.enterMonacoEditorValue(value);
  }

  // Markdown Editor
  async enterMarkdownEditorValue(value: string) {
    await this.enterMonacoEditorValue(value);
  }

  // Slider
  async changeSliderValue(value: string) {
    await this.sliderInput.fill(value);
  }

  async isElementTypeNameVisible(elementName: string, isVisible: boolean = true) {
    return await this.isVisible(this.sidebarModal.getByText(elementName), isVisible);
  }

  // Collection tab
  async isTabNameVisible(tabName: string) {
    return await this.isVisible(this.tabItems.filter({hasText: tabName}));
  }

  async clickTabWithName(tabName: string) {
    const tabLocator = this.tabItems.filter({hasText: tabName});
    await this.click(tabLocator);
  }

  async doesElementHaveName(name: string) {
    await this.hasValue(this.enterAName, name);
  }

  async doesElementTableColumnNameValuesMatch(expectedValues: string[]) {
    await this.waitForVisible(this.elementElementCollectionView);
    for (const [index, text] of expectedValues.entries()) {
      await expect(this.elementTableColumnName.nth(index).getByLabel(text)).toBeVisible();
    }
  }

  async clickSelectVariantButton() {
    // Retry the open: an early click can be lost to the async variant load, leaving the list closed.
    const variantRow = this.cultureVariant.first();
    await expect(async () => {
      if (!(await variantRow.isVisible())) {
        await this.click(this.selectAVariantBtn);
      }
      await expect(variantRow).toBeVisible({timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.medium});
  }

  async clickExpendSegmentButton(elementName: string) {
    await this.click(this.cultureVariant.filter({hasText: elementName}).locator(this.expandSegmentBtn));
  }

  async clickVariantAddModeButtonForLanguageName(language: string) {
    const addModeButton = this.page.locator('button.switch-button.add-mode', {hasText: language});
    await expect(async () => {
      // Gate the reopen on "no variant rows" (a stable closed-signal), not the add-mode button, which
      // lags under load - reopening an already-open selector toggles it shut. The cleared name field
      // confirms the switch to the new variant; click the <button> (force) since the label doesn't switch.
      if (!(await this.cultureVariant.first().isVisible())) {
        await this.click(this.selectAVariantBtn);
        await expect(this.cultureVariant.first()).toBeVisible({timeout: ConstantHelper.timeout.medium});
      }
      await this.click(addModeButton, {force: true});
      await expect(this.elementNameTxt).toHaveValue('', {timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.veryLong});
  }

  async clickSaveAndCloseButton() {
    await this.click(this.saveAndCloseBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  // List View
  async clickCreateElementWithName(name: string) {
    await this.click(this.page.getByLabel(`Create ${name}`));
    await this.waitForTimeout(ConstantHelper.wait.short);
  }

  async enterNameInContainer(name: string) {
    await this.enterText(this.enterNameInContainerTxt, name);
  }

  async goToElementInElementCollectionViewWithName(elementName: string) {
    await this.click(this.elementCollectionView.getByLabel(elementName));
  }

  async doesElementCollectionViewHaveNoItemsInList() {
    await this.isVisible(this.elementCollectionView.filter({hasText: 'There are no items to show in the list.'}));
  }

  async doesElementListHaveNoItemsInList() {
    await this.isVisible(this.umbElementCollection.filter({hasText: 'No items'}));
  }

  async clickNameButtonInElementCollectionView() {
    await this.click(this.nameBtn);
  }

  async doesFirstItemInElementCollectionViewHaveName(name: string) {
    await expect(this.elementCollectionViewTableRow.first()).toContainText(name);
  }

  async doesElementCollectionViewContainCount(count: number) {
    await this.hasCount(this.elementCollectionViewTableRow, count);
  }

  async selectElementWithNameInElementCollectionView(name: string) {
    await this.click(this.elementCollectionViewTableRow.filter({hasText: name}));
  }

  async clickPublishSelectedListItems() {
    await this.click(this.publishSelectedListItems);
  }

  async clickUnpublishSelectedListItems() {
    await this.click(this.unpublishSelectedListItems);
  }

  async clickDuplicateToSelectedListItems() {
    // Force click is needed
    await this.click(this.duplicateToSelectedListItems, {force: true});
  }

  async clickMoveToSelectedListItems() {
    // Force click is needed
    await this.click(this.moveToSelectedListItems, {force: true});
  }

  async clickTrashSelectedListItems() {
    await this.click(this.trashSelectedListItems);
  }

  async selectElementWithNameAtRoot(name: string) {
    await this.openCaretButtonForName('Element');
    await this.click(this.modalElement.getByLabel(name));
    await this.clickChooseButton();
  }

  async clickTrashButton() {
    await this.click(this.trashBtn);
  }

  async clickExactTrashButton() {
    await this.click(this.exactTrashBtn);
  }

  async isElementElementCollectionViewVisible(isVisible: boolean = true) {
    await this.isVisible(this.elementElementCollectionView, isVisible);
  }

  async isElementFolderCollectionViewVisible(isVisible: boolean = true) {
    await this.isVisible(this.elementFolderCollectionView, isVisible, ConstantHelper.timeout.long);
  }

  async isElementGridViewVisible(isVisible: boolean = true) {
    await this.isVisible(this.elementGridView, isVisible);
  }

  async changeElementSectionLanguage(newLanguageName: string) {
    await this.click(this.elementLanguageSelect);
    // Force click is needed
    await this.click(this.elementLanguageSelectPopover.getByText(newLanguageName), {force: true});
  }

  async doesElementSectionHaveLanguageSelected(languageName: string) {
    await this.hasText(this.elementLanguageSelect, languageName);
  }

  async isElementReadOnly(isVisible: boolean = true) {
    await this.isVisible(this.elementReadOnly, isVisible);
  }

  async doesElementNameInputHaveValue(name: string) {
    await expect(this.elementNameTxt).toHaveValue(name, {timeout: ConstantHelper.timeout.long});
  }

  async isElementNameInputEditable(isEditable: boolean = true) {
    await this.waitForVisible(this.elementNameTxt);
    await expect(this.elementNameTxt).toBeEditable({editable: isEditable});
  }

  async isActionsMenuForRecycleBinVisible(isVisible: boolean = true) {
    await this.isActionsMenuForNameVisible('Recycle Bin', isVisible);
  }

  async isElementVisibleInRecycleBinCollection(name: string, isVisible: boolean = true) {
    const row = this.page
      .locator('[data-mark="collection-view:Umb.CollectionView.ElementRecycleBin.TreeItem.Table"] uui-table-row')
      .filter({hasText: name});
    await this.isVisible(row, isVisible);
  }

  async isActionsMenuForRootVisible(isVisible: boolean = true) {
    await this.isActionsMenuForNameVisible('Element', isVisible);
  }

  async clickEmptyRecycleBinButton() {
    // Use the workspace's plain <button> (the hover tree entity-action doesn't open the confirm dialog).
    // The click can land before its handler is wired, leaving the dialog closed; retry the open until it appears.
    const emptyRecycleBinBtn = this.page.locator('button', {hasText: 'Empty recycle bin'});
    await expect(async () => {
      if (!(await this.confirmEmptyRecycleBinBtn.isVisible())) {
        await this.click(emptyRecycleBinBtn, {force: true});
      }
      await expect(this.confirmEmptyRecycleBinBtn).toBeVisible({timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.medium});
  }

  async clickConfirmEmptyRecycleBinButton() {
    // The confirm dialog can re-render after opening, detaching the button; retry the click until it lands.
    await expect(async () => {
      await this.click(this.confirmEmptyRecycleBinBtn, {force: true, timeout: ConstantHelper.timeout.short});
    }).toPass({timeout: ConstantHelper.timeout.medium});
  }

  async isElementPropertyEditable(propertyName: string, isEditable: boolean = true) {
    const propertyLocator = this.elementWorkspace.locator(this.property).filter({hasText: propertyName}).locator('#input');
    await this.waitForVisible(propertyLocator);
    await expect(propertyLocator).toBeEditable({editable: isEditable});
  }

  async doesElementPropertyHaveValue(propertyName: string, value: string) {
    const propertyLocator = this.elementWorkspace.locator(this.property).filter({hasText: propertyName}).locator('#input');
    await this.hasValue(propertyLocator, value);
  }

  async clickContentTab() {
    await this.click(this.splitView.getByRole('tab', {name: 'Content'}));
  }

  async isElementTreeEmpty() {
    await this.hasCount(this.elementTreeItem, 0);
  }

  async doesElementWorkspaceContainName(name: string) {
    await expect(this.elementWorkspaceEditor.locator('#input')).toHaveValue(name);
  }

  async doesElementWorkspaceHaveText(text: string) {
    await this.containsText(this.elementWorkspace, text);
  }

  async clickDuplicateToButton() {
    await this.click(this.duplicateToBtn);
  }

  async clickDuplicateButton() {
    await this.click(this.duplicateBtn);
  }

  async clickMoveToButton() {
    await this.click(this.moveToBtn);
  }

  async moveToElementWithName(parentNames: string[], moveTo: string) {
    for (const elementName of parentNames) {
      await this.click(this.container.getByLabel(`Expand child items for ${elementName}`));
    }
    // The move-target tree re-renders as it loads, so the item is visible but never reports "stable";
    // force the click once present rather than waiting out an animation that never settles.
    await this.click(this.container.getByLabel(moveTo), {force: true});
    await this.clickChooseContainerButton();
  }

  async isCaretButtonVisibleForElementName(elementName: string, isVisible: boolean = true) {
    await this.isVisible(this.page.locator(`[label="${elementName}"]`).getByLabel('Expand child items for '), isVisible);
  }

  async reloadElementTree() {
    // Force click is needed
    await this.click(this.elementTreeRefreshBtn, {force: true});
  }

  async clickSortChildrenButton() {
    await this.click(this.sortChildrenBtn);
  }

  async clickRollbackButton() {
    await this.click(this.rollbackBtn);
  }

  async clickRollbackContainerButton() {
    await this.click(this.rollbackContainerBtn);
  }

  async clickPreviousRollBackItem() {
    // Wait for the modal's async pre-selection of the current version, otherwise it clobbers our pick.
    await expect(this.activeRollbackItem).toBeVisible();
    const previousVersion = this.rollbackItem.filter({hasNotText: "Current published version"}).last();
    await this.click(previousVersion);
    await expect(previousVersion).toHaveClass(/active/);
  }

  /** @deprecated Prefer {@link clickPreviousRollBackItem}; kept for backwards compatibility. */
  async clickLatestRollBackItem() {
    await this.click(this.rollbackItem.last());
  }

  async clickPublicAccessButton() {
    await this.click(this.publicAccessBtn);
  }

  async addGroupBasedPublicAccess(memberGroupName: string, elementName: string) {
    await this.click(this.groupBasedProtectionBtn);
    await this.clickNextButton();
    await this.click(this.chooseMemberGroupBtn);
    await this.click(this.page.getByLabel(memberGroupName));
    await this.clickChooseModalButton();
    await this.click(this.selectLoginPageElement);
    await this.click(this.container.getByLabel(elementName, {exact: true}));
    await this.clickChooseModalButton();
    await this.click(this.selectErrorPageElement);
    await this.click(this.container.getByLabel(elementName, {exact: true}));
    await this.clickChooseModalButton();
    await this.click(this.containerSaveBtn);
  }

  async sortChildrenDragAndDrop(dragFromSelector: Locator, dragToSelector: Locator, verticalOffset: number = 0, horizontalOffset: number = 0, steps: number = 5) {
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
    await this.page.mouse.move(elementCenterX + horizontalOffset, elementCenterY + verticalOffset, {steps: steps});
    await this.page.waitForTimeout(ConstantHelper.wait.debounce);
    // If we do not have this, the drag and drop will not work
    await this.hover(dragToSelector);
    await this.page.mouse.up();
  }

  async clickSortButton() {
    await this.click(this.sortBtn);
  }

  async doesIndexElementInTreeContainName(parentName: string, childName: string, index: number) {
    await expect(this.elementTreeItem.locator(`[label="${parentName}"]`).locator('umb-tree-item').nth(index).locator('#label')).toHaveText(childName);
  }

  async selectMemberGroup(memberGroupName: string) {
    await this.click(this.uuiCheckbox.getByLabel(memberGroupName));
  }

  async isPermissionInActionsMenuVisible(permissionName: string, isVisible: boolean = true) {
    await this.isVisible(this.actionsMenu.getByRole('button', {
      name: permissionName,
      exact: true
    }), isVisible);
  }

  async clickElementLinkButton() {
    await this.click(this.linkToElementBtn);
  }

  async clickMediaLinkButton() {
    await this.click(this.linkToMediaBtn);
  }

  async clickManualLinkButton() {
    await this.click(this.linkToManualBtn);
  }

  // Block Grid - Block List
  async clickAddBlockElementButton() {
    await this.click(this.addBlockElementBtn);
  }

  async clickAddBlockWithNameButton(name: string) {
    await this.click(this.page.getByLabel(`Add ${name}`));
  }

  async clickCreateInModal(headline: string, options?: {waitForClose?: 'target' | 'any'}) {
    const modalLocator = this.page.locator('[headline="' + headline + '"]');
    await this.click(modalLocator.getByLabel('Create'));

    if (options?.waitForClose === 'target') {
      await this.waitForHidden(modalLocator);
    } else if (options?.waitForClose === 'any') {
      await this.waitForHidden(this.openedModal);
    }
  }

  async isAddBlockElementButtonVisible(isVisible: boolean = true) {
    await this.isVisible(this.addBlockElementBtn, isVisible);
  }

  async isAddBlockElementButtonWithLabelVisible(blockName: string, label: string, isVisible: boolean = true) {
    await this.isVisible(this.property.filter({hasText: blockName}).locator(this.addBlockElementBtn).filter({hasText: label}), isVisible);
  }

  async doesFormValidationMessageContainText(text: string) {
    await this.containsText(this.formValidationMessage, text);
  }

  async doesBlockElementHaveName(name: string) {
    await this.containsText(this.blockName, name);
  }

  async clickAddBlockSettingsTabButton() {
    await this.click(this.addBlockSettingsTabBtn);
  }

  async clickEditBlockGridBlockButton() {
    await this.hoverAndClick(this.blockGridEntry, this.editBlockEntryBtn);
  }

  async clickDeleteBlockGridBlockButton() {
    await this.hoverAndClick(this.blockGridEntry, this.deleteBlockEntryBtn);
  }

  async clickEditBlockListBlockButton() {
    await this.hoverAndClick(this.blockListEntry, this.editBlockEntryBtn);
  }

  async clickDeleteBlockListBlockButton() {
    await this.hoverAndClick(this.blockListEntry, this.deleteBlockEntryBtn);
  }

  async clickCopyBlockListBlockButton(groupName: string, propertyName: string, blockName: string, index: number = 0) {
    const blockListBlock = this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName}).locator(this.blockListEntry).nth(index).filter({hasText: blockName});
    await this.hoverAndClick(blockListBlock, blockListBlock.locator(this.copyBlockEntryBtn), {force: true});
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async clickCopyBlockGridBlockButton(groupName: string, propertyName: string, blockName: string, index: number = 0) {
    const blockGridBlock = this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName}).locator(this.blockGridEntry).nth(index).filter({hasText: blockName});
    await this.hoverAndClick(blockGridBlock, blockGridBlock.locator(this.copyBlockEntryBtn), {force: true});
    await this.page.waitForTimeout(ConstantHelper.wait.short);
  }

  async clickPasteFromClipboardButtonForProperty(groupName: string, propertyName: string) {
    await this.page.waitForTimeout(ConstantHelper.wait.short);
    const property = this.workspaceEditTab.filter({hasText: groupName}).locator(this.property).filter({hasText: propertyName});
    await this.click(property.locator(this.pasteFromClipboardBtn), {force: true});
  }

  async clickActionsMenuForProperty(groupName: string, propertyName: string) {
    const property = this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName});
    await this.hoverAndClick(property, property.locator(this.openActionsMenu), {force: true});
  }

  async clickAddBlockGridElementWithName(elementTypeName: string) {
    await this.click(this.page.getByRole('link', {name: `Add ${elementTypeName}`, exact: true}));
  }

  async clickEditBlockListEntryWithName(blockListElementName: string) {
    await this.click(this.blockListEntry.filter({hasText: blockListElementName}).getByLabel('edit'), {force: true});
  }

  async clickEditBlockGridEntryWithName(blockGridElementName: string) {
    const blockGridElementLocator = this.blockGridEntry.filter({hasText: blockGridElementName});
    const blockGridEditButton = blockGridElementLocator.getByLabel('edit');
    await this.hoverAndClick(blockGridElementLocator, blockGridEditButton, {force: true});
  }

  async goToRTEBlockWithName(groupName: string, propertyName: string, blockName: string, index: number = 0) {
    const rteProperty = this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName});
    const rteBlockLocator = rteProperty.locator(this.rteBlock).filter({hasText: blockName}).nth(index);
    await this.click(rteBlockLocator);
  }

  async clickSelectBlockElementWithName(elementTypeName: string) {
    await this.click(this.page.getByRole('button', {name: elementTypeName, exact: true}));
  }

  async clickSelectBlockElementInAreaWithName(elementTypeName: string) {
    await this.click(this.container.getByRole('button', {name: elementTypeName, exact: true}));
  }

  async clickBlockElementWithName(elementTypeName: string) {
    await this.click(this.page.getByRole('link', {name: elementTypeName, exact: true}), {force: true});
  }

  async enterPropertyValue(propertyName: string, value: string) {
    const property = this.property.filter({hasText: propertyName});
    await this.enterText(property.locator('input'), value);
  }

  async doesBlockContainBlockInAreaWithName(blockWithAreaName: string, areaName: string, blockInAreaName: string, index: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: blockWithAreaName})).nth(index);
    const area = blockWithArea.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    const blockInArea = area.locator(this.blockGridEntry.filter({hasText: blockInAreaName}));
    await this.waitForVisible(blockInArea);
  }

  async doesBlockContainBlockCountInArea(blockWithAreaName: string, areaName: string, blocksInAreaCount: number, index: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: blockWithAreaName})).nth(index);
    const area = blockWithArea.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    const blocks = area.locator(this.blockGridEntry);
    await this.hasCount(blocks, blocksInAreaCount);
  }

  async doesBlockContainCountOfBlockInArea(blockWithAreaName: string, areaName: string, blockInAreaName: string, count: number, index: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: blockWithAreaName})).nth(index);
    const area = blockWithArea.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    const blockInArea = area.locator(this.blockGridEntry.filter({hasText: blockInAreaName}));
    await this.hasCount(blockInArea, count);
  }

  async getBlockAtRootDataElementKey(blockName: string, index: number = 0) {
    const blockGridEntrySelector = 'umb-block-grid-entry';
    return this.blockGridEntries.locator(`.umb-block-grid__layout-container > ${blockGridEntrySelector}`).filter({hasText: blockName}).nth(index).getAttribute('data-element-key');
  }

  async getBlockAreaKeyFromParentBlockDataElementKey(parentKey: string, index: number = 0) {
    const block = this.page.locator(`[data-element-key="${parentKey}"]`);
    return block.locator(this.blockGridAreasContainer).locator('.umb-block-grid__area-container > umb-block-grid-entries').nth(index).getAttribute('area-key');
  }

  async getBlockDataElementKeyInArea(parentBlockName: string, areaName: string, blockName: string, parentIndex: number = 0, childIndex: number = 0) {
    const parentBlock = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: parentBlockName})).nth(parentIndex);
    const area = parentBlock.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    const block = area.locator(this.blockGridEntry.filter({hasText: blockName})).nth(childIndex);
    return block.getAttribute('data-element-key');
  }

  async removeBlockFromArea(parentBlockName: string, areaName: string, blockName: string, parentIndex: number = 0, childIndex: number = 0) {
    const parentBlock = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: parentBlockName})).nth(parentIndex);
    const area = parentBlock.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    const block = area.locator(this.blockGridEntry.filter({hasText: blockName})).nth(childIndex);
    await this.hoverAndClick(block, block.getByLabel('delete'), {force: true});
  }

  async doesBlockAreaContainColumnSpan(blockWithAreaName: string, areaName: string, columnSpan: number, index: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: blockWithAreaName})).nth(index);
    const area = blockWithArea.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    await this.hasAttribute(area, 'data-area-col-span', columnSpan.toString());
  }

  async doesBlockAreaContainRowSpan(blockWithAreaName: string, areaName: string, rowSpan: number, index: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: blockWithAreaName})).nth(index);
    const area = blockWithArea.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    await this.hasAttribute(area, 'data-area-row-span', rowSpan.toString());
  }

  async clickInlineAddToAreaButton(parentBlockName: string, areaName: string, parentIndex: number = 0, buttonIndex: number = 1) {
    const parentBlock = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: parentBlockName})).nth(parentIndex);
    const area = parentBlock.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    await this.click(area.locator(this.inlineCreateBtn).nth(buttonIndex));
  }

  async addBlockToAreasWithExistingBlock(blockWithAreaName: string, areaName: string, parentIndex: number = 0, addToIndex: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock).filter({hasText: blockWithAreaName}).nth(parentIndex);
    await this.hover(blockWithArea);
    const area = blockWithArea.locator(this.blockGridAreasContainer).locator(`[data-area-alias="${areaName}"]`);
    const addBlockBtn = area.locator(this.inlineCreateBtn).nth(addToIndex);
    await this.hover(addBlockBtn, {force: true});
    await this.click(addBlockBtn, {force: true});
  }

  async doesBlockGridBlockWithAreaContainCreateLabel(blockWithAreaName: string, createLabel: string, index: number = 0) {
    const blockWithArea = this.blockGridEntry.locator(this.blockGridBlock.filter({hasText: blockWithAreaName})).nth(index);
    return await this.isVisible(blockWithArea.locator(this.blockGridAreasContainer).getByLabel(createLabel));
  }

  async doesPropertyContainValue(propertyName: string, value: string) {
    await expect(this.property.filter({hasText: propertyName}).locator('input')).toHaveValue(value);
  }

  async clickCreateButtonForModalWithElementTypeNameAndGroupName(headlineName: string, groupName: string) {
    await this.click(this.blockWorkspace.filter({hasText: `Add ${headlineName}`}).filter({hasText: groupName}).getByLabel('Create'));
  }

  async clickUpdateButtonForModalWithElementTypeNameAndGroupName(headlineName: string, groupName: string) {
    await this.click(this.blockWorkspace.filter({hasText: `Edit ${headlineName}`}).filter({hasText: groupName}).locator(this.updateBtn));
  }

  async clickExactCopyButton() {
    await this.click(this.exactCopyBtn);
  }

  async clickExactReplaceButton() {
    await this.click(this.replaceExactBtn);
  }

  async doesClipboardHaveCopiedBlockWithName(elementName: string, propertyName: string, blockName: string, index: number = 0) {
    await this.isVisible(this.clipboardEntryPicker.getByLabel(`${elementName} - ${propertyName} - ${blockName}`).nth(index));
  }

  async doesClipboardHaveCopiedBlocks(elementName: string, propertyName: string, index: number = 0) {
    await this.isVisible(this.clipboardEntryPicker.getByLabel(`${elementName} - ${propertyName}`).nth(index));
  }

  async doesClipboardContainCopiedBlocksCount(count: number) {
    await this.hasCount(this.clipboardEntryPicker.locator(this.menuItem), count);
  }

  async selectClipboardEntryWithName(elementName: string, propertyName: string, blockName: string, index: number = 0) {
    await this.doesClipboardHaveCopiedBlockWithName(elementName, propertyName, blockName, index);
    await this.click(this.clipboardEntryPicker.getByLabel(`${elementName} - ${propertyName} - ${blockName}`).nth(index));
  }

  async selectClipboardEntriesWithName(elementName: string, propertyName: string, index: number = 0) {
    await this.doesClipboardHaveCopiedBlocks(elementName, propertyName, index);
    await this.click(this.clipboardEntryPicker.getByLabel(`${elementName} - ${propertyName}`).nth(index));
  }

  async goToBlockGridBlockWithName(groupName: string, propertyName: string, blockName: string, index: number = 0) {
    const blockGridBlock = this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName}).locator(this.blockGridEntry).nth(index).filter({hasText: blockName});
    await this.click(blockGridBlock);
  }

  async goToBlockListBlockWithName(groupName: string, propertyName: string, blockName: string, index: number = 0) {
    const blocklistBlock = this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName}).locator(this.blockListEntry).nth(index).filter({hasText: blockName});
    await this.click(blocklistBlock);
  }

  async doesBlockEditorBlockWithNameContainValue(groupName: string, propertyName: string, inputType: string = ConstantHelper.inputTypes.general, value) {
    await expect(this.blockWorkspaceEditTab.filter({hasText: groupName}).locator(this.property).filter({hasText: propertyName}).locator(inputType)).toContainText(value);
  }

  async clickCloseButton() {
    await this.click(this.closeBtn);
  }

  async clickPasteButton() {
    await this.click(this.pasteBtn, {force: true});
  }

  async doesBlockListPropertyHaveBlockAmount(groupName: string, propertyName: string, amount: number) {
    await this.hasCount(this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName}).locator(this.blockListEntry), amount);
  }

  async doesBlockGridPropertyHaveBlockAmount(groupName: string, propertyName: string, amount: number) {
    await this.hasCount(this.workspaceEditTab.filter({hasText: groupName}).locator(this.workspaceEditProperties).filter({hasText: propertyName}).locator(this.blockGridEntry), amount);
  }

  async doesPropertyContainValidationMessage(groupName: string, propertyName: string, message: string) {
    await expect(this.blockWorkspaceEditTab.filter({hasText: groupName}).locator(this.property).filter({hasText: propertyName}).locator(this.validationMessage)).toContainText(message);
  }

  async clickInsertBlockButton() {
    await this.click(this.insertBlockBtn);
  }

  // TipTap
  async enterRTETipTapEditor(value: string) {
    await this.enterText(this.tipTapEditor, value);
  }

  async typeRTETipTapEditorValue(value: string, toClearFirst = false) {
    await this.typeText(this.tipTapEditor, value, {clearFirst: toClearFirst});
  }

  async clickCreateBlockModalButtonAndWaitForModalToClose() {
    await this.click(this.modalCreateBtn);
    await this.waitForHidden(this.backofficeModalContainer);
  }

  async clickUpdateBlockModalButtonAndWaitForModalToClose() {
    await this.click(this.modalUpdateBtn);
    await this.waitForHidden(this.backofficeModalContainer);
  }
  async enterRTETipTapEditorWithName(name: string , value: string){
    const tipTapEditorLocator = this.page.locator(`[data-mark="property:${name}"]`).locator(this.tipTapEditor);
    await this.enterText(tipTapEditorLocator, value);
  }

  async clickTipTapToolbarIconWithTitle(iconTitle: string) {
    await this.click(this.tipTapPropertyEditor.getByTitle(iconTitle, {exact: true}).locator('svg'));
  }

  async doesUploadedSvgThumbnailHaveSrc(imageSrc: string) {
    await this.hasAttribute(this.uploadedSvgThumbnail, 'src', imageSrc);
  }

  async doesRichTextEditorBlockContainLabel(richTextEditorAlias: string, label: string) {
    await expect(this.page.getByTestId(`property:${richTextEditorAlias}`).locator(this.rteBlock)).toContainText(label);
  }

  async doesBlockEditorModalContainEditorSize(editorSize: string, elementName: string) {
    await this.isVisible(this.backofficeModalContainer.locator(`[size="${editorSize}"]`).locator(`[headline="Add ${elementName}"]`));
  }

  async doesBlockEditorModalContainInline(richTextEditorAlias: string, elementName: string) {
    await this.containsText(this.page.getByTestId(`property:${richTextEditorAlias}`).locator(this.tiptapInput).locator(this.rteBlockInline), elementName);
  }

  async doesBlockHaveBackgroundColor(elementName: string, backgroundColor: string) {
    await this.isVisible(this.page.locator('umb-block-type-card', {hasText: elementName}).locator(`[style="background-color:${backgroundColor};"]`));
  }

  async doesBlockHaveIconColor(elementName: string, backgroundColor: string) {
    await this.isVisible(this.page.locator('umb-block-type-card', {hasText: elementName}).locator(`[color="${backgroundColor}"]`));
  }

  async addElementDomain(domainName: string, languageName: string) {
    await this.clickCultureAndHostnamesButton();
    await this.clickAddNewHostnameButton();
    await this.enterDomain(domainName);
    await this.selectHostnameLanguageOption(languageName);
    await this.clickSaveModalButton();
  }

  // Scheduled Publishing
  async clickViewMoreOptionsButton() {
    await this.click(this.viewMoreOptionsBtn);
  }

  async clickSchedulePublishButton() {
    await this.click(this.schedulePublishBtn);
  }

  async clickSchedulePublishModalButton() {
    await this.click(this.schedulePublishModalBtn);
  }

  async enterPublishTime(time: string, index: number = 0) {
    const publishAtTxt = this.elementScheduleModal.locator('.publish-date').nth(index).locator('uui-form-layout-item').first().locator('#input');
    await this.enterText(publishAtTxt, time);
  }

  async enterUnpublishTime(time: string, index: number = 0) {
    const unpublishAtTxt = this.elementScheduleModal.locator('.publish-date').nth(index).locator('uui-form-layout-item').last().locator('#input');
    await this.enterText(unpublishAtTxt, time);
  }

  async doesPublishAtValidationMessageContainText(text: string) {
    await this.containsText(this.publishAtValidationMessage, text);
  }

  async doesUnpublishAtValidationMessageContainText(text: string) {
    await this.containsText(this.unpublishAtValidationMessage, text);
  }

  async doesLastPublishedContainText(text: string) {
    await this.containsText(this.lastPublished, text);
  }

  async doesPublishAtContainText(text: string) {
    await this.containsText(this.publishAt, text);
  }

  async doesRemoveAtContainText(text: string) {
    await this.containsText(this.removeAt, text);
  }

  async clickSelectAllCheckbox() {
    await this.click(this.selectAllCheckbox);
  }

  async doesSchedulePublishModalButtonContainDisabledTag(hasDisabledTag: boolean = false) {
    if (!hasDisabledTag) {
      await expect(this.schedulePublishModalBtn).not.toHaveAttribute('disabled', '');
    } else {
      await this.hasAttribute(this.schedulePublishModalBtn, 'disabled', '');
    }
  }

  async clickInlineBlockCaretButtonForName(blockEditorName: string, index: number = 0) {
    const caretButtonLocator = this.blockListEntry.filter({hasText: blockEditorName}).nth(index).locator('uui-symbol-expand svg');
    await this.click(caretButtonLocator);
  }

  async doesTiptapHaveWordCount(count: number) {
    await this.hasText(this.tiptapStatusbarWordCount, `${count} words`);
  }

  async doesTiptapHaveCharacterCount(count: number) {
    await this.hasText(this.tiptapStatusbarWordCount, `${count} characters`);
  }

  async clickTiptapWordCountButton() {
    await this.click(this.tiptapStatusbarWordCount);
  }

  async doesElementPathHaveText(text: string) {
    await this.hasText(this.tiptapStatusbarElementPath, text);
  }

  async clickConfirmToPublishButton() {
    await this.click(this.confirmToPublishBtn);
    // Extra wait to ensure publish process starts
    await this.waitForTimeout(ConstantHelper.wait.medium);
  }

  async clickPublishWithDescendantsButton() {
    await this.click(this.publishWithDescendantsBtn);
  }

  async clickIncludeUnpublishedDescendantsToggle() {
    await this.click(this.includeUnpublishedDescendantsToggle);
  }

  async clickPublishWithDescendantsModalButton() {
    await this.click(this.publishWithDescendantsModalBtn);
  }

  async doesElementVariantLanguageItemHaveCount(count: number) {
    await this.hasCount(this.elementVariantLanguageItem, count);
  }

  async doesElementVariantLanguageItemHaveName(name: string) {
    await this.containsText(this.elementVariantLanguagePicker, name);
  }

  async clickSchedulePublishLanguageButton(languageName: string) {
    await this.click(this.page.getByRole('menu').filter({hasText: languageName}));
  }

  async clickBlockCardWithName(name: string, toForce: boolean = false) {
    const blockWithNameLocator = this.page.locator('uui-card-block-type', {hasText: name});
    // The card can sit below the fold in the nested-block picker; scrollIntoView brings it in and, unlike
    // the raw scrollIntoViewIfNeeded, waits for visibility first so a missing card fails fast.
    await this.scrollIntoView(blockWithNameLocator);
    await this.click(blockWithNameLocator, {force: toForce});
  }

  async clickStyleSelectButton() {
    await this.click(this.styleSelectBtn);
  }

  async clickCascadingMenuItemWithName(name: string) {
    const menuItemLocator = this.cascadingMenuContainer.locator(`uui-menu-item[label="${name}"]`);
    await this.click(menuItemLocator);
  }

  async hoverCascadingMenuItemWithName(name: string) {
    const menuItemLocator = this.cascadingMenuContainer.locator(`uui-menu-item[label="${name}"]`);
    await this.hover(menuItemLocator);
  }

  async selectAllRTETipTapEditorText() {
    await this.click(this.tipTapEditor);
    await this.pressKey(this.tipTapEditor, 'Control+A');
  }

  async clearTipTapEditor() {
    await this.waitForVisible(this.tipTapEditor);
    // We use the middle mouse button click so we don't accidentally open a block in the RTE. This solution avoids that.
    await this.tipTapEditor.click({button: "middle"});
    await this.pressKey(this.tipTapEditor, 'Control+A');
    await this.pressKey(this.tipTapEditor, 'Backspace');
  }

  async clickBlockElementInRTEWithName(elementTypeName: string) {
    const blockElementLocator = this.page.locator('uui-ref-node umb-ufm-render').filter({hasText: elementTypeName});
    await this.click(blockElementLocator, {force: true});
  }

  async doesModalFormValidationMessageContainText(text: string) {
    await this.containsText(this.modalFormValidationMessage, text);
  }

  async enterSearchKeywordInTreePickerModal(keyword: string) {
    // The search input lives behind the modal's Search tab and is not visible while the Browse tab is active.
    await this.click(this.treePickerSearchTabBtn);
    await this.enterText(this.treePickerSearchTxt, keyword);
    await this.pressKey(this.treePickerSearchTxt, 'Enter');
  }

  async enterSearchKeywordInMediaPickerModal(keyword: string) {
    await this.enterText(this.mediaPickerSearchTxt, keyword);
    await this.pressKey(this.mediaPickerSearchTxt, 'Enter');
  }

  async enterSearchKeywordInMemberPickerModal(keyword: string) {
    await this.enterText(this.memberPickerSearchTxt, keyword);
    await this.pressKey(this.memberPickerSearchTxt, 'Enter');
  }

  async isElementNameReadOnly() {
    await expect(this.elementNameTxt).toHaveAttribute('readonly');
  }

  // Block Custom View
  async isBlockCustomViewVisible(blockCustomViewLocator: string, isVisible: boolean = true) {
    await this.isVisible(this.page.locator(blockCustomViewLocator), isVisible);
  }

  async isSingleBlockElementVisible(isVisible: boolean = true) {
    const count = await this.refListBlock.count();
    if (isVisible) {
      expect(count, `Expected only one element, but found ${count}`).toBe(1);
    } else {
      expect(count, `Expected only one element, but found ${count}`).toBe(0);
    }
    await this.isVisible(this.refListBlock, isVisible);
  }

  async doesBlockCustomViewHaveValue(customBlockViewLocator: string, valueText: string) {
    const locator = this.page.locator(`${customBlockViewLocator} p`);
    await this.waitForVisible(locator);
    await this.hasText(locator, valueText);
  }

  async clickPropertyActionWithName(name: string) {
    const actionLocator = this.propertyActionMenu.locator(`umb-property-action uui-menu-item[label="${name}"]`);
    await this.click(actionLocator);
  }

  async isElementWithNameVisibleInList(elementName: string, isVisible: boolean = true) {
    await this.isVisible(this.elementTableColumnName.filter({hasText: elementName}), isVisible);
  }

  async selectElementBlueprintWithName(blueprintName: string) {
    const blueprintLocator = this.elementCreateOptionsModal.locator('uui-menu-item', {hasText: blueprintName});
    await this.click(blueprintLocator);
  }

  async doesElementModalHaveText(text: string) {
    await this.containsText(this.elementCreateOptionsModal, text);
  }

  async doesElementCollectionViewItemsHaveCount(pageSize: number){
    await this.hasCount(this.elementCollectionViewCustomRows, pageSize);
  }

  async isElementCollectionViewItemWithNameVisible(itemName: string, index: number = 0){
    await expect(this.elementCollectionViewCustomRows.nth(index)).toContainText(itemName);
  }

  async clickPaginationNextButton(){
    await this.click(this.nextPaginationBtn);
  }

  // Entity Data Picker
  async chooseCollectionMenuItemWithName(name: string) {
    await this.clickChooseButton();
    await this.click(this.collectionMenu.locator('umb-collection-menu-item', {hasText: name}));
    await this.clickChooseContainerButton();
    await this.page.waitForTimeout(500);
  }

  async chooseTreeMenuItemWithName(name: string, parentNames: string[] = []) {
    await this.clickChooseButton();
    for (const itemName of parentNames) {
      await this.click(this.entityPickerTree.locator('umb-tree-item').getByLabel(`Expand child items for ${itemName}`));
    }
    await this.click(this.container.getByLabel(name));
    await this.clickChooseContainerButton();
    await this.page.waitForTimeout(500);
  }

  async isChooseButtonVisible(isVisible: boolean = true) {
    await this.isVisible(this.chooseBtn, isVisible);
  }

  async clickElementNotificationOptionWithName(name: string) {
    const notificationOptionLocator = this.page.locator(`umb-element-notifications-modal [id$="${name}"]`).locator('#toggle');
    await this.click(notificationOptionLocator);
  }

  async switchLanguage(languageName: string) {
    await this.click(this.languageToggle);
    const languageOptionLocator = this.elementVariantDropdown.locator('.culture-variant').filter({hasText: languageName});
    await this.click(languageOptionLocator);
    await expect(languageOptionLocator).toContainClass('selected');
  }

  async clickAddBlockListElementWithName(blockName: string) {
    const createNewButtonLocator = this.page.getByTestId(`property:${blockName.toLowerCase()}`).getByLabel('Create new');
    await this.click(createNewButtonLocator);
  }

  async isAddBlockListElementWithNameDisabled(blockName: string) {
    const createNewButtonLocator = this.page.getByTestId(`property:${blockName.toLowerCase()}`).locator('uui-button[label="Create new"]');
    await expect(createNewButtonLocator).toHaveAttribute('disabled');
  }

  async isAddBlockListElementWithNameVisible(blockName: string) {
    const createNewButtonLocator = this.page.getByTestId(`property:${blockName.toLowerCase()}`).locator('uui-button[label="Create new"]');
    await this.waitForVisible(createNewButtonLocator);
    await expect(createNewButtonLocator).not.toHaveAttribute('disabled');
  }

  async enterBlockPropertyValue(propertyName: string, value: string) {
    const property = this.blockProperty.filter({hasText: propertyName});
    await this.enterText(property.locator('input'), value);
  }

  async isBlockPropertyEditable(propertyName: string, isEditable: boolean = true) {
    const propertyLocator = this.blockProperty.filter({hasText: propertyName}).locator('#input');
    await this.waitForVisible(propertyLocator);
    await expect(propertyLocator).toBeEditable({editable: isEditable});
  }

  async isInlineBlockPropertyVisible(propertyName: string, isVisible: boolean = true) {
    const propertyLocator = this.blockListEntry.locator(this.blockProperty).filter({hasText: propertyName});
    await this.isVisible(propertyLocator, isVisible);
  }

  async isInlineBlockPropertyVisibleForBlockWithName(blockName: string, propertyName: string, isVisible: boolean = true, index: number = 0) {
    const blockEntryLocator = this.blockListEntry.filter({hasText: blockName}).nth(index);
    const propertyLocator = blockEntryLocator.locator(this.blockProperty).filter({hasText: propertyName});
    await this.isVisible(propertyLocator, isVisible);
  }

  async enterInlineBlockPropertyValue(propertyName: string, value: string, index: number = 0) {
    const propertyLocator = this.blockListEntry.nth(index).locator(this.blockProperty).filter({hasText: propertyName});
    await this.enterText(propertyLocator.locator('input'), value);
  }

  async doesInlineBlockPropertyHaveValue(propertyName: string, value: string, index: number = 0) {
    const propertyLocator = this.blockListEntry.nth(index).locator(this.blockProperty).filter({hasText: propertyName}).locator('input');
    await this.hasValue(propertyLocator, value);
  }

  async clickConfirmTrashButtonAndWaitForElementToBeTrashed() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickConfirmTrashButton(), ConstantHelper.statusCodes.ok);
  }

  async clickConfirmEmptyRecycleBinButtonAndWaitForRecycleBinToBeEmptied() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.recycleBinElement, this.clickConfirmEmptyRecycleBinButton(), ConstantHelper.statusCodes.ok);
  }

  async clickConfirmToPublishButtonAndWaitForElementToBePublished() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickConfirmToPublishButton(), ConstantHelper.statusCodes.ok);
  }

  async isLinkPickerAddButtonEnabled() {
    await expect(this.linkPickerAddBtn).toBeEnabled();
  }

  async isLinkPickerAddButtonDisabled() {
    await expect(this.linkPickerAddBtn).toBeDisabled();
  }

  async clickLinkPickerCloseButton() {
    await this.click(this.linkPickerCloseBtn);
  }

  async clickLinkPickerAddButton() {
    await this.click(this.linkPickerAddBtn);
  }

  async clickLinkPickerTargetToggle() {
    await this.click(this.linkPickerTargetToggle);
  }

  async clickConfirmToResetButton() {
    await this.click(this.confirmToResetBtn);
  }

  async doesTextStringHaveExpectedValue(expectedValue: string) {
    await this.hasValue(this.textstringTxt, expectedValue);
  }

  async doesTextAreaHaveExpectedValue(expectedValue: string) {
    await this.hasValue(this.textAreaTxt, expectedValue);
  }

  async clickElementButton() {
    await this.click(this.elementBtn);
  }

  async clickElementFolderButton() {
    await this.click(this.elementFolderBtn);
  }

  async clickCreateFolderButtonAndWaitForElementFolderToBeCreated() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.elementFolder, this.clickCreateFolderButton(), ConstantHelper.statusCodes.created);
  }

  async clickConfirmCreateFolderButtonAndWaitForElementFolderToBeCreated() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.elementFolder, this.clickConfirmCreateFolderButton(), ConstantHelper.statusCodes.created);
  }

  async clickConfirmRenameFolderButtonAndWaitForElementFolderToBeRenamed() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.elementFolder, this.clickConfirmRenameButton(), ConstantHelper.statusCodes.ok);
  }

  async clickConfirmTrashButtonAndWaitForElementFolderToBeTrashed() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.elementFolder, this.clickConfirmTrashButton(), ConstantHelper.statusCodes.ok);
  }

  async clickConfirmToUnpublishButtonAndWaitForElementToBeUnpublished() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.element, this.clickConfirmToUnpublishButton(), ConstantHelper.statusCodes.ok);
  }

  async clickDeleteButtonForTrashedElememtWithName(elementName: string) {
    const trashedElementLocator = this.page.locator('uui-menu-item[label="' + elementName + '"]');
    const deleteButtonLocator = trashedElementLocator.getByLabel('Delete', {exact: true});
    await this.hoverAndClick(trashedElementLocator, deleteButtonLocator, {force: true});
  }

  async clickConfirmToDeleteButtonAndWaitForElementToBeDeleted() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.recycleBinElement, () => this.clickConfirmToDeleteButton(), ConstantHelper.statusCodes.ok, ConstantHelper.httpMethods.delete);
  }

  async clickEntityActionOnElementWithName(elementName: string) {
    const elementLocator = this.page.locator('uui-menu-item[label="' + elementName + '"]');
    const firstEntityActionButton = elementLocator.locator(this.entityActionsBundle).locator('uui-button #button');
    await this.hoverAndClick(elementLocator, firstEntityActionButton, {force: true});
  }

  async isEntityActionForElementWithNameHidden(elementName: string) {
    const elementLocator = this.page.locator('uui-menu-item[label="' + elementName + '"]');
    const entityActionLocator = elementLocator.locator(this.entityActionsBundle);
    await expect(entityActionLocator).toBeHidden();
  }

  async isNoReferencesTextVisible() {
    await this.isVisible(this.noReferencesText);
    await expect(this.noReferencesText).toHaveText('This item has no references.');
  }

  async doesReferencesItemsInInfoTabHaveCount(count: number) {
    await this.hasCount(this.referencesItemsInInfoTab, count);
  }
}
