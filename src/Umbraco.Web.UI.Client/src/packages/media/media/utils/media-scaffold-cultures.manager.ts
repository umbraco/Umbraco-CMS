import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UMB_APP_LANGUAGE_CONTEXT } from '@umbraco-cms/backoffice/language';
import { UmbMediaTypeDetailRepository, type UmbMediaTypeDetailModel } from '@umbraco-cms/backoffice/media-type';
import { UMB_VARIANT_CONTEXT } from '@umbraco-cms/backoffice/variant';

export interface UmbMediaScaffoldCultures {
	/** The cultures to create variants for; `[null]` for an invariant media type. */
	variantCultures: Array<string | null>;
	/** The cultures to store an uploaded file for; `[null]` when the media file does not vary by culture. */
	fileCultures: Array<string | null>;
}

const UMB_MEDIA_FILE_PROPERTY_ALIAS = 'umbracoFile';

/**
 * Works out which cultures to create new media in, for media created outside the media workspace (uploads and new
 * folders). Culture variant media is created in the culture the user is working in and in every mandatory language,
 * so it can be saved.
 */
export class UmbMediaScaffoldCulturesManager extends UmbControllerBase {
	readonly #mediaTypeDetailRepository = new UmbMediaTypeDetailRepository(this);
	readonly #mediaTypes = new Map<string, Promise<UmbMediaTypeDetailModel | undefined>>();
	#activeCulture?: string | null;

	constructor(host: UmbControllerHost) {
		super(host);

		this.consumeContext(UMB_VARIANT_CONTEXT, (context) => {
			this.observe(context?.culture, (culture) => (this.#activeCulture = culture), '_observeActiveCulture');
		});
	}

	/**
	 * Gets the cultures to create new media of a media type in.
	 * @param {string} mediaTypeUnique - The unique of the media type
	 * @returns {Promise<UmbMediaScaffoldCultures>} The cultures for the variants and for an uploaded file
	 */
	async getCultures(mediaTypeUnique: string): Promise<UmbMediaScaffoldCultures> {
		const mediaType = await this.#getMediaType(mediaTypeUnique);
		if (!mediaType?.variesByCulture) {
			return { variantCultures: [null], fileCultures: [null] };
		}

		const appLanguageContext = await this.getContext(UMB_APP_LANGUAGE_CONTEXT);
		const activeCulture = this.#activeCulture ?? appLanguageContext?.getAppCulture();
		const mandatoryCultures = ((await appLanguageContext?.getMandatoryLanguages()) ?? []).map((x) => x.unique);
		const cultures = [...new Set([activeCulture, ...mandatoryCultures].filter((x): x is string => !!x))];

		const fileVariesByCulture =
			mediaType.properties?.find((property) => property.alias === UMB_MEDIA_FILE_PROPERTY_ALIAS)?.variesByCulture ??
			false;

		return { variantCultures: cultures, fileCultures: fileVariesByCulture ? cultures : [null] };
	}

	#getMediaType(mediaTypeUnique: string): Promise<UmbMediaTypeDetailModel | undefined> {
		let mediaType = this.#mediaTypes.get(mediaTypeUnique);
		if (!mediaType) {
			mediaType = this.#mediaTypeDetailRepository.requestByUniques([mediaTypeUnique]).then(({ data }) => {
				const result = data?.[0] as UmbMediaTypeDetailModel | undefined;
				// a failed lookup isn't cached, so the next upload tries again
				if (!result) this.#mediaTypes.delete(mediaTypeUnique);
				return result;
			});
			this.#mediaTypes.set(mediaTypeUnique, mediaType);
		}

		return mediaType;
	}
}
