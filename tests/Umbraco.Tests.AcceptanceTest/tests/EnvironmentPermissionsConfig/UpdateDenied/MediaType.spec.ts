import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const mediaTypeName = 'LockedMediaType';
const mediaTypeFolderName = 'LockedMediaTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.mediaType.goToSection(ConstantHelper.sections.settings);
});

test('can create a media type from the media types root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create');
});

test('cannot rename a media type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeFolderName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Folder.Update', false);
});

test('cannot move a media type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('MoveTo', false);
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
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${mediaType.id}/import`, {});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Update');
});
