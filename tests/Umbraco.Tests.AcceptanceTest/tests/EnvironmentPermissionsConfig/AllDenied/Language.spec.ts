import {test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.language.goToLanguages();
});

test('cannot create or delete a language from the languages collection', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.language.isLanguageNameVisible(languageName);
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions have been applied.
  await umbracoUi.language.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.language.isCollectionActionWithNameVisible('Create', false);
  await umbracoUi.language.isEntityActionVisibleInCollectionRowForName(languageName, 'Delete', false);
});

test('cannot create a language from the languages tree item', async ({umbracoUi}) => {
  // Arrange
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions have been applied.
  await umbracoUi.language.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.language.isInlineEntityActionVisibleForName('Languages', 'Create', false);
});

test('cannot edit a language in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.clickLanguageByName(languageName);

  // Assert
  await umbracoUi.language.isReadOnlyTagVisible();
  await umbracoUi.language.isSaveButtonEnabled(false);
  await umbracoUi.language.isWorkspaceNameEditable(false);
});

test('cannot open the create language workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.goToWorkspaceRoute('language/create');

  // Assert
  await umbracoUi.language.isEntityDetailForbiddenVisible();
  await umbracoUi.language.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
