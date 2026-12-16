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

test('cannot create a template under a template', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.template.clickRootFolderCaretButton();

  // Act
  await umbracoUi.template.clickActionsMenuForTemplate(templateName);

  // Assert
  await umbracoUi.template.isEntityActionWithNameVisible('Delete');
  await umbracoUi.template.isEntityActionWithNameVisible('Create', false);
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
