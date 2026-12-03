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
	actionDescriptions: {
		update: "Permettre d'enregistrer un noeud",
	},
	auditTrails: {
		save: 'Contenu enregistré',
		savevariant: 'Contenu enregistré pour les langues : %0%',
		smallSave: 'Enregistrer',
		smallSaveVariant: 'Enregistrer',
	},
	auditTrailsMedia: {
		save: 'Média enregistré',
	},
	buttons: {
		deleteTag: 'Supprimer une étiquette',
	},
	content: {
		readyToSave: 'Prêt.e à enregistrer?',
	},
	contentTypeEditor: {
		compositionRemoveWarning:
			"La suppression d'une composition supprimera les données de toutes les propriétés associées. Une fois que vous enregistrez le type de document, il n'y a plus moyen de faire marche arrière.",
	},
	dashboard: {
		nothinghappens:
			"Si Umbraco ne s'ouvre pas, peut-être devez-vous autoriser l'ouverture des fenêtres surgissantes pour ce site.",
	},
	errorHandling: {
		errorButDataWasSaved:
			"Vos données ont été enregistrées, mais avant de pouvoir publier votre page, il y a des erreurs que vous devez d'abord corriger :",
	},
	general: {
		email: 'Courriel',
		reciept: 'Courriel de réception des données de formulaire',
		saving: 'Enregistrement...',
		upload: 'Téléverser',
	},
	healthcheck: {
		notificationEmailsCheckErrorMessage:
			"L'adresse de courriel de notification est toujours à sa valeur par défaut : <strong>%0%</strong>.",
		notificationEmailsCheckSuccessMessage: 'Un courriel de notification a été envoyé à <strong>%0%</strong>.',
	},
	lockout: {
		renewSession: 'Renouvelez votre session maintenant pour enregistrer votre travail',
	},
	logViewer: {
		savedSearches: 'Recherches enregistrées',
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
	publish: {
		contentPublishedFailedReqCultureValidationError:
			"La validation a échoué pour la langue obligatoire '%0%'. Cette langue a été enregistrée mais pas publiée.",
	},
	rte: {
		config_allowedMediaTypes_description:
			"Limiter à des types de médias spécifiques pour le sélecteur de média de la barre d'outils et le téléversement par glisser-déposer.",
		config_mediaParentId: 'Dossier de téléversement des images',
		config_mediaParentId_description: "Choisissez l'emplacement de téléversement des images collées.",
	},
	speechBubbles: {
		contentTypeSavedHeader: 'Type de document enregistré',
		cssErrorHeader: 'Feuille de style non enregistrée',
		cssSavedHeader: 'Feuille de style enregistrée',
		cssSavedText: 'Feuille de style enregistrée sans erreurs',
		dataTypeSaved: 'Type de données enregistré',
		dictionaryItemSaved: 'Élément de dictionnaire enregistré',
		editContentSavedHeader: 'Contenu enregistré',
		editMediaSaved: 'Média enregistré',
		editMediaSavedText: 'Média enregistré sans erreurs',
		editMemberSaved: 'Membre enregistré',
		editStylesheetPropertySaved: 'Propriété de feuille de style enregistrée',
		editStylesheetSaved: 'Feuille de style enregistrée',
		editTemplateSaved: 'Modèle enregistré',
		editUserError: "Erreur lors de l'enregistrement de l'utilisateur (consultez les journaux)",
		editUserGroupSaved: "Groupe d'utilisateurs enregistré",
		editUserSaved: 'Utilisateur enregistré',
		editUserTypeSaved: "Type d'utilisateur enregistré",
		editVariantSavedText: '%0% enregistré',
		fileErrorHeader: 'Fichier non enregistré',
		fileErrorText: "Le fichier n'a pas pu être enregistré. Vérifiez les permissions de fichier.",
		fileSavedHeader: 'Fichier enregistré',
		fileSavedText: 'Fichier enregistré sans erreurs',
		folderUploadNotAllowed:
			"Ce fichier est téléversé dans le cadre d'un dossier, mais la création d'un nouveau dossier n'est pas autorisée ici",
		languageSaved: 'Langue enregistrée',
		mediaTypeSavedHeader: 'Type de média enregistré',
		memberGroupSavedHeader: 'Groupe de membres enregistré',
		memberTypeSavedHeader: 'Type de membre enregistré',
		operationSavedHeader: 'Enregistré',
		operationSavedHeaderReloadUser: 'Enregistré. Veuillez rafraîchir votre navigateur pour voir les changements',
		partialViewErrorHeader: 'Vue partielle non enregistrée',
		partialViewErrorText: "Une erreur est survenue lors de l'enregistrement du fichier.",
		partialViewSavedHeader: 'Vue partielle enregistrée',
		partialViewSavedText: 'Vue partielle enregistrée sans erreurs!',
		permissionsSavedFor: 'Permissions enregistrées pour',
		templateErrorHeader: 'Modèle non enregistré',
		templateSavedHeader: 'Modèle enregistré',
		templateSavedText: 'Modèle enregistré sans erreurs!',
		validationFailedMessage: "Les erreurs de validation doivent être corrigées avant de pouvoir enregistrer l'élément",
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
