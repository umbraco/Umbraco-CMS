import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const partialViewName = 'LockedPartialView.cshtml';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.partialView.goToSection(ConstantHelper.sections.settings);
});

test('can create a partial view from the partial views root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.partialView.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.partialView.isEntityActionWithNameVisible('Create');
});

test('cannot rename a partial view', async ({umbracoUi}) => {
  // Act
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Assert
  // Delete is the only action left, so it shows inline and there is no actions menu.
  await umbracoUi.partialView.isInlineEntityActionVisibleForName(partialViewName, 'Delete');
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
