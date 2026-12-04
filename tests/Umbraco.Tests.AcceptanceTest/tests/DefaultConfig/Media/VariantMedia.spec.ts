import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const mediaTypeName = 'TestVariantMediaType';
const documentTypeName = 'TestDocumentTypeForVariantMedia';
const englishMediaName = 'TestVariantMediaEnglish';
const danishMediaName = 'TestVariantMediaDanish';
const englishLanguageName = 'English';
const danishLanguageName = 'Danish';
const englishCulture = 'en-US';
const danishCulture = 'da';
const textDataTypeName = 'Textstring';
const uploadDataTypeName = 'Upload File';
const englishFile = 'File.txt';
const danishFile = 'Article.pdf';

test.beforeEach(async ({umbracoApi, umbracoUi}) => {
  await umbracoApi.documentType.ensureNameNotExists(documentTypeName);
  await umbracoApi.mediaType.ensureNameNotExists(mediaTypeName);
  await umbracoApi.language.ensureNameNotExists(danishLanguageName);
  await umbracoApi.language.createDanishLanguage();
  await umbracoUi.goToBackOffice();
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.documentType.ensureNameNotExists(documentTypeName);
  await umbracoApi.mediaType.ensureNameNotExists(mediaTypeName);
  await umbracoApi.language.ensureNameNotExists(danishLanguageName);
});

test('can create media with a name for each culture', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const dataType = await umbracoApi.dataType.getByName(textDataTypeName);
  await umbracoApi.mediaType.createMediaTypeWithPropertyEditorThatVariesByCulture(mediaTypeName, textDataTypeName, dataType.id);
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.clickCreateMediaWithType(mediaTypeName);
  await umbracoUi.media.enterMediaItemName(englishMediaName);
  await umbracoUi.media.switchToCulture(danishLanguageName);
  await umbracoUi.media.enterMediaItemName(danishMediaName);
  await umbracoUi.media.clickSaveButtonAndWaitForMediaToBeCreated();

  // Assert
  const media = await umbracoApi.media.getByName(englishMediaName);
  expect(media.variants.find((variant) => variant.culture === englishCulture).name).toBe(englishMediaName);
  expect(media.variants.find((variant) => variant.culture === danishCulture).name).toBe(danishMediaName);
});

test('can upload a different file for each culture', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const dataType = await umbracoApi.dataType.getByName(uploadDataTypeName);
  await umbracoApi.mediaType.createMediaTypeWithPropertyEditorThatVariesByCulture(mediaTypeName, uploadDataTypeName, dataType.id, 'umbracoFile');
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.clickCreateMediaWithType(mediaTypeName);
  await umbracoUi.media.enterMediaItemName(englishMediaName);
  await umbracoUi.media.uploadFile('./fixtures/mediaLibrary/' + englishFile);
  await umbracoUi.media.doesInputUploadFileHaveName(englishFile);
  await umbracoUi.media.switchToCulture(danishLanguageName);
  await umbracoUi.media.enterMediaItemName(danishMediaName);
  await umbracoUi.media.uploadFile('./fixtures/mediaLibrary/' + danishFile);
  await umbracoUi.media.doesInputUploadFileHaveName(danishFile);
  await umbracoUi.media.clickSaveButtonAndWaitForMediaToBeCreated();

  // Assert
  const media = await umbracoApi.media.getByName(englishMediaName);
  const fileOf = (culture: string) => media.values.find((value) => value.alias === 'umbracoFile' && value.culture === culture)?.value?.src;
  expect(fileOf(englishCulture)).toContain(englishFile.toLowerCase());
  expect(fileOf(danishCulture)).toContain(danishFile.toLowerCase());
});

test('keeps a pending upload when switching culture before saving', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const dataType = await umbracoApi.dataType.getByName(uploadDataTypeName);
  await umbracoApi.mediaType.createMediaTypeWithPropertyEditorThatVariesByCulture(mediaTypeName, uploadDataTypeName, dataType.id, 'umbracoFile');
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.clickCreateMediaWithType(mediaTypeName);
  await umbracoUi.media.enterMediaItemName(englishMediaName);
  await umbracoUi.media.uploadFile('./fixtures/mediaLibrary/' + englishFile);
  await umbracoUi.media.doesInputUploadFileHaveName(englishFile);
  await umbracoUi.media.switchToCulture(danishLanguageName);
  await umbracoUi.media.isInputDropzoneVisible();
  await umbracoUi.media.switchToCulture(englishLanguageName);

  // Assert
  await umbracoUi.media.doesInputUploadFileHaveName(englishFile);
  await umbracoUi.media.clickSaveButtonAndWaitForMediaToBeCreated();
  const media = await umbracoApi.media.getByName(englishMediaName);
  const englishValue = media.values.find((value) => value.alias === 'umbracoFile' && value.culture === englishCulture);
  expect(englishValue?.value?.src).toContain(englishFile.toLowerCase());
});

test('shows picked media in the culture of the document being edited', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const englishDocumentName = 'TestVariantMediaPageEnglish';
  const danishDocumentName = 'TestVariantMediaPageDanish';
  const mediaPickerDataTypeName = 'Media Picker';
  const dataType = await umbracoApi.dataType.getByName(textDataTypeName);
  const mediaTypeId = await umbracoApi.mediaType.createMediaTypeWithPropertyEditorThatVariesByCulture(mediaTypeName, textDataTypeName, dataType.id);
  const mediaId = await umbracoApi.media.createMediaWithCultureNames(mediaTypeId, {[englishCulture]: englishMediaName, [danishCulture]: danishMediaName});
  const mediaPicker = await umbracoApi.dataType.getByName(mediaPickerDataTypeName);
  const documentTypeId = await umbracoApi.documentType.createDocumentTypeWithPropertyEditor(documentTypeName, mediaPickerDataTypeName, mediaPicker.id, 'TestGroup', true, false);
  await umbracoApi.document.createDocumentWithCultureNamesAndImageMediaPicker(documentTypeId, {[englishCulture]: englishDocumentName, [danishCulture]: danishDocumentName}, 'mediaPicker', mediaId);
  await umbracoUi.content.goToSection(ConstantHelper.sections.content);

  // Act
  await umbracoUi.content.goToContentWithName(englishDocumentName);
  await umbracoUi.content.isMediaNameVisible(englishMediaName);
  await umbracoUi.content.switchLanguage(danishLanguageName);

  // Assert
  await umbracoUi.content.isMediaNameVisible(danishMediaName);
  await umbracoUi.content.isMediaNameVisible(englishMediaName, false);
});
