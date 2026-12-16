import {test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToMemberGroups();
});

test('cannot delete a member group from the member groups collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.memberGroup.isCollectionActionWithNameVisible('Create');
  await umbracoUi.memberGroup.isEntityActionVisibleInCollectionRowForName(memberGroupName, 'Delete', false);
});

test('can edit a member group in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberGroup.clickMemberGroupLinkByName(memberGroupName);

  // Assert
  await umbracoUi.memberGroup.isSaveButtonEnabled();
  await umbracoUi.memberGroup.isReadOnlyTagVisible(false);
  await umbracoUi.memberGroup.isWorkspaceNameEditable();
});
