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

test('cannot create a media type in a media type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeFolderName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create', false);
});

test('cannot create or duplicate from a media type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.mediaType.isEntityActionWithNameVisible('DuplicateTo', false);
});

test('can edit a media type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isSaveButtonEnabled();
  await umbracoUi.mediaType.isReadOnlyTagVisible(false);
  await umbracoUi.mediaType.isWorkspaceNameEditable();
  await umbracoUi.mediaType.isPropertyTypeEditable('LockedProperty');
});

test('cannot open the create media type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.goToWorkspaceRoute('media-type/create/parent/media-type-root/null');

  // Assert
  await umbracoUi.mediaType.isEntityDetailForbiddenVisible();
  await umbracoUi.mediaType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
