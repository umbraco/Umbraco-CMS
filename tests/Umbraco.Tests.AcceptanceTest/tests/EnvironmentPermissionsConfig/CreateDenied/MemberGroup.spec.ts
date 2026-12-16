import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToMemberGroups();
});

test('cannot create a member group from the member groups collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.memberGroup.isEntityActionVisibleInCollectionRowForName(memberGroupName, 'Delete');
  await umbracoUi.memberGroup.isCollectionActionWithNameVisible('Create', false);
});

test('cannot create a member group from the member groups tree item', async ({umbracoUi}) => {
  // Arrange
  // A sibling's action shows the sidebar's actions have rendered.
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Members', 'Create');

  // Assert
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Member Groups', 'Create', false);
});

test('can edit a member group in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberGroup.clickMemberGroupLinkByName(memberGroupName);

  // Assert
  await umbracoUi.memberGroup.isSaveButtonEnabled();
  await umbracoUi.memberGroup.isReadOnlyTagVisible(false);
  await umbracoUi.memberGroup.isWorkspaceNameEditable();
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
