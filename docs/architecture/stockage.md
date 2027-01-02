# Stockage des données de Vigie

## Décidé

### Emplacement et droits

- `C:\ProgramData\Vigie\` ; droits explicites, non hérités : Système et Administrateurs
  seulement. Rien n'est jamais chargé depuis un dossier modifiable par un utilisateur.
- Rapports : `Documents\Vigie\Rapports` de l'utilisateur qui les crée (à part du budget).

```
ProgramData\Vigie\
  etat.json              réglages, rôle, appairage, fenêtre d'appairage (heure de fin, essais)
  autorite\              certificats du cabinet et des postes (serveur), liste de révocation ;
                         les clés privées restent dans le magasin de clés de Windows (CNG,
                         non exportables), jamais ici
  historique\AAAA-MM.jsonl   actions, réparations, alertes : une ligne par événement
  resultats\             résultats détaillés des contrôles
  copies\<fichier>\      copies des fichiers de configuration, secrets masqués
  journaux\              journaux techniques
  rapports-registre.json identifiant et empreinte de chaque rapport (12 mois)
  pannes-connues.json    dernière copie valide reçue
```

### Budget : 100 Mo

| Données | Place | Règle |
| --- | --- | --- |
| Historique (actions, réparations, alertes) | quelques Mo | 12 mois toujours gardés, jamais effacés pour faire de la place |
| Journaux techniques | 10 Mo | rotation par fichiers de 1 Mo |
| Copies des fichiers de configuration | 20 Mo | 20 versions au plus par fichier ; la plus récente toujours gardée |
| Résultats détaillés | le reste | ceux de plus de 30 jours partent en premier |

Ordre d'effacement quand le plafond approche (à 90 %) : journaux techniques les plus
anciens → copies de fichiers les plus anciennes → résultats détaillés de plus de 30 jours.
Si l'historique de 12 mois ne tient plus, Vigie le signale (Information) sans l'effacer.
Le contrôle du budget se fait à chaque écriture d'historique et au moment calme quotidien.

### Écriture sûre

- Écriture dans un fichier temporaire du même dossier, puis remplacement atomique
  (`File.Replace` ou `MoveFileEx` avec écriture forcée sur le disque) : une coupure de
  courant ne laisse jamais un fichier à moitié écrit.
- Un fichier illisible au démarrage est mis de côté (`.illisible`), noté dans le journal,
  et remplacé par la dernière copie valide ou les valeurs par défaut. Jamais de plantage.
- Historique en ajout seulement (une ligne JSON par événement) ; une ligne coupée en fin
  de fichier est ignorée.

### Secrets

- Mot de passe de la messagerie, code de protection (empreinte), vérificateur SRP :
  chiffrés par Windows (DPAPI, portée machine) ; jamais dans un journal, un rapport ou une
  copie de fichier.
- Copies des fichiers de configuration : chaque valeur sensible remplacée par « •••• » et
  une empreinte HMAC-SHA-256 calculée avec une clé propre au poste (chiffrée DPAPI), avant
  d'être écrite.

## À compléter

Référence : cahier des charges, sections 3, 4, 6, 7, 9, 10, 11, 13, 15 et 16 ;
`docs/architecture/protocole.md` ; `docs/architecture/canal-local.md` ;
`knowledge/fichiers-almapro.md` ; `knowledge/schema.json` ;
`docs/architecture/arbitrages-etape-0.md`. Les parties « Décidé » ci-dessus l’emportent.
Les décisions du 21 décembre 2026 sont reportées ci-dessous.

Les exemples JSON ci-dessous illustrent la forme. Horodatage : ISO 8601 avec décalage,
à la seconde. Empreinte SHA-256 : 64 caractères hexadécimaux en minuscules. Octets :
Base64 standard avec remplissage (RFC 4648, §4). `schema` : entier `1`.
Les textes montrés à l’utilisateur ne sont pas stockés : chaque poste les reconstruit
depuis `Vigie.Texts` à partir du code et du niveau.

### Règles communes d’écriture

- UTF-8. Un fichier JSON illisible, trop grand, ou hors schéma au démarrage : mis de
  côté sous le même nom suivi de `.illisible`, noté dans le journal technique, puis
  remplacé par la dernière copie valide ou les valeurs par défaut. Jamais de plantage.
- Écriture atomique : fichier temporaire du même dossier, suffixe `.vigie-tmp`, puis
  remplacement (`File.Replace` ou `MoveFileEx` avec écriture forcée). Une coupure ne
  laisse jamais un fichier à moitié écrit. Un `.vigie-tmp` resté après une coupure est
  supprimé au démarrage, jamais chargé.
- Dernière copie valide : `etat.json.bak`, produite à chaque écriture réussie par le
  paramètre de sauvegarde de `File.Replace`. Même règle pour `rapports-registre.json`.
- Historique : ajout seulement, une ligne JSON par événement. Une ligne coupée en fin
  de fichier est ignorée. Une ligne illisible au milieu d’un `.jsonl` est ignorée et
  notée ; les autres lignes sont lues ; le fichier n’est pas mis de côté.
- Aucun secret en clair, aucune donnée patient, aucune phrase de recherche, aucun
  contenu de dossier interdit (`knowledge/fichiers-almapro.md`, section 12).
- `uninstall.ini` n’est jamais copié dans `copies\`.
- Tailles maximales : `etat.json` 1 Mo ; un fichier de `resultats\` 1 Mo ; une ligne
  d’historique 8 Ko ; `rapports-registre.json` 2 Mo. Au-delà : écriture refusée et
  notée ; à la lecture, fichier mis de côté `.illisible`.
- Unités binaires : 1 Mo = 1 048 576 octets, 1 Ko = 1 024 octets. 100 Mo =
  104 857 600 octets. Le seuil de 90 % porte sur 104 857 600 octets. Journaux : 10 Mo,
  rotation par fichiers de 1 Mo. Copies : 20 Mo.
- Noms des rôles : `serveur`, `posteCabinet`, `posteADistance`, `posteAccesDistant`,
  `posteUnique`.
- Fuseau du cabinet : identifiant de fuseau Windows, jamais `UTC+04:00`.
- Moment calme : 15 minutes sans clavier ni souris.
- Niveau `sansObjet` : toujours affiché « Ne concerne pas ce poste ».
- `schema` : entier, `1`. Il augmente seulement pour un changement incompatible ;
  Vigie sait lire la version précédente et la convertit.

Les rapports dans `Documents\Vigie\Rapports` et `rapports-registre.json` sont à part
du budget de 100 Mo (section 3 et section 10).

Le relevé de mémoire, de processeur et de taille des données n’est pas écrit dans
`etat.json`. Il reste en mémoire du service et se lit par `etat.lire`. La taille
des données réutilise la mesure de `BudgetDonnees` (registre des rapports exclu).

### `etat.json`

Un seul fichier par poste. Il porte les réglages, le rôle, l’appairage, la fenêtre
d’appairage et les dates des tâches de fond. Les secrets n’y figurent que par
référence. Chaque secret est un fichier `ProgramData\Vigie\secrets\<reference>.bin`,
dossier réservé au compte Système (pas aux Administrateurs). Chaque secret est chiffré
avec une entropie propre à son usage.

```json
{
  "schema": 1,
  "role": "posteCabinet",
  "roleDetecte": "posteCabinet",
  "horsDuCabinet": false,
  "nomPoste": "Accueil",
  "modeAffichage": "simple",
  "nePasDeranger": false,
  "serveurAussiPosteDeTravail": null,
  "cabinet": {
    "nomCabinet": "Cabinet des Lilas",
    "identifiantCabinet": "LILAS-7F3A",
    "fuseau": "Mauritius Standard Time",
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
      "problemeResolu": false,
      "destinataires": [],
      "serveurEnvoi": null,
      "port": null,
      "utilisateur": null
    },
    "dossierSauvegardeAlmapro": null,
    "conservationRapportsMois": 12
  },
  "appairage": {
    "relie": true,
    "nomWindowsServeur": "SERVEUR-CAB",
    "adresseServeur": "100.64.1.2",
    "empreinteAutorite": "<empreinte>",
    "empreinteCertificatPoste": "<empreinte>",
    "finCertificatPoste": "2031-12-04T00:00:00+04:00"
  },
  "fenetreAppairage": {
    "ouverte": false,
    "fin": null,
    "essais": 0
  },
  "secrets": {
    "motDePasseMessagerie": { "present": false, "reference": null },
    "codeProtection": {
      "actif": false,
      "detenteur": null,
      "iterations": 600000,
      "reparationsSimplesProtegees": false,
      "referenceEmpreinte": null
    },
    "verificateurSrp": { "present": false, "reference": null },
    "cleHmacCopies": { "present": true, "reference": "<référence DPAPI>" },
    "codeCabinet": { "present": false, "reference": null }
  },
  "protection": {
    "echecs": 0,
    "attenteJusqua": null,
    "reinitialisationDemandeeLe": null
  },
  "taches": {
    "controlesLegers": { "derniereReussite": null },
    "controlesLourds": { "derniereReussite": null },
    "pannesConnues": { "derniereReussite": null },
    "mesureTailles": { "derniereReussite": null },
    "miseAJour": { "derniereReussite": null },
    "copiesConfiguration": { "derniereReussite": null },
    "reveilProgramme": { "derniereReussite": null },
    "extinctionProgrammee": { "derniereReussite": null }
  },
  "derniereVersionAlmaproServeur": null,
  "dernierServeurHeureNtp": null,
  "derniereVersionAlmaproNtp": null,
  "planReseau": { "appareils": [] },
  "service": { "arretPropre": false },
  "verificationInstallation": {
    "ok": true,
    "horodatage": "2026-12-04T16:42:07+04:00",
    "points": [
      { "cle": "verif.veille", "niveau": "enOrdre" }
    ]
  }
}
```

Précisions :

- `role` : `serveur`, `posteCabinet`, `posteADistance`, `posteUnique`,
  `posteAccesDistant` (mêmes valeurs que `canal-local.md`). Un rôle ne change jamais
  tout seul.
- `horsDuCabinet` : vrai seulement pour un portable déjà relié, rôle inchangé
  « Poste du cabinet ».
- `cabinet` : mêmes champs que `reglages` de `protocole.md`. Sur un client, c’est la
  dernière copie reçue du serveur. Les réglages de portée « Poste » restent à la racine.
- `appairage.adresseServeur` : hôte ou adresse IP du serveur (sans port), enregistrée
  après une connexion réussie ; obligatoire pour un `posteADistance` (pas de découverte
  UDP). `nomWindowsServeur` reste le nom Windows du serveur.
- `fenetreAppairage` : heure de fin et nombre d’essais gardés sur le disque. Un
  redémarrage ne rouvre pas une fenêtre close et ne remet pas le compteur à zéro.
  5 essais par fenêtre. Sur un client, un poste unique ou un poste en accès distant :
  fenêtre toujours close.
- `secrets.*.reference` : nom interne du blob DPAPI, jamais le secret. Le code de
  protection n’est jamais stocké : seulement l’empreinte PBKDF2-SHA256 (600 000
  itérations), chiffrée DPAPI. Le vérificateur SRP n’existe que sur le serveur.
  Le mot de passe de messagerie n’existe que sur le serveur, et sur un poste d’alerte
  seulement si le relais est activé.
- `codeCabinet` : chiffré DPAPI (portée machine) en plus du vérificateur SRP, sur le
  serveur seulement, pour qu’un administrateur puisse le consulter.
- `taches.*.derniereReussite` : date de la dernière exécution réussie, pour rattraper
  au démarrage suivant. L’extinction manquée n’est jamais rattrapée ; sa date sert
  seulement à l’historique.
- `derniereVersionAlmaproServeur` : dernière version connue du serveur, pour ALM-14
  d’un portable hors du cabinet.
- `dernierServeurHeureNtp` : nom du dernier serveur d’heure non vide vu (TEL-02).
- `derniereVersionAlmaproNtp` : version d’AlmaPro associée à ce nom. Absente sur un ancien fichier ; alors TEL-02 ne conclut pas « effacé ».
- `service` : absent au premier démarrage (ce n’est pas un plantage). Ensuite
  `arretPropre` vaut `false` tant que le service tourne, et `true` après un arrêt
  ou un arrêt du système notifié. Au démarrage suivant, `arretPropre` à `false`
  est noté dans l’historique (`service.demarrage`, résultat `echec`).
  Ce n’est pas un secret.
- `verificationInstallation` : résultat de la dernière vérification d’installation
  (démarrage du service et une fois par jour). `ok` vrai si aucun point n’est
  `probleme`. `points[].cle` : clé de `Vigie.Texts`. `points[].niveau` : valeur
  du schéma (`enOrdre`, `information`, `probleme`, `sansObjet`). Absent tant
  qu’aucune vérification n’a été faite.
- `planReseau` :
  `{"appareils":[{"adresseMaterielle":"…","nom":"Imprimante accueil","masque":false,"position":{"x":3,"y":1}}]}`.
  Clé : adresse matérielle. Position en cases de grille. 200 appareils au plus.
- `conservationRapportsMois` : 12 par défaut, réglable (section 10).

Champs interdits dans `etat.json` : code cabinet en clair, code de protection, code de
secours, mot de passe, clé HMAC en clair, `codeBcb`, `noAdeli`, `proxy/login`,
`proxy/password`, tout `psc/*`, phrase de recherche, donnée patient.

### Une ligne d’historique (`historique\AAAA-MM.jsonl`)

Une ligne = un objet JSON, sans retour à la ligne interne. Fichier du mois civil
dans le fuseau du cabinet. Conservation : 12 mois. L’historique des 12 derniers mois
n’est jamais effacé pour faire de la place.

```json
{
  "heure": "2026-12-04T16:42:07+04:00",
  "nomPoste": "Accueil",
  "compteWindows": "Dr Martin",
  "origineNomPoste": "Accueil",
  "cible": "Accueil",
  "genre": "reparation",
  "action": "net.set_private",
  "resultat": "fait",
  "annulee": false,
  "etatAvant": { "profilReseau": "Public" },
  "raison": null
}
```

- `genre`, liste fermée : `reparation`, `annulation`, `verification`, `reglage`,
  `extinction`, `alerte`, `protection`, `tache`, `miseAJour`, `fichier`, `role`,
  `appairage`, `service`, `rapport`.
- `action` de réparation : identifiant stable de la section 9, ou
  `power.shutdown_clean`, ou `config.save_file`. Hors section 9 : le `type` du
  canal local ou du protocole qui l’a déclenchée (`reglage.cabinet`,
  `tache.lancer`, `poste.retirer`…), plus `extinction.programmee`,
  `protection.echec`, `protection.alerte`, `service.demarrage`,
  `miseAJour.installee`.
- `resultat`, liste fermée : `fait`, `echec`, `refuse`, `annule`, `sansEffet`.
- `etatAvant` : objet des seules valeurs techniques nécessaires à l’annulation.
  Absent ou `null` si l’action n’est pas réversible. Jamais un fichier entier,
  jamais un secret. Pour `dmp.set_time_server` : anciennes valeurs de `ntp`
  seulement. Pour `net.wifi_autoconnect` : ancien `connectionMode` seulement.
  Pour `config.save_file` : référence de la copie masquée, pas le contenu.
- `raison` d’extinction : les mêmes valeurs que `extinction.retour` du protocole
  (`sessionSansIcone`, `almaproAttendReponse`, `almaproNonFerme`,
  `programmeOuvert`, `arretBloque`, `pasCeSoir`, `reporte`). Si un programme
  reste ouvert : nom du programme seulement, jamais le nom d’un document.
- `compteWindows` : nom de la session. Masqué à l’affichage du rapport si le
  réglage du cabinet le demande. Jamais un autre compte.
- Vérification lancée à la main : `compteWindows`, `origineNomPoste`, `cible`,
  `heure`.
- Échec du code de protection : une ligne d’historique, `action` =
  `protection.echec`, jamais le code saisi. Après 10 échecs : une ligne d’alerte,
  `action` = `protection.alerte`.
- Alerte : poste, constat technique déjà autorisé, heure. Pas d’adresse IP, pas
  de description du réseau, pas de pièce jointe.
- Changement de `MedicalProject.ini` : une ligne d’historique, sans clé hors
  liste blanche.

Jamais dans une ligne : donnée patient, code cabinet, code de protection, mot de
passe, phrase de recherche, chemin de détection Defender, titre d’impression,
adresse d’une liaison MySQL venue d’Internet, contenu de `uninstall.ini`.

« Résumés compacts » (section 3) : la même ligne JSON, réduite aux champs utiles
(aucun texte, aucun détail technique superflu). Pas de second format.

Historique de plus de 12 mois : effacé à l’échéance, au moment calme, même sous le
budget.

### Un résultat de contrôle (`resultats\`)

Un dossier par poste. `dernier.json` = dernier résultat de chaque contrôle
(source de l’affichage). `AAAA-MM-JJ.jsonl` = une ligne seulement quand le
niveau d’un contrôle change (pas toutes les 15 minutes). Ce sont ces fichiers
datés qui partent après 30 jours si le budget l’exige.

Le résultat stocké est la source de l’affichage et du rapport. L’écran et le
rapport reconstruisent le constat, le pourquoi, les étapes, l’action et le lien
depuis `Vigie.Texts` et le catalogue. Ils n’inventent pas un autre niveau.

```json
{
  "code": "NET-07",
  "niveau": "probleme",
  "mesureLe": "2026-12-04T16:42:07+04:00",
  "contexte": "service",
  "aVerifierSurLePoste": false,
  "nomPoste": "Accueil",
  "details": { "portMysql": 3306 }
}
```

- `code` : code du catalogue (ALM-01 … CAB-12) ou identifiant d’une panne connue.
- `niveau` : `enOrdre`, `information`, `aSurveiller`, `probleme`, `nonVerifie`,
  `sansObjet`, `aVerifierSurLePoste`. Correspondance d’affichage :
  En ordre, Information, À surveiller, Problème, Non vérifié, Ne concerne pas ce
  poste, À vérifier sur le poste lui-même. `nonVerifie` n’est jamais compté comme
  réussi.
- `mesureLe` : date de la mesure, affichée à l’écran et dans le rapport. Une
  mesure de plus de 7 jours est signalée comme ancienne.
- `contexte` : `service` ou `session`.
- `aVerifierSurLePoste` : vrai pour NET-08 et CAR-10 lancés à distance.
- `details` : valeurs techniques déjà autorisées (liste blanche, tailles, dates,
  versions, états de service). Jamais un fichier entier, jamais un secret, jamais
  un chemin de détection Defender, jamais le titre d’un document d’impression,
  jamais un nom de fichier de `imageexterne`, jamais `datadir` autrement que par
  la taille totale.

Même forme que `resultats.controles` de `protocole.md`, plus `mesureLe`,
`contexte` et `nomPoste`. Un résultat hors schéma n’est pas affiché comme
« En ordre » : il devient « Non vérifié ».

Les fichiers datés de plus de 30 jours partent en premier quand le budget l’exige
(Décidé). Ceux de 30 jours ou moins restent tant que l’ordre d’effacement n’a
pas épuisé journaux et copies. Si le plafond est encore dépassé après l’ordre
d’effacement : Vigie ne garde plus que `dernier.json` pour chaque poste (plus de
fichiers datés), garde tout l’historique de 12 mois, et affiche l’Information
une fois. Il n’efface jamais l’historique de moins de 12 mois.

### `rapports-registre.json`

Tenu sur le poste qui crée le rapport et sur le serveur. Gardé 12 mois comme les
rapports. Le registre du serveur suffit si le poste a été réinstallé. La
vérification compare l’identifiant et l’empreinte au registre, pas à la copie
de `Documents\Vigie\Rapports`.

```json
{
  "schema": 1,
  "rapports": [
    {
      "identifiant": "VG-20261204-164207-LILAS7F3A",
      "empreinteHtml": "<64 caractères hexadécimaux>",
      "empreintePdf": null,
      "heure": "2026-12-04T16:42:07+04:00",
      "portee": "cabinet",
      "formats": ["html", "pdf"],
      "signe": true,
      "nomPoste": "SERVEUR-CAB"
    }
  ]
}
```

- `identifiant` : `VG-` + date et heure à la seconde + identifiant du cabinet
  sans tiret (exemple de la section 16 : `VG-20261204-164207-LILAS7F3A`).
- `empreinteHtml` : empreinte des octets UTF-8 du HTML sans la dernière ligne
  de signature. `empreintePdf` : SHA-256 des octets du PDF, `null` tant que le
  PDF n’existe pas. Vérifier un PDF compare ses octets à `empreintePdf`, un HTML
  à `empreinteHtml`.
- `heure` : heure du poste qui génère le rapport.
- `portee` : `cabinet`, `cePoste`, `autrePoste`.
- `formats` : `html`, `pdf`, ou les deux.
- `signe` : faux si le serveur était injoignable (« non signé »).
- Entrée de plus de 12 mois (ou de la durée réglée) : retirée du registre.
  Le fichier du rapport dans Documents suit la même durée.

Le HTML et le PDF eux-mêmes ne sont pas dans `ProgramData\Vigie`.

### Faits collectés

Liste fermée. Un fait issu d’un fichier d’AlmaPro ne reprend que les clés de
`knowledge/fichiers-almapro.md`. Un fait hors liste est ignoré : rien n’est
enregistré, rien n’est envoyé.

Deux usages :

1. **Moteur des pannes connues** (section 11 et `knowledge/schema.json`) : faits
   évalués sur le poste. Ils ne voyagent pas tous vers le serveur.
2. **Contrôles croisés et vue d’ensemble** : sous-ensemble envoyé au serveur,
   identique à la liste « Faits envoyés au serveur » de `protocole.md`.

#### Faits du moteur des pannes connues

Liste fermée de la section 11, reprise par `knowledge/schema.json` :

| Fait | Contenu autorisé | Interdit |
| --- | --- | --- |
| `windows.edition` | Édition de Windows (Famille, Pro…) | — |
| `windows.version` | Version de Windows | — |
| `windows.build` | Numéro de build | — |
| `windows.updates` | `{"installees":[{"kb":"KB5048667","date":"2026-12-10"}],"enAttente":2,"redemarrageEnAttente":true}` ; mises à jour installées depuis 90 jours | Chemins de fichiers, noms de documents |
| `almapro.version` | Version lue dans `almaver.ini`, à défaut `MedicalProject.ini` `VERSION` | Toute autre clé de ces fichiers |
| `apps.installed` | Tous les logiciels déclarés à Windows (nom affiché, éditeur, version), **sur le poste seulement** | Jamais envoyés au serveur, jamais dans le rapport, sauf le nom d’un logiciel cité par une panne connue qui s’applique |
| `defender.detections` | Nom de la menace et date | Chemin du fichier (peut contenir un nom de patient) |
| `file.exists` | Présence d’un fichier dont `arg` est dans la liste fermée de `knowledge/schema.json` | Contenu du fichier ; tout chemin hors liste |
| `file.version` | Version d’un fichier dont `arg` est dans la même liste fermée | Contenu ; tout chemin hors liste |
| `service.state` | État d’un service de la liste fermée : `mysql`, `carteAPuce`, `detectionCarte`, `impression`, `heure`, `filezilla`, `tailscale`, `defender` | Tout autre nom. Un nouveau service exige d’abord un contrôle du catalogue qui s’en sert |
| `check.<CODE>` | Niveau du contrôle ALM, TEL, NET, TSN, SEC, BPR, SAV, SYS, CAR, BCB ou CAB | Texte affiché |
| `cabinet.timezone` | Fuseau du cabinet (identifiant Windows) | — |
| `role` | Rôle du poste | — |

`file.exists` et `file.version` : `arg` pris dans la liste fermée de chemins
(jetons `<AlmaPro>`, `<BCB>`, `<ProgramFiles>`…) tenue dans `knowledge/schema.json`.
Un fichier de pannes connues ne peut pas faire sonder un chemin quelconque.

#### Faits envoyés au serveur

Même liste fermée que `protocole.md`. Recopiée ici pour le stockage local : le
serveur n’enregistre que ces clés.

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

CAB-06 s’appuie sur la date du dernier `presence`, sans fait supplémentaire.
CAB-10 compare les adresses déjà reçues.

#### Faits locaux tirés des fichiers d’AlmaPro

Collectés sur le poste pour les contrôles. Internes à `Vigie.Checks`, sans clé
de fait stockée. Ils n’apparaissent que dans `details` des résultats, en liste
blanche. Seuls ceux de la liste d’envoi quittent le poste.

| Fait | Clé ou lecture autorisée | Fichier |
| --- | --- | --- |
| `almapro.medicalproject.version` | `ALMAPRO` `VERSION` | `MedicalProject.ini` |
| `almapro.servername` | `CHEMIN` `SERVERNAME` | `MedicalProject.ini` |
| `almapro.cheminReseau` | `CHEMIN_RESEAU` | `MedicalProject.ini` |
| `almapro.nomPartageDisque` | `NOM_PARTAGE_DISQUE_SERVEUR` | `MedicalProject.ini` |
| `almapro.repAlmaproPartage` | `REP_ALMAPRO_PARTAGE` | `MedicalProject.ini` |
| `almapro.repBdmedPartage` | `REP_BDMED_PARTAGE` | `MedicalProject.ini` |
| `almapro.sauvegardePath` | `Sauvegarde` `Path` (serveur ; chemin abrégé dans le rapport) | `MedicalProject.ini` |
| `almapro.reconnexionAutomatique` | `ACCES_DISTANT` `RECONNEXION_AUTOMATIQUE` | `MedicalProject.ini` |
| `almapro.dmpNiveauErreur` | `DMP` `NIVEAUERREUR` | `MedicalProject.ini` |
| `almapro.almaver.version` | `ALMAPRO` `VERSION` | `almaver.ini` |
| `almapro.annuaire.dateMaj` | `ANNUAIRE` `DATEMAJ` | `annuaire.ini` |
| `almapro.annuaire.periode` | `ANNUAIRE` `PERIODEMAJJOUR` | `annuaire.ini` |
| `almapro.dmpDumpPath` | `DmpFrameDumpPath` (sert seulement à interdire le dossier) | `dmpconnect_params.ini` |
| `almapro.cheminMed` | `ConfigBCB` `CheminMED` | `paramprescription.ini` |
| `icanopee.ntp.server`, `icanopee.ntp.port` | `config/ntp/server`, `config/ntp/port` | `config.xml` |
| `icanopee.log.json`, `icanopee.log.dmp` | `config/service/log_level`, `config/dmpconnect/log_level` | `config.xml` |
| `icanopee.transactionDump` | `transactionDumpDirectory` (dossier interdit) | `config.xml` |
| `icanopee.proxy.server`, `icanopee.proxy.port` | `config/proxy/server`, `config/proxy/port` | `config.xml` |
| `mysql.port` | `mysqld` `port` | `my.ini` |
| `mysql.datadirTaille` | taille totale de `datadir`, aucun fichier ouvert, `datadir` non envoyé | `my.ini` |
| `mysql.bindAddress` | `bind-address` | `my.ini` |
| `icanopee.composants` | `Product Name`, `Product Version`, `Product Configuration`, `Product Hash`, `Product Architecture` | `.versinfo` |
| `galss.sedica` | `NbLecteur`, `Mode`, `TypeLecteur`, `NumCoupleur`, `NomRessource` | `sedica.ini` |
| `galss.canaux` | clés listées de `galss.ini` | `galss.ini` |
| `almapro.fonctionsEssai` | couples section/clé à valeur vraie | `alma_params.ini` |
| `sauvegarde.module.date`, `sauvegarde.module.version` | `version.txt` | module autonome |
| `sauvegarde.module.sauvegardeTxtDate` | date de modification seulement | `sauvegarde.txt` |
| `bcb.dateExpiration`, `bcb.dateMaj`, `bcb.dateFichiers`, `bcb.versionDll`, `bcb.typeAbonnement`, `bcb.cheminCtree`, `bcb.generatedTime`, `bcb.erreurConnexion` | champs autorisés de `bcbVersions.bin` | BCB |
| `bcb.paquet.versionDate`, `bcb.paquet.description`, `bcb.paquet.tailles` | `versionDate`, `updateDescription`, `downloadedSize`, `fileSize`, `fileToLaunch` | `update_<n>.act` |
| `almapro.config.duplicateKey` | clé en double, première valeur gardée | tout `.ini` lu |
| `almapro.fichier.absent`, `almapro.fichier.illisible` | fichier absent, verrouillé ou illisible | tout fichier lu |
| `uninstall.listeReference` | lignes `Q0` des `.exe`, `.dll`, `.ocx` de `<AlmaPro>` seulement | `uninstall.ini` |
| `uninstall.mysqlIni` | chemin `my.ini` des lignes `N0` | `uninstall.ini` |

`api_lec.ini` : aucun fait tant que le fichier n’a pas été vu (point 1 de la
section 18). En attendant, la partie concernée de CAR-08 rend « Non vérifié ».

#### Jamais collectés, jamais stockés, jamais envoyés

- `codeBcb`, `noAdeli`
- `proxy/login`, `proxy/password`, tout `psc/*`
- `PREFERENCE_*`, `ePrescription`, `CONFIG` de `MedicalProject.ini`
- contenu de `uninstall.ini` hors lignes autorisées ; nom de session tiré de ce fichier
- noms de fichiers de `imageexterne` ; contenu de `exportalma`, `DUMP`, `TraceDMP`,
  `TransactionJS`, `datadir`
- `FileZilla Server.xml` et journaux FileZilla
- `pbcb.inf`, `inca.xml`, journaux de BCBUpdate (le nom du journal donne seulement
  une date)
- `sauvegarde.txt` interprété ; fichier `.wx` du module de sauvegarde
- `paramalma.ini`, `ClearMed.ini`, `majalmarecente.ini`, `AlmaPro2018.ini`
- titres, propriétaires ou contenu des documents d’impression
- contenu d’une carte Vitale ou CPS, code PIN
- clé Wi-Fi
- adresses des liaisons MySQL venues d’Internet (seulement un nombre et une date)
- code cabinet, code de protection, code de secours, mot de passe de messagerie
- phrase tapée dans « Décrivez ce qui ne va pas »
- chemins et noms de fichiers des journaux Windows et des détections Defender

### Cas de test du stockage

Pas de code à cette étape. Chaque cas décrit l’entrée, le résultat attendu, et
l’échec lorsqu’il y en a un. Les essais se feront au jalon 1.

#### Écriture sûre

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Écriture nominale de `etat.json` | Réglage modifié, disque disponible | Fichier temporaire du même dossier, remplacement atomique, relecture identique |
| Coupure pendant l’écriture | Courant coupé après le temporaire, avant le remplacement | Au redémarrage : ancien `etat.json` intact, ou nouveau fichier complet ; jamais un JSON tronqué utilisé |
| Coupure pendant le remplacement | Courant coupé pendant `File.Replace` / `MoveFileEx` | Au redémarrage : un fichier complet et lisible ; l’autre mis de côté s’il est illisible |
| Temporaire orphelin | Fichier `.vigie-tmp` resté après une coupure | Supprimé au démarrage ; jamais chargé comme état |
| Dernière copie valide | `etat.json` illisible, `etat.json.bak` lisible | `etat.json` mis de côté `.illisible` ; état repris depuis `.bak` |
| Disque plein à l’écriture de `etat.json` | Plus de place pour le temporaire | Ancien fichier conservé ; échec noté dans le journal ; pas de plantage ; pas de fichier à moitié écrit |
| Disque plein à l’ajout d’historique | Plus de place pour une ligne | Ligne non écrite ; historique déjà présent intact ; échec noté |
| Disque plein pendant un résultat | Écriture de `resultats\` impossible | Contrôle : « Non vérifié » plutôt qu’un faux « En ordre » ; ancien résultat conservé s’il existe |

#### Fichiers illisibles

| Cas | Entrée | Attendu |
| --- | --- | --- |
| `etat.json` corrompu au démarrage | JSON tronqué ou octets invalides | Fichier renommé `etat.json.illisible` ; journal technique ; dernière copie valide ou valeurs par défaut ; service démarré |
| `etat.json` hors schéma | Champ obligatoire absent, `role` inconnu | Même traitement `.illisible` |
| `rapports-registre.json` illisible | JSON invalide | `rapports-registre.json.illisible` ; registre vide ou dernière copie valide ; les rapports de Documents ne sont pas effacés |
| Résultat de contrôle illisible | Fichier de `resultats\` corrompu | Mis de côté `.illisible` ; le contrôle est relancé ; affichage « Non vérifié » en attendant |
| Copie de configuration illisible | Fichier de `copies\` corrompu | Mis de côté ; la copie la plus récente encore lisible reste |
| Secret en clair dans `etat.json` | Champ `motDePasse` ou code en clair ajouté à la main | Fichier refusé au chargement ; `.illisible` ; secret jamais journalisé |
| Droits trop larges | `ProgramData\Vigie` lisible par un utilisateur | Vérification de l’installation en échec ; rien n’est chargé depuis un dossier modifiable par un utilisateur |

#### Historique `.jsonl`

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Ligne nominale | Objet JSON complet, fin de ligne | Ligne lue |
| Ligne tronquée en fin de fichier | Dernière ligne sans fin d’objet, coupure pendant l’ajout | Ligne ignorée ; les lignes précédentes restent ; pas de plantage |
| Ligne du milieu illisible | Une ligne corrompue entre deux lignes valides | Cette ligne ignorée et notée ; les autres lues ; fichier non mis de côté |
| Ligne avec secret | Ligne contenant un mot de passe ou un code | Ligne refusée à l’écriture ; rien d’écrit |
| Ligne avec phrase de recherche | Champ contenant la phrase tapée | Refus d’écriture |
| Fichier du mois absent | Premier événement du mois | Fichier `AAAA-MM.jsonl` créé |
| Historique de plus de 12 mois | Fichier d’un mois hors fenêtre | Effacé à l’échéance, au moment calme, même sous le budget |

#### Budget de 100 Mo

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Sous le seuil | Taille totale sous 90 % de 104 857 600 octets | Aucun effacement |
| Seuil atteint | Taille à 90 % | Effacement dans l’ordre : journaux techniques les plus anciens, puis copies les plus anciennes (la plus récente de chaque fichier gardée), puis résultats de plus de 30 jours |
| Journaux déjà au minimum | Seuil encore dépassé, journaux déjà réduits | Passage aux copies, puis aux résultats de plus de 30 jours |
| Copies : dernière version | Plusieurs versions d’un même fichier | La plus récente n’est jamais effacée |
| Copies au-delà de 20 versions | 21e copie d’un fichier | La plus ancienne part ; 20 versions au plus |
| Résultats de moins de 30 jours | Seuil encore dépassé, plus de journaux ni de copies effaçables | Fichiers datés de moins de 30 jours encore présents ; si le plafond reste dépassé : seulement `dernier.json` par poste, historique de 12 mois gardé, Information une fois |
| Historique de 12 mois | Seuil dépassé, historique volumineux | Historique intact ; Information si les 12 mois ne tiennent plus ; jamais effacé pour faire de la place |
| Contrôle du budget | Écriture d’historique, puis moment calme quotidien | Le contrôle a lieu à ces deux moments (Décidé) |
| Rapports hors budget | `Documents\Vigie\Rapports` et `rapports-registre.json` volumineux | Ils n’entrent pas dans les 100 Mo |
| Journaux au-delà de 10 Mo | Journaux techniques | Rotation par fichiers de 1 Mo ; plafond 10 Mo |

#### Faits et confidentialité

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Fait hors liste d’envoi | Client qui envoie `codeBcb` | Clé ignorée ; rien d’enregistré sur le serveur |
| Clé hors liste blanche | Lecture de `PREFERENCE_*` | Absente des faits, du journal, du résultat, du rapport |
| `uninstall.ini` | Fichier réel anonymisé | Seules les lignes autorisées ; fichier jamais copié dans `copies\` |
| Copie de `config.xml` | Fichier avec `proxy/password` | Copie avec « •••• » et empreinte HMAC ; valeur absente |
| Détection Defender | Menace avec chemin | Nom et date seulement |
| Impression | File avec documents | Nombre, âge, état ; jamais le titre |
| Liaison MySQL Internet | Connexion vue | Nombre et date ; jamais l’adresse |
| `bcbVersions.bin` | Fichier synthétique | `codeBcb` et `noAdeli` sautés, jamais gardés |
| `file.exists` hors liste | Panne connue avec un chemin absent de `knowledge/schema.json` | Entrée refusée par le schéma ; aucun sondage |
| `service.state` hors liste | `arg` = un service hors liste fermée | Fait ignoré |
| `apps.installed` | Liste complète des logiciels | Reste sur le poste ; absente du serveur et du rapport, sauf nom cité par une panne connue qui s’applique |

#### Registre des rapports

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Rapport créé | HTML signé | Entrée avec identifiant, empreinte, date ; conservation 12 mois |
| PDF du même rapport | Même identifiant | `empreintePdf` propre, distincte de `empreinteHtml` ; `null` tant que le PDF n’existe pas |
| PDF modifié | PDF dont un octet a changé | Comparaison à `empreintePdf` : rapport modifié |
| Rapport modifié | HTML dont un octet a changé | « Ce rapport a été modifié après sa création » |
| Serveur injoignable | Rapport créé sur un client | `signe` = faux ; « non signé » |
| Poste réinstallé | Registre local absent | Vérification possible avec le registre du serveur |
| Entrée de plus de 12 mois | Date hors conservation | Retirée du registre |
