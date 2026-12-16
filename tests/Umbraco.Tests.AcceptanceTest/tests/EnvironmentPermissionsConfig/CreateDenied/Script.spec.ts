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

test('cannot create a script in a script folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();

  // Act
  await umbracoUi.script.clickActionsMenuForScript(scriptFolderName);

  // Assert
  await umbracoUi.script.isEntityActionWithNameVisible('Delete');
  await umbracoUi.script.isEntityActionWithNameVisible('Create', false);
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
