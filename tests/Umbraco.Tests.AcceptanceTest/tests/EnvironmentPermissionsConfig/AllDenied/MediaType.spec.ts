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

test('cannot open the actions menu of a media type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();
  await umbracoUi.mediaType.isInlineEntityActionVisibleForName(mediaTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.mediaType.isSidebarActionsMenuVisibleForName(mediaTypeFolderName, false);
});

test('can only export a media type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Export');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('DuplicateTo', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('MoveTo', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot edit a media type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isReadOnlyTagVisible();
  await umbracoUi.mediaType.isSaveButtonEnabled(false);
  await umbracoUi.mediaType.isWorkspaceNameEditable(false);
  await umbracoUi.mediaType.isPropertyTypeEditable('LockedProperty', false);
  await umbracoUi.mediaType.isAddPropertyButtonVisible(false);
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

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Create');
});

test('cannot update a media type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const mediaType = await umbracoApi.mediaType.getByName(mediaTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${mediaType.id}`, mediaType);
  const moveResponse = await umbracoApi.put(`${url}/${mediaType.id}/move`, {target: null});
  const renameFolderResponse = await umbracoApi.put(`${folderUrl}/${missingFolderId}`, {name: 'Renamed'});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
});

test('cannot delete a media type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const mediaType = await umbracoApi.mediaType.getByName(mediaTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${mediaType.id}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${missingFolderId}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Delete');
});

// This needs Create and Update, and either may be the one reported when both are denied.
test('cannot import a media type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const mediaType = await umbracoApi.mediaType.getByName(mediaTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaType}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${mediaType.id}/import`, {});

  // Assert
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.MediaType.Create', 'Umb.MediaType.Update']).toContain(importResponse.headers()['umb-denied-permission']);
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.MediaType.Create', 'Umb.MediaType.Update']).toContain(importExistingResponse.headers()['umb-denied-permission']);
});

// Listing the available compositions only reads, even though it is a POST.
test('can list the available compositions of a media type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaType}`;
  const noCompositions = {id: null, currentPropertyAliases: [], currentCompositeIds: []};

  // Act
  const response = await umbracoApi.post(`${url}/available-compositions`, noCompositions);

  // Assert
  expect(response.status()).toBe(ConstantHelper.statusCodes.ok);
});
