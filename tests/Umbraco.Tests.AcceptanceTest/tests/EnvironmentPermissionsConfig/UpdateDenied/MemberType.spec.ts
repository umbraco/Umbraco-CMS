import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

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

test('cannot rename a member type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeFolderName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Folder.Update', false);
});

test('cannot move a member type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.memberType.isEntityActionWithNameVisible('MoveTo', false);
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

test('cannot update a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${memberType.id}`, memberType);
  const moveResponse = await umbracoApi.put(`${url}/${memberType.id}/move`, {target: null});
  const renameFolderResponse = await umbracoApi.put(`${folderUrl}/${missingFolderId}`, {name: 'Renamed'});
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${memberType.id}/import`, {});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
});
