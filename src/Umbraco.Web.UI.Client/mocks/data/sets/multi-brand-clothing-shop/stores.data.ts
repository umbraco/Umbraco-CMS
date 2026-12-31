import type { UmbMbcsText } from './localized-text.js';

// [name, address, phone]
export type UmbMbcsStoreRow = [name: UmbMbcsText, address: string, phone: string];

export const littleOnesStores: Array<UmbMbcsStoreRow> = [
	[{ en: 'Copenhagen', da: 'København' }, 'Østergade 24, 1100 København K', '+45 70 00 00 01'],
	[{ en: 'Hamburg', da: 'Hamborg' }, 'Spitalerstraße 10, 20095 Hamburg', '+49 40 0000 0002'],
	[{ en: 'Odense', da: 'Odense' }, 'Vestergade 45, 5000 Odense C', '+45 70 00 00 03'],
];

export const outdoorShopStores: Array<UmbMbcsStoreRow> = [
	[{ en: 'Copenhagen', da: 'København' }, 'Kronprinsensgade 8, 1114 København K', '+45 70 00 01 01'],
	[{ en: 'Hamburg', da: 'Hamborg' }, 'Neuer Wall 30, 20354 Hamburg', '+49 40 0000 0102'],
	[{ en: 'Aalborg', da: 'Aalborg' }, 'Bispensgade 15, 9000 Aalborg', '+45 70 00 01 03'],
];
