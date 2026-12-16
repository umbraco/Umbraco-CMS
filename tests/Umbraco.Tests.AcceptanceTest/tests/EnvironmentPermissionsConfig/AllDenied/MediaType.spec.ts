import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const mediaTypeName = 'LockedMediaType';
const mediaTypeFolderName = 'LockedMediaTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.mediaType.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the media types root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.isInlineEntityActionVisibleForName('Media Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.mediaType.isSidebarActionsMenuVisibleForName('Media Types', false);
});

test('cannot open the actions menu of a media type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();
  await umbracoUi.mediaType.isInlineEntityActionVisibleForName(mediaTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.mediaType.isSidebarActionsMenuVisibleForName(mediaTypeFolderName, false);
});

test('can only export a media type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Export');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('DuplicateTo', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('MoveTo', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot edit a media type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isReadOnlyTagVisible();
  await umbracoUi.mediaType.isSaveButtonEnabled(false);
  await umbracoUi.mediaType.isWorkspaceNameEditable(false);
  await umbracoUi.mediaType.isPropertyTypeEditable('LockedProperty', false);
  await umbracoUi.mediaType.isAddPropertyButtonVisible(false);
});

test('cannot open the create media type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToWorkspaceRoute('media-type/create/parent/media-type-root/null');

  // Assert
  await umbracoUi.mediaType.isEntityDetailForbiddenVisible();
  await umbracoUi.mediaType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
