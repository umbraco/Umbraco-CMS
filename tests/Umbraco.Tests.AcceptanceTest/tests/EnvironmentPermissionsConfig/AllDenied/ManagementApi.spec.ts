import {ApiHelpers, ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const endpoints = ConstantHelper.apiEndpoints;
const permissions = ConstantHelper.environmentPermissions;
// The environment permissions are checked before the item is looked up, so a request for an item that doesn't exist
// is refused all the same, while a request that is not refused changes nothing.
const missingId = crypto.randomUUID();

// Reads an item seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs: the path segment that addresses it, and
// a body that updates it without changing it.
const seededById = async (item: Promise<{id: string}>) => {
  const seeded = await item;
  return {path: seeded.id, body: seeded};
};
const seededByPath = async (item: Promise<{path: string, content: string}>) => {
  const seeded = await item;
  return {path: encodeURIComponent(seeded.path), body: {content: seeded.content}};
};

const dataType = {name: 'data type', endpoint: endpoints.dataType, permissions: permissions.dataType, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.dataType.getByName('LockedDataType'))};
const dictionaryItem = {name: 'dictionary item', endpoint: endpoints.dictionary, permissions: permissions.dictionaryItem, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.dictionary.getByName('LockedDictionaryItem'))};
const documentType = {name: 'document type', endpoint: endpoints.documentType, permissions: permissions.documentType, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.documentType.getByName('LockedDocumentType'))};
const language = {name: 'language', endpoint: endpoints.language, permissions: permissions.language, missingPath: 'xx-XX',
  getSeeded: async (api: ApiHelpers) => ({path: 'da-DK', body: await api.language.get('da-DK')})};
const mediaType = {name: 'media type', endpoint: endpoints.mediaType, permissions: permissions.mediaType, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.mediaType.getByName('LockedMediaType'))};
const memberGroup = {name: 'member group', endpoint: endpoints.memberGroup, permissions: permissions.memberGroup, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.memberGroup.getByName('LockedMemberGroup'))};
const memberType = {name: 'member type', endpoint: endpoints.memberType, permissions: permissions.memberType, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.memberType.getByName('LockedMemberType'))};
const partialView = {name: 'partial view', endpoint: endpoints.partialView, permissions: permissions.partialView, missingPath: encodeURIComponent('Missing.cshtml'),
  fileName: 'LockedPartialView.cshtml', getSeeded: (api: ApiHelpers) => seededByPath(api.partialView.get('LockedPartialView.cshtml'))};
const script = {name: 'script', endpoint: endpoints.script, permissions: permissions.script, missingPath: encodeURIComponent('Missing.js'),
  fileName: 'LockedScript.js', getSeeded: (api: ApiHelpers) => seededByPath(api.script.get('LockedScript.js'))};
const stylesheet = {name: 'stylesheet', endpoint: endpoints.stylesheet, permissions: permissions.stylesheet, missingPath: encodeURIComponent('Missing.css'),
  fileName: 'LockedStylesheet.css', getSeeded: (api: ApiHelpers) => seededByPath(api.stylesheet.get('LockedStylesheet.css'))};
const template = {name: 'template', endpoint: endpoints.template, permissions: permissions.template, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.template.getByName('LockedTemplate'))};
const webhook = {name: 'webhook', endpoint: endpoints.webhook, permissions: permissions.webhook, missingPath: missingId,
  getSeeded: (api: ApiHelpers) => seededById(api.webhook.getByName('LockedWebhook'))};

const items = [dataType, dictionaryItem, documentType, language, mediaType, memberGroup, memberType, partialView, script, stylesheet, template, webhook];
const files = [partialView, script, stylesheet];
const foldersById = [
  {name: 'data type', endpoint: endpoints.dataTypeFolder, permissions: permissions.dataType, missingPath: missingId},
  {name: 'document type', endpoint: endpoints.documentTypeFolder, permissions: permissions.documentType, missingPath: missingId},
  {name: 'media type', endpoint: endpoints.mediaTypeFolder, permissions: permissions.mediaType, missingPath: missingId},
  {name: 'member type', endpoint: endpoints.memberTypeFolder, permissions: permissions.memberType, missingPath: missingId},
];
const foldersByPath = [
  {name: 'partial view', endpoint: endpoints.partialViewFolder, permissions: permissions.partialView, missingPath: 'MissingFolder'},
  {name: 'script', endpoint: endpoints.scriptFolder, permissions: permissions.script, missingPath: 'MissingFolder'},
  {name: 'stylesheet', endpoint: endpoints.stylesheetFolder, permissions: permissions.stylesheet, missingPath: 'MissingFolder'},
];
const copyable = [dataType, documentType, mediaType, memberType];
const movable = [dataType, dictionaryItem, documentType, mediaType, memberType];
const importable = [documentType, mediaType, memberType];

