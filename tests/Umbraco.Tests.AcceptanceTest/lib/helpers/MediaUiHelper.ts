import {UiBaseLocators} from "./UiBaseLocators";
import {expect, Locator, Page} from "@playwright/test";
import {ConstantHelper} from "./ConstantHelper";

export class MediaUiHelper extends UiBaseLocators {
  private readonly createMediaItemBtn: Locator;
  private readonly mediaNameTxt: Locator;
  private readonly actionModalCreateBtn: Locator;
  private readonly trashBtn: Locator;
  private readonly restoreThreeDotsBtn: Locator;
  private readonly confirmEmptyRecycleBinBtn: Locator;
  private readonly mediaCreateBtn: Locator;
  private readonly mediaListHeader: Locator;
  private readonly mediaCardItemsValues: Locator;
  private readonly mediaListView: Locator;
  private readonly mediaGridView: Locator;
  private readonly mediaListNameValues: Locator;
  private readonly bulkTrashBtn: Locator;
  private readonly bulkMoveToBtn: Locator;
  private readonly mediaHeader: Locator;
  private readonly mediaHeaderActionsMenu: Locator;
  private readonly emptyRecycleBinBtn: Locator;
  private readonly mediaTreeItem: Locator;
  private readonly mediaPopoverLayout: Locator;
  private readonly mediaWorkspace: Locator;
  private readonly mediaCollectionUploadInput: Locator;
  private readonly focalPointImg: Locator;
  private readonly cropZoomSlider: Locator;
  private readonly saveCropBtn: Locator;
  private readonly imageCropperPreview: Locator;
  private readonly infoTab: Locator;
  private readonly referencesItemsInInfoTab: Locator;
  private readonly mediaLinkInInfoTab: Locator;
  private readonly dropzoneMediaTypePickerModal: Locator;
  private readonly removeFilesBtn: Locator;

  constructor(page: Page) {
    super(page);
    this.createMediaItemBtn = page.locator('umb-create-media-collection-action').getByLabel('Create');
    this.mediaNameTxt = page.locator('#name-input #input');
    this.actionModalCreateBtn = page.locator('#action-modal').getByLabel('Create');
    this.trashBtn = page.getByLabel(/^Trash(…)?$/);
    this.restoreThreeDotsBtn = page.getByRole('button', {name: 'Restore…'});
    this.confirmEmptyRecycleBinBtn = page.locator('#confirm').getByLabel('Empty recycle bin', {exact: true});
    this.mediaCreateBtn = this.page.locator('umb-collection-toolbar').getByLabel('Create');
    this.mediaListView = this.page.locator('umb-media-table-collection-view');
    this.mediaGridView = this.page.locator('umb-media-grid-collection-view');
    this.mediaListHeader = this.mediaListView.locator('uui-table-head-cell span');
    this.mediaCardItemsValues = this.mediaCardItems.locator('#name');
    this.mediaListNameValues = this.mediaListView.locator('umb-media-table-column-name span');
    this.bulkTrashBtn = page.locator('umb-entity-bulk-action uui-button').filter({hasText: 'Trash'});
    this.bulkMoveToBtn = page.locator('umb-entity-bulk-action uui-button').filter({hasText: 'Move to'});
    this.mediaHeader = page.getByRole('heading', {name: 'Media'});
    this.mediaHeaderActionsMenu = page.locator('#header #action-modal');
    this.emptyRecycleBinBtn = page.locator('[label="Empty recycle bin"]').locator('svg');
    this.mediaTreeItem = page.locator('umb-media-tree-item');
    this.mediaPopoverLayout = page.locator('umb-popover-layout');
    this.mediaWorkspace = page.locator('umb-media-workspace-editor');
    // The collection's dropzone handles a file picked through its input the same way as a dropped file.
    this.mediaCollectionUploadInput = page.locator('umb-media-collection umb-dropzone-media uui-file-dropzone #input');
    this.focalPointImg = page.locator('umb-image-cropper-focus-setter #image');
    this.cropZoomSlider = page.locator('umb-image-cropper uui-slider input');
    this.saveCropBtn = page.locator('umb-image-cropper').getByRole('button', {name: 'Save', exact: true});
    this.imageCropperPreview = page.locator('umb-image-cropper-preview');
    this.infoTab = page.getByTestId('workspace:view-link:Umb.WorkspaceView.Media.Info');
    this.referencesItemsInInfoTab = page.locator('umb-entity-references-workspace-info-app uui-ref-list umb-entity-item-ref');
    this.mediaLinkInInfoTab = page.locator('umb-media-links-workspace-info-app a.link-item');
    this.dropzoneMediaTypePickerModal = page.locator('umb-dropzone-media-type-picker-modal');
    this.removeFilesBtn = page.locator('umb-input-upload-field').getByRole('button', {name: 'Clear file(s)', exact: true});
  }

