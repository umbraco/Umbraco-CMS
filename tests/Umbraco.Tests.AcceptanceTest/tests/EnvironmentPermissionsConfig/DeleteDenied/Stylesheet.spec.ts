import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const stylesheetName = 'LockedStylesheet.css';
const stylesheetFolderName = 'LockedStylesheetFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.stylesheet.goToSection(ConstantHelper.sections.settings);
});

test('can create a stylesheet from the stylesheets root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.stylesheet.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.stylesheet.isEntityActionWithNameVisible('Create');
});

test('cannot delete a stylesheet folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Act
  await umbracoUi.stylesheet.clickActionsMenuForStylesheet(stylesheetFolderName);

  // Assert
  await umbracoUi.stylesheet.isEntityActionWithNameVisible('Create');
  await umbracoUi.stylesheet.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a stylesheet', async ({umbracoUi}) => {
  // Act
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Assert
  // Rename is the only action left, so it shows inline and there is no actions menu.
  await umbracoUi.stylesheet.isInlineEntityActionVisibleForName(stylesheetName, 'Rename');
  await umbracoUi.stylesheet.isSidebarActionsMenuVisibleForName(stylesheetName, false);
});

test('can edit a stylesheet in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Act
  await umbracoUi.stylesheet.clickTreeItemWithName(stylesheetName);

  // Assert
  await umbracoUi.stylesheet.isSaveButtonEnabled();
  await umbracoUi.stylesheet.isReadOnlyTagVisible(false);
  await umbracoUi.stylesheet.isMonacoEditorEditable();
});
