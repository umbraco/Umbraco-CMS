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

test('can delete a template from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.clickRootFolderCaretButton();

  // Act
  await umbracoUi.template.clickActionsMenuForTemplate(templateName);

  // Assert
  await umbracoUi.template.isEntityActionWithNameVisible('Delete');
});

test('cannot edit a template in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.clickRootFolderCaretButton();

  // Act
  await umbracoUi.template.clickTreeItemWithName(templateName);

  // Assert
  await umbracoUi.template.isReadOnlyTagVisible();
  await umbracoUi.template.isSaveButtonEnabled(false);
  await umbracoUi.template.isWorkspaceNameEditable(false);
  await umbracoUi.template.isMonacoEditorReadOnly();
});

test('cannot update a template through the Management API', async ({umbracoApi}) => {
  // Arrange
  const template = await umbracoApi.template.getByName(templateName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.template}`;

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${template.id}`, template);

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.Template.Update');
});
