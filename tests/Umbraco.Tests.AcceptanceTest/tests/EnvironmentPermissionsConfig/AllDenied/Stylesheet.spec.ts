import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const stylesheetName = 'LockedStylesheet.css';
const stylesheetFolderName = 'LockedStylesheetFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.stylesheet.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the stylesheets root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.isInlineEntityActionVisibleForName('Stylesheets', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.stylesheet.isSidebarActionsMenuVisibleForName('Stylesheets', false);
});

test('cannot open the actions menu of a stylesheet folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();
  await umbracoUi.stylesheet.isInlineEntityActionVisibleForName(stylesheetFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.stylesheet.isSidebarActionsMenuVisibleForName(stylesheetFolderName, false);
});

test('cannot open the actions menu of a stylesheet', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();
  await umbracoUi.stylesheet.isInlineEntityActionVisibleForName(stylesheetFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.stylesheet.isSidebarActionsMenuVisibleForName(stylesheetName, false);
});

test('cannot edit a stylesheet in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Act
  await umbracoUi.stylesheet.clickTreeItemWithName(stylesheetName);

  // Assert
  await umbracoUi.stylesheet.isReadOnlyTagVisible();
  await umbracoUi.stylesheet.isSaveButtonEnabled(false);
  await umbracoUi.stylesheet.isMonacoEditorReadOnly();
});

test('cannot open the create stylesheet workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.stylesheet.goToWorkspaceRoute('stylesheet/create/parent/stylesheet-root/null');

  // Assert
  await umbracoUi.stylesheet.isEntityDetailForbiddenVisible();
  await umbracoUi.stylesheet.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a stylesheet through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheet}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheetFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Create');
});

test('cannot update a stylesheet through the Management API', async ({umbracoApi}) => {
  // Arrange
  const stylesheet = await umbracoApi.stylesheet.get(stylesheetName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheet}`;
  const path = encodeURIComponent(stylesheet.path);

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${path}`, {content: stylesheet.content});
  const renameResponse = await umbracoApi.put(`${url}/${path}/rename`, {name: stylesheet.name});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Update');
  expect(renameResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Update');
});

test('cannot delete a stylesheet through the Management API', async ({umbracoApi}) => {
  // Arrange
  const stylesheet = await umbracoApi.stylesheet.get(stylesheetName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheet}`;
  const path = encodeURIComponent(stylesheet.path);
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheetFolder}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${path}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${encodeURIComponent(stylesheetFolderName)}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Delete');
});