for (const item of items) {
  test(`cannot create a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${item.endpoint}`, {});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.create);
  });

  test(`cannot update a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Arrange
    const seeded = await item.getSeeded(umbracoApi);

    // Act
    const response = await umbracoApi.put(`${umbracoApi.baseUrl}${item.endpoint}/${seeded.path}`, seeded.body);

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.update);
  });

  test(`cannot delete a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.delete(`${umbracoApi.baseUrl}${item.endpoint}/${item.missingPath}`);

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.delete);
  });
}

// A file renamed to its own name is left as it was, should the rename not be refused.
for (const file of files) {
  test(`cannot rename a ${file.name} through the Management API`, async ({umbracoApi}) => {
    // Arrange
    const seeded = await file.getSeeded(umbracoApi);

    // Act
    const response = await umbracoApi.put(`${umbracoApi.baseUrl}${file.endpoint}/${seeded.path}/rename`, {name: file.fileName});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(file.permissions.update);
  });
}

for (const folder of [...foldersById, ...foldersByPath]) {
  test(`cannot create a ${folder.name} folder through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${folder.endpoint}`, {});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(folder.permissions.create);
  });

  test(`cannot delete a ${folder.name} folder through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.delete(`${umbracoApi.baseUrl}${folder.endpoint}/${folder.missingPath}`);

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(folder.permissions.delete);
  });
}

// Only folders addressed by id can be renamed.
for (const folder of foldersById) {
  test(`cannot rename a ${folder.name} folder through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.put(`${umbracoApi.baseUrl}${folder.endpoint}/${folder.missingPath}`, {name: 'Renamed'});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(folder.permissions.update);
  });
}

for (const item of copyable) {
  test(`cannot copy a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${item.endpoint}/${missingId}/copy`, {target: null});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.create);
  });
}

for (const item of movable) {
  test(`cannot move a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.put(`${umbracoApi.baseUrl}${item.endpoint}/${missingId}/move`, {target: null});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.update);
  });
}

// Importing creates or updates, so it needs both permissions, and the first one denied is reported.
for (const item of importable) {
  test(`cannot import a new ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${item.endpoint}/import`, {});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.create);
  });

  test(`cannot import over an existing ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.put(`${umbracoApi.baseUrl}${item.endpoint}/${missingId}/import`, {});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.create);
  });

  // Listing the available compositions only reads, even though it is a POST.
  test(`can list the available compositions of a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${item.endpoint}/available-compositions`, {id: null, currentPropertyAliases: [], currentCompositeIds: []});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBeUndefined();
    expect(response.status()).toBe(ConstantHelper.statusCodes.ok);
  });
}

test('cannot import a dictionary item through the Management API', async ({umbracoApi}) => {
  // Act
  const response = await umbracoApi.post(`${umbracoApi.baseUrl}${endpoints.dictionaryImport}`, {});

  // Assert
  expect(umbracoApi.getDeniedPermission(response)).toBe(permissions.dictionaryItem.create);
});

test('cannot create a template for a document type through the Management API', async ({umbracoApi}) => {
  // Act
  const response = await umbracoApi.post(`${umbracoApi.baseUrl}${endpoints.documentType}/${missingId}/template`, {});

  // Assert
  expect(umbracoApi.getDeniedPermission(response)).toBe(permissions.template.create);
});

// Running a template query only reads, even though it is a POST.
test('can run a template query through the Management API', async ({umbracoApi}) => {
  // Act
  const response = await umbracoApi.post(`${umbracoApi.baseUrl}${endpoints.template}/query/execute`, {take: 1});

  // Assert
  expect(umbracoApi.getDeniedPermission(response)).toBeUndefined();
  expect(response.status()).toBe(ConstantHelper.statusCodes.ok);
});
