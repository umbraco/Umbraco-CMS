import { UMB_TIPTAP_TABLE_PROPERTIES_MODAL_ALIAS } from './modals/constants.js';

const UMB_MENU_TIPTAP_TABLE_ALIAS = 'Umb.Menu.Tiptap.Table';
const UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS = 'Umb.Menu.Tiptap.TableColumn';
const UMB_MENU_TIPTAP_TABLE_ROW_ALIAS = 'Umb.Menu.Tiptap.TableRow';
const UMB_MENU_TIPTAP_TABLE_CELL_ALIAS = 'Umb.Menu.Tiptap.TableCell';

const modals: Array<UmbExtensionManifest> = [
	{
		type: 'modal',
		alias: UMB_TIPTAP_TABLE_PROPERTIES_MODAL_ALIAS,
		name: 'Tiptap Table Properties Modal',
		element: () =>
			import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapTablePropertiesModalElement })),
	},
];

const coreExtensions: Array<UmbExtensionManifest> = [
	{
		type: 'tiptapExtension',
		kind: 'button',
		alias: 'Umb.Tiptap.Table',
		name: 'Table Tiptap Extension',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapTableExtensionApi })),
		meta: {
			icon: 'icon-table',
			label: '#tiptap_table',
			group: '#tiptap_extGroup_interactive',
		},
	},
];

const toolbarExtensions: Array<UmbExtensionManifest> = [
	{
		type: 'tiptapToolbarExtension',
		kind: 'menu',
		alias: 'Umb.Tiptap.Toolbar.Table',
		name: 'Table Tiptap Extension',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapToolbarTableExtensionApi })),
		element: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTiptapTableToolbarMenuElement })),
		forExtensions: ['Umb.Tiptap.Table'],
		items: [
			{
				label: '#tiptap_table_cell',
				menu: UMB_MENU_TIPTAP_TABLE_CELL_ALIAS,
			},
			{
				label: '#tiptap_table_row',
				menu: UMB_MENU_TIPTAP_TABLE_ROW_ALIAS,
			},
			{
				label: '#tiptap_table_column',
				menu: UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS,
				separatorAfter: true,
			},
		],
		menu: UMB_MENU_TIPTAP_TABLE_ALIAS,
		meta: {
			alias: 'table',
			icon: 'icon-table',
			label: '#tiptap_table',
			look: 'icon',
		},
	},
];

const tableMenu: Array<UmbExtensionManifest> = [
	{
		type: 'menu',
		alias: UMB_MENU_TIPTAP_TABLE_ALIAS,
		name: 'Tiptap Table Menu',
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableProperties',
		name: 'Tiptap Table Menu Item: Table Properties',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTablePropertiesAction })),
		weight: 110,
		meta: {
			label: '#tiptap_table_properties',
			menus: [UMB_MENU_TIPTAP_TABLE_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableDelete',
		name: 'Tiptap Table Menu Item: Delete Table',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableDeleteAction })),
		weight: 100,
		meta: {
			label: '#tiptap_table_delete',
			icon: 'icon-trash',
			menus: [UMB_MENU_TIPTAP_TABLE_ALIAS],
		},
	},
];

const tableColumnMenu: Array<UmbExtensionManifest> = [
	{
		type: 'menu',
		alias: UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS,
		name: 'Tiptap Table Column Menu',
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableColumnAddBefore',
		name: 'Tiptap Table Menu Item: Add Column Before',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableColumnAddBeforeAction })),
		weight: 120,
		meta: {
			label: '#tiptap_table_columnAddBefore',
			icon: 'icon-navigation-first',
			menus: [UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableColumnAddAfter',
		name: 'Tiptap Table Menu Item: Add Column After',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableColumnAddAfterAction })),
		weight: 110,
		meta: {
			label: '#tiptap_table_columnAddAfter',
			icon: 'icon-tab-key',
			menus: [UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableColumnDelete',
		name: 'Tiptap Table Menu Item: Delete Column',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableColumnDeleteAction })),
		weight: 100,
		meta: {
			label: '#tiptap_table_columnDelete',
			icon: 'icon-trash',
			menus: [UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableColumnToggleHeader',
		name: 'Tiptap Table Menu Item: Toggle Header Column',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableColumnToggleHeaderAction })),
		weight: 90,
		meta: {
			label: '#tiptap_table_columnToggleHeader',
			menus: [UMB_MENU_TIPTAP_TABLE_COLUMN_ALIAS],
		},
	},
];

