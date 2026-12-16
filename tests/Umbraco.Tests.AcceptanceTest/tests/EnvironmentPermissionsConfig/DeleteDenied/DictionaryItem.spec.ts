import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const dictionaryName = 'LockedDictionaryItem';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);
});

test('can create a dictionary item from the dictionary collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.dictionary.isCollectionActionWithNameVisible('Create');
});

test('cannot delete a dictionary item', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.clickActionsMenuForDictionary(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Delete', false);
});

test('can edit a dictionary item in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.goToDictionaryItem(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isSaveButtonEnabled();
  await umbracoUi.dictionary.isReadOnlyTagVisible(false);
  await umbracoUi.dictionary.isWorkspaceNameEditable();
  await umbracoUi.dictionary.isTranslationEditableForLanguage('da-DK');
});
