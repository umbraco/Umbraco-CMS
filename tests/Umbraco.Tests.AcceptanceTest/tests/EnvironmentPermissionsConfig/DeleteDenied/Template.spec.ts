import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const templateName = 'LockedTemplate';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.template.goToSection(ConstantHelper.sections.settings);
});

test('can create a template from the templates root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.template.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.template.isEntityActionWithNameVisible('Create');
});

test('cannot delete a template from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.clickRootFolderCaretButton();

  // Act
  await umbracoUi.template.clickActionsMenuForTemplate(templateName);

  // Assert
  await umbracoUi.template.isEntityActionWithNameVisible('Create');
  await umbracoUi.template.isEntityActionWithNameVisible('Delete', false);
});

test('can edit a template in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.clickRootFolderCaretButton();

  // Act
  await umbracoUi.template.clickTreeItemWithName(templateName);

  // Assert
  await umbracoUi.template.isSaveButtonEnabled();
  await umbracoUi.template.isReadOnlyTagVisible(false);
  await umbracoUi.template.isWorkspaceNameEditable();
  await umbracoUi.template.isMonacoEditorEditable();
});

test('cannot delete a template through the Management API', async ({umbracoApi}) => {
  // Arrange
  const template = await umbracoApi.template.getByName(templateName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.template}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${template.id}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.Template.Delete');
});
