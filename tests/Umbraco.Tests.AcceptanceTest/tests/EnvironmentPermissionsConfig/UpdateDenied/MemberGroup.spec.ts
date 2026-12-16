import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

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

test('cannot update a member group through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberGroup = await umbracoApi.memberGroup.getByName(memberGroupName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberGroup}`;

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${memberGroup.id}`, memberGroup);

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.MemberGroup.Update');
});
