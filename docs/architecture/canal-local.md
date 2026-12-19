# Canal local (icône, fenêtre et service sur un même poste)

## Décidé

- **Un canal nommé** : `\\.\pipe\Vigie`. Mode message, 64 Ko au plus par message, même
  enveloppe JSON que le protocole entre postes (`protocole.md`).
- **Droits du canal** (ACL posée à la création par le service, jamais héritée) :
  - Système : contrôle total ;
  - Utilisateurs interactifs (`S-1-5-4`) : lecture et écriture ;
  - Réseau (`S-1-5-2`) : refusé ; option `PIPE_REJECT_REMOTE_CLIENTS` activée.
- **Identité de l'appelant** : le service lit l'identifiant du processus et de la session
  de l'appelant (`GetNamedPipeClientProcessId`, `ProcessIdToSessionId`) et vérifie que le
  programme est bien `Vigie.Tray.exe` ou `Vigie.App.exe` du dossier d'installation de Vigie
  (chemin exact, signature attendue sur les versions signées).
- **Trois niveaux de demande, liste fermée** :
  1. Lecture (états, résultats, historique) : tout appelant reconnu.
  2. Actions libres (vérifier, créer un rapport, réveiller, éteindre son poste, « Ne pas
     déranger ») : tout appelant reconnu.
  3. Actions d'administrateur (réparations de la section 9, réglages du cabinet, éditeur
     de fichiers…) : seulement depuis `Vigie.App.exe --admin <action>`, relancé par la
     demande d'autorisation de Windows.
- **Vérification d'une action d'administrateur, sans faille de délai** : sur la même
  connexion et dans le même échange, le service emprunte l'identité de l'appelant
  (`ImpersonateNamedPipeClient`), vérifie que son jeton est **élevé** (l'appartenance au
  groupe Administrateurs ne suffit pas), vérifie le code de protection s'il est activé,
  revérifie les paramètres de l'action, puis exécute. Aucune autorisation n'est gardée en
  mémoire pour une demande suivante.
- L'icône d'une session ne peut agir que pour sa propre session (fermer les programmes
  avant l'extinction, notifications).
- Un message mal formé ou d'un type inconnu est rejeté ; après 10 rejets en 1 minute, la
  connexion est fermée et l'événement noté.

## À compléter

- Liste exacte des demandes et réponses (types, schémas), par niveau.
- Tests : appelant non élevé qui demande une action d'administrateur, programme imité
  (autre chemin), message trop long, connexion depuis une autre session.
