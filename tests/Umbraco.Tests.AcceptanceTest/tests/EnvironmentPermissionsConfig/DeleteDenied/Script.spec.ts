import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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

test('cannot delete a script folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.script.clickRootFolderCaretButton();

  // Act
  await umbracoUi.script.clickActionsMenuForScript(scriptFolderName);

  // Assert
  await umbracoUi.script.isEntityActionWithNameVisible('Create');
  await umbracoUi.script.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a script', async ({umbracoUi}) => {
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
