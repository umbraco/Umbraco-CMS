/**
 * Creator Name: The Umbraco community
 * Creator Link: https://docs.umbraco.com/umbraco-cms/extending/language-files
 *
 * Language Alias: fr
 * Language Int Name: French (CA)
 * Language Local Name: français (CA)
 * Language LCID:
 * Language Culture: fr-CA
 */
import type { UmbLocalizationDictionary } from '@umbraco-cms/backoffice/localization-api';

export default {
	buttons: {
		deleteTag: 'Supprimer une étiquette',
	},
	dashboard: {
		nothinghappens:
			"Si Umbraco ne s'ouvre pas, peut-être devez-vous autoriser l'ouverture des fenêtres surgissantes pour ce site.",
	},
	general: {
		email: 'Courriel',
		reciept: 'Courriel de réception des données de formulaire',
		upload: 'Téléverser',
	},
	healthcheck: {
		notificationEmailsCheckErrorMessage:
			"L'adresse de courriel de notification est toujours à sa valeur par défaut : <strong>%0%</strong>.",
		notificationEmailsCheckSuccessMessage: 'Un courriel de notification a été envoyé à <strong>%0%</strong>.',
	},
	login: {
		email: 'Courriel',
		forgottenPasswordInstruction:
			"Un courriel contenant un lien pour réinitialiser votre mot de passe sera envoyé à l'adresse spécifiée",
		requestPasswordResetConfirmation:
			"Nous avons envoyé un courriel contenant les instructions de réinitialisation du mot de passe, si l'adresse correspond à un utilisateur enregistré.",
		requiredEmailValidationMessage: 'Veuillez saisir une adresse de courriel',
	},
	media: {
		clickToUpload: 'Cliquez pour téléverser',
		disallowedFileExtension: (extension: string) =>
			`Impossible de téléverser les fichiers .${extension}, car aucun type de média ne prend en charge ce type de fichier`,
		disallowedMediaType:
			"Impossible de téléverser ce fichier, le type de média avec l'alias '%0%' n'est pas autorisé ici",
		disallowedMediaTypeNotAllowedHere: (extension: string, mediaTypeName: string) =>
			`Impossible de téléverser les fichiers .${extension} ici, car le type de média associé ${mediaTypeName} n'est pas autorisé à cet emplacement`,
		disallowedMediaTypesNotAllowedHere: (extension: string, mediaTypeNames: string) =>
			`Impossible de téléverser les fichiers .${extension} ici, car les types de médias associés (${mediaTypeNames}) ne sont pas autorisés à cet emplacement`,
		invalidFileSize: 'Impossible de téléverser ce fichier, il est trop volumineux',
		uploadNotAllowed: "Le téléversement n'est pas autorisé à cet emplacement.",
		uploadValidationFailed: (mediaTypeName: string) =>
			`Le type de média ${mediaTypeName} a une ou plusieurs propriétés obligatoires. Il doit être téléversé individuellement via le menu 'Créer'`,
	},
	member: {
		externalMemberDescription:
			"Ce membre est géré par un fournisseur d'authentification externe. Les données d'identité comme le courriel et le nom d'utilisateur sont gérées par le fournisseur, pas par Umbraco.",
	},
	placeholders: {
		email: 'Entrez votre courriel',
		enteremail: 'Entrez un courriel...',
		enterTags: 'Ajouter des étiquettes (appuyer sur Entrée entre chaque étiquette)...',
		usernameHint: "Votre nom d'utilisateur est généralement votre adresse de courriel",
	},
	rte: {
		config_allowedMediaTypes_description:
			"Limiter à des types de médias spécifiques pour le sélecteur de média de la barre d'outils et le téléversement par glisser-déposer.",
		config_mediaParentId: 'Dossier de téléversement des images',
		config_mediaParentId_description: "Choisissez l'emplacement de téléversement des images collées.",
	},
	speechBubbles: {
		dictionaryItemSaved: 'Élément de dictionnaire enregistré',
		folderUploadNotAllowed:
			"Ce fichier est téléversé dans le cadre d'un dossier, mais la création d'un nouveau dossier n'est pas autorisée ici",
		partialViewSavedText: 'Vue partielle enregistrée sans erreurs!',
		templateSavedText: 'Modèle enregistré sans erreurs!',
	},
	translation: {
		uploadTranslationXml: 'Téléverser le fichier de traduction XML',
	},
	user: {
		avatarUploadSuccess: 'Avatar téléversé',
		emailDescription: (usernameIsEmail: boolean) => {
			return usernameIsEmail
				? "L'adresse de courriel sert aux notifications, à la récupération du mot de passe et comme nom d'utilisateur pour se connecter"
				: "L'adresse de courriel sert aux notifications et à la récupération du mot de passe";
		},
		emailRequired: 'Requis - saisissez une adresse de courriel pour cet utilisateur',
		inviteUserHelp:
			"Inviter de nouveaux utilisateurs pour leur donner accès à Umbraco. Un courriel d'invitation sera envoyé à chaque utilisateur avec des informations concernant la connexion à Umbraco. Les invitations sont valables pendant 72 heures.",
		userinviteAvatarMessage:
			'Ajouter une photo de vous permettra aux autres utilisateurs de vous reconnaître facilement. Cliquez sur le cercle ci-dessus pour téléverser votre photo.',
	},
	validation: {
		duplicateEmail: "Le courriel '%0%' est déjà utilisé",
		invalidEmail: 'Courriel non valide',
		validateAsEmail: 'Valider comme courriel',
	},
} as UmbLocalizationDictionary;
