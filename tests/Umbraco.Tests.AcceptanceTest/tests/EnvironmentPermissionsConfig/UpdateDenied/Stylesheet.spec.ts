import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const stylesheetName = 'LockedStylesheet.css';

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

test('cannot rename a stylesheet from its actions menu', async ({umbracoUi}) => {
  // Act
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Assert
  // Delete is the only action left, so it shows inline and there is no actions menu.
  await umbracoUi.stylesheet.isInlineEntityActionVisibleForName(stylesheetName, 'Delete');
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

test('cannot update a stylesheet through the Management API', async ({umbracoApi}) => {
  // Arrange
  const stylesheet = await umbracoApi.stylesheet.get(stylesheetName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheet}`;
  const path = encodeURIComponent(stylesheet.path);

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${path}`, {content: stylesheet.content});
  const renameResponse = await umbracoApi.put(`${url}/${path}/rename`, {name: stylesheet.name});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Update');
  expect(renameResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Update');
});
