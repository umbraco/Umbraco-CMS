import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test('blocks creating a member group in the backoffice', async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToSection(ConstantHelper.sections.members);
  const sectionUrl = umbracoUi.page.url();
  await umbracoUi.memberGroup.clickMemberGroupsMenu();

  await test.step('Collection', async () => {
    await umbracoUi.memberGroup.isEntityActionVisibleInCollectionRowForName(memberGroupName, 'Delete');
    await umbracoUi.memberGroup.isCollectionActionWithNameVisible('Create', false);
  });

  await test.step('Root', async () => {
    // The root has no actions left to check first, so a sibling's action shows the sidebar's actions have rendered.
    await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Members', 'Create');
    await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Member Groups', 'Create', false);
  });

  await test.step('Workspace', async () => {
    await umbracoUi.memberGroup.clickMemberGroupLinkByName(memberGroupName);
    await umbracoUi.memberGroup.isSaveButtonEnabled();
    await umbracoUi.memberGroup.isReadOnlyTagVisible(false);
    await umbracoUi.memberGroup.isWorkspaceNameEditable();
  });

  await test.step('Create route', async () => {
    await umbracoUi.page.goto(`${sectionUrl}/workspace/member-group/create`);
    await umbracoUi.memberGroup.isEntityDetailForbiddenVisible();
    await umbracoUi.memberGroup.doesEntityDetailForbiddenHaveText('Not available in this environment');
  });
});

test('blocks creating a member group through the Management API', async ({umbracoApi}) => {
  // Act
  const response = await umbracoApi.post(`${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberGroup}`, {});

  // Assert
  expect(response.status()).toBe(403);
  expect(response.headers()['umb-denied-permission']).toBe('Umb.MemberGroup.Create');
});
