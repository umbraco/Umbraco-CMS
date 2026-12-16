import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const partialViewName = 'LockedPartialView.cshtml';
const partialViewFolderName = 'LockedPartialViewFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.partialView.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the partial views root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.isInlineEntityActionVisibleForName('Partial Views', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName('Partial Views', false);
});

test('cannot open the actions menu of a partial view folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();
  await umbracoUi.partialView.isInlineEntityActionVisibleForName(partialViewFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName(partialViewFolderName, false);
});

test('cannot open the actions menu of a partial view', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();
  await umbracoUi.partialView.isInlineEntityActionVisibleForName(partialViewFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName(partialViewName, false);
});

test('cannot edit a partial view in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Act
  await umbracoUi.partialView.clickTreeItemWithName(partialViewName);

  // Assert
  await umbracoUi.partialView.isReadOnlyTagVisible();
  await umbracoUi.partialView.isSaveButtonEnabled(false);
  await umbracoUi.partialView.isMonacoEditorReadOnly();
});

test('cannot open the create partial view workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.partialView.goToWorkspaceRoute('partial-view/create/parent/partial-view-root/null');

  // Assert
  await umbracoUi.partialView.isEntityDetailForbiddenVisible();
  await umbracoUi.partialView.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a partial view through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialView}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialViewFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Create');
});

test('cannot update a partial view through the Management API', async ({umbracoApi}) => {
  // Arrange
  const partialView = await umbracoApi.partialView.get(partialViewName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialView}`;
  const path = encodeURIComponent(partialView.path);

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${path}`, {content: partialView.content});
  const renameResponse = await umbracoApi.put(`${url}/${path}/rename`, {name: partialView.name});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Update');
  expect(renameResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Update');
});

test('cannot delete a partial view through the Management API', async ({umbracoApi}) => {
  // Arrange
  const partialView = await umbracoApi.partialView.get(partialViewName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialView}`;
  const path = encodeURIComponent(partialView.path);
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialViewFolder}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${path}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${encodeURIComponent(partialViewFolderName)}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Delete');
});
