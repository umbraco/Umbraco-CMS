import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const scriptName = 'LockedScript.js';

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

test('cannot rename a script from its actions menu', async ({umbracoUi}) => {
  // Act
  await umbracoUi.script.clickRootFolderCaretButton();

  // Assert
  // Delete is the only action left, so it shows inline and there is no actions menu.
  await umbracoUi.script.isInlineEntityActionVisibleForName(scriptName, 'Delete');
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
