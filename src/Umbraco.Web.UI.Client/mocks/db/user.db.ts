import { stringFilter, queryFilter, objectArrayFilter } from '../utils.js';
import type { UmbMockUserModel } from '../data/mock-data-set.types.js';
import { umbMockManager } from '../mock-manager.js';
import { umbUserGroupMockDb } from './user-group.db.js';
import { UmbEntityMockDbBase } from './utils/entity/entity-base.js';
import { UmbMockEntityItemManager } from './utils/entity/entity-item.manager.js';
import { UmbMockEntityDetailManager } from './utils/entity/entity-detail.manager.js';
import { UmbId } from '@umbraco-cms/backoffice/id';
import type {
	CalculatedUserStartNodesResponseModel,
	CreateUserRequestModel,
	CurrentUserConfigurationResponseModel,
	CurrentUserResponseModel,
	InviteUserRequestModel,
	PagedUserResponseModel,
	UpdateUserGroupsOnUserRequestModel,
	UserConfigurationResponseModel,
	UserItemResponseModel,
	UserResponseModel,
} from '@umbraco-cms/backoffice/external/backend-api';
import { UserStateModel } from '@umbraco-cms/backoffice/external/backend-api';

interface UserFilterOptions {
	skip: number;
	take: number;
	orderBy: string;
	orderDirection: string;
	userGroupIds: Array<{ id: string }>;
	userStates: Array<string>;
	filter: string;
}

const userGroupFilter = (filterOptions: UserFilterOptions, item: UmbMockUserModel) =>
	objectArrayFilter(filterOptions.userGroupIds, item.userGroupIds, 'id');
const userStateFilter = (filterOptions: UserFilterOptions, item: UmbMockUserModel) =>
	stringFilter(filterOptions.userStates, item.state);
const userQueryFilter = (filterOptions: UserFilterOptions, item: UmbMockUserModel) =>
	queryFilter(filterOptions.filter, item.name);

const passwordConfiguration = {
	minimumPasswordLength: 8,
	requireDigit: true,
	requireLowercase: true,
	requireUppercase: true,
	requireNonLetterOrDigit: true,
};

const defaultConfiguration: UserConfigurationResponseModel = {
	allowChangePassword: true,
	allowTwoFactor: true,
	canInviteUsers: true,
	passwordConfiguration,
	usernameIsEmail: true,
};

// Temp mocked database
class UmbUserMockDB extends UmbEntityMockDbBase<UmbMockUserModel> {
	item = new UmbMockEntityItemManager<UmbMockUserModel>(this, itemMapper);
	detail = new UmbMockEntityDetailManager<UmbMockUserModel>(this, createMockMapper, detailResponseMapper);

	constructor(data: UmbMockUserModel[]) {
		super('user', data);
	}

	calculateStartNodes(id: string): CalculatedUserStartNodesResponseModel {
		const user = this.data.find((user) => user.id === id);
		if (!user) {
			throw new Error(`User with id ${id} not found`);
		}

		return {
			id: user.id,
			documentStartNodeIds: user.documentStartNodeIds,
			mediaStartNodeIds: user.mediaStartNodeIds,
			documentBlueprintStartNodeIds: user.documentBlueprintStartNodeIds,
			elementStartNodeIds: user.elementStartNodeIds,
			hasDocumentRootAccess: user.hasDocumentRootAccess,
			hasMediaRootAccess: user.hasMediaRootAccess,
			hasDocumentBlueprintRootAccess: user.hasDocumentBlueprintRootAccess,
			hasElementRootAccess: user.hasElementRootAccess,
		};
	}

	clientCredentials(id: string): Array<string> {
		const user = this.data.find((user) => user.id === id);
		if (!user) {
			throw new Error(`User with id ${id} not found`);
		}

		// TODO: Implement logic to return client credentials for the user
		return [];
	}

	getConfiguration(): UserConfigurationResponseModel {
		return umbMockManager.getDataSet().userConfiguration ?? defaultConfiguration;
	}

	getCurrentConfiguration(): CurrentUserConfigurationResponseModel {
		return {
			allowChangePassword: true,
			allowTwoFactor: true,
			keepUserLoggedIn: true,
			passwordConfiguration: this.getConfiguration().passwordConfiguration,
		};
	}

