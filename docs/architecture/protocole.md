# Protocole entre postes

## Décidé

### Transport

- **TCP 47851**, toujours du client vers le serveur. Le serveur n'ouvre jamais de connexion
  vers un client. Chaque client garde **une seule connexion** ouverte vers le serveur ; les
  demandes du serveur (vérification à distance, extinction, distribution d'un fichier)
  passent par elle.
- **TLS mutuel** (`SslStream`), TLS 1.2 au minimum, TLS 1.3 quand les deux postes le
  permettent (Windows 11, Windows Server 2022). Certificats ECDSA P-256 émis par l'autorité
  du cabinet, gardée par le serveur. Le client vérifie que le certificat du serveur est
  signé par l'autorité du cabinet enregistrée à l'appairage (pas de magasin de Windows) ;
  le serveur exige le certificat du client à la poignée de main et refuse un certificat
  révoqué.
- **Reconnexion** : délai croissant (2 s, 4 s, 8 s… jusqu'à 5 minutes), remis à zéro
  après une connexion réussie. Une coupure n'est jamais une alerte en soi : seuls les états
  de la section 6 du cahier des charges comptent.

### Trames

- Chaque message = 4 octets (longueur, gros-boutiste) + un objet JSON en UTF-8.
- **1 Mo au plus par message**. Un fichier (mise à jour, pannes connues) voyage en morceaux
  de 64 Ko avec son empreinte SHA-256, vérifiée à l'arrivée avant tout usage.
- Enveloppe :

```json
{ "v": 1, "type": "presence", "id": "3f2a…", "reponseA": null, "donnees": { } }
```

- `v` : version du protocole (entier). `type` : liste fermée (ci-dessous). `id` :
  identifiant unique du message. `reponseA` : `id` de la demande, pour une réponse.
- Tout message mal formé, trop long, d'un type inconnu ou aux données hors schéma est
  rejeté et noté dans le journal technique, sans réponse détaillée. Après 10 rejets en
  1 minute, la connexion est fermée.

### Versions

- Le serveur accepte les clients de **même version de protocole ou de la précédente
  (N et N-1)**. Un client de version plus ancienne reçoit un refus poli et le dit à
  l'utilisateur (« Ce poste attend sa mise à jour de Vigie »).
- La mise à jour se fait d'abord sur le serveur, puis sur les postes : c'est ce qui rend
  N-1 suffisant.
- Champ inconnu : ignoré (pour la compatibilité). Champ obligatoire manquant : rejet.

### Présence

- `presence` toutes les **30 secondes** : état (allumé, session ouverte ou non, nom de la
  session si le cabinet ne l'a pas masqué), version de Vigie, rôle.
- Allumé = `presence` reçue depuis moins de 90 secondes. `veille` et `arret` sont annoncés
  juste avant (section 6 du cahier des charges).

### Découverte (UDP 47852)

- Diffusion seulement au démarrage, à l'appairage et quand le serveur ne répond plus,
  avec délai croissant.
- Demande : `VIGIE-DECOUVERTE` + version. Réponse du serveur : nom du serveur, port TCP,
  empreinte courte de l'autorité du cabinet.
- La découverte ne prouve rien : seule la connexion TLS, vérifiée contre l'autorité
  enregistrée, établit la confiance.

### Appairage (SRP-6a)

1. Le client ouvre une connexion TLS **sans certificat client** ; il ne fait pas encore
   confiance au certificat du serveur.
2. Échange SRP-6a (RFC 5054, groupe 3072 bits, SHA-256) sur le code cabinet. Le code n'est
   jamais transmis. Le vérificateur SRP est calculé à la création du code et gardé chiffré
   sur le serveur.
3. Avec la clé de session SRP, chacun authentifie (HMAC-SHA-256) l'empreinte de l'autorité
   du cabinet et la demande de certificat du client : un faux serveur qui ne connaît pas le
   code échoue, et l'échange est lié à cette connexion TLS précise.
4. Le serveur émet le certificat du client, l'annonce sur le serveur (« Nouveau poste
   relié : Accueil »), et ferme la connexion ; le client se reconnecte en TLS mutuel.
- Fenêtre : 1 heure après l'installation du serveur, 15 minutes après chaque « Ajouter un
  poste ». Heure de fin et nombre d'essais **gardés sur le disque** : un redémarrage du
  service ne rouvre pas une fenêtre close et ne remet pas le compteur à zéro.
- 5 essais par fenêtre, puis fermeture annoncée. Chaque essai utilise de nouvelles valeurs
  aléatoires (pas de rejeu possible).
- Règle de pare-feu Tailscale de la fenêtre : voir la section 16 du cahier des charges
  (retirée à la fin, à l'arrêt du service et au redémarrage après un arrêt brutal).

### Révocation

- « Retirer ce poste » ajoute l'empreinte de son certificat à la liste de révocation du
  serveur (fichier de `ProgramData\Vigie`) et coupe sa connexion. Le serveur vérifie cette
  liste à chaque connexion. Pas de liste publiée : seul le serveur en a besoin.
- Certificats des postes valables 5 ans, renouvelés automatiquement par la connexion
  existante 30 jours avant la fin.

## À compléter

Référence : cahier des charges, sections 3 à 6, 8, 10 à 13, 15 et 16 ; `knowledge/fichiers-almapro.md` ;
`knowledge/extinction.md`. Les parties « Décidé » ci-dessus l’emportent. Un point absent du
cahier des charges n’est pas tranché ici : il figure dans « Questions pour Laurent ».

Le poste unique et le poste en accès distant d’AlmaPro n’ouvrent pas cette liaison. Un
portable déjà relié, hors du cabinet, ne cherche pas le serveur.

Le **réveil** d’un poste ne passe pas par ce protocole : le serveur envoie un paquet UDP
de réveil sur le réseau local (section 6). Aucun `type` de réveil n’existe.

### Règles communes des messages

L’enveloppe, la taille maximale (1 Mo) et le rejet sont ceux de « Décidé ». Précisions
pour le schéma :

- `v` : entier. Version courante du protocole : **1**, comme l’exemple de « Décidé ».
- `id` : chaîne non vide, unique pour chaque message émis. Format exact : question 1.
- `reponseA` : `null` pour un message qui n’est pas une réponse ; sinon l’`id` de la demande.
- `donnees` : objet JSON. Un champ inconnu est ignoré. Un champ obligatoire manquant, d’un
  type JSON incorrect, ou une valeur hors de la liste fermée du champ : rejet.
- Horodatage, empreinte SHA-256 et octets (Base64 ou autre) : encodage exact, question 19.
  Les exemples ci-dessous utilisent ISO 8601 avec décalage, 64 caractères hexadécimaux, et
  Base64, uniquement comme illustration.
- Noms de postes : 40 caractères au plus, lettres, chiffres, espaces et tirets.
- Aucune donnée patient, aucun secret en clair, aucun contenu de dossier interdit
  (`knowledge/fichiers-almapro.md`, section 12). Les secrets des fichiers de configuration
  sont masqués **sur le poste source**, avant tout envoi.

Deux liaisons TLS distinctes :

| Liaison | Certificat client | `type` autorisés |
| --- | --- | --- |
| Appairage | Absent | uniquement `appairage.*` |
| Cabinet | Présent, émis par l’autorité, non révoqué | tous les autres `type` de la liste fermée |

Un `type` hors de sa liaison est rejeté. Après l’appairage, le serveur ferme la connexion ;
le client se reconnecte en TLS mutuel.

Sens : **C→S** = client vers serveur ; **S→C** = serveur vers client, sur la connexion déjà
ouverte par le client. Le serveur n’ouvre jamais de connexion vers un client.

Client de version **N-2 ou plus ancienne** : après TLS mutuel, le serveur n’accepte que
`ouverture` ; il répond `refus.version` puis peut envoyer `fichier.*` de nature
`miseAJour`. Tout autre `type` est rejeté. Le client affiche le texte déjà fixé
(`vigie.version_attendue`).

### Liste fermée des `type`

| `type` | Sens | Liaison | Rôle |
| --- | --- | --- | --- |
| `ouverture` | C→S | Cabinet | Premier message après TLS mutuel : version, identité du poste |
| `ouverture.reponse` | S→C | Cabinet | Acceptation (`reponseA` = `id` de `ouverture`) |
| `refus.version` | S→C | Cabinet | Refus poli d’un client N-2 ou plus ancien |
| `presence` | C→S | Cabinet | Signal toutes les 30 secondes |
| `presence.reponse` | S→C | Cabinet | Heure du serveur, pour SYS-06 |
| `veille` | C→S | Cabinet | Annonce juste avant la mise en veille |
| `arret` | C→S | Cabinet | Annonce juste avant l’arrêt |
| `resultats` | C→S | Cabinet | Résultats des contrôles du poste |
| `faits` | C→S | Cabinet | Faits utiles aux contrôles croisés et à la vue d’ensemble |
| `cabinet.etat` | S→C | Cabinet | États, résultats croisés et faits déjà reçus, pour l’affichage |
| `verification.demande` | C→S puis S→C | Cabinet | Demande de vérification (lecture seule) |
| `verification.progression` | C→S | Cabinet | Avancement |
| `verification.resultat` | C→S | Cabinet | Fin de vérification, avec résultats |
| `extinction.ordre` | S→C | Cabinet | Ordre d’extinction programmée ou « Éteindre tout le cabinet » |
| `extinction.retour` | C→S | Cabinet | Décompte, report, refus, abandon ou arrêt demandé |
| `extinction.decision` | C→S | Cabinet | « Éteindre maintenant », « Reporter d’une heure », « Pas ce soir » |
| `fichier.annonce` | S→C | Cabinet | Début d’un fichier (pannes connues ou mise à jour) |
| `fichier.morceau` | S→C | Cabinet | Morceau de 64 Ko au plus |
| `fichier.fin` | S→C | Cabinet | Fin d’envoi ; le client vérifie SHA-256 puis la signature |
| `fichier.accuse` | C→S | Cabinet | Fichier accepté ou rejeté, après vérification locale |
| `reglages` | S→C | Cabinet | Réglages du cabinet, empreinte du code de protection |
| `reglages.accuse` | C→S | Cabinet | Réglages pris en compte |
| `alerte.messagerie` | S→C | Cabinet | Relais d’alerte e-mail, seulement si le cabinet l’a activé |
| `historique.evenement` | C→S | Cabinet | Événement d’historique du poste |
| `historique.demande` | C→S | Cabinet | Lecture de l’historique gardé sur le serveur |
| `historique.reponse` | S→C | Cabinet | Lignes d’historique |
| `rapport.demande` | C→S | Cabinet | Demande de signature d’un rapport |
| `rapport.signature` | S→C | Cabinet | Signature ECDSA P-256, ou serveur injoignable côté client |
| `certificat.demande` | C→S | Cabinet | Renouvellement, 30 jours avant la fin |
| `certificat.reponse` | S→C | Cabinet | Nouveau certificat du poste |
| `depart` | C→S | Cabinet | Désinstallation : le serveur retire le poste de la liste |
| `appairage.client` | C→S | Appairage | Identité SRP et valeur A |
| `appairage.serveur` | S→C | Appairage | Sel et valeur B |
| `appairage.preuve` | C→S | Appairage | Preuve M1, HMAC, demande de certificat |
| `appairage.resultat` | S→C | Appairage | Preuve M2, certificat du poste, certificat de l’autorité |
| `appairage.refus` | S→C | Appairage | Fenêtre fermée, essais épuisés, ou preuve refusée |

Les `type` `tache.demande`, `alerte.poste`, `fichier.consultation` et le détail du plan du
réseau ne sont pas dans cette liste : questions 8 à 11.

### Schémas des `donnees`

Dans chaque schéma, les champs listés sont obligatoires sauf mention « facultatif ».
Les textes montrés à l’utilisateur ne voyagent pas : chaque poste les reconstruit depuis
`Vigie.Texts` à partir du code et du niveau.

#### `ouverture` (C→S)

```json
{
  "versionProtocole": 1,
  "versionVigie": "0.1.0",
  "nomPoste": "Accueil",
  "nomWindows": "ACCUEIL-PC",
  "role": "posteCabinet"
}
```

`role` : `serveur` n’est pas envoyé par un client. Valeurs : `posteCabinet`, `posteADistance`.
`versionVigie` : chaîne de version lue à l’exécution, jamais saisie à la main.

#### `ouverture.reponse` (S→C)

```json
{
  "versionProtocole": 1,
  "versionVigie": "0.1.0",
  "nomWindowsServeur": "SERVEUR-CAB"
}
```

#### `refus.version` (S→C)

```json
{
  "versionAccepteeMin": 1,
  "versionClient": 0
}
```

`versionClient` est la valeur `v` reçue. Aucun autre champ. Pas de détail d’erreur.

#### `presence` (C→S)

```json
{
  "sessionOuverte": true,
  "nomSession": "Dr Martin",
  "versionVigie": "0.1.0",
  "role": "posteCabinet",
  "heurePoste": "2026-12-04T16:42:07+04:00"
}
```

- `sessionOuverte` : booléen.
- `nomSession` : facultatif. Présent seulement si une session est ouverte **et** si le
  cabinet n’a pas masqué les noms (question 6). Jamais un autre nom de compte.
- `heurePoste` : heure du poste au moment de l’envoi (SYS-06, CAB-08). Ce champ s’ajoute
  à ceux déjà listés dans « Décidé » pour la présence.

Le serveur retient l’heure de réception. Allumé = `presence` reçue depuis moins de
90 secondes.

#### `presence.reponse` (S→C)

```json
{
  "heureServeur": "2026-12-04T16:42:07+04:00"
}
```

Le client retranche la moitié du temps aller-retour, comme l’indique
`knowledge/controles-lot-a.md` (SYS-06).

#### `veille` (C→S) et `arret` (C→S)

```json
{
  "heurePoste": "2026-12-04T19:05:00+04:00"
}
```

Envoyés juste avant la veille ou l’arrêt. Le démarrage rapide peut faire recevoir `veille`
à la place de `arret` : le serveur reconnaît ensuite le type de démarrage (point 35 du
cahier des charges). Réponse du serveur : question 16.

#### `resultats` (C→S)

```json
{
  "mesureLe": "2026-12-04T16:42:07+04:00",
  "controles": [
    {
      "code": "NET-07",
      "niveau": "probleme",
      "aVerifierSurLePoste": false,
      "details": { "portMysql": 3306 }
    }
  ]
}
```

- `code` : code du catalogue (ALM-01 … CAB-12) ou identifiant d’une panne connue.
- `niveau` : `enOrdre`, `information`, `aSurveiller`, `probleme`, `nonVerifie`,
  `sansObjet`, `aVerifierSurLePoste`.
- `aVerifierSurLePoste` : vrai pour NET-08 et CAR-10 lancés à distance.
- `details` : objet de valeurs techniques déjà autorisées (liste blanche, tailles, dates,
  versions, états de service). Jamais un fichier entier, jamais un secret, jamais un
  chemin de détection Defender, jamais le titre d’un document d’impression.

Un envoi peut être partiel (contrôles légers) ou complet. Taille : 1 Mo au plus, comme
tout message.

#### `faits` (C→S)

```json
{
  "mesureLe": "2026-12-04T16:42:07+04:00",
  "faits": {
    "role": "posteCabinet",
    "almapro.version": "4.4.1.3"
  }
}
```

Liste fermée des clés : section « Faits envoyés au serveur » ci-dessous. Une clé hors
liste : le serveur ignore la clé (champ inconnu) et n’enregistre rien d’autre.

#### `cabinet.etat` (S→C)

```json
{
  "mesureLe": "2026-12-04T16:42:07+04:00",
  "postes": [
    {
      "nomPoste": "Accueil",
      "nomWindows": "ACCUEIL-PC",
      "role": "posteCabinet",
      "etat": "allume",
      "dernierContact": "2026-12-04T16:42:07+04:00",
      "sessionOuverte": true,
      "nomSession": "Dr Martin",
      "versionVigie": "0.1.0"
    }
  ],
  "croises": []
}
```

`etat` : `allume`, `veille`, `eteint`, `injoignable`. `nomSession` suit la même règle que
`presence`. `croises` : même forme qu’un élément de `resultats.controles`, codes CAB-01 à
CAB-12. Cadence d’envoi : question 12.

#### `verification.demande`

Depuis un client, C→S (vérifier un autre poste, ou tout le cabinet). Le serveur, S→C,
demande alors à chaque poste visé encore joignable de lancer **ses** contrôles, en lecture
seule.

```json
{
  "portee": "poste",
  "groupe": null,
  "origineNomPoste": "Accueil"
}
```

- `portee` : `cePoste` (le destinataire se vérifie lui-même), `poste`, `cabinet`.
- `groupe` : facultatif ; un groupe du diagnostic (`almapro`, `dmp`, `bcb`, `reseau`,
  `cartes`, `securite`, `sauvegarde`, `systeme`) ou `null` pour tous les contrôles.
- Aucune réparation, aucune extinction, aucune écriture.

Si le serveur est éteint, le client n’envoie rien : l’interface le dit et propose de le
réveiller.

#### `verification.progression` (C→S)

```json
{
  "faits": 12,
  "total": 43,
  "codeEnCours": "NET-07"
}
```

`total` : nombre de contrôles prévus pour cette demande, selon le rôle. `codeEnCours` :
facultatif.

#### `verification.resultat` (C→S)

Même objet que `resultats`, plus :

```json
{
  "mesureLe": "2026-12-04T16:42:07+04:00",
  "portee": "cePoste",
  "controles": []
}
```

Le serveur inscrit la vérification dans l’historique : qui, depuis quel poste, sur quel
poste, quand.

#### `extinction.ordre` (S→C)

```json
{
  "origine": "grille",
  "heurePrevue": "2026-12-04T20:00:00+04:00",
  "action": "power.shutdown_clean"
}
```

`origine` : `grille` ou `demande`. `action` : toujours `power.shutdown_clean`. Les postes
à distance sont exclus de la grille et de « Éteindre tout le cabinet », sauf réglage
contraire (section 6). Le fichier des pannes connues ne peut pas émettre cet ordre.

#### `extinction.retour` (C→S)

```json
{
  "phase": "decompte",
  "raison": null,
  "heure": "2026-12-04T19:50:00+04:00"
}
```

`phase` : `decompte`, `attenteActivite`, `fermeture`, `abandon`, `arretDemande`.
`raison` : facultatif sauf si `phase` = `abandon`. Valeurs de `raison`, liste fermée
reprise de `knowledge/extinction.md` :

- `sessionSansIcone`
- `almaproAttendReponse`
- `almaproNonFerme`
- `programmeOuvert` (avec `nomProgramme`, jamais le nom d’un document)
- `arretBloque`
- `pasCeSoir`
- `reporte`

#### `extinction.decision` (C→S)

```json
{
  "choix": "reporter",
  "compteWindows": "Dr Martin",
  "heure": "2026-12-04T19:52:00+04:00"
}
```

`choix` : `maintenant`, `reporter`, `pasCeSoir`. Aucun droit d’administrateur. Le serveur
note le report dans l’historique.

#### `fichier.annonce` (S→C)

```json
{
  "nature": "pannesConnues",
  "taille": 120000,
  "sha256": "3f9a21c4…7b0e",
  "signature": "<base64>",
  "version": null,
  "canal": null
}
```

- `nature` : `pannesConnues` ou `miseAJour`.
- `taille` : octets du fichier. Pannes connues : plus de 2 Mo → le serveur ne l’annonce
  pas (déjà rejeté au téléchargement). Mise à jour : taille maximale, question 4.
- `sha256` : empreinte du fichier entier.
- `signature` : pour `pannesConnues`, signature Ed25519 du projet (Base64). Pour
  `miseAJour` : `null` (la signature Authenticode est dans l’installateur ; l’empreinte
  attendue est dans le fichier signé des pannes connues déjà en place).
- `version` et `canal` (`Stable` ou `Test`) : pour `miseAJour` seulement.

Le client refuse un fichier de pannes connues plus ancien que celui en place, et une
version de Vigie inférieure à celle installée.

#### `fichier.morceau` (S→C)

```json
{
  "nature": "pannesConnues",
  "sha256": "3f9a21c4…7b0e",
  "index": 0,
  "donnees": "<base64>"
}
```

Premier `index` : question 24. Chaque morceau respecte le plafond « 64 Ko » (question 21).
Le dernier peut être plus court. `sha256` relie le morceau à l’annonce. Débit limité et
moment calme : section 3 ; valeur du débit, question 5. Reprise après coupure : question 3.

#### `fichier.fin` (S→C)

```json
{
  "nature": "pannesConnues",
  "sha256": "3f9a21c4…7b0e",
  "nombreMorceaux": 2
}
```

Le client reconstitue le fichier, calcule SHA-256, compare à l’annonce, puis vérifie la
signature **lui-même**. Un écart : fichier écarté, copie précédente conservée.

#### `fichier.accuse` (C→S)

```json
{
  "nature": "pannesConnues",
  "sha256": "3f9a21c4…7b0e",
  "accepte": true,
  "raison": null
}
```

`raison` si `accepte` = faux : `empreinte`, `signature`, `tropAncien`, `versionInferieure`,
`incomplet`. Pas d’autre détail.

#### `reglages` (S→C)

Envoyé après `ouverture.reponse`, puis à chaque modification d’un réglage du cabinet.

```json
{
  "nomCabinet": "Cabinet des Lilas",
  "identifiantCabinet": "LILAS-7F3A",
  "fuseau": "UTC+04:00",
  "masquerNomsRapport": true,
  "seuilsDisqueGo": { "surveiller": 10, "probleme": 3 },
  "ancienneteSauvegardeJours": { "surveiller": 1, "probleme": 3 },
  "telechargerPannesConnues": true,
  "misesAJour": "automatique",
  "canalMiseAJour": "Stable",
  "testsInternet": true,
  "essaiComptesSansMotDePasse": false,
  "contactMaintenance": {
    "nom": "Assistance AlmaPro",
    "telephone": "01 55 93 14 14",
    "email": "contact@almapro.org"
  },
  "reveilProgramme": { "actif": false, "jours": [], "heure": null },
  "extinction": {
    "active": false,
    "grille": {},
    "eteindreServeur": false,
    "exclurePostesADistance": true
  },
  "heuresHabituelles": null,
  "postesAlerte": ["Serveur", "Accueil"],
  "alertesEmail": {
    "actives": false,
    "relaisPostesAlerte": false,
    "delaiMinutes": 15,
    "problemeResolu": false
  },
  "codeProtection": {
    "actif": false,
    "detenteur": null,
    "sel": null,
    "empreinte": null,
    "iterations": 600000,
    "reparationsSimplesProtegees": false
  },
  "dossierSauvegardeAlmapro": null,
  "portMysqlServeur": 3306
}
```

- `misesAJour` : `automatique` ou `demander`.
- `contactMaintenance` : nom, téléphone, e-mail ; horaires et numéro de contrat facultatifs
  s’ils ont été saisis. Ce n’est pas un secret.
- `codeProtection.empreinte` et `sel` : Base64 de l’empreinte PBKDF2-SHA256 (600 000
  itérations) et du sel. Jamais le code, jamais le code de secours.
- `alertesEmail` : destinataires, serveur d’envoi et délai. **Pas** le mot de passe
  (voir `alerte.messagerie`).
- `portMysqlServeur` : lu dans `my.ini` du serveur, transmis aux clients
  (`knowledge/controles-lot-a.md`).
- `dossierSauvegardeAlmapro` : utile au serveur ; un chemin qui contient un nom de session
  n’est pas renvoyé aux clients (question 13).

Les réglages de portée « Poste » (nom du poste, Ne pas déranger, mode Simple ou Expert,
rôle) ne voyagent pas dans ce message.

#### `reglages.accuse` (C→S)

```json
{ "applique": true }
```

#### `alerte.messagerie` (S→C)

Seulement si `alertesEmail.actives` et `relaisPostesAlerte` sont vrais, et seulement vers
un poste de la liste des postes d’alerte.

```json
{
  "destinataires": [{ "nom": "Dr Martin", "adresse": "cabinet@example.org" }],
  "serveurEnvoi": "smtp.example.org",
  "port": 587,
  "utilisateur": "vigie@example.org",
  "motDePasse": "<secret>",
  "tls": true
}
```

Le mot de passe voyage uniquement dans ce message, sur TLS mutuel. Il n’est jamais
journalisé, jamais mis dans un rapport, jamais renvoyé dans `reglages`. Si le relais est
désactivé, ce `type` n’est pas émis ; un client qui le recevrait le rejette.

#### `historique.evenement` (C→S)

```json
{
  "heure": "2026-12-04T16:42:07+04:00",
  "compteWindows": "Dr Martin",
  "action": "verification",
  "cible": "Accueil",
  "resultat": "fait",
  "annulee": false
}
```

`action` : identifiant de réparation, `power.shutdown_clean`, `verification`,
`reglage`, `extinction`, ou autre identifiant déjà prévu par le cahier des charges.
Jamais de donnée patient, jamais de code, jamais la phrase de recherche.

#### `historique.demande` (C→S)

```json
{
  "depuis": "2026-11-04T00:00:00+04:00",
  "jusqua": "2026-12-04T23:59:59+04:00"
}
```

Fenêtre maximale : 12 mois (durée de conservation).

#### `historique.reponse` (S→C)

```json
{
  "lignes": []
}
```

Chaque ligne a la forme de `historique.evenement`, plus `nomPoste`.

#### `rapport.demande` (C→S)

```json
{
  "identifiant": "VG-20261204-164207-LILAS7F3A",
  "empreinteSha256": "3f9a21c4…7b0e",
  "portee": "cabinet",
  "heure": "2026-12-04T16:42:07+04:00"
}
```

L’empreinte porte sur les octets UTF-8 du HTML sans la dernière ligne de signature
(section 16). Le HTML lui-même n’est pas envoyé (il décrit le réseau ; la signature suffit).
PDF : même identifiant et même empreinte, inscrits au registre.

#### `rapport.signature` (S→C)

```json
{
  "identifiant": "VG-20261204-164207-LILAS7F3A",
  "empreinteSha256": "3f9a21c4…7b0e",
  "signature": "<base64 ECDSA P-256>",
  "signe": true
}
```

Si le serveur est injoignable, le client n’envoie pas `rapport.demande` : le rapport porte
« non signé ». `signe` = faux n’est pas utilisé dans cette réponse.

#### `certificat.demande` (C→S)

```json
{
  "demande": "<base64>",
  "finActuelle": "2031-12-04T00:00:00+04:00"
}
```

Le client prépare une nouvelle clé non exportable et une demande de certificat. Format de
`demande` : question 2. Envoyé lorsque la fin de validité est dans 30 jours ou moins.

#### `certificat.reponse` (S→C)

```json
{
  "certificat": "<base64>",
  "fin": "2036-12-04T00:00:00+04:00"
}
```

Validité : 5 ans. L’ancien certificat reste accepté jusqu’à sa fin (question 14). Après
enregistrement, le client se reconnecte.

#### `depart` (C→S)

```json
{ "nomPoste": "Accueil" }
```

Le serveur retire le poste de la liste. La révocation du certificat reste l’action
« Retirer ce poste » sur le serveur.

#### Appairage (liaison sans certificat client)

Valeurs SRP : Base64 des entiers non signés, gros-boutiste. Identité SRP : question 7.
Le code cabinet n’apparaît dans aucun message.

**`appairage.client` (C→S)**

```json
{
  "identite": "<identité SRP>",
  "a": "<base64>",
  "nomPoste": "Accueil",
  "nomWindows": "ACCUEIL-PC",
  "role": "posteCabinet"
}
```

**`appairage.serveur` (S→C)**

```json
{
  "sel": "<base64>",
  "b": "<base64>"
}
```

**`appairage.preuve` (C→S)**

```json
{
  "m1": "<base64>",
  "hmac": "<base64>",
  "demandeCertificat": "<base64>"
}
```

`hmac` = HMAC-SHA-256, avec la clé de session SRP, de l’empreinte de l’autorité du cabinet
et de `demandeCertificat`, liés à cette connexion TLS (Décidé). Ordre et séparation des
octets authentifiés : question 20.

**`appairage.resultat` (S→C)**

```json
{
  "m2": "<base64>",
  "hmac": "<base64>",
  "certificatPoste": "<base64>",
  "certificatAutorite": "<base64>",
  "nomPoste": "Accueil"
}
```

Le client n’accepte le certificat de l’autorité qu’après vérification de `m2` et du HMAC.
Puis le serveur ferme la connexion.

**`appairage.refus` (S→C)**

```json
{ "motif": "fenetreFermee" }
```

`motif` : `fenetreFermee`, `essaisEpuises`, `preuveRefusee`. L’interface utilise les textes
déjà prévus (`relier.fenetre_fermee`, `relier.essais_epuises`, `relier.code_faux`). Un
échec de preuve compte comme un essai. 5 essais par fenêtre, puis fermeture. Chaque essai
utilise de nouvelles valeurs aléatoires.

### Faits envoyés au serveur

Liste fermée. Un fait issu d’un fichier d’AlmaPro ne reprend que les clés de
`knowledge/fichiers-almapro.md`. Les faits `windows.*`, `almapro.version`, `apps.installed`,
`defender.detections`, `file.exists`, `file.version`, `service.state`, `cabinet.timezone`,
`role` et `check.<CODE>` sont ceux de la section 11 : ils restent sur le poste pour les
pannes connues ; seuls ceux utiles au serveur sont recopiés ci-dessous.

Jamais envoyés : `codeBcb`, `noAdeli`, `proxy/login`, `proxy/password`, tout `psc/*`,
`PREFERENCE_*`, contenu de `uninstall.ini`, noms de fichiers de `imageexterne`, titres
d’impression, adresses des liaisons MySQL venues d’Internet, clé Wi-Fi, code cabinet, code
de protection, mot de passe de messagerie (hors `alerte.messagerie`).

| Clé | Source | Sert à |
| --- | --- | --- |
| `role` | détection + confirmation | CAB-05, vue d’ensemble |
| `nomPoste`, `nomWindows` | réglage, Windows | vue d’ensemble |
| `windows.edition`, `windows.version`, `windows.build` | Windows | vue d’ensemble |
| `versionVigie` | programme | vue d’ensemble |
| `almapro.version` | `almaver.ini`, à défaut `MedicalProject.ini` `VERSION` | CAB-02, ALM-07 |
| `almapro.medicalproject.version` | `MedicalProject.ini` `VERSION` | détail ALM-07 |
| `almapro.servername` | `CHEMIN` `SERVERNAME` | CAB-03, CAB-05, NET-09 |
| `almapro.cheminReseau` | `CHEMIN_RESEAU` | NET-08, CAB-04 |
| `almapro.repAlmaproPartage`, `almapro.repBdmedPartage` | `MedicalProject.ini` | rôle, ALM-03, ALM-04 |
| `almapro.baseIci` | règle de `fichiers-almapro.md` §4 | CAB-05 |
| `almapro.cheminMed` | `paramprescription.ini` `CheminMED` | BCB-05 |
| `reseau.groupeTravail` | Windows | CAB-01, NET-10 |
| `reseau.adresse`, `reseau.masque`, `reseau.passerelle` | carte du réseau actif | CAB-09, CAB-10, plan |
| `reseau.adresseMaterielle` | carte du réseau actif | réveil, vue d’ensemble, CAB-10 |
| `reseau.typeLiaison` | câble ou Wi-Fi | plan |
| `reseau.signalWifi` | force du signal, si Wi-Fi | plan, NET-11 |
| `reseau.tempsReponseMs` | mesure vers le serveur | plan |
| `heure.fuseau`, `heure.decalageMinutes`, `heure.reglesEte` | Windows | CAB-08, SYS-07 |
| `heure.poste` | horloge du poste | CAB-08, SYS-06 |
| `bcb.presente` | `C:\BCB` | CAB-07, BCB-01 |
| `bcb.versionDll` | `bcbVersions.bin` `versionDLL` | CAB-07, BCB-02 |
| `bcb.dateExpiration` | `dateExpiration` | CAB-07, BCB-03 |
| `bcb.dateMaj` | `dateMAJ` | CAB-07, BCB-04 |
| `almapro.bibliotheques` | versions des `wd*.dll` de la famille courante, `dmp-connect.dll`, `mssconnect.dll` | CAB-11, ALM-11 |
| `icanopee.composants` | `.versinfo` : nom, version, empreinte `Product Hash` | CAB-11, TEL-04 |
| `tailscale.installe` | présence | CAB-12, TSN |
| `tailscale.liaison` | `directe` ou `relayee` | CAB-12, TSN-05 |
| `tailscale.tempsReponseMs` | mesure Vigie | CAB-12, TSN-05 |
| `tailscale.expirationCle` | `status --json` | CAB-12, TSN-02 |
| `mysql.port` | `my.ini` `port` (serveur) | NET-07 |
| `check.NET-06`, `check.NET-07`, `check.NET-08` | résultats | CAB-04 |

`Sauvegarde` `Path` n’est pas un fait client. `datadir` n’est pas envoyé : seulement la
taille totale, dans les résultats SYS-10 du serveur. Defender : nom de menace et date,
sans chemin, et seulement dans les résultats SEC, pas dans les faits croisés.

CAB-06 s’appuie sur la date du dernier `presence`, sans fait supplémentaire. CAB-10
compare les adresses déjà reçues.

### Cas de test du protocole

Pas de code à cette étape. Chaque cas décrit l’entrée, le résultat attendu, et l’échec
lorsqu’il y en a un. Les essais se feront au jalon 1 (liaison, appairage, présence) puis
aux jalons suivants pour les autres `type`.

#### Trames

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Taille pile au plafond | Message JSON dont la taille égale le plafond retenu pour « 1 Mo » (question 21), enveloppe et schéma valides | Accepté |
| Taille plafond + 1 | Longueur annoncée supérieure au plafond, ou JSON plus long | Rejet, journal technique, pas de réponse détaillée |
| Longueur 0 | 4 octets à 0 | Rejet |
| Longueur incohérente | Longueur plus grande que les octets reçus, connexion coupée | Rejet, connexion fermée |
| JSON illisible | UTF-8 invalide, ou `{` non fermé | Rejet |
| Champ d’enveloppe manquant | Absence de `v`, `type`, `id`, `reponseA` ou `donnees` | Rejet |
| `donnees` hors schéma | `presence` sans `sessionOuverte` | Rejet |
| Champ inconnu | `presence` avec un champ `inconnu` en plus des champs prévus | Accepté ; le champ est ignoré |
| `type` inconnu | `"type": "inconnu"` | Rejet |
| `type` hors liaison | `presence` sur la liaison d’appairage ; `appairage.client` en TLS mutuel | Rejet |
| Sens interdit | Client qui envoie `fichier.annonce` ; serveur qui envoie `presence` | Rejet |
| 9 rejets en 1 minute | 9 messages mal formés, puis un `presence` valide | Connexion encore ouverte ; le `presence` est traité |
| 10 rejets en 1 minute | 10 messages mal formés en moins d’une minute | Connexion fermée ; événement noté ; reconnexion avec délai croissant |
| Rejets hors de la même minute | Moins de 10 rejets dans toute fenêtre d’une minute | Connexion encore ouverte (fenêtre glissante ou fixe : question 22) |

#### Versions

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Client N | `v` = version du serveur | `ouverture.reponse` ; échanges normaux |
| Client N-1 | `v` = version précédente | Accepté |
| Client N-2 | `v` = version courante moins 2 | `refus.version` ; le client affiche qu’il attend sa mise à jour ; ensuite seuls `fichier.*` de `miseAJour` |
| Client N-2 qui envoie `presence` | Après `refus.version` | Rejet |
| Champ `v` absent | Enveloppe sans `v` | Rejet |

#### Appairage

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Code juste, fenêtre ouverte | Échange SRP complet, HMAC juste | Certificat émis ; annonce sur le serveur ; connexion fermée ; reconnexion TLS mutuel |
| Code faux | Preuve M1 incorrecte | `appairage.refus` `preuveRefusee` ; un essai compté |
| Rejeu de A | Renvoyer le même `appairage.client` (même A) sur une nouvelle connexion | Échec ; pas de certificat |
| Rejeu de M1 | Renvoyer la même `appairage.preuve` | Échec |
| 5 essais | 5 preuves refusées dans la même fenêtre | Fenêtre fermée ; 6e essai : `essaisEpuises` |
| Fenêtre close | Essai après 1 heure (installation) ou 15 minutes (« Ajouter un poste ») | `fenetreFermee` |
| Redémarrage du service | Fenêtre close, service relancé | Fenêtre toujours close ; compteur d’essais inchangé |
| HMAC d’un faux serveur | HMAC calculé sans la clé de session SRP, ou sur une autre empreinte d’autorité | Client refuse le certificat |
| Code présent dans un message | Un champ contenant le code cabinet | Rejet |

#### Révocation et certificats

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Poste révoqué | TLS mutuel avec le certificat d’un poste retiré | Poignée de main refusée ; aucun message applicatif |
| Poste révoqué, connexion déjà ouverte | « Retirer ce poste » pendant une liaison | Connexion coupée ; reconnexion refusée |
| Certificat d’une autre autorité | Certificat client non émis par l’autorité du cabinet | Refus |
| Renouvellement à 30 jours | `certificat.demande` dans les 30 jours avant la fin | `certificat.reponse` ; 5 ans de validité |
| Renouvellement trop tôt | Demande alors qu’il reste plus de 30 jours | Question 23 |
| Demande de certificat hors renouvellement et hors appairage | `certificat.demande` sans besoin | Rejet |

#### Contenus interdits

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Fait hors liste | `faits` avec `codeBcb` ou `noAdeli` | Clé ignorée ; rien d’enregistré ; le message n’est pas un succès pour cette clé |
| Secret dans `resultats` | Détail contenant un mot de passe de proxy | Rejet du message (donnée hors liste blanche) |
| Relais e-mail désactivé | `alerte.messagerie` alors que le relais est faux | Non émis ; s’il arrive, rejet |
| Morceau trop grand | `fichier.morceau` plus grand que le plafond retenu pour « 64 Ko » (question 21) | Rejet |
| SHA-256 faux | Fichier reconstitué dont l’empreinte diffère | `fichier.accuse` `accepte` = faux, `raison` = `empreinte` ; fichier non utilisé |
| Signature fausse | Pannes connues dont la signature Ed25519 ne correspond pas | Fichier non utilisé ; ancienne copie conservée |
| Vérification à distance qui écrit | `verification.demande` accompagnée d’une action | Rejet ; aucune réparation à distance |

### Questions pour Laurent

1. Format de `id` : UUID, hexadécimal, autre ? L’exemple de « Décidé » montre seulement `3f2a…`.
2. Forme de la demande de certificat (`demandeCertificat`, `certificat.demande`) : PKCS#10, clé publique seule, autre ?
3. Reprise d’un fichier après coupure : le client redemande-t-il à partir du dernier `index` reçu, ou le serveur recommence à 0 ?
4. Taille maximale d’un installateur de mise à jour distribué en morceaux ?
5. Valeur du débit limité pendant la distribution d’une mise à jour ?
6. Le masquage du nom de session dans `presence` suit-il le réglage « Masquer les noms d’utilisateurs dans le rapport », ou un autre réglage ?
7. Identité SRP (`identite`) : valeur fixe, nom Windows du poste, autre ?
8. Un client peut demander une tâche de fond du serveur (section 3). Faut-il un `type` `tache.demande` / `tache.reponse` dans cette liste ?
9. Les alertes montrées sur les postes d’alerte (section 5) passent-elles par un `type` `alerte.poste` ?
10. La consultation, depuis le serveur, des fichiers de configuration d’un autre poste (section 13) passe-t-elle par ce protocole en V1, et avec quel masquage à l’envoi ?
11. Le plan du réseau (appareils non Vigie, personnalisation) a-t-il ses propres messages, ou seulement les faits d’adresse déjà listés ?
12. Cadence de `cabinet.etat` : à chaque `presence`, à chaque changement d’état, autre ?
13. Le dossier de sauvegarde AlmaPro, qui peut contenir un nom de session, est-il envoyé aux clients dans `reglages` ?
14. Après renouvellement, l’ancien certificat du poste reste-t-il accepté jusqu’à sa date de fin ?
15. Découverte UDP : « Décidé » indique nom du serveur, port TCP et empreinte courte de l’autorité ; la section 16 indique seulement le nom Windows et la version de Vigie. Quelle réponse faut-il coder ?
16. `veille` et `arret` doivent-ils recevoir une réponse du serveur avant que le poste parte ?
17. Un rejeu d’appairage compte-t-il comme un essai parmi les 5 ?
18. Format exact de la demande UDP `VIGIE-DECOUVERTE` + version (séparateur, encodage) ?
19. Encodage dans le JSON : horodatage (ISO 8601 ou autre), SHA-256 (hexadécimal ou Base64), octets (Base64 ou autre) ?
20. HMAC d’appairage : ordre des deux éléments authentifiés, et séparateur éventuel ?
21. « 1 Mo » et « 64 Ko » : 1 048 576 et 65 536 octets, ou 1 000 000 et 64 000 ? Le plafond porte-t-il sur le JSON seul, ou sur les 4 octets de longueur plus le JSON ?
22. Les « 10 rejets en 1 minute » : fenêtre glissante ou fenêtre fixe ?
23. Une demande de renouvellement de certificat plus de 30 jours avant la fin est-elle refusée, ou simplement ignorée ?
24. `index` du premier morceau de fichier : 0 ou 1 ?
