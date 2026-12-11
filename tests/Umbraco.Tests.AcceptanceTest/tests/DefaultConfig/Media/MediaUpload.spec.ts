import {ConstantHelper, NotificationConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const fixturePath = './fixtures/mediaLibrary/';
// The dropzone names each media item after its file, without the extension.
const uploadedFiles = [
  {filePath: 'Umbraco.png', mediaName: 'Umbraco', mediaTypeName: 'Image'},
  {filePath: 'Article.pdf', mediaName: 'Article', mediaTypeName: 'Article'},
  {filePath: 'Audio.mp3', mediaName: 'Audio', mediaTypeName: 'Audio'},
  {filePath: 'File.txt', mediaName: 'File', mediaTypeName: 'File'},
];
const disallowedFile = {filePath: 'DisallowedFile.aspx', mediaName: 'DisallowedFile'};
const folderName = 'TestFolderForUpload';
const restrictedParentName = 'TestParentAllowingOnlyFolders';
const restrictedMediaTypeName = 'TestMediaTypeAllowingOnlyFolders';
const twoImageTypesParentName = 'TestParentAllowingTwoImageTypes';
const twoImageTypesParentMediaTypeName = 'TestMediaTypeAllowingTwoImageTypes';
const secondImageMediaTypeName = 'TestSecondImageMediaType';
const replacedFileMediaName = 'TestFileToReplace';

async function removeTestData(umbracoApi) {
  for (const file of uploadedFiles) {
    await umbracoApi.media.ensureNameNotExists(file.mediaName);
  }
  for (const mediaName of [disallowedFile.mediaName, folderName, restrictedParentName, twoImageTypesParentName, replacedFileMediaName]) {
    await umbracoApi.media.ensureNameNotExists(mediaName);
  }
  for (const mediaTypeName of [restrictedMediaTypeName, twoImageTypesParentMediaTypeName, secondImageMediaTypeName]) {
    await umbracoApi.mediaType.ensureNameNotExists(mediaTypeName);
  }
}

test.beforeEach(async ({umbracoApi, umbracoUi}) => {
  await removeTestData(umbracoApi);
  await umbracoUi.goToBackOffice();
});

test.afterEach(async ({umbracoApi}) => {
  await removeTestData(umbracoApi);
});

test('can upload multiple files at once and each gets the media type matching its file extension', {tag: '@release'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.uploadFilesToMediaCollection(uploadedFiles.map((file) => fixturePath + file.filePath));

  // Assert
  for (const file of uploadedFiles) {
    await umbracoUi.media.isMediaItemCardWithNameVisible(file.mediaName);
    const mediaData = await umbracoApi.media.getByName(file.mediaName);
    const mediaTypeData = await umbracoApi.mediaType.getByName(file.mediaTypeName);
    expect(mediaData.mediaType.id).toEqual(mediaTypeData.id);
  }
});

test('can upload a file into a media folder', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const file = uploadedFiles[0];
  const folderId = await umbracoApi.media.createDefaultMediaFolder(folderName);
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithNameAndWaitForCollectionToLoad(folderName, folderId);

  // Act
  await umbracoUi.media.uploadFilesToMediaCollection([fixturePath + file.filePath]);

  // Assert
  await umbracoUi.media.isMediaItemCardWithNameVisible(file.mediaName);
  expect(await umbracoApi.media.doesMediaItemHaveChildName(folderId, file.mediaName)).toBeTruthy();
});

test('cannot upload a file into a media item whose media type does not allow the media type of the file', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const file = uploadedFiles[0];
  const folderMediaType = await umbracoApi.mediaType.getByName('Folder');
  // The collection makes the media item show the collection view, which holds the upload dropzone.
  const mediaListView = await umbracoApi.dataType.getByName('List View - Media');
  const restrictedMediaTypeId = await umbracoApi.mediaType.createMediaTypeWithAllowedChildNode(restrictedMediaTypeName, folderMediaType.id, mediaListView.id);
  const restrictedParentId = await umbracoApi.media.createMediaWithMediaTypeId(restrictedParentName, restrictedMediaTypeId);
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithNameAndWaitForCollectionToLoad(restrictedParentName, restrictedParentId);

  // Act
  await umbracoUi.media.uploadFilesToMediaCollection([fixturePath + file.filePath]);

  // Assert
  await umbracoUi.media.doesWarningNotificationHaveText(NotificationConstantHelper.warning.mediaTypeNotAllowedAtLocation);
  await umbracoUi.media.isUploadPlaceholderWithFileNameFailed(file.filePath);
  expect(await umbracoApi.media.doesMediaItemHaveChildName(restrictedParentId, file.mediaName)).toBeFalsy();
});

