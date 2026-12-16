import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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
