import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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
  await umbracoUi.template.isTreeItemVisible(templateName);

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
