import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const scriptName = 'LockedScript.js';
const scriptFolderName = 'LockedScriptFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.script.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the scripts root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.isInlineEntityActionVisibleForName('Scripts', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.script.isSidebarActionsMenuVisibleForName('Scripts', false);
});

test('cannot open the actions menu of a script folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();
  await umbracoUi.script.isInlineEntityActionVisibleForName(scriptFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.script.isSidebarActionsMenuVisibleForName(scriptFolderName, false);
});

test('cannot open the actions menu of a script', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();
  await umbracoUi.script.isInlineEntityActionVisibleForName(scriptFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.script.isSidebarActionsMenuVisibleForName(scriptName, false);
});

test('cannot edit a script in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();

  // Act
  await umbracoUi.script.clickTreeItemWithName(scriptName);

  // Assert
  await umbracoUi.script.isReadOnlyTagVisible();
  await umbracoUi.script.isSaveButtonEnabled(false);
  await umbracoUi.script.isMonacoEditorReadOnly();
});

test('cannot open the create script workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.script.goToWorkspaceRoute('script/create/parent/script-root/null');

  // Assert
  await umbracoUi.script.isEntityDetailForbiddenVisible();
  await umbracoUi.script.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a script through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.script}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.scriptFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.Script.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.Script.Create');
});

test('cannot update a script through the Management API', async ({umbracoApi}) => {
  // Arrange
  const script = await umbracoApi.script.get(scriptName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.script}`;
  const path = encodeURIComponent(script.path);

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${path}`, {content: script.content});
  const renameResponse = await umbracoApi.put(`${url}/${path}/rename`, {name: script.name});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.Script.Update');
  expect(renameResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameResponse.headers()['umb-denied-permission']).toBe('Umb.Script.Update');
});

test('cannot delete a script through the Management API', async ({umbracoApi}) => {
  // Arrange
  const script = await umbracoApi.script.get(scriptName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.script}`;
  const path = encodeURIComponent(script.path);
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.scriptFolder}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${path}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${encodeURIComponent(scriptFolderName)}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.Script.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.Script.Delete');
});
