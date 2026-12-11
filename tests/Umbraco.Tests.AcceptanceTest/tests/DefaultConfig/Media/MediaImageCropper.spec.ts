import {AliasHelper, ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const mediaName = 'TestImageForCropper';
const mediaTypeName = 'TestImageMediaTypeWithCrop';
const dataTypeName = 'TestImageCropperWithCrop';
const cropLabel = 'TestCrop';

test.beforeEach(async ({umbracoApi}) => {
  await umbracoApi.media.ensureNameNotExists(mediaName);
  await umbracoApi.mediaType.ensureNameNotExists(mediaTypeName);
  await umbracoApi.dataType.ensureNameNotExists(dataTypeName);
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.media.ensureNameNotExists(mediaName);
  await umbracoApi.mediaType.ensureNameNotExists(mediaTypeName);
  await umbracoApi.dataType.ensureNameNotExists(dataTypeName);
});

test('can set the focal point of an image', {tag: '@release'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const focalPoint = {left: 0.8, top: 0.2};
  const mediaId = await umbracoApi.media.createDefaultMediaWithImage(mediaName);
  await umbracoUi.goToBackOffice();
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithName(mediaName);

  // Act
  await umbracoUi.media.setFocalPoint(focalPoint.left * 100, focalPoint.top * 100);
  await umbracoUi.media.clickSaveButtonAndWaitForMediaToBeUpdated();

  // Assert
  const mediaData = await umbracoApi.media.get(mediaId);
  const imageValue = mediaData.values.find((value) => value.alias === 'umbracoFile').value;
  // A click lands on a whole pixel, so the stored focal point is close to, not exactly, the requested one.
  expect(imageValue.focalPoint.left).toBeCloseTo(focalPoint.left, 1);
  expect(imageValue.focalPoint.top).toBeCloseTo(focalPoint.top, 1);
});

test('can define a crop of an image', {tag: '@release'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const dataTypeId = await umbracoApi.dataType.createImageCropperDataTypeWithOneCrop(dataTypeName, cropLabel, 100, 50);
  const mediaTypeId = await umbracoApi.mediaType.createMediaTypeWithPropertyEditor(mediaTypeName, dataTypeName, dataTypeId, 'TestGroup', true);
  const mediaId = await umbracoApi.media.createMediaWithImageInProperty(mediaName, mediaTypeId, AliasHelper.toAlias(dataTypeName));
  await umbracoUi.goToBackOffice();
  await umbracoUi.media.goToSection(ConstantHelper.sections.media);
  await umbracoUi.media.goToMediaWithName(mediaName);

  // Act
  await umbracoUi.media.clickCropWithLabel(cropLabel);
  await umbracoUi.media.zoomCropToMaximum();
  await umbracoUi.media.clickSaveCropButton();
  await umbracoUi.media.isCropWithLabelUserDefined(cropLabel);
  await umbracoUi.media.clickSaveButtonAndWaitForMediaToBeUpdated();

  // Assert
  const mediaData = await umbracoApi.media.get(mediaId);
  const imageValue = mediaData.values.find((value) => value.alias === AliasHelper.toAlias(dataTypeName)).value;
  const crop = imageValue.crops.find((crop) => crop.alias === AliasHelper.toAlias(cropLabel));
  expect(crop.coordinates).toBeTruthy();
});
