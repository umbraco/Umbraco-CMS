import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const mediaTypeName = 'LockedMediaType';
const mediaTypeFolderName = 'LockedMediaTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.mediaType.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the media types root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.isInlineEntityActionVisibleForName('Media Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.mediaType.isSidebarActionsMenuVisibleForName('Media Types', false);
});

test('cannot create a media type in a media type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeFolderName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create', false);
});

test('cannot create or duplicate from a media type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('DuplicateTo', false);
});

test('can edit a media type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isSaveButtonEnabled();
  await umbracoUi.mediaType.isReadOnlyTagVisible(false);
  await umbracoUi.mediaType.isWorkspaceNameEditable();
  await umbracoUi.mediaType.isPropertyTypeEditable('LockedProperty');
});

test('cannot open the create media type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToWorkspaceRoute('media-type/create/parent/media-type-root/null');

  // Assert
  await umbracoUi.mediaType.isEntityDetailForbiddenVisible();
  await umbracoUi.mediaType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a media type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const mediaType = await umbracoApi.mediaType.getByName(mediaTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaTypeFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const copyResponse = await umbracoApi.post(`${url}/${mediaType.id}/copy`, {target: null});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${mediaType.id}/import`, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
});
