import {AliasHelper, ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const mediaName = 'TestImageForInfoTab';
const contentName = 'TestContentReferencingMedia';
const documentTypeName = 'TestDocumentTypeReferencingMedia';
const mediaPickerDataTypeName = 'Single Media Picker';
let mediaId = '';

test.beforeEach(async ({umbracoApi}) => {
  await umbracoApi.document.ensureNameNotExists(contentName);
  await umbracoApi.documentType.ensureNameNotExists(documentTypeName);
  mediaId = await umbracoApi.media.createDefaultMediaWithImage(mediaName);
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.document.ensureNameNotExists(contentName);
  await umbracoApi.documentType.ensureNameNotExists(documentTypeName);
  await umbracoApi.media.ensureNameNotExists(mediaName);
});

test('can see the content that references a media item in the info tab', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const mediaPickerDataType = await umbracoApi.dataType.getByName(mediaPickerDataTypeName);
  const documentTypeId = await umbracoApi.documentType.createDocumentTypeWithPropertyEditor(documentTypeName, mediaPickerDataTypeName, mediaPickerDataType.id);
  await umbracoApi.document.createDocumentWithOneMediaPicker(contentName, documentTypeId, mediaId, AliasHelper.toAlias(mediaPickerDataTypeName));
  await umbracoUi.goToBackOffice();
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);

  // Act
  await umbracoUi.media.goToMediaWithName(mediaName);
  await umbracoUi.media.clickInfoTab();

  // Assert
  await umbracoUi.media.doesReferencesItemsInInfoTabHaveCount(1);
  await umbracoUi.media.isReferenceItemNameVisible(contentName);
});

test('can open the file of a media item from the link in the info tab', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const mediaUrl = await umbracoApi.media.getFullMediaUrl(mediaId);
  await umbracoUi.goToBackOffice();
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithName(mediaName);
  await umbracoUi.media.clickInfoTab();

  // Act
  const filePage = await umbracoUi.media.clickMediaLinkInInfoTabAndWaitForNewPage();

  // Assert
  await umbracoUi.media.doesMediaLinkInInfoTabHaveUrl(mediaUrl);
  expect(filePage.url()).toEqual(mediaUrl);
  // The browser shows an image file as a document holding only that image; an error page holds none.
  await expect(filePage.locator('img')).toBeVisible();
});
