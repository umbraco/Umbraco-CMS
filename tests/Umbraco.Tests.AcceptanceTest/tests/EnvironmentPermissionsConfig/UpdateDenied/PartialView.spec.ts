import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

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

test('cannot rename a partial view from its actions menu', async ({umbracoUi}) => {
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

test('cannot update a partial view through the Management API', async ({umbracoApi}) => {
  // Arrange
  const partialView = await umbracoApi.partialView.get(partialViewName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialView}`;
  const path = encodeURIComponent(partialView.path);

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${path}`, {content: partialView.content});
  const renameResponse = await umbracoApi.put(`${url}/${path}/rename`, {name: partialView.name});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Update');
  expect(renameResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Update');
});
