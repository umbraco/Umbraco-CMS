import type { UmbLocalizationDictionary } from '@umbraco-cms/backoffice/localization-api';

export default {
	auth: {
		email: 'Courriel',
		forgottenPasswordInstruction:
			"Un courriel contenant un lien pour réinitialiser votre mot de passe sera envoyé à l'adresse spécifiée",
		requestPasswordResetConfirmation:
			"Nous avons envoyé un courriel contenant les instructions de réinitialisation du mot de passe, si l'adresse correspond à un utilisateur enregistré.",
		requiredEmailValidationMessage: 'Veuillez saisir une adresse de courriel',
	},
} satisfies UmbLocalizationDictionary;
