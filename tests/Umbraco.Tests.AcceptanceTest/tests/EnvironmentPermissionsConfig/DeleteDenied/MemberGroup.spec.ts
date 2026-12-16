import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToMemberGroups();
});

test('cannot delete a member group from the member groups collection from its actions menu', async ({umbracoUi}) => {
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

test('cannot delete a member group through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberGroup = await umbracoApi.memberGroup.getByName(memberGroupName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberGroup}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${memberGroup.id}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.MemberGroup.Delete');
});
