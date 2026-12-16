import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const mediaTypeName = 'LockedMediaType';
const mediaTypeFolderName = 'LockedMediaTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.mediaType.goToSection(ConstantHelper.sections.settings);
});

test('can create a media type from the media types root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.mediaType.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Create');
});

test('cannot rename a media type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeFolderName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Folder.Update', false);
});

test('cannot move a media type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('MoveTo', false);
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
