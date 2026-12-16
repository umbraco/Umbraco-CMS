import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const scriptName = 'LockedScript.js';
const scriptFolderName = 'LockedScriptFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.script.goToSection(ConstantHelper.sections.settings);
});

test('can create a script from the scripts root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.script.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.script.isEntityActionWithNameVisible('Create');
});

test('cannot delete a script folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();

  // Act
  await umbracoUi.script.clickActionsMenuForScript(scriptFolderName);

  // Assert
  await umbracoUi.script.isEntityActionWithNameVisible('Create');
  await umbracoUi.script.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a script from its actions menu', async ({umbracoUi}) => {
  // Act
  await umbracoUi.script.clickRootFolderCaretButton();

  // Assert
  // Rename is the only action left, so it shows inline and there is no actions menu.
  await umbracoUi.script.isInlineEntityActionVisibleForName(scriptName, 'Rename');
  await umbracoUi.script.isSidebarActionsMenuVisibleForName(scriptName, false);
});

test('can edit a script in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();

  // Act
  await umbracoUi.script.clickTreeItemWithName(scriptName);

  // Assert
  await umbracoUi.script.isSaveButtonEnabled();
  await umbracoUi.script.isReadOnlyTagVisible(false);
  await umbracoUi.script.isMonacoEditorEditable();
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
