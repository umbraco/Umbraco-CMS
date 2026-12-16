import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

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

test('cannot create a member type in a member type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeFolderName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Create', false);
});

test('cannot create or duplicate from a member type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('DuplicateTo', false);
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

test('cannot open the create member type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToWorkspaceRoute('member-type/create/parent/member-type-root/null');

  // Assert
  await umbracoUi.memberType.isEntityDetailForbiddenVisible();
  await umbracoUi.memberType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberTypeFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const copyResponse = await umbracoApi.post(`${url}/${memberType.id}/copy`, {target: null});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${memberType.id}/import`, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
});
