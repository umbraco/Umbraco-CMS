import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const partialViewName = 'LockedPartialView.cshtml';
const partialViewFolderName = 'LockedPartialViewFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.partialView.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the partial views root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.isInlineEntityActionVisibleForName('Partial Views', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName('Partial Views', false);
});

test('cannot open the actions menu of a partial view folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();
  await umbracoUi.partialView.isInlineEntityActionVisibleForName(partialViewFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName(partialViewFolderName, false);
});

test('cannot open the actions menu of a partial view', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();
  await umbracoUi.partialView.isInlineEntityActionVisibleForName(partialViewFolderName, 'ReloadChildrenOf');

  // Assert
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

test('cannot open the create partial view workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.partialView.goToWorkspaceRoute('partial-view/create/parent/partial-view-root/null');

  // Assert
  await umbracoUi.partialView.isEntityDetailForbiddenVisible();
  await umbracoUi.partialView.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
