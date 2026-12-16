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

test('cannot delete a media type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeFolderName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Folder.Update');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a media type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.mediaType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.mediaType.clickActionsMenuForMediaType(mediaTypeName);

  // Assert
  await umbracoUi.mediaType.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.mediaType.isEntityActionWithNameVisible('Delete', false);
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
