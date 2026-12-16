import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const endpoints = ConstantHelper.apiEndpoints;
const permissions = ConstantHelper.environmentPermissions;
// The environment permissions are checked before the item is looked up, so a request for an item that doesn't exist
// is refused all the same, while a request that is not refused changes nothing.
const missingId = crypto.randomUUID();

const dataType = {name: 'data type', endpoint: endpoints.dataType, permissions: permissions.dataType};
const dictionaryItem = {name: 'dictionary item', endpoint: endpoints.dictionary, permissions: permissions.dictionaryItem};
const documentType = {name: 'document type', endpoint: endpoints.documentType, permissions: permissions.documentType};
const language = {name: 'language', endpoint: endpoints.language, permissions: permissions.language};
const mediaType = {name: 'media type', endpoint: endpoints.mediaType, permissions: permissions.mediaType};
const memberGroup = {name: 'member group', endpoint: endpoints.memberGroup, permissions: permissions.memberGroup};
const memberType = {name: 'member type', endpoint: endpoints.memberType, permissions: permissions.memberType};
const partialView = {name: 'partial view', endpoint: endpoints.partialView, permissions: permissions.partialView};
const script = {name: 'script', endpoint: endpoints.script, permissions: permissions.script};
const stylesheet = {name: 'stylesheet', endpoint: endpoints.stylesheet, permissions: permissions.stylesheet};
const template = {name: 'template', endpoint: endpoints.template, permissions: permissions.template};
const webhook = {name: 'webhook', endpoint: endpoints.webhook, permissions: permissions.webhook};

const items = [dataType, dictionaryItem, documentType, language, mediaType, memberGroup, memberType, partialView, script, stylesheet, template, webhook];
const folders = [
  {name: 'data type', endpoint: endpoints.dataTypeFolder, permissions: permissions.dataType},
  {name: 'document type', endpoint: endpoints.documentTypeFolder, permissions: permissions.documentType},
  {name: 'media type', endpoint: endpoints.mediaTypeFolder, permissions: permissions.mediaType},
  {name: 'member type', endpoint: endpoints.memberTypeFolder, permissions: permissions.memberType},
  {name: 'partial view', endpoint: endpoints.partialViewFolder, permissions: permissions.partialView},
  {name: 'script', endpoint: endpoints.scriptFolder, permissions: permissions.script},
  {name: 'stylesheet', endpoint: endpoints.stylesheetFolder, permissions: permissions.stylesheet},
];
const copyable = [dataType, documentType, mediaType, memberType];
const importable = [documentType, mediaType, memberType];

for (const item of items) {
  test(`cannot create a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${item.endpoint}`, {});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.create);
  });
}

for (const folder of folders) {
  test(`cannot create a ${folder.name} folder through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.post(`${umbracoApi.baseUrl}${folder.endpoint}`, {});

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(folder.permissions.create);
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

// Importing creates or updates, so it needs both permissions.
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