	/**
	 * Set user groups
	 * @param {UpdateUserGroupsOnUserRequestModel} data
	 * @memberof UmbUserData
	 */
	setUserGroups(data: UpdateUserGroupsOnUserRequestModel): void {
		const users = this.data.filter((user) => data.userIds?.map((reference) => reference.id).includes(user.id));

		users.forEach((user) => {
			user.userGroupIds = data.userGroupIds;
		});
	}

	/**
	 * Get current user
	 * @returns {*}  {UmbCurrentUser}
	 * @memberof UmbUserData
	 */
	getCurrentUser(): CurrentUserResponseModel {
		const currentUser = this.data.find((user) => user.id === umbMockManager.currentUserId) ?? this.data[0];
		const permissions = currentUser.userGroupIds?.length
			? umbUserGroupMockDb.getPermissions(currentUser.userGroupIds)
			: [];
		const fallbackPermissions = currentUser.userGroupIds?.length
			? umbUserGroupMockDb.getFallbackPermissions(currentUser.userGroupIds)
			: [];
		const allowedSections = currentUser.userGroupIds?.length
			? umbUserGroupMockDb.getAllowedSections(currentUser.userGroupIds)
			: [];
		const hasAccessToAllLanguages = currentUser.userGroupIds?.length
			? umbUserGroupMockDb.getHasAccessToAllLanguages(currentUser.userGroupIds)
			: false;
		const hasAccessToInvariantForVariant = currentUser.userGroupIds?.length
			? umbUserGroupMockDb.getHasAccessToInvariantForVariant(currentUser.userGroupIds)
			: false;
		const languages = currentUser.userGroupIds?.length
			? umbUserGroupMockDb.getAllowedLanguages(currentUser.userGroupIds)
			: [];

		return {
			id: currentUser.id,
			name: currentUser.name,
			email: currentUser.email,
			userName: currentUser.email,
			hasAccessToSensitiveData: true,
			avatarUrls: [],
			hasAccessToAllLanguages,
			hasAccessToInvariantForVariant,
			languageIsoCode: currentUser.languageIsoCode || null,
			languages,
			documentStartNodeIds: currentUser.documentStartNodeIds,
			mediaStartNodeIds: currentUser.mediaStartNodeIds,
			documentBlueprintStartNodeIds: currentUser.documentBlueprintStartNodeIds,
			elementStartNodeIds: currentUser.elementStartNodeIds,
			hasDocumentRootAccess: currentUser.hasDocumentRootAccess,
			hasMediaRootAccess: currentUser.hasMediaRootAccess,
			hasDocumentBlueprintRootAccess: currentUser.hasDocumentBlueprintRootAccess,
			hasElementRootAccess: currentUser.hasElementRootAccess,
			fallbackPermissions,
			permissions,
			allowedSections,
			isAdmin: currentUser.isAdmin,
			userGroupIds: currentUser.userGroupIds,
		};
	}

	getMfaLoginProviders() {
		return umbMockManager.getDataSet().mfaLoginProviders ?? [];
	}

	enableMfaProvider(providerName: string) {
		const providers = umbMockManager.getDataSet().mfaLoginProviders ?? [];
		const provider = providers.find((x) => x.providerName === providerName);
		if (provider) {
			provider.isEnabledOnUser = true;
			return true;
		}

		return false;
	}

	disableMfaProvider(providerName: string) {
		const providers = umbMockManager.getDataSet().mfaLoginProviders ?? [];
		const provider = providers.find((x) => x.providerName === providerName);
		if (provider) {
			provider.isEnabledOnUser = false;
			return true;
		}

		return false;
	}

	/**
	 * Disable users
	 * @param {Array<string>} ids
	 * @memberof UmbUserData
	 */
	disable(ids: Array<string>): void {
		const users = this.data.filter((user) => ids.includes(user.id ?? ''));
		users.forEach((user) => {
			user.state = UserStateModel.DISABLED;
		});
	}

	/**
	 * Enable users
	 * @param {Array<string>} ids
	 * @memberof UmbUserData
	 */
	enable(ids: Array<string>): void {
		const users = this.data.filter((user) => ids.includes(user.id));
		users.forEach((user) => {
			user.state = UserStateModel.ACTIVE;
		});
	}

