import type { UmbLocalizationDictionary } from '@umbraco-cms/backoffice/localization-api';

export default {
	auth: {
		continue: 'Continuer',
		validate: 'Valider',
		login: 'Connexion',
		email: 'Email',
		username: "Nom d'utilisateur",
		password: 'Mot de passe',
		submit: 'Envoyer',
		required: 'Requis',
		success: 'Succès',
		forgottenPassword: 'Mot de passe oublié?',
		forgottenPasswordInstruction:
			"Un email contenant un lien pour réinitialiser votre mot de passe sera envoyé à l'adresse spécifiée",
		requestPasswordResetConfirmation:
			"Nous avons envoyé un email contenant les instructions de réinitialisation du mot de passe, si l'adresse correspond à un utilisateur enregistré.",
		setPasswordConfirmation: 'Votre mot de passe a été mis à jour',
		rememberMe: 'Se souvenir de moi',
		error: 'Erreur',
		defaultError: "Une erreur s'est produite lors du traitement de votre demande.",
		errorInPasswordFormat:
			'Le mot de passe doit contenir au moins {0} caractères, dont au moins {1} caractères spéciaux.',
		passwordMismatch: 'Le mot de passe confirmé ne correspond pas au nouveau mot de passe saisi!',
		passwordMinLength: 'Le mot de passe doit contenir au moins {0} caractères.',
		passwordIsBlank: 'Le mot de passe ne peut pas être vide.',
		userFailedLogin: 'Oups! Impossible de vous connecter. Vérifiez vos identifiants et réessayez.',
		userLockedOut: 'Votre compte a été bloqué. Veuillez réessayer plus tard.',
		userInvitePending:
			"Votre compte n'a pas encore été activé. Veuillez demander à votre administrateur de vous envoyer une nouvelle invitation.",
		userDisabled: 'Votre compte a été désactivé. Veuillez contacter votre administrateur.',
		receivedErrorFromServer: 'Le serveur a retourné une erreur',
		passwordResetUnavailable:
			"Désolé, la réinitialisation du mot de passe n'est pas disponible pour le moment. Veuillez réessayer plus tard ou contacter votre administrateur.",
		resetCodeExpired: 'Le lien sur lequel vous avez cliqué est non valide ou a expiré',
		userInviteWelcomeMessage:
			"Bonjour et bienvenue dans Umbraco! Il ne vous faudra qu'une minute pour commencer, il vous suffit de définir un mot de passe.",
		userInviteExpiredMessage:
			'Bienvenue dans Umbraco! Malheureusement, votre invitation a expiré. Veuillez contacter votre administrateur et lui demander de vous la renvoyer.',
		newPassword: 'Nouveau mot de passe',
		confirmNewPassword: 'Confirmer le mot de passe',
		greeting0: 'Bienvenue',
		greeting1: 'Bienvenue',
		greeting2: 'Bienvenue',
		greeting3: 'Bienvenue',
		greeting4: 'Bienvenue',
		greeting5: 'Bienvenue',
		greeting6: 'Bienvenue',
		mfaTitle: 'Une dernière étape',
		mfaCodeInputHelp: "Entrez le code de votre application d'authentification",
		mfaText: "Vous avez activé l'authentification à deux facteurs et devez vérifier votre identité.",
		mfaMultipleText: "Veuillez choisir une méthode d'authentification à deux facteurs",
		mfaCodeInput: 'Code de vérification',
		mfaInvalidCode: 'Le code saisi est non valide',
		signInWith: 'Identifiez-vous avec {0}',
		returnToLogin: 'Revenir au formulaire de connexion',
		localLoginDisabled:
			"Malheureusement, la connexion directe n'est pas possible. Elle a été désactivée par un fournisseur.",
		friendlyGreeting: 'Bonjour',
		requiredEmailValidationMessage: 'Veuillez saisir une adresse email',
		requiredUsernameValidationMessage: "Veuillez saisir un nom d'utilisateur",
		requiredPasswordValidationMessage: 'Veuillez saisir un mot de passe',
		showPassword: 'Montrer le mot de passe',
		hidePassword: 'Cacher le mot de passe',
	},
} satisfies UmbLocalizationDictionary;
