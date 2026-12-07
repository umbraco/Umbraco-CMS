import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const folderName = 'TestDictionaryFolder';
const childFolderName = 'TestDictionaryChildFolder';
const dictionaryName = 'TestDictionaryInFolder';
// These names must not be changed as they are declared in the file TestDictionaryFolder.udt
const importFolderName = 'TestImportFolder';
const importSubFolderName = 'TestImportSubFolder';
const importFolderItemName = 'TestImportFolderItem';
const importFolderChildName = 'TestImportFolderChild';

test.beforeEach(async ({umbracoApi, umbracoUi}) => {
  await umbracoApi.dictionary.ensureNameNotExists(folderName);
  await umbracoApi.dictionary.ensureNameNotExists(dictionaryName);
  await umbracoApi.dictionary.ensureNameNotExists(importFolderName);
  await umbracoUi.goToBackOffice();
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.dictionary.ensureNameNotExists(folderName);
  await umbracoApi.dictionary.ensureNameNotExists(dictionaryName);
  await umbracoApi.dictionary.ensureNameNotExists(importFolderName);
});

test('can create a dictionary folder', {tag: '@smoke'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickCreateButtonAtRoot();
  await umbracoUi.dictionary.clickCreateDictionaryFolderOptionButton();
  await umbracoUi.dictionary.enterFolderName(folderName);
  await umbracoUi.dictionary.clickCreateFolderButtonAndWaitForFolderToBeCreated();

  // Assert
  const folder = await umbracoApi.dictionary.getByName(folderName);
  expect(folder).toBeTruthy();
  expect(await umbracoApi.dictionary.doesFolderExist(folder.id)).toBeTruthy();
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(folderName);
});

test('can create a dictionary folder in a dictionary folder', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const folderId = await umbracoApi.dictionary.createFolder(folderName);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuForName(folderName);
  await umbracoUi.dictionary.clickCreateActionMenuOption();
  await umbracoUi.dictionary.clickCreateDictionaryFolderOptionButton();
  await umbracoUi.dictionary.enterFolderName(childFolderName);
  await umbracoUi.dictionary.clickCreateFolderButtonAndWaitForFolderToBeCreated();

  // Assert
  expect(await umbracoApi.dictionary.getTreeChildrenNames(folderId)).toEqual([childFolderName]);
  await umbracoUi.dictionary.reloadTree(folderName);
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(childFolderName);
});

test('can create a dictionary item in a dictionary folder', {tag: '@smoke'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const folderId = await umbracoApi.dictionary.createFolder(folderName);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuForName(folderName);
  await umbracoUi.dictionary.clickCreateActionMenuOption();
  await umbracoUi.dictionary.clickCreateDictionaryItemOptionButton();
  await umbracoUi.dictionary.enterDictionaryName(dictionaryName);
  await umbracoUi.dictionary.clickSaveButtonAndWaitForDictionaryToBeCreated();

  // Assert
  await umbracoUi.dictionary.isErrorNotificationVisible(false);
  expect(await umbracoApi.dictionary.getTreeChildrenNames(folderId)).toEqual([dictionaryName]);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary, true, true);
  await umbracoUi.dictionary.reloadTree(folderName);
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(dictionaryName);
});

test('can delete an empty dictionary folder', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const folderId = await umbracoApi.dictionary.createFolder(folderName);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuForName(folderName);
  await umbracoUi.dictionary.deleteFolder();

  // Assert
  await expect.poll(() => umbracoApi.dictionary.doesFolderExist(folderId)).toBeFalsy();
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(folderName, false);
});

test('can move a dictionary item to a dictionary folder', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const folderId = await umbracoApi.dictionary.createFolder(folderName);
  await umbracoApi.dictionary.create(dictionaryName);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuForDictionary(dictionaryName);
  await umbracoUi.dictionary.moveToFolder(folderName);

  // Assert
  await expect.poll(() => umbracoApi.dictionary.getTreeChildrenNames(folderId)).toEqual([dictionaryName]);
  await umbracoUi.dictionary.reloadTree(folderName);
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(dictionaryName);
});

test('can export a dictionary folder', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const folderId = await umbracoApi.dictionary.createFolder(folderName);
  await umbracoApi.dictionary.create(dictionaryName, [], folderId);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuForName(folderName);
  const exportFileName = await umbracoUi.dictionary.exportDictionaryFolder();

  // Assert
  expect(exportFileName).toEqual(folderId + '.udt');
});

test('can import a dictionary folder', {tag: '@smoke'}, async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const udtFilePath = './fixtures/dictionary/TestDictionaryFolder.udt';
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuAtRoot();
  await umbracoUi.dictionary.clickImportActionMenuOption();
  await umbracoUi.dictionary.importDictionaryAndWaitForDictionaryToBeImported(udtFilePath);

  // Assert
  const importedFolder = await umbracoApi.dictionary.getByName(importFolderName);
  expect(importedFolder).toBeTruthy();
  expect((await umbracoApi.dictionary.getTreeChildrenNames(importedFolder.id)).sort()).toEqual([importFolderItemName, importSubFolderName].sort());
  expect(await umbracoApi.dictionary.doesNameExist(importFolderChildName)).toBeTruthy();
  await umbracoUi.reloadPage();
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(importFolderName);
});

test('can import a dictionary item into a dictionary folder', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  const udtFilePath = './fixtures/dictionary/TestSingleDictionary.udt';
  // This name must not be changed as it is declared in the file TestSingleDictionary.udt
  const importDictionaryName = 'TestImportDictionary';
  await umbracoApi.dictionary.ensureNameNotExists(importDictionaryName);
  const folderId = await umbracoApi.dictionary.createFolder(folderName);
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);

  // Act
  await umbracoUi.dictionary.clickActionsMenuForName(folderName);
  await umbracoUi.dictionary.clickImportActionMenuOption();
  await umbracoUi.dictionary.importDictionaryAndWaitForDictionaryToBeImported(udtFilePath);

  // Assert
  expect(await umbracoApi.dictionary.getTreeChildrenNames(folderId)).toEqual([importDictionaryName]);
  await umbracoUi.dictionary.reloadTree(folderName);
  await umbracoUi.dictionary.isDictionaryTreeItemVisible(importDictionaryName);
});
