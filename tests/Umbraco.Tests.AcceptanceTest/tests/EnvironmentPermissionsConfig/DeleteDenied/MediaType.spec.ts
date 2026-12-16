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

test('cannot delete a media type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeFolderName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Folder.Update');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a media type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete', false);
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

test('cannot delete a media type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const mediaType = await umbracoApi.mediaType.getByName(mediaTypeName);
  const mediaTypeFolder = await umbracoApi.mediaType.getByName(mediaTypeFolderName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.mediaTypeFolder}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${mediaType.id}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${mediaTypeFolder.id}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MediaType.Delete');
});
