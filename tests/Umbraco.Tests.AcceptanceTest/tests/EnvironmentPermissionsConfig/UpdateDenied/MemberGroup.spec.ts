import {test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToMemberGroups();
});

test('can create and delete member groups from the member groups collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.memberGroup.isCollectionActionWithNameVisible('Create');
  await umbracoUi.memberGroup.isEntityActionVisibleInCollectionRowForName(memberGroupName, 'Delete');
});

test('can create a member group from the member groups tree item', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Member Groups', 'Create');
});

test('cannot edit a member group in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberGroup.clickMemberGroupLinkByName(memberGroupName);

  // Assert
  await umbracoUi.memberGroup.isReadOnlyTagVisible();
  await umbracoUi.memberGroup.isSaveButtonEnabled(false);
  await umbracoUi.memberGroup.isWorkspaceNameEditable(false);
});
