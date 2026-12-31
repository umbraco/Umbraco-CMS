import { CULTURE_DA, CULTURE_EN } from './ids.js';

/** Text in every language of the set, for values and names that vary by culture. */
export interface UmbMbcsText {
	en: string;
	da: string;
}

export type UmbMbcsLanguage = keyof UmbMbcsText;

export const LANGUAGE_BY_CULTURE: Record<string, UmbMbcsLanguage> = {
	[CULTURE_EN]: 'en',
	[CULTURE_DA]: 'da',
};

export const textFor = (text: UmbMbcsText, culture: string): string => text[LANGUAGE_BY_CULTURE[culture]];

/** Builds the text once per language. */
export const localize = (build: (language: UmbMbcsLanguage) => string): UmbMbcsText => ({
	en: build('en'),
	da: build('da'),
});

/** For text that reads the same in every language, such as a brand or a person's name. */
export const sameInAllLanguages = (text: string): UmbMbcsText => ({ en: text, da: text });
