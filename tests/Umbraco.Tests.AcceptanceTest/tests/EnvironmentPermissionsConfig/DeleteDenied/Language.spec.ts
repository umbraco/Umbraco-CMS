import {test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.language.goToLanguages();
});

test('cannot delete a language from the languages collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.language.isCollectionActionWithNameVisible('Create');
  await umbracoUi.language.isEntityActionVisibleInCollectionRowForName(languageName, 'Delete', false);
});

test('can edit a language in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.clickLanguageByName(languageName);

  // Assert
  await umbracoUi.language.isSaveButtonEnabled();
  await umbracoUi.language.isReadOnlyTagVisible(false);
  await umbracoUi.language.isWorkspaceNameEditable();
});
