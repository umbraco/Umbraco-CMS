import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const templateName = 'LockedTemplate';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.template.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the templates root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.isInlineEntityActionVisibleForName('Templates', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.template.isSidebarActionsMenuVisibleForName('Templates', false);
});

test('cannot open the actions menu of a template', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.clickRootFolderCaretButton();
  await umbracoUi.template.isInlineEntityActionVisibleForName(templateName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.template.isSidebarActionsMenuVisibleForName(templateName, false);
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

test('cannot open the create template workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.template.goToWorkspaceRoute('template/create/parent/template-root/null');

  // Assert
  await umbracoUi.template.isEntityDetailForbiddenVisible();
  await umbracoUi.template.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a template through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.template}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.Template.Create');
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

// Running a template query only reads, even though it is a POST.
test('can run a template query through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.template}`;

  // Act
  const response = await umbracoApi.post(`${url}/query/execute`, {take: 1});

  // Assert
  expect(response.status()).toBe(ConstantHelper.statusCodes.ok);
});