  async clickCreateMediaItemButton() {
    await this.click(this.createMediaItemBtn);
  }

  async enterMediaItemName(name: string) {
    await this.enterText(this.mediaNameTxt, name, {verify: true});
  }

  async clickMediaTypeWithNameButton(mediaTypeName: string) {
    await this.click(this.page.getByLabel(mediaTypeName, {exact: true}));
  }

  async doesMediaCardsContainAmount(count: number) {
    await this.hasCount(this.mediaCardItems, count);
  }

  async doesMediaCardContainText(name: string) {
    await this.containsText(this.mediaCardItems, name);
  }

  async clickTrashButton() {
    await this.click(this.trashBtn);
  }

  async restoreMediaItem(name: string) {
    await this.clickActionsMenuForName(name);
    await this.click(this.restoreThreeDotsBtn);
    await this.page.waitForTimeout(ConstantHelper.wait.medium);
    await this.clickRestoreButton();
  }

  async deleteMediaItem(name: string) {
    await this.clickActionsMenuForName(name);
    await this.clickDeleteActionMenuOption();
    await this.clickConfirmToDeleteButton();
  }

  async deleteMediaItemAndWaitForMediaToBeDeleted(name: string) {
    await this.clickActionsMenuForName(name);
    await this.clickDeleteActionMenuOption();
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.media, this.clickConfirmToDeleteButton(), ConstantHelper.statusCodes.ok);
  }

  async clickCreateMediaWithType(mediaTypeName: string) {
    await this.click(this.mediaCreateBtn);
    await this.clickMediaTypeInPopoverByName(mediaTypeName);
  }

  async clickMediaTypeName(mediaTypeName: string) {
    await this.click(this.documentTypeNode.filter({hasText: mediaTypeName}));
  }

  async clickMediaTypeInPopoverByName(mediaTypeName: string) {
    await this.click(this.mediaPopoverLayout.getByLabel(mediaTypeName));
  }

  async clickEmptyRecycleBinButton() {
    await this.hoverAndClick(this.recycleBinMenuItem, this.emptyRecycleBinBtn, {force: true});
    await expect(this.confirmEmptyRecycleBinBtn).toBeVisible({timeout: ConstantHelper.timeout.long});
  }

  async clickConfirmEmptyRecycleBinButton() {
    await this.click(this.confirmEmptyRecycleBinBtn, {force: true, timeout: ConstantHelper.timeout.long});
  }

  async clickCreateModalButton() {
    await this.click(this.actionModalCreateBtn);
  }

  async clickMediaCaretButtonForName(name: string) {
    await this.click(this.page.locator(`umb-media-tree-item [label="${name}"]`).locator('#caret-button'));
  }

  async openMediaCaretButtonForName(name: string) {
    const menuItem = this.page.locator(`umb-media-tree-item [label="${name}"]`);
    const isCaretButtonOpen = await menuItem.getAttribute('show-children');

    if (isCaretButtonOpen === null) {
      await this.clickMediaCaretButtonForName(name);
    }
  }

  async doesMediaGridValuesMatch(expectedValues: string[]) {
    for (const [index, text] of expectedValues.entries()) {
      await expect(this.mediaCardItemsValues.nth(index)).toHaveText(text);
    }
  }

  async doesMediaListHeaderValuesMatch(expectedValues: string[]) {
    for (const [index, text] of expectedValues.entries()) {
      await expect(this.mediaListHeader.nth(index)).toHaveText(text);
    }
  }

  async doesMediaListNameValuesMatch(expectedValues: string[]) {
    for (const [index, text] of expectedValues.entries()) {
      await expect(this.mediaListNameValues.nth(index)).toHaveText(text);
    }
  }

  async isMediaGridViewVisible(isVisible: boolean = true) {
    await this.isVisible(this.mediaGridView, isVisible);
  }

  async isMediaListViewVisible(isVisible: boolean = true) {
    await this.isVisible(this.mediaListView, isVisible);
  }

  async doesMediaWorkspaceHaveText(text: string) {
    await this.containsText(this.mediaWorkspace, text);
  }

  async clickBulkTrashButton() {
    await this.click(this.bulkTrashBtn);
  }

  async clickBulkMoveToButton() {
    await this.click(this.bulkMoveToBtn);
  }

  async isMediaCardWithNameSelected(mediaName: string, isSelected: boolean = true) {
    const mediaLocator = this.mediaCardItems.filter({hasText: mediaName});
    if (isSelected) {
      await expect(mediaLocator).toHaveAttribute('selected');
    } else {
      await expect(mediaLocator).not.toHaveAttribute('selected');
    }
  }

  async clickModalTextByName(name: string) {
    await this.click(this.sidebarModal.getByLabel(name, {exact: true}));
  }

  async reloadMediaTree() {
    await this.click(this.mediaHeader);
    await this.click(this.mediaHeaderActionsMenu, {force: true});
    await this.clickReloadChildrenActionMenuOption();
  }

  async isMediaTreeItemVisible(name: string, isVisible: boolean = true) {
    return await this.isVisible(this.mediaTreeItem.getByLabel(name, {exact: true}), isVisible);
  }

  async doesMediaItemInTreeHaveThumbnail(name: string, thumbnailIconName: string) {
    const mediaThumbnailIconLocator = this.page.locator(`umb-media-tree-item [label="${name}"]`).locator('#icon-container #icon');
    await this.hasAttribute(mediaThumbnailIconLocator, 'name', thumbnailIconName);
  }

  async isChildMediaVisible(parentName: string, childName: string, isVisible: boolean = true) {
    return await this.isVisible(this.mediaTreeItem.filter({hasText: parentName}).getByText(childName, {exact: true}), isVisible);
  }

  async clickCaretButtonForMediaName(name: string) {
    await this.click(this.mediaTreeItem.filter({hasText: name}).last().locator('#caret-button').last());
  }

  async goToMediaWithName(mediaName: string) {
    await this.click(this.mediaTreeItem.getByText(mediaName, {exact: true}));
  }

  /**
   * Opens a media item and waits for its collection of children to load.
   * Until then the collection's dropzone has no parent yet, so a file uploaded earlier is created at the media root.
   */
  async goToMediaWithNameAndWaitForCollectionToLoad(mediaName: string, mediaId: string) {
    const collectionResponse = this.waitForResponse(
      (response) => response.url().includes(ConstantHelper.apiEndpoints.mediaCollection) && new URL(response.url()).searchParams.get('id') === mediaId && response.ok(),
    );
    await this.goToMediaWithName(mediaName);
    await collectionResponse;
  }

  async clickSaveButtonAndWaitForMediaToBeCreated() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.media, this.clickSaveButton(), ConstantHelper.statusCodes.created);
  }

  async clickSaveButtonAndWaitForMediaToBeUpdated() {
    return await this.clickSaveButtonAndWaitForWorkspaceToBeSaved(ConstantHelper.apiEndpoints.media, ConstantHelper.workspaceActions.mediaSave);
  }

  async clickConfirmTrashButtonAndWaitForMediaToBeTrashed(expectedCount: number = 1) {
    if (expectedCount === 1) {
      return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.media, this.clickConfirmTrashButton(), ConstantHelper.statusCodes.ok, ConstantHelper.httpMethods.put);
    }
    return await this.waitForMultipleResponsesAfterExecutingPromise(ConstantHelper.apiEndpoints.media, this.clickConfirmTrashButton(), ConstantHelper.statusCodes.ok, expectedCount, ConstantHelper.httpMethods.put);
  }

  async clickConfirmEmptyRecycleBinButtonAndWaitForRecycleBinToBeEmptied() {
    return await this.waitForResponseAfterExecutingPromise(ConstantHelper.apiEndpoints.recycleBinMedia, this.clickConfirmEmptyRecycleBinButton(), ConstantHelper.statusCodes.ok);
  }

  async clickChooseModalButtonAndWaitForMediaWithIdsToBeMoved(mediaIds: string[]) {
    // Wait for the move of each specific media id, so the assertion can't race an unrelated /move response.
    await Promise.all([
      ...mediaIds.map((id) =>
        this.waitForResponse(
          (resp) =>
            resp.url().includes(`/media/${id}/move`) &&
            resp.status() === ConstantHelper.statusCodes.ok,
        ),
      ),
      this.clickChooseModalButton(),
    ]);
  }

  /**
   * Uploads files through the dropzone of the open media collection, as a drop would.
   * When the collection belongs to a media item, open it with {@link goToMediaWithNameAndWaitForCollectionToLoad} first.
   */
  async uploadFilesToMediaCollection(filePaths: string[]) {
    await this.setInputFiles(this.mediaCollectionUploadInput, filePaths);
  }

  /**
   * Checks the card of a created media item in the collection.
   * Upload placeholders are rendered as cards too, but they are not matched: only a created media item has a media data-mark.
   */
  async isMediaItemCardWithNameVisible(name: string, isVisible: boolean = true) {
    await this.isVisible(this.page.locator(`uui-card-media[data-mark^="media:"][name="${name}"]`), isVisible);
  }

  async isUploadPlaceholderWithFileNameFailed(fileName: string) {
    await this.isVisible(this.page.locator(`uui-card-media.media-placeholder-item[name="${fileName}"] umb-temporary-file-badge[error]`));
  }

  /**
   * Sets the focal point by clicking the image in the image cropper.
   * @param widthPercentage - Horizontal position, as a percentage of the image width from its left edge
   * @param heightPercentage - Vertical position, as a percentage of the image height from its top edge
   */
  async setFocalPoint(widthPercentage: number = 50, heightPercentage: number = 50) {
    // The click position is computed from the rendered box, which is only final once the image has loaded.
    await expect(this.focalPointImg).toHaveJSProperty('complete', true);
    const box = await this.focalPointImg.boundingBox();
    if (!box) {
      throw new Error('Focal point image has no bounding box');
    }
    await this.click(this.focalPointImg, {position: {x: (box.width * widthPercentage) / 100, y: (box.height * heightPercentage) / 100}});
  }

  async clickCropWithLabel(cropLabel: string) {
    await this.click(this.imageCropperPreview.filter({has: this.page.getByText(cropLabel, {exact: true})}));
  }

  async zoomCropToMaximum() {
    await this.pressKey(this.cropZoomSlider, 'End');
  }

  async clickSaveCropButton() {
    await this.click(this.saveCropBtn);
  }

  async isCropWithLabelUserDefined(cropLabel: string) {
    const cropPreview = this.imageCropperPreview.filter({has: this.page.getByText(cropLabel, {exact: true})});
    await this.isVisible(cropPreview.locator('#user-defined'));
  }

  async isMediaTypeOptionInDropzoneMediaTypePickerVisible(mediaTypeName: string, isVisible: boolean = true) {
    await this.isVisible(this.dropzoneMediaTypePickerModal.getByRole('button', {name: mediaTypeName, exact: true}), isVisible);
  }

  async chooseMediaTypeInDropzoneMediaTypePicker(mediaTypeName: string) {
    await this.click(this.dropzoneMediaTypePickerModal.getByRole('button', {name: mediaTypeName, exact: true}));
  }

  async clickRemoveFilesButton() {
    await this.click(this.removeFilesBtn);
  }

  async clickInfoTab() {
    await this.click(this.infoTab);
  }

  async doesReferencesItemsInInfoTabHaveCount(count: number) {
    await this.hasCount(this.referencesItemsInInfoTab, count);
  }

  async doesMediaLinkInInfoTabHaveUrl(url: string) {
    await this.hasAttribute(this.mediaLinkInInfoTab, 'href', url);
  }

  /**
   * Clicks the media link in the info tab, which opens the file in a new page.
   * @returns The new page, once it has loaded
   */
  async clickMediaLinkInInfoTabAndWaitForNewPage() {
    const [newPage] = await Promise.all([
      this.page.context().waitForEvent('page'),
      this.click(this.mediaLinkInInfoTab),
    ]);
    await newPage.waitForLoadState();
    return newPage;
  }

  /** @deprecated Prefer {@link clickChooseModalButtonAndWaitForMediaWithIdsToBeMoved}, which waits per media id (deterministic); kept for backwards compatibility. */
  async clickChooseModalButtonAndWaitForMediaItemsToBeMoved(movedMediaItems: number) {
    return await this.waitForMultipleResponsesAfterExecutingPromise('/move', this.clickChooseModalButton(), ConstantHelper.statusCodes.ok, movedMediaItems);
  }
}
