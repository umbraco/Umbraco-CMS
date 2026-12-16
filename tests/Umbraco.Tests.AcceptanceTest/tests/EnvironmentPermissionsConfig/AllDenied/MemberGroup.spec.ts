import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberGroupName = 'LockedMemberGroup';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberGroup.goToSection(ConstantHelper.sections.settings);
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions
  // have been applied before the member groups are opened.
  await umbracoUi.memberGroup.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');
  await umbracoUi.memberGroup.goToMemberGroups();
});

test('cannot create or delete a member group from the member groups collection', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberGroup.isTextWithExactNameVisible(memberGroupName);

  // Assert
  await umbracoUi.memberGroup.isCollectionActionWithNameVisible('Create', false);
  await umbracoUi.memberGroup.isEntityActionVisibleInCollectionRowForName(memberGroupName, 'Delete', false);
});

test('cannot create a member group from the member groups tree item', async ({umbracoUi}) => {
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
