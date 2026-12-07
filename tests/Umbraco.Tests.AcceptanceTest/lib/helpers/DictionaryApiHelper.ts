import {ApiHelpers} from "./ApiHelpers";

export class DictionaryApiHelper {
  api: ApiHelpers

  constructor(api: ApiHelpers) {
    this.api = api;
  }

  async get(id: string) {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/' + id);
    return await response.json();
  }

  async doesExist(id: string) {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/' + id);
    return response.status() === 200;
  }

  async create(name: string, translations?: { isoCode: string, translation: string }[], parentId?: string) {
    const dictionary = {
      "name": name,
      "translations": translations,
      "parent": parentId ? {"id" : parentId} : null
    }
    const response = await this.api.post(this.api.baseUrl + '/umbraco/management/api/v1/dictionary', dictionary);
    // Returns the id of the created dictionary
    return this.api.getIdFromLocation(response);
  }

  async update(id: string, dictionary: object) {
    return await this.api.put(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/' + id, dictionary);
  }

  async delete(id: string) {
    return await this.api.delete(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/' + id);
  }

  async getAllAtRoot() {
    return await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/tree/dictionary/root?skip=0&take=10000');
  }

  async getItems(ids: string[]) {
    let idArray = 'id=' + ids[0];
    let i: number;

    for (i = 1; i < ids.length; ++i) {
      idArray += '&id=' + ids[i];
    }
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/tree/dictionary/item?' + idArray);
    const json = await response.json();

    if (json !== null) {
      return json;
    }
    return null;
  }

  async getChildren(id: string) {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/tree/dictionary/children?parentId=' + id + '&skip=0&take=10000');
    const items = await response.json();
    return this.api.itemsOf(items);
  }

  // The version 2.0 tree contains dictionary folders as well as dictionary items.
  private async getTreeRoot() {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v2/tree/dictionary/root?skip=0&take=10000');
    return this.api.itemsOf(await response.json());
  }

  private async getTreeChildren(id: string) {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v2/tree/dictionary/children?parentId=' + id + '&skip=0&take=10000');
    return this.api.itemsOf(await response.json());
  }

  private async deleteTreeItem(treeItem) {
    if (treeItem.hasChildren) {
      for (const child of await this.getTreeChildren(treeItem.id)) {
        await this.deleteTreeItem(child);
      }
    }
    return treeItem.isFolder ? await this.deleteFolder(treeItem.id) : await this.delete(treeItem.id);
  }

  private async findTreeItemByName(name: string, treeItems) {
    for (const treeItem of treeItems) {
      if (treeItem.name === name) {
        return treeItem;
      }
      if (treeItem.hasChildren) {
        const result = await this.findTreeItemByName(name, await this.getTreeChildren(treeItem.id));
        if (result) {
          return result;
        }
      }
    }
    return false;
  }

  async getByName(name: string) {
    const treeItem = await this.findTreeItemByName(name, await this.getTreeRoot());
    if (!treeItem) {
      return false;
    }
    return treeItem.isFolder ? await this.getFolder(treeItem.id) : await this.get(treeItem.id);
  }

  async doesNameExist(name: string) {
    return await this.getByName(name);
  }

  async ensureNameNotExists(name: string) {
    // Repeated so that leftovers with the same name are removed too; bounded so a failing delete cannot loop forever
    for (let attempt = 0; attempt < 5; attempt++) {
      const treeItem = await this.findTreeItemByName(name, await this.getTreeRoot());
      if (!treeItem) {
        return;
      }
      await this.deleteTreeItem(treeItem);
    }
  }

  async createFolder(name: string, parentId?: string) {
    const folder = {
      "name": name,
      "parent": parentId ? {"id": parentId} : null
    }
    const response = await this.api.post(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/folder', folder);
    // Returns the id of the created folder
    return this.api.getIdFromLocation(response);
  }

  async getFolder(id: string) {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/folder/' + id);
    return await response.json();
  }

  async doesFolderExist(id: string) {
    const response = await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/folder/' + id);
    return response.status() === 200;
  }

  async deleteFolder(id: string) {
    return await this.api.delete(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/folder/' + id);
  }

  async getTreeChildrenNames(parentId: string) {
    return (await this.getTreeChildren(parentId)).map((child) => child.name);
  }

  async export(id: string, includeChildren: boolean) {
    return await this.api.get(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/' + id + '/export?includeChidren=' + includeChildren);
  }

  async import(temporaryFileId: string, parentId: string) {
    const importDictionary = {
      "temporaryFile": temporaryFileId ? {"id" : temporaryFileId} : null,
      "parent": parentId ? {"id" : parentId} : null
    }
    return await this.api.post(this.api.baseUrl + '/umbraco/management/api/v1/dictionary/import', importDictionary);
  }

  async createDefaultDictionary(name: string) {
    await this.ensureNameNotExists(name);
    const allLanguages = await this.api.language.getAll();
    const jsonLanguages = await allLanguages.json();
    const languageIsoCode = this.api.itemsOf(jsonLanguages)[0].isoCode;
    const translations = [
      {
        "isoCode": languageIsoCode,
        "translation": name
      }
    ];

    return await this.create(name, translations);
  }
}
