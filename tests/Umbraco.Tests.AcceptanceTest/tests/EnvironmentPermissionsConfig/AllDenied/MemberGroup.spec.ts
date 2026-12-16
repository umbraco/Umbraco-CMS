import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToMemberGroups();
});

test('cannot create or delete a member group from the member groups collection', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberGroup.isTextWithExactNameVisible(memberGroupName);
  // No action is left to check first, so a sibling's action shows the actions have rendered.
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Members', 'Create');

  // Assert
  await umbracoUi.memberGroup.isCollectionActionWithNameVisible('Create', false);
  await umbracoUi.memberGroup.isEntityActionVisibleInCollectionRowForName(memberGroupName, 'Delete', false);
});

test('cannot create a member group from the member groups tree item', async ({umbracoUi}) => {
  // Arrange
  // A sibling's action shows the sidebar's actions have rendered.
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Members', 'Create');

  // Assert
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Member Groups', 'Create', false);
});

test('cannot edit a member group in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberGroup.clickMemberGroupLinkByName(memberGroupName);

  // Assert
  await umbracoUi.memberGroup.isReadOnlyTagVisible();
  await umbracoUi.memberGroup.isSaveButtonEnabled(false);
  await umbracoUi.memberGroup.isWorkspaceNameEditable(false);
});

test('cannot open the create member group workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberGroup.goToWorkspaceRoute('member-group/create');

  // Assert
  await umbracoUi.memberGroup.isEntityDetailForbiddenVisible();
  await umbracoUi.memberGroup.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a member group through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberGroup}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.MemberGroup.Create');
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
