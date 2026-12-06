export interface UmbMediaUrlModel {
	unique: string;
	/** The URL of the media file in the default language, or of the invariant file. */
	url?: string;
	extension?: string;
	/** The URLs of the media files; one per culture when the file varies by culture. */
	urls?: Array<UmbMediaUrlInfoModel>;
}

export interface UmbMediaUrlInfoModel {
	culture: string | null;
	url?: string;
}
