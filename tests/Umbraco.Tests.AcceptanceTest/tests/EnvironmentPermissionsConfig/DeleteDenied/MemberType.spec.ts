import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberTypeName = 'LockedMemberType';
const memberTypeFolderName = 'LockedMemberTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberType.goToSection(ConstantHelper.sections.settings);
});

test('can create a member type from the member types root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Create');
});

test('cannot delete a member type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeFolderName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Folder.Update');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a member type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete', false);
});

test('can edit a member type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isSaveButtonEnabled();
  await umbracoUi.memberType.isReadOnlyTagVisible(false);
  await umbracoUi.memberType.isWorkspaceNameEditable();
  await umbracoUi.memberType.isPropertyTypeEditable('LockedProperty');
});
