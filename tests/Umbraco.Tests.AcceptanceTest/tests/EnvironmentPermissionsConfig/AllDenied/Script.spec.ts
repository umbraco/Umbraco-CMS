import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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
