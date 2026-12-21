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

Référence : cahier des charges, sections 3, 5, 6, 7, 9, 10, 13, 15 et 16 ;
`docs/architecture/protocole.md` ; `knowledge/extinction.md` ;
`docs/architecture/arbitrages-etape-0.md`. Les parties « Décidé » ci-dessus l’emportent.
Les décisions du 21 décembre 2026 sont reportées ci-dessous.

### Règles communes

Même enveloppe JSON que le protocole entre postes :

```json
{ "v": 1, "type": "etat.lire", "id": "3f2a…", "reponseA": null, "donnees": { } }
```

- `v`, `id`, `reponseA`, `donnees` : mêmes règles que `protocole.md`. `id` : UUID
  version 4, format `D` en minuscules. `reponseA` : obligatoire, `null` hors réponse.
- Tailles en octets binaires. **64 Ko** = 65 536 octets de JSON en UTF-8 (le canal est
  en mode message, sans en-tête de longueur).
- Contenus de plus de 64 Ko : en morceaux sur le canal, type `morceau`, avec `reponseA`
  = `id` de la demande, `index` à partir de 0, 32 768 octets de données au plus par
  morceau (64 Ko une fois en Base64 et dans l’enveloppe), SHA-256 du tout dans le
  premier message, 16 Mo au plus par transfert. Exception : le zip des journaux. Le
  service lit les journaux en tant que Système, puis écrit le zip **sous l’identité de
  l’appelant** (`ImpersonateNamedPipeClient`) dans `Documents\Vigie\Journaux\` ; il ne
  renvoie que le chemin.
- Horodatage : ISO 8601 avec décalage, à la seconde. SHA-256 : 64 caractères
  hexadécimaux en minuscules. Octets : Base64 standard avec remplissage (RFC 4648, §4).
- Champ inconnu : ignoré. Champ obligatoire manquant, type JSON incorrect, ou valeur hors
  liste fermée : rejet, sans réponse détaillée. Après 10 rejets en 1 minute, la connexion
  est fermée, l’événement noté, et les nouvelles connexions du même processus refusées
  pendant 1 minute. Rien de plus.
- Appelant reconnu : `Vigie.Tray.exe` ou `Vigie.App.exe` du dossier d’installation, chemin
  exact, signature attendue sur les versions signées (Décidé). Sur une version de test
  non signée, le canal accepte un appelant non signé **seulement si le service lui-même
  n’est pas signé**. Un service signé exige que l’appelant porte la même signature que lui.
- Noms des rôles : `serveur`, `posteCabinet`, `posteADistance`, `posteAccesDistant`,
  `posteUnique`.
- Noms des tâches de fond : `controlesLegers`, `controlesLourds`, `pannesConnues`,
  `mesureTailles`, `miseAJour`, `copiesConfiguration`, `reveilProgramme`,
  `extinctionProgrammee`.
- Moment calme : 15 minutes sans clavier ni souris.
- Les textes montrés à l’utilisateur ne voyagent pas : l’interface les reconstruit depuis
  `Vigie.Texts`.
- Aucune donnée patient. Aucun secret en clair dans une réponse, un journal ou
  l’historique. Le code de protection n’est envoyé que dans `protection.deverrouiller`,
  `protection.activer`, `protection.modifier` et `desinstallation.autoriser`, puis
  oublié ; il n’est jamais renvoyé. Le code cabinet ne passe que dans
  `appairage.rejoindre`, puis est oublié aussitôt l’échange fini.
- La phrase de « Décrivez ce qui ne va pas » ne passe pas par le canal : elle reste dans
  la fenêtre, le temps de la recherche.

Sens :

| Sens | Qui parle |
| --- | --- |
| I→S | Icône ou fenêtre vers le service |
| S→I | Service vers l’icône d’une session, sur la connexion que l’icône a ouverte |

Une seule connexion duplex par icône, ouverte à l’ouverture de session, gardée tant que
la session dure ; demandes et réponses des deux sens reliées par `id` et `reponseA`,
comme entre postes. La fenêtre ouvre sa propre connexion tant qu’elle est ouverte. Une
instance `--admin` ouvre une connexion pour un seul échange, puis la ferme.

Niveaux (Décidé) :

1. Lecture : tout appelant reconnu.
2. Actions libres : tout appelant reconnu.
3. Actions d’administrateur : seulement `Vigie.App.exe --admin <type> [<action>]`,
   jeton élevé, même connexion et même échange (Décidé). La ligne de commande sert
   seulement à l’affichage (quel écran de confirmation montrer). **Le service ne lit
   pas la ligne de commande** de l’appelant : la sécurité repose sur le programme
   reconnu, le jeton élevé, le code de protection et la revérification des paramètres,
   dans le même échange.

L’icône n’émet que le niveau 1, le niveau 2, et les réponses S→I de sa propre session.
Elle n’émet jamais une demande de niveau 3.

Si le code de protection est activé, une demande protégée sans autorisation de 10 minutes
pour **cette** session Windows est refusée, même au niveau 3. L’autorisation de 10 minutes
ne remplace pas le jeton élevé.

Chaque demande I→S a une réponse `….reponse` avec `reponseA` égal à l’`id` de la demande.
Une réponse d’échec porte `ok` = faux et `motif` parmi : `refuse`, `nonEleve`,
`codeRequis`, `horsSession`, `schema`, `tropLong`. Pas d’autre détail.

### Niveau 1 — Lecture

Tout appelant reconnu. Aucune modification.

| `type` | Sens | Rôle |
| --- | --- | --- |
| `etat.lire` | I→S | État de ce poste, badge, rôle, version |
| `etat.lire.reponse` | S→I | Réponse |
| `postes.lire` | I→S | Liste des postes du cabinet |
| `postes.lire.reponse` | S→I | Réponse |
| `resultats.lire` | I→S | Résultats des contrôles |
| `resultats.lire.reponse` | S→I | Réponse |
| `historique.lire` | I→S | Historique |
| `historique.lire.reponse` | S→I | Réponse |
| `fichier.lire` | I→S | Consultation d’un fichier de configuration, secrets masqués |
| `fichier.lire.reponse` | S→I | Réponse |
| `fichier.changements.lire` | I→S | Copies masquées pour « Voir les changements » |
| `fichier.changements.lire.reponse` | S→I | Réponse |
| `taches.lire` | I→S | Tâches de fond : dernière réussite, prochaine prévue |
| `taches.lire.reponse` | S→I | Réponse |
| `consommation.lire` | I→S | Mémoire, processeur sur 24 heures, espace disque |
| `consommation.lire.reponse` | S→I | Réponse |
| `reglages.lire` | I→S | Réglages du cabinet et de ce poste, sans secret |
| `reglages.lire.reponse` | S→I | Réponse |
| `rapport.verifier` | I→S | Vérifier un rapport déjà créé |
| `rapport.verifier.reponse` | S→I | Réponse |

#### `etat.lire` / `etat.lire.reponse`

Demande : `donnees` = `{}`.

```json
{
  "ok": true,
  "nomPoste": "Accueil",
  "nomCabinet": "Cabinet des Lilas",
  "role": "posteCabinet",
  "versionVigie": "0.1.0",
  "badge": "aucun",
  "phraseBadge": "accueil.tout_va_bien",
  "serviceJoignable": true,
  "serveurJoignable": true,
  "verificationInstallation": {
    "ok": true,
    "horodatage": "2026-12-04T16:42:07+04:00",
    "points": [
      { "cle": "verif.veille", "niveau": "enOrdre" }
    ]
  },
  "budget": {
    "disponible": true,
    "methodeMemoire": "privateWorkingSet",
    "memoireServiceMo": 28,
    "memoireIconeMo": 12,
    "processeurPourcent": 0.05,
    "disqueDonneesMo": 12,
    "etatMemoireService": "ok",
    "etatMemoireIcone": "ok",
    "etatDisque": "ok",
    "etatProcesseur": "inconnu"
  }
}
```

`nomCabinet` : nom affiché du cabinet (jamais le code cabinet). Chaîne vide si le
cabinet n’est pas encore nommé. `badge` : `aucun`, `surveiller`, `alerte`.
`phraseBadge` : clé de `Vigie.Texts`, pas le texte lui-même. `role` : `serveur`,
`posteCabinet`, `posteADistance`, `posteUnique`, `posteAccesDistant`.
`serveurJoignable` : faux sur un client quand le serveur ne répond plus depuis 90 s ;
toujours vrai sur le serveur et les postes seuls.
`verificationInstallation` : dernier résultat de la vérification d’installation
(`ok`, `horodatage`, `points` avec `cle` de `Vigie.Texts` et `niveau` du schéma).
`null` tant qu’aucune vérification n’a été faite. Lecture de niveau 1.
`budget` : dernier relevé de ressources, en mémoire seulement. `disponible` faux
tant qu’aucun relevé n’a été fait (délai de 2 minutes au démarrage).
`methodeMemoire` : `privateWorkingSet` ou `repliPrivateBytes`. Mémoire en Mo
binaires. `memoireIconeMo` : `null` si l’icône n’est pas en cours. Les nombres
de l’exemple sont une illustration.

#### `postes.lire.reponse`

```json
{
  "ok": true,
  "postes": [
    {
      "nomPoste": "Accueil",
      "role": "posteCabinet",
      "etat": "allume",
      "sessionOuverte": true,
      "nomSession": null,
      "dernierContact": "2026-12-04T16:42:07+04:00"
    }
  ]
}
```

`etat` : `allume`, `veille`, `eteint`, `injoignable`. `role` : mêmes valeurs que
`etat.lire` (`serveur`, `posteCabinet`, `posteADistance`, …). `nomSession` : présent dès
qu’une session est ouverte. Le masquage des noms ne concerne que le rapport.

#### `resultats.lire`

```json
{ "portee": "cePoste", "nomPoste": null, "groupe": null }
```

`portee` : `cePoste`, `poste`, `cabinet`. `groupe` : un des huit groupes du diagnostic,
ou `null`.

Réponse : même forme que `resultats` de `protocole.md` (`code`, `niveau`,
`aVerifierSurLePoste`, `details`), plus `mesureLe`.

#### `historique.lire`

```json
{
  "depuis": "2026-11-04T00:00:00+04:00",
  "jusqua": "2026-12-04T23:59:59+04:00"
}
```

Fenêtre maximale : 12 mois. Réponse : lignes d’historique sans donnée patient, sans code,
sans phrase de recherche.

#### `fichier.lire`

```json
{ "nom": "MedicalProject.ini", "nomPoste": null }
```

`nom` : un fichier de la liste de la section 13, jamais `uninstall.ini`. `nomPoste` :
`null` pour ce poste ; un autre poste seulement depuis le serveur, en lecture seule.
Le service masque les valeurs sensibles avant de répondre. Contenu de plus de 64 Ko :
morceaux `morceau`, comme ci-dessus.

```json
{
  "ok": true,
  "nom": "MedicalProject.ini",
  "taille": 1200,
  "modifieLe": "2026-12-04T16:42:07+04:00",
  "contenuMasque": "…"
}
```

#### `fichier.changements.lire`

```json
{ "nom": "MedicalProject.ini" }
```

Réponse : au plus 20 versions, secrets remplacés par « •••• » et une empreinte HMAC,
jamais la valeur.

#### `taches.lire.reponse`

```json
{
  "ok": true,
  "taches": [
    {
      "id": "controlesLegers",
      "derniereReussite": "2026-12-04T16:42:07+04:00",
      "prochaine": "2026-12-04T16:57:07+04:00"
    }
  ]
}
```

`id` : `controlesLegers`, `controlesLourds`, `pannesConnues`, `mesureTailles`,
`miseAJour`, `copiesConfiguration`, `reveilProgramme`, `extinctionProgrammee`.

#### `consommation.lire.reponse`

```json
{
  "ok": true,
  "memoireServiceMo": 28,
  "processeurPourcent": 0.05,
  "disqueDonneesMo": 12
}
```

Les nombres de l’exemple sont une illustration, pas une mesure.

#### `reglages.lire.reponse`

Réglages de la section 13. Le code cabinet n’y figure pas : sa consultation passe par
`code.cabinet.lire` (niveau 3, serveur seulement). Le mot de passe de messagerie n’y
figure jamais. L’empreinte du code de protection n’y figure pas.

#### `rapport.verifier`

```json
{ "chemin": "Documents\\\\Vigie\\\\Rapports\\\\…" }
```

Le chemin reste dans le processus de l’utilisateur ; le service vérifie identifiant,
empreinte et signature. Réponse : `authentique` vrai ou faux. Pas de texte inventé :
l’interface utilise les phrases déjà prévues pour « Vérifier un rapport ».

### Niveau 2 — Actions libres

Tout appelant reconnu. Confirmation à l’écran avant l’envoi, quand le cahier des charges
l’exige.

| `type` | Sens | Rôle |
| --- | --- | --- |
| `verification.lancer` | I→S | Vérifier ce poste, un groupe, un autre poste, ou tout le cabinet |
| `verification.lancer.reponse` | S→I | Acceptation |
| `verification.progression` | S→I | Avancement |
| `rapport.creer` | I→S | Créer un rapport |
| `rapport.creer.reponse` | S→I | Identifiant, fichiers, signature ou « non signé » |
| `journaux.preparer` | I→S | Préparer les journaux |
| `journaux.preparer.reponse` | S→I | Chemin du zip |
| `reveil.demander` | I→S | Réveiller un poste, ou les postes endormis |
| `reveil.demander.reponse` | S→I | Réponse |
| `extinction.poste` | I→S | Éteindre ce poste proprement |
| `extinction.poste.reponse` | S→I | Réponse |
| `extinction.decision` | I→S | Éteindre maintenant, reporter d’une heure, pas ce soir |
| `extinction.decision.reponse` | S→I | Réponse |
| `nePasDeranger.regler` | I→S | Ne pas déranger, sur ce poste, jusqu’à la fin de la journée |
| `nePasDeranger.regler.reponse` | S→I | Réponse |
| `reparation.simple` | I→S | Une des neuf réparations simples |
| `reparation.simple.reponse` | S→I | Réponse, puis contrôle relancé |
| `reparation.simple.annuler` | I→S | Annuler une réparation simple réversible |
| `reparation.simple.annuler.reponse` | S→I | Réponse |
| `protection.deverrouiller` | I→S | Saisie du code de protection |
| `protection.deverrouiller.reponse` | S→I | Accord ou refus, sans renvoyer le code |
| `protection.verrouiller` | I→S | Verrouiller maintenant |
| `protection.verrouiller.reponse` | S→I | Réponse |
| `carte.tester` | I→S | CAR-10, à la demande, dans cette session |
| `carte.tester.reponse` | S→I | Présence et type technique seulement |
| `bcbupdate.ouvrir` | I→S | Ouvrir BCBUpdate dans cette session |
| `bcbupdate.ouvrir.reponse` | S→I | Réponse |
| `tache.lancer` | I→S | Lancer maintenant une tâche de fond |
| `tache.lancer.reponse` | S→I | Réponse |
| `modeAffichage.regler` | I→S | Mode Simple ou Expert |
| `modeAffichage.regler.reponse` | S→I | Réponse |
| `rapport.pdf.enregistrer` | I→S | Empreinte du PDF créé par la fenêtre |
| `rapport.pdf.enregistrer.reponse` | S→I | Réponse |

`tache.lancer`, `carte.tester` et `bcbupdate.ouvrir` : niveau 2, confirmé.

#### `verification.lancer`

```json
{
  "portee": "cePoste",
  "nomPoste": null,
  "groupe": null,
  "reveillerAbsents": false
}
```

`portee` : `cePoste`, `groupe`, `poste`, `cabinet`. Lecture seule. NET-08 et CAR-10
lancés pour un autre poste restent `aVerifierSurLePoste`.

#### `rapport.creer`

```json
{
  "portee": "cabinet",
  "nomPoste": null,
  "format": "pdfEtHtml",
  "masquerNoms": true,
  "inclureHistorique": true,
  "versionReduite": false
}
```

`format` : `pdf`, `html`, `pdfEtHtml`. Le PDF est produit par la fenêtre (seul programme
qui accueille WebView2). Le service fournit le HTML et demande la signature au serveur.
HTML de plus de 64 Ko : morceaux `morceau`. Après avoir créé le PDF, la fenêtre envoie
`rapport.pdf.enregistrer`.

#### `journaux.preparer`

```json
{ "avertissementAccepte": true }
```

Sans `avertissementAccepte` = vrai : refus. Le zip ne contient jamais TraceDMP,
TransactionJS, `uninstall.ini` ni les documents externes.

#### `reveil.demander`

```json
{ "nomPoste": "Accueil", "tous": false }
```

Un poste à distance : refus, motif `refuse`. Le réveil lui-même est un paquet UDP, pas
ce canal.

#### `extinction.poste`

```json
{ "action": "power.shutdown_clean" }
```

Même méthode que `knowledge/extinction.md`. Pas de droits d’administrateur.

#### `extinction.decision`

```json
{ "choix": "reporter" }
```

`choix` : `maintenant`, `reporter`, `pasCeSoir`. Le service note le compte Windows de
l’appelant et l’heure. L’icône n’envoie cette décision que pour sa propre session.

#### `nePasDeranger.regler`

```json
{ "actif": true }
```

Portée : ce poste, jusqu’à la fin de la journée.

#### `reparation.simple`

```json
{
  "action": "alm.start_mysql",
  "confirmation": true
}
```

`action`, liste fermée : `alm.start_mysql`, `card.start_scard`, `card.restart_detection`,
`card.disable_usb_power_saving`, `time.sync`, `time.start_service_and_sync`,
`print.restart_spooler`, `dmp.set_time_server`, `net.wifi_autoconnect`.

`confirmation` doit être vrai. Si l’option « Demander aussi le code pour les réparations
simples » est active, le service exige l’autorisation de 10 minutes de cette session.

`dmp.set_time_server` : le service n’écrit que `ntp/server` et `ntp/port`. AlmaPro fermé.

`net.wifi_autoconnect` : seulement `connectionMode` auto du profil Wi-Fi qui apporte
Internet. La clé n’est jamais lue.

#### `reparation.simple.annuler`

```json
{ "action": "card.disable_usb_power_saving", "confirmation": true }
```

Seulement si l’historique porte un état d’avant. Les actions sans annulation de la
section 9 n’en ont pas.

#### `protection.deverrouiller`

```json
{ "code": "<saisi>" }
```

Le service compare à l’empreinte, en temps constant. Réponse : `ok`, `detenteur` (pour
l’affichage déjà prévu), jamais le code. 5 échecs : attente ; 10 échecs : alerte.
L’autorisation vaut 10 minutes pour cette session Windows seulement.

#### `carte.tester`

`donnees` = `{}`. L’icône de la session fait le test PC/SC en mode partagé. Réponse :
`cartePresente`, `typeCarte` (`vitale`, `cps`, `inconnu`). Jamais le contenu de la carte,
jamais un code PIN.

#### `tache.lancer`

```json
{ "id": "pannesConnues" }
```

`id` parmi les six premières tâches seulement : `controlesLegers`, `controlesLourds`,
`pannesConnues`, `mesureTailles`, `miseAJour`, `copiesConfiguration`. Le réveil et
l’extinction ne se lancent jamais à la main par ce bouton. Sur un client, une tâche du
serveur est transmise au serveur par le protocole entre postes (`tache.demande`).

#### `modeAffichage.regler`

```json
{ "mode": "expert" }
```

`mode` : `simple` ou `expert`. Niveau 2. Refusé avec `codeRequis` si le code de
protection est actif et que cette session n’a pas l’autorisation de 10 minutes.

#### `rapport.pdf.enregistrer`

```json
{
  "identifiant": "VG-20261204-164207-LILAS7F3A",
  "empreintePdf": "3f9a21c4…7b0e"
}
```

Niveau 2. `empreintePdf` : SHA-256 des octets du PDF, distincte de celle du HTML. Le
service l’inscrit au registre local et le transmet au serveur (`rapport.pdf`).

### Niveau 3 — Actions d’administrateur

Seulement depuis `Vigie.App.exe --admin <type> [<action>]`, relancé par la demande de
Windows. La ligne de commande sert seulement à l’affichage. Le service ne la lit pas.

Sur la même connexion et dans le même échange : jeton élevé, code de protection s’il est
activé, paramètres revérifiés, puis exécution. Aucune autorisation d’élévation gardée
pour plus tard (Décidé).

| `type` | `action` (exemples) | Rôle |
| --- | --- | --- |
| `reparation.admin` | identifiant de la section 9 hors réparations simples | Réparation avec administrateur |
| `reparation.admin.annuler` | même identifiant | Annulation |
| `reglage.cabinet` | `reglage.cabinet` | Un réglage de portée Cabinet |
| `reglage.poste` | `reglage.poste` | Nom du poste et rôle |
| `alerte.email.regler` | `alerte.email.regler` | Destinataires, messagerie, délai, relais |
| `poste.ajouter` | `poste.ajouter` | Ouvre la fenêtre d’ajout de 15 minutes |
| `poste.retirer` | `poste.retirer` | Révoque le certificat, retire le pare-feu |
| `code.cabinet.changer` | `code.cabinet.changer` | Nouveau code pour les prochains ajouts |
| `code.cabinet.lire` | `code.cabinet.lire` | Consultation, copie, impression ; serveur seulement ; le code de protection n’est pas demandé pour la simple consultation |
| `protection.activer` | `protection.activer` | Active le code ; le code de secours est renvoyé une seule fois |
| `protection.modifier` | `protection.modifier` | Change ou désactive le code |
| `protection.reinitialiser` | `protection.reinitialiser` | Demande de réinitialisation, effet après 24 h |
| `fichier.enregistrer` | `config.save_file` | Éditeur protégé |
| `fichier.restaurer` | `fichier.restaurer` | Restaurer la version précédente |
| `extinction.cabinet` | `power.shutdown_clean` | Éteindre tout le cabinet |
| `fichiers.remettre` | `fichiers.remettre` | Remettre en place les fichiers mis de côté |
| `rappel.sauvegarde.suspendre` | `rappel.sauvegarde.suspendre` | Suspendre le rappel, 7 jours au plus |
| `installation.terminer` | `installation.terminer` | Rôle confirmé ; nom du cabinet et fuseau sur le serveur |
| `appairage.rejoindre` | `appairage.rejoindre` | « Rejoindre le cabinet » et « Rejoindre un autre serveur » |
| `role.devenirServeur` | `role.devenirServeur` | « Ce poste devient le serveur du cabinet » |
| `desinstallation.autoriser` | `desinstallation.autoriser` | Vérifie le code de protection pour le programme de désinstallation, ou `/PROTECTION=…` |

`Vigie.App.exe --installer` est lancé élevé par l’installateur : ses demandes sont de
niveau 3.

#### `appairage.rejoindre`

```json
{
  "action": "appairage.rejoindre",
  "confirmation": true,
  "codeCabinet": "<saisi>"
}
```

Seul message du canal où le code cabinet passe. Oublié aussitôt l’échange fini. Jamais
journalisé, jamais renvoyé.

#### `installation.terminer`

```json
{
  "action": "installation.terminer",
  "confirmation": true,
  "role": "serveur",
  "nomCabinet": "Cabinet des Lilas",
  "fuseau": "Mauritius Standard Time"
}
```

`nomCabinet` et `fuseau` : sur le serveur seulement. `fuseau` : identifiant de fuseau
Windows.

#### `desinstallation.autoriser`

```json
{
  "action": "desinstallation.autoriser",
  "confirmation": true,
  "codeProtection": "<saisi>"
}
```

Vérifie le code de protection, ou `/PROTECTION=…` pour une désinstallation silencieuse.
Le code n’est jamais renvoyé.

Chaque demande de ce niveau porte `"confirmation": true`. Réponse : `….reponse`.

#### `reparation.admin`

```json
{
  "action": "net.set_private",
  "confirmation": true
}
```

`action`, liste fermée : `fw.add_almapro_rule`, `defender.add_almapro_exclusions`,
`net.set_private`, `net.enable_discovery`, `net.disable_password_sharing`,
`smb.apply_almapro_settings`, `fw.enable_file_sharing`, `fw.allow_ping_check`,
`power.enable_wake`, `card.set_aside_galss`, `time.set_cabinet_timezone`,
`tsn.set_private`, `fw.allow_remote_post`.

`config.save_file` passe par `fichier.enregistrer`, pas par ce `type`.

#### `reglage.cabinet`

```json
{
  "action": "reglage.cabinet",
  "confirmation": true,
  "cle": "fuseau",
  "valeur": "Mauritius Standard Time"
}
```

`cle`, liste fermée : `nomCabinet`, `dossierSauvegarde`, `ancienneteSauvegarde`,
`contactMaintenance`, `reveilProgramme`, `extinction`, `eteindreServeur`,
`masquerNomsRapport`, `seuilsDisque`, `telechargerPannesConnues`, `misesAJour`,
`canalMiseAJour`, `testsInternet`, `essaiComptesSansMotDePasse`, `heuresHabituelles`,
`fuseau`, `postesAlerte`.

Les alertes e-mail ont leur propre `type`. Le code cabinet et le code de protection aussi.

#### `alerte.email.regler`

```json
{
  "action": "alerte.email.regler",
  "confirmation": true,
  "actives": true,
  "destinataires": [{ "nom": "Dr Martin", "adresse": "cabinet@example.org" }],
  "serveurEnvoi": "smtp.example.org",
  "port": 587,
  "utilisateur": "vigie@example.org",
  "motDePasse": "<secret>",
  "relaisPostesAlerte": false,
  "delaiMinutes": 15,
  "problemeResolu": false
}
```

Le mot de passe n’est accepté que dans cette demande. Il n’est jamais renvoyé, jamais
journalisé. TLS obligatoire.

#### `poste.retirer`

```json
{ "action": "poste.retirer", "confirmation": true, "nomPoste": "Ancien-PC" }
```

#### `code.cabinet.changer`

```json
{ "action": "code.cabinet.changer", "confirmation": true }
```

Le nouveau code est généré par le service, même format (deux lettres sans I ni O,
quatre chiffres). L’administrateur ne le choisit jamais. Les postes déjà reliés
gardent leur accès.

#### `protection.activer`

```json
{
  "action": "protection.activer",
  "confirmation": true,
  "code": "<saisi deux fois côté fenêtre>",
  "detenteur": "Dr Martin",
  "reparationsSimplesProtegees": false
}
```

Le service refuse un code de moins de 6 chiffres, une suite, une répétition, ou un code
égal au code cabinet. Réponse : `codeSecours` une seule fois. Ensuite, plus jamais.

#### `fichier.enregistrer`

```json
{
  "action": "config.save_file",
  "confirmation": true,
  "nom": "MedicalProject.ini",
  "contenu": "…"
}
```

Seulement sur ce poste. AlmaPro fermé (et BCBUpdate pour `paramprescription.ini`).
Secrets de `config.xml` : masqués à l’écran, réécrits tels quels, jamais lus pour
`proxy/login`, `proxy/password` ni `psc/*`. Contenu de plus de 64 Ko : morceaux
`morceau`.

#### `extinction.cabinet`

```json
{ "action": "power.shutdown_clean", "confirmation": true }
```

Seulement sur le serveur. Chaque poste reçoit ensuite l’ordre par le protocole entre
postes.

### Service → icône (session)

L’icône n’agit que pour sa propre session (Décidé). Si une session ouverte n’a pas
d’icône qui répond en 30 secondes, l’extinction est abandonnée
(`knowledge/extinction.md`).

| `type` | Sens | Rôle |
| --- | --- | --- |
| `session.controle` | S→I | NET-08, BCB-05, NET-09 (copie du profil), BPR-11, BPR-12, SYS-15 (imprimante par défaut) |
| `session.controle.reponse` | I→S | Résultat du contrôle |
| `session.inactivite.lire` | S→I | Mesure d’inactivité (`GetLastInputInfo`) |
| `session.inactivite.lire.reponse` | I→S | Secondes depuis la dernière activité |
| `session.notification` | S→I | Notification ou badge |
| `session.notification.reponse` | I→S | Affichée, ou retenue (plein écran, Ne pas déranger) |
| `session.extinction.decompte` | S→I | Afficher le décompte de 10 minutes |
| `session.extinction.decompte.reponse` | I→S | Décompte affiché |
| `session.extinction.attente` | S→I | Afficher `extinction.decompte.attente` |
| `session.extinction.fermer` | S→I | Fermer AlmaPro puis les autres programmes, sans forcer |
| `session.extinction.fermer.reponse` | I→S | Tout est fermé, ou abandon avec raison |
| `session.almapro.ouvert` | S→I | Demander si AlmaPro tourne dans cette session |
| `session.almapro.ouvert.reponse` | I→S | Oui ou non |
| `session.bcbupdate.ouvrir` | S→I | Ouvrir BCBUpdate dans cette session |
| `session.bcbupdate.ouvrir.reponse` | I→S | Réponse |
| `session.carte.tester` | S→I | CAR-10 dans cette session |
| `session.carte.tester.reponse` | I→S | Présence et type technique |

#### `session.controle`

```json
{ "code": "NET-08" }
```

`code` : `NET-08`, `BCB-05`, `NET-09`, `BPR-11`, `BPR-12`, `SYS-15`. Réponse : même
forme qu’un élément de `resultats`. Pour NET-09, l’icône lit la copie du profil selon
`knowledge/fichiers-almapro.md` ; elle ne renvoie que les clés de la liste blanche.

#### `session.inactivite.lire.reponse`

```json
{ "inactifDepuisSecondes": 120 }
```

Le service s’en sert pour le moment calme (15 minutes sans clavier ni souris) et pour
l’attente avant extinction (5 minutes puis 10 minutes, `knowledge/extinction.md`).

#### `session.notification`

```json
{
  "cle": "…",
  "badge": "alerte",
  "autrePoste": false
}
```

`cle` : clé de `Vigie.Texts`. Pas de texte libre. Pendant AlmaPro utilisé, une alerte
d’un autre poste ne change que le badge.

#### `session.extinction.decompte`

```json
{ "heurePrevue": "2026-12-04T20:00:00+04:00" }
```

L’icône affiche `extinction.decompte` et les trois boutons. Elle n’envoie
`extinction.decision` que pour sa session.

#### `session.extinction.fermer.reponse`

```json
{
  "toutFerme": false,
  "raison": "almaproAttendReponse",
  "nomProgramme": null
}
```

`raison` : mêmes valeurs que `protocole.md` (`sessionSansIcone`, `almaproAttendReponse`,
`almaproNonFerme`, `programmeOuvert`, `arretBloque`). `nomProgramme` seulement pour
`programmeOuvert`, jamais le nom d’un document. Jamais de fermeture forcée.

### Cas de test du canal local

Pas de code à cette étape. Chaque cas décrit l’entrée, le résultat attendu, et l’échec.

#### Identité et droits

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Appelant reconnu, niveau 1 | `Vigie.App.exe` du dossier d’installation, `etat.lire` | Accepté |
| Appelant non élevé, niveau 3 | `Vigie.App.exe` sans `--admin`, ou `--admin` sans jeton élevé, `reparation.admin` | Refus `nonEleve` ; rien n’est modifié |
| Membre des Administrateurs, jeton non élevé | Même demande | Refus `nonEleve` |
| Programme imité, autre chemin | `Vigie.App.exe` copié hors du dossier d’installation | Connexion refusée |
| Programme imité, autre nom | Un autre exécutable qui ouvre le canal | Connexion refusée |
| Signature invalide | Version signée, fichier dont la signature ne correspond pas | Connexion refusée |
| Version de test non signée | Service non signé, appelant non signé du dossier d’installation | Accepté |
| Service signé, appelant non signé | Version signée du service, appelant sans signature | Connexion refusée |
| Icône qui demande le niveau 3 | `Vigie.Tray.exe` envoie `reparation.admin` | Refus |
| Code de protection actif, session non déverrouillée | Niveau 3, jeton élevé, pas d’autorisation de 10 minutes | Refus `codeRequis` |
| Autorisation d’une autre session | Session A déverrouillée, session B envoie le niveau 3 | Refus `codeRequis` |

#### Sessions

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Icône, sa propre session | `session.extinction.fermer` vers l’icône de la session 2, réponse de cette icône | Traité |
| Action sur une autre session | Icône de la session 1 qui envoie `extinction.decision` en prétendant la session 2 | Refus `horsSession` |
| Contrôle de session demandé à la mauvaise icône | Service qui accepterait une réponse NET-08 d’une autre session | Réponse ignorée ; contrôle « Non vérifié » |
| Session sans icône | Extinction, une session ouverte sans réponse en 30 secondes | Poste non éteint ; raison `sessionSansIcone` |
| Deux sessions | Décompte et fermeture demandés à chaque icône | Chaque icône ne voit que sa session |

#### Trames

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Taille pile au plafond | Message de 65 536 octets de JSON UTF-8, schéma valide | Accepté |
| Taille plafond + 1 | Message plus long que 65 536 octets | Rejet ; pas de réponse détaillée |
| Type inconnu | `"type": "inconnu"` | Rejet |
| Schéma invalide | `reparation.simple` sans `action` | Rejet |
| Champ inconnu | `etat.lire` avec un champ en plus | Accepté ; champ ignoré |
| Action hors liste | `reparation.simple` avec `net.set_private` | Rejet |
| 9 rejets en 1 minute | 9 messages mal formés, puis `etat.lire` | Connexion encore ouverte |
| 10 rejets en 1 minute | 10 messages mal formés en moins d’une minute | Connexion fermée ; événement noté ; nouvelles connexions du même processus refusées pendant 1 minute |
| JSON illisible | UTF-8 invalide | Rejet |

#### Réseau et secrets

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Connexion réseau | Client distant qui ouvre `\\serveur\pipe\Vigie` | Refusé (`PIPE_REJECT_REMOTE_CLIENTS`, SID Réseau refusé) |
| SID Réseau local | Jeton portant `S-1-5-2` | Refusé |
| Code de protection dans une réponse | Toute réponse | Le code n’y figure pas |
| Mot de passe e-mail dans `reglages.lire` | Lecture des réglages | Champ absent |
| Fichier avec secret | `fichier.lire` de `config.xml` | `proxy/password` et `psc/*` masqués ou absents |
| `uninstall.ini` | `fichier.lire` avec ce nom | Refus |
| Phrase de recherche | Un `type` qui porterait la phrase | Type absent de la liste ; s’il arrive, rejet |
| CAR-10 | Réponse du test | Pas de contenu de carte, pas de PIN |
| Fermeture forcée | Une demande d’extinction | Aucun `Kill` ; abandon si un programme reste ouvert |
| Zip des journaux | `journaux.preparer` | Zip écrit sous l’identité de l’appelant dans `Documents\Vigie\Journaux\` ; seul le chemin revient |
| `tache.lancer` du réveil | `id` = `reveilProgramme` | Rejet |
| `code.cabinet.lire` sur un client | Demande hors serveur | Refus |
| Mode Expert, code actif, session non déverrouillée | `modeAffichage.regler` | Refus `codeRequis` |
| PDF enregistré | `rapport.pdf.enregistrer` avec l’empreinte du PDF | Inscrit au registre local ; transmis au serveur |
