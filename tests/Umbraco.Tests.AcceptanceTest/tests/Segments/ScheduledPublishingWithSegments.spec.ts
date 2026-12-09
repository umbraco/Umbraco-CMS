import {ConstantHelper, NotificationConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from "@playwright/test";

// Content
const contentName = 'TestSegmentScheduleContent';
// DocumentType
const documentTypeName = 'TestSegmentScheduleDocType';
// DataType
const dataTypeName = 'Textstring';
const editorAlias = 'Umbraco.TextBox';
// Segments
const vipMemberSegment = 'VIP members';
const vipMemberSegmentAlias = 'vip-members';
// Test Values
const defaultSegmentValue = 'Default segment value';
const vipSegmentValue = 'VIP segment value';
const updatedVipSegmentValue = 'Updated VIP segment value';

// The acceptance-test site suspends the scheduled publishing job, so these tests assert the schedule is stored and
// the published values are untouched, not that the job later runs.
test.beforeEach(async ({umbracoApi}) => {
  await umbracoApi.document.ensureNameNotExists(contentName);
  await umbracoApi.documentType.ensureNameNotExists(documentTypeName);
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.document.ensureNameNotExists(contentName);
  await umbracoApi.documentType.ensureNameNotExists(documentTypeName);
});

test('can schedule the publishing of an updated VIP segment value on segment-only content', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const dataTypeData = await umbracoApi.dataType.getByName(dataTypeName);
  const documentTypeId = await umbracoApi.documentType.createDocumentTypeWithPropertyEditor(documentTypeName, dataTypeName, dataTypeData.id, 'TestGroup', false, false, false, true, true);
  const documentId = await umbracoApi.document.createDocumentWithMultipleSegmentValues(contentName, documentTypeId, dataTypeName, editorAlias, [
    {value: defaultSegmentValue, segment: null},
    {value: vipSegmentValue, segment: vipMemberSegmentAlias},
  ]);
  await umbracoApi.document.publish(documentId);
  await umbracoUi.goToBackOffice();
  await umbracoUi.content.goToSection(ConstantHelper.sections.content);
  await umbracoUi.content.goToContentWithName(contentName);
  await umbracoUi.content.clickSelectVariantButton();
  await umbracoUi.content.clickSegmentVariantButton(vipMemberSegment);

  // Act
  await umbracoUi.content.enterTextstring(updatedVipSegmentValue);
  await umbracoUi.content.clickViewMoreOptionsButton();
  await umbracoUi.content.clickSchedulePublishButton();
  const publishDateTime = await umbracoApi.getCurrentTimePlusMinute();
  await umbracoUi.content.enterPublishTime(publishDateTime);
  await umbracoUi.content.clickSchedulePublishModalButton();

  // Assert
  await umbracoUi.content.doesSuccessNotificationHaveText(NotificationConstantHelper.success.schedulePublishingUpdated);
  const contentData = await umbracoApi.document.get(documentId);
  expect(contentData.variants[0].state).toBe('PublishedPendingChanges');
  expect(contentData.variants[0].scheduledPublishDate).toBeTruthy();
  const draftVip = contentData.values.find(value => value.culture === null && value.segment === vipMemberSegmentAlias);
  expect(draftVip).toBeTruthy();
  expect(draftVip.value).toBe(updatedVipSegmentValue);
  const [publishedDefault, publishedVip] = await umbracoApi.document.getPublishedValuesByCultureAndSegmentForDocument(documentId, [
    {culture: null, segment: null},
    {culture: null, segment: vipMemberSegmentAlias},
  ]);
  expect(publishedDefault).toBeTruthy();
  expect(publishedDefault.value).toBe(defaultSegmentValue);
  expect(publishedVip).toBeTruthy();
  expect(publishedVip.value).toBe(vipSegmentValue);
});