test('cannot upload a file with a disallowed file extension', {tag: '@release'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.uploadFilesToMediaCollection([fixturePath + disallowedFile.filePath]);

  // Assert
  await umbracoUi.media.doesWarningNotificationHaveText(NotificationConstantHelper.warning.disallowedFileType);
  await umbracoUi.media.isUploadPlaceholderWithFileNameFailed(disallowedFile.filePath);
  expect(await umbracoApi.media.doesNameExist(disallowedFile.mediaName)).toBeFalsy();
});

test('can upload the allowed files when a batch also contains a file with a disallowed file extension', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const allowedFile = uploadedFiles[0];
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.uploadFilesToMediaCollection([fixturePath + allowedFile.filePath, fixturePath + disallowedFile.filePath]);

  // Assert
  await umbracoUi.media.isMediaItemCardWithNameVisible(allowedFile.mediaName);
  await umbracoUi.media.isUploadPlaceholderWithFileNameFailed(disallowedFile.filePath);
  expect(await umbracoApi.media.doesNameExist(allowedFile.mediaName)).toBeTruthy();
  expect(await umbracoApi.media.doesNameExist(disallowedFile.mediaName)).toBeFalsy();
});

test('can choose the media type of an uploaded file when several media types match its file extension', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const file = uploadedFiles[0];
  const imageMediaType = await umbracoApi.mediaType.getByName(file.mediaTypeName);
  const imageCropperDataType = await umbracoApi.dataType.getByName('Image Cropper');
  const secondImageMediaTypeId = await umbracoApi.mediaType.createMediaTypeWithImageCropperFileProperty(secondImageMediaTypeName, imageCropperDataType.id);
  const mediaListView = await umbracoApi.dataType.getByName('List View - Media');
  const parentMediaTypeId = await umbracoApi.mediaType.createMediaTypeWithAllowedChildNodes(twoImageTypesParentMediaTypeName, [imageMediaType.id, secondImageMediaTypeId], mediaListView.id);
  const parentId = await umbracoApi.media.createMediaWithMediaTypeId(twoImageTypesParentName, parentMediaTypeId);
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithNameAndWaitForCollectionToLoad(twoImageTypesParentName, parentId);

  // Act
  await umbracoUi.media.uploadFilesToMediaCollection([fixturePath + file.filePath]);
  await umbracoUi.media.isMediaTypeOptionInDropzoneMediaTypePickerVisible(file.mediaTypeName);
  await umbracoUi.media.chooseMediaTypeInDropzoneMediaTypePicker(secondImageMediaTypeName);

  // Assert
  await umbracoUi.media.isMediaItemCardWithNameVisible(file.mediaName);
  expect(await umbracoApi.media.doesMediaItemHaveChildName(parentId, file.mediaName)).toBeTruthy();
  const mediaData = await umbracoApi.media.getByName(file.mediaName);
  expect(mediaData.mediaType.id).toEqual(secondImageMediaTypeId);
});

test('can replace the file of a media item', async ({umbracoApi, umbracoUi, page}) => {
  // Arrange
  const replacementFile = 'UpdatedFile.txt';
  const mediaId = await umbracoApi.media.createDefaultMediaFile(replacedFileMediaName);
  const originalMediaUrl = await umbracoApi.media.getFullMediaUrl(mediaId);
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithName(replacedFileMediaName);

  // Act
  await umbracoUi.media.clickRemoveFilesButton();
  await umbracoUi.media.uploadFile(fixturePath + replacementFile);
  await umbracoUi.media.clickSaveButtonAndWaitForMediaToBeUpdated();

  // Assert
  const mediaUrl = await umbracoApi.media.getFullMediaUrl(mediaId);
  expect(mediaUrl).not.toEqual(originalMediaUrl);
  expect(mediaUrl.endsWith('/' + replacementFile.toLowerCase())).toBeTruthy();
  const fileResponse = await page.request.get(mediaUrl);
  expect(fileResponse.status()).toBe(ConstantHelper.statusCodes.ok);
  expect((await fileResponse.text()).trim()).toEqual('UpdatedFile');
});
