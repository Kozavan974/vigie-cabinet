# Extinction programmée et à la demande — méthode

Référence : cahier des charges, section 6, « Extinction programmée et à la demande ».
Ce fichier dit **comment** faire ; le cahier des charges dit **quoi**. En cas d'écart, il fait foi.

Action unique : `power.shutdown_clean` (pas une réparation : pas d'état d'avant ni
d'annulation ; historique obligatoire). Désactivée par défaut.

## Qui fait quoi

| Étape | Qui | Pourquoi |
| --- | --- | --- |
| Grille (réglée sur le serveur), décision, ordre au poste, arrêt de MySQL, arrêt de Windows | Service (compte système) | Seul à avoir le droit d'arrêter le poste et un service |
| Décompte, boutons, fermeture d'AlmaPro | Icône, dans **chaque** session ouverte (canal nommé) | Le service, en session 0, ne peut pas fermer une fenêtre d'une session |
| Ordre « Éteindre tout le cabinet » vers un client | Serveur, par la liaison TLS que le client a ouverte | Aucun nouveau port, aucune connexion du serveur vers un client |

Règle : si une session ouverte (`WTSEnumerateSessions`, état actif ou déconnecté) n'a pas
d'icône qui répond au canal nommé dans les 30 secondes, le poste **n'est pas éteint**
(raison : « une session ouverte n'a pas pu être fermée proprement »).

## Déroulé sur un poste

1. **T − 10 min** : l'icône de chaque session affiche le décompte (fenêtre au premier plan,
   sans voler le clavier). Boutons : « Éteindre maintenant », « Reporter d'une heure »,
   « Pas ce soir ». Aucun droit d'administrateur pour reporter ou annuler. Un report est
   noté dans l'historique (compte Windows, heure).
   À T, si le clavier ou la souris ont servi dans les 5 dernières minutes, attendre 10 minutes
   sans activité (`GetLastInputInfo`, lu par l'icône dans sa session) avant l'étape 2, et
   afficher `extinction.decompte.attente`. Jamais d'extinction sous les yeux de quelqu'un.
2. **T** : chaque icône ferme AlmaPro (`AlmaProV4.exe`, sessions de l'utilisateur seulement) :
   - `WM_CLOSE` à la fenêtre principale de premier niveau du processus, **une seule fois** ;
   - attendre la fin du processus 2 minutes au plus ;
   - pendant l'attente, si une autre fenêtre de premier niveau d'AlmaPro apparaît (question,
     enregistrement), ne rien cliquer : abandon immédiat, raison « AlmaPro attend une réponse » ;
   - au bout de 2 minutes : abandon, raison « AlmaPro ne s'est pas fermé » ;
   - **jamais** `TerminateProcess`, `taskkill /F`, `Process.Kill` sur AlmaPro, BCBUpdate,
     le module de sauvegarde autonome ou MySQL.
   Comportement exact d'AlmaPro : à confirmer (point 46 du cahier des charges).
   Puis, de la même façon, chaque autre programme qui a une fenêtre visible de premier niveau
   dans la session (sauf l'Explorateur, qui reste ouvert) : un seul `WM_CLOSE` par fenêtre
   principale, 2 minutes au plus par programme, abandon au premier dialogue apparu
   (raison `extinction.raison.programme`, avec le nom du programme, jamais celui d'un document).
   Raison : un arrêt non forcé bloqué par un travail non enregistré reste en suspens jusqu'à ce
   que la personne devant le poste réponde, et ne peut pas être annulé par Vigie (documentation
   de `ExitWindowsEx`, vérifiée le 13 décembre 2026). Il ne faut donc jamais demander l'arrêt
   tant qu'une fenêtre de programme reste ouverte.
3. Toutes les icônes ont répondu « tout est fermé » : le service
   appelle `InitiateShutdownW` avec `SHUTDOWN_POWEROFF`, **sans** `SHUTDOWN_FORCE_OTHERS` ni
   `SHUTDOWN_FORCE_SELF`, sans `SHUTDOWN_HYBRID` (arrêt complet, pour le réveil réseau), avec
   `SHUTDOWN_INSTALL_UPDATES` sur un client si des mises à jour attendent ; motif
   `SHTDN_REASON_MAJOR_OTHER | SHTDN_REASON_FLAG_PLANNED`. Serveur : sans
   `SHUTDOWN_INSTALL_UPDATES`.
4. Cas restant (point 47) : un programme sans fenêtre qui bloquerait quand même l'arrêt.
   `AbortSystemShutdown` ne s'applique pas à `InitiateShutdownW` sans délai : le service note
   l'heure de la demande ; s'il tourne encore 10 minutes après, il écrit « l'arrêt a été bloqué
   par un programme » dans l'historique (Information du matin). À tester au laboratoire.
5. Avant l'arrêt, le service écrit dans l'historique « extinction demandée » ; au démarrage
   suivant, il complète l'entrée (« faite » si le journal système montre un arrêt propre
   demandé par Vigie). Une entrée « non faite » produit l'Information du matin.

Pas de rattrapage : un poste en veille ou éteint à l'heure prévue n'est pas éteint plus tard.
Un portable sur batterie suit la même règle.

## Poste unique et poste en accès distant

Poste unique : sa propre grille (réglée sur lui-même, désactivée par défaut), puis les
conditions 2 à 4 de la section suivante (il porte la base et la sauvegarde). Poste en accès
distant : pas de grille ; seulement « Éteindre ce poste proprement » dans le menu de l'icône.

## Serveur (option « Éteindre aussi le serveur »)

Refuser d'activer l'option si le module de sauvegarde autonome est réglé pour arrêter
l'ordinateur après la sauvegarde (le dire).

Si l'accès distant d'AlmaPro est en place (SEC-06), l'option reste possible mais affiche
`extinction.serveur.acces_distant` au moment de l'activer. Les liaisons venues d'Internet
vers MySQL comptent au point 2 comme les autres : un médecin connecté de chez lui empêche
l'arrêt. Jamais de fermeture d'AlmaPro sur le serveur en dehors de l'extinction du serveur.

Après l'heure prévue, toutes les minutes pendant 60 minutes au plus, le serveur vérifie :

1. Tous les postes appairés sont « Éteint », « En veille » ou « Injoignable » (section 6).
2. Aucune liaison TCP établie vers le port de MySQL (lu dans my.ini) depuis une autre adresse
   que le serveur lui-même : `GetExtendedTcpTable` (`TCP_TABLE_OWNER_PID_CONNECTIONS`). Ne
   jamais se connecter à MySQL.
3. Aucune sauvegarde en cours (programme du module de sauvegarde actif sur une sauvegarde,
   fichiers du dossier de sauvegarde modifiés dans les 5 dernières minutes, service
   `wbengine` en cours) et aucune sauvegarde attendue avant le prochain allumage prévu
   (heure habituelle = médiane des heures des 14 dernières sauvegardes réussies).
4. Puis le décompte de 10 minutes dans les sessions du serveur, la fermeture d'AlmaPro comme
   sur un poste, l'arrêt du service MySQL (`ServiceController.Stop`, attente jusqu'à
   10 minutes de l'état « arrêté » ; s'il ne s'arrête pas : abandon, on le laisse tourner,
   jamais de fin forcée), et l'arrêt de Windows.

Au bout de 60 minutes sans que tout soit réuni : le serveur reste allumé, raison notée.

Au réglage, refuser une heure d'extinction du serveur antérieure à l'heure habituelle de la
sauvegarde du même soir (texte `extinction.serveur.sauvegarde`).

## Tests

- Faits simulés : grille, sessions, réponses des icônes, état des postes, liaisons MySQL,
  sauvegarde en cours ou attendue. Chaque raison d'abandon a son test.
- Test d'architecture : aucune référence à `Process.Kill`, `TerminateProcess` ou
  `SHUTDOWN_FORCE_*` dans `Vigie.Actions` et `Vigie.App`.