	/**
	 * Unlock users
	 * @param {Array<string>} ids
	 * @memberof UmbUserData
	 */
	unlock(ids: Array<string>): void {
		const users = this.data.filter((user) => ids.includes(user.id));
		users.forEach((user) => {
			user.failedLoginAttempts = 0;
			user.state = UserStateModel.ACTIVE;
		});
	}

	/**
	 * Invites a user
	 * @param {InviteUserRequestModel} data
	 * @memberof UmbUserData
	 */
	invite(data: InviteUserRequestModel) {
		const invitedUser = {
			...data,
			state: UserStateModel.INVITED,
		};

		const newUserId = this.detail.create(invitedUser);

		return { userId: newUserId };
	}

	filter(options: UserFilterOptions): PagedUserResponseModel {
		const allItems = this.getAll();

		const filterOptions: UserFilterOptions = {
			skip: options.skip || 0,
			take: options.take || 25,
			orderBy: options.orderBy || 'name',
			orderDirection: options.orderDirection || 'asc',
			userGroupIds: options.userGroupIds,
			userStates: options.userStates,
			filter: options.filter,
		};

		const filteredItems = allItems.filter(
			(item) =>
				userGroupFilter(filterOptions, item) &&
				userStateFilter(filterOptions, item) &&
				userQueryFilter(filterOptions, item),
		);
		const totalItems = filteredItems.length;

		const paginatedItems = filteredItems.slice(filterOptions.skip, filterOptions.skip + filterOptions.take);

		return { total: totalItems, items: paginatedItems };
	}
}

const itemMapper = (item: UmbMockUserModel): UserItemResponseModel => {
	return {
		avatarUrls: item.avatarUrls,
		id: item.id,
		kind: item.kind,
		name: item.name,
		flags: item.flags,
	};
};

const createMockMapper = (item: CreateUserRequestModel): UmbMockUserModel => {
	return {
		email: item.email,
		userName: item.userName,
		name: item.name,
		userGroupIds: item.userGroupIds,
		id: UmbId.new(),
		languageIsoCode: null,
		documentStartNodeIds: [],
		mediaStartNodeIds: [],
		documentBlueprintStartNodeIds: [],
		elementStartNodeIds: [],
		hasDocumentRootAccess: false,
		hasMediaRootAccess: false,
		hasDocumentBlueprintRootAccess: false,
		hasElementRootAccess: false,
		avatarUrls: [],
		state: UserStateModel.INACTIVE,
		failedLoginAttempts: 0,
		createDate: new Date().toUTCString(),
		updateDate: new Date().toUTCString(),
		lastLoginDate: null,
		lastLockoutDate: null,
		lastPasswordChangeDate: null,
		isAdmin: item.userGroupIds.map((reference) => reference.id).includes(umbUserGroupMockDb.getAll()[0].id),
		kind: item.kind,
		flags: [],
	};
};

const detailResponseMapper = (item: UmbMockUserModel): UserResponseModel => {
	return {
		avatarUrls: item.avatarUrls,
		createDate: item.createDate,
		documentStartNodeIds: item.documentStartNodeIds,
		documentBlueprintStartNodeIds: item.documentBlueprintStartNodeIds,
		elementStartNodeIds: item.elementStartNodeIds,
		email: item.email,
		failedLoginAttempts: item.failedLoginAttempts,
		hasDocumentRootAccess: item.hasDocumentRootAccess,
		hasMediaRootAccess: item.hasMediaRootAccess,
		hasDocumentBlueprintRootAccess: item.hasDocumentBlueprintRootAccess,
		hasElementRootAccess: item.hasElementRootAccess,
		id: item.id,
		isAdmin: item.isAdmin,
		kind: item.kind,
		languageIsoCode: item.languageIsoCode,
		lastLockoutDate: item.lastLockoutDate,
		lastLoginDate: item.lastLoginDate,
		lastPasswordChangeDate: item.lastPasswordChangeDate,
		mediaStartNodeIds: item.mediaStartNodeIds,
		name: item.name,
		state: item.state,
		updateDate: item.updateDate,
		userGroupIds: item.userGroupIds,
		userName: item.userName,
	};
};

export const umbUserMockDb = new UmbUserMockDB([]);