const tableRowMenu: Array<UmbExtensionManifest> = [
	{
		type: 'menu',
		alias: UMB_MENU_TIPTAP_TABLE_ROW_ALIAS,
		name: 'Tiptap Table Row Menu',
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableRowAddBefore',
		name: 'Tiptap Table Menu Item: Add Row Before',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableRowAddBeforeAction })),
		weight: 120,
		meta: {
			label: '#tiptap_table_rowAddBefore',
			icon: 'icon-page-up',
			menus: [UMB_MENU_TIPTAP_TABLE_ROW_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableRowAddAfter',
		name: 'Tiptap Table Menu Item: Add Row After',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableRowAddAfterAction })),
		weight: 110,
		meta: {
			label: '#tiptap_table_rowAddAfter',
			icon: 'icon-page-down',
			menus: [UMB_MENU_TIPTAP_TABLE_ROW_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableRowDelete',
		name: 'Tiptap Table Menu Item: Delete Row',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableRowDeleteAction })),
		weight: 100,
		meta: {
			label: '#tiptap_table_rowDelete',
			icon: 'icon-trash',
			menus: [UMB_MENU_TIPTAP_TABLE_ROW_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableRowToggleHeader',
		name: 'Tiptap Table Menu Item: Toggle Header Row',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableRowToggleHeaderAction })),
		weight: 90,
		meta: {
			label: '#tiptap_table_rowToggleHeader',
			menus: [UMB_MENU_TIPTAP_TABLE_ROW_ALIAS],
		},
	},
];

const tableCellMenu: Array<UmbExtensionManifest> = [
	{
		type: 'menu',
		alias: UMB_MENU_TIPTAP_TABLE_CELL_ALIAS,
		name: 'Tiptap Table Cell Menu',
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableCellMerge',
		name: 'Tiptap Table Menu Item: Merge Cell',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableCellMergeAction })),
		weight: 120,
		meta: {
			label: '#tiptap_table_cellMerge',
			menus: [UMB_MENU_TIPTAP_TABLE_CELL_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableCellSplit',
		name: 'Tiptap Table Menu Item: Split Cell',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableCellSplitAction })),
		weight: 110,
		meta: {
			label: '#tiptap_table_cellSplit',
			menus: [UMB_MENU_TIPTAP_TABLE_CELL_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableCellMergeSplit',
		name: 'Tiptap Table Menu Item: Merge Or Split Cell',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableCellMergeSplitAction })),
		weight: 100,
		meta: {
			label: '#tiptap_table_cellMergeSplit',
			menus: [UMB_MENU_TIPTAP_TABLE_CELL_ALIAS],
		},
	},
	{
		type: 'menuItem',
		kind: 'action',
		alias: 'Umb.MenuItem.Tiptap.TableCellToggleHeader',
		name: 'Tiptap Table Menu Item: Toggle Header Cell',
		api: () => import('../extension-apis.bundle.js').then((m) => ({ default: m.UmbTableCellToggleHeaderAction })),
		weight: 90,
		meta: {
			label: '#tiptap_table_cellToggleHeader',
			menus: [UMB_MENU_TIPTAP_TABLE_CELL_ALIAS],
		},
	},
];

const menus: Array<UmbExtensionManifest> = [...tableMenu, ...tableColumnMenu, ...tableRowMenu, ...tableCellMenu];

export const manifests = [...modals, ...coreExtensions, ...toolbarExtensions, ...menus];
