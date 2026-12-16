import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const partialViewName = 'LockedPartialView.cshtml';
const partialViewFolderName = 'LockedPartialViewFolder';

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

test('cannot delete a partial view folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Act
  await umbracoUi.partialView.clickActionsMenuForPartialView(partialViewFolderName);

  // Assert
  await umbracoUi.partialView.isEntityActionWithNameVisible('Create');
  await umbracoUi.partialView.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a partial view from its actions menu', async ({umbracoUi}) => {
  // Act
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Assert
  // Rename is the only action left, so it shows inline and there is no actions menu.
  await umbracoUi.partialView.isInlineEntityActionVisibleForName(partialViewName, 'Rename');
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName(partialViewName, false);
});

test('can edit a partial view in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Act
  await umbracoUi.partialView.clickTreeItemWithName(partialViewName);

  // Assert
  await umbracoUi.partialView.isSaveButtonEnabled();
  await umbracoUi.partialView.isReadOnlyTagVisible(false);
  await umbracoUi.partialView.isMonacoEditorEditable();
});

test('cannot delete a partial view through the Management API', async ({umbracoApi}) => {
  // Arrange
  const partialView = await umbracoApi.partialView.get(partialViewName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialView}`;
  const path = encodeURIComponent(partialView.path);
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialViewFolder}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${path}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${encodeURIComponent(partialViewFolderName)}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Delete');
});
