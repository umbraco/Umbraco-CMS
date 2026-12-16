import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberTypeName = 'LockedMemberType';
const memberTypeFolderName = 'LockedMemberTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberType.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the member types root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.isInlineEntityActionVisibleForName('Member Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.memberType.isSidebarActionsMenuVisibleForName('Member Types', false);
});

test('cannot open the actions menu of a member type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();
  await umbracoUi.memberType.isInlineEntityActionVisibleForName(memberTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.memberType.isSidebarActionsMenuVisibleForName(memberTypeFolderName, false);
});

test('can only export a member type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Export');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('DuplicateTo', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('MoveTo', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot edit a member type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isReadOnlyTagVisible();
  await umbracoUi.memberType.isSaveButtonEnabled(false);
  await umbracoUi.memberType.isWorkspaceNameEditable(false);
  await umbracoUi.memberType.isPropertyTypeEditable('LockedProperty', false);
  await umbracoUi.memberType.isAddPropertyButtonVisible(false);
});

test('cannot open the create member type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToWorkspaceRoute('member-type/create/parent/member-type-root/null');

  // Assert
  await umbracoUi.memberType.isEntityDetailForbiddenVisible();
  await umbracoUi.memberType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
