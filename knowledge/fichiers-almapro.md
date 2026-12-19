# Fichiers d'AlmaPro lus par Vigie

Définition unique de ce que Vigie lit dans les fichiers d'AlmaPro, et comment. Établie
d'après de vrais fichiers d'une installation AlmaPro 4.4.1.3 (5 et 6 décembre 2026), copiés et
anonymisés dans `tests/fixtures/almapro/` ; les points encore incertains renvoient à la
section 18 du cahier des charges (points à valider). Toute lecture d'un fichier d'AlmaPro
passe par le lecteur décrit ici (`Vigie.Core`, classe `AlmaProIniReader` ou équivalent),
jamais par une lecture ad hoc dans un contrôle.

## 1. Règles communes

- **Lecture seule**, en partage complet (lecture, écriture et suppression autorisées aux
  autres), fichier refermé aussitôt. Vigie n'écrit dans ces fichiers que par l'éditeur
  protégé (section 13 du cahier des charges), à la main de l'utilisateur.
- **Taille maximale** : 64 Ko pour un .ini, 5 Mo pour `uninstall.ini`. Au-delà : « Non
  vérifié », jamais de lecture partielle interprétée.
- **Encodage** : BOM UTF-8 présent → UTF-8 ; sinon UTF-8 strict s'il est valide ; sinon
  Windows-1252. Les .ini d'AlmaPro vus sont en ASCII, `uninstall.ini` est en UTF-8 sans BOM.
  L'éditeur protégé réenregistre dans l'encodage et avec les fins de ligne d'origine.
- **Fins de ligne** : CRLF attendu, LF accepté, dernière ligne sans fin de ligne acceptée
  (`dmpconnect_params.ini` n'en a pas).
- **Nom de fichier** : casse ignorée (`paramprescription.INI` existe sous cette forme).
- **Syntaxe** : `[SECTION]` puis `CLE=VALEUR`. Sections et clés insensibles à la casse ;
  espaces autour du nom et de la valeur retirés ; lignes vides ou faites seulement d'espaces ignorées ;
  lignes commençant par `;` ignorées (et par `#` dans `my.ini`). Des clés peuvent précéder toute section (section sans nom).
- **Clé en double** : la première valeur est gardée, comme le fait Windows ; le double est
  remonté comme fait (`almapro.config.duplicateKey`) pour le détail du contrôle concerné.
- **Booléens** : `TRUE`/`FALSE`, `1`/`0`, sans tenir compte de la casse. Toute autre valeur
  = inconnue (le contrôle concerné rend « Non vérifié »).
- **Liste blanche** : le lecteur ne renvoie que les clés listées dans ce document. Les autres
  (préférences de l'utilisateur, éventuels identifiants) ne sortent jamais du lecteur : ni
  journal, ni fait, ni rapport, ni message d'erreur.
- **Erreur** (fichier absent, verrouillé, illisible) : fait « absent » ou « illisible »,
  jamais d'exception qui remonte au contrôle.

## 2. Dossier d'installation d'AlmaPro

1. Registre : `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AlmaProWD`,
   valeur `InstallLocation` (chercher aussi sous `WOW6432Node`, l'installateur WinDev pouvant
   être 32 bits).
2. Sinon `C:\almapro`.

Dans la suite, `<AlmaPro>` désigne ce dossier.

## 3. `C:\Windows\MedicalProject.ini`

Configuration réseau et version d'AlmaPro sur ce poste (manuel 2.20.8). Le manuel l'écrit
aussi `medicalprojet.ini` (2.4.2) : si `MedicalProject.ini` est absent et que
`medicalprojet.ini` existe, le lire et le signaler dans le détail d'ALM-07.

| Section | Clé | Exemple réel | Sens | Utilisé par |
| --- | --- | --- | --- | --- |
| `ALMAPRO` | `VERSION` | `4.4.1.3` | Version d'AlmaPro (section 6) | ALM-07, TEL-03, CAB-02 |
| `CHEMIN` | `SERVERNAME` | `100.64.12.34` | Serveur AlmaPro : adresse du cabinet, adresse Tailscale ou nom (section 4) | rôle, NET-06, NET-07, NET-09, TSN-07, CAB-03, CAB-05 |
| `CHEMIN` | `CHEMIN_RESEAU` | `\\100.64.12.34\almapro` | Chemin réseau du dossier AlmaPro du serveur | NET-08 (chemin testé tel quel) |
| `CHEMIN` | `NOM_PARTAGE_DISQUE_SERVEUR` | `C` | Lettre du disque partagé du serveur (sens à confirmer, point 29) | détail seulement |
| `CHEMIN` | `REP_ALMAPRO_PARTAGE` | `TRUE` | AlmaPro utilise le dossier AlmaPro partagé (point 29) | ALM-03, NET-08, rôle « poste unique » |
| `CHEMIN` | `REP_BDMED_PARTAGE` | `TRUE` | AlmaPro utilise le dossier des posologies partagé (point 29) | ALM-04, NET-08 |
| `Sauvegarde` | `Path` | `C:\Users\utilisateur\Desktop\Sauvegarde` (serveur) | Dossier de sauvegarde d'AlmaPro | réglage « Dossier de sauvegarde AlmaPro » prérempli, SAV-01 à SAV-08 |
| `ACCES_DISTANT` | `RECONNEXION_AUTOMATIQUE` | `FALSE` | AlmaPro démarre directement en accès distant (manuel 2.4.2) | ALM-12, ALM-14 |
| `DMP` | `NIVEAUERREUR` | absente | Présente (5) quand le mode verbeux du manuel est activé (2.20.9) | ALM-13 |

Jamais lues : `PREFERENCE_*`, `ePrescription`, `CONFIG` et toute autre section.

**Serveur et client (exemples réels du 6 décembre 2026).** Le MedicalProject.ini du serveur
n'a **pas de section `[CHEMIN]`** : pas de `SERVERNAME`, pas de `CHEMIN_RESEAU`. Il porte en
revanche `[Sauvegarde] Path`. Le client a `[CHEMIN]` et pas `[Sauvegarde]`. Le chemin de
sauvegarde contient le nom de la session Windows : affiché tel quel sur le poste, il est
abrégé dans le rapport (`C:\Users\…\Desktop\Sauvegarde`).

**Bascule accès distant ↔ poste client.** Le manuel (2.4.4) fait déplacer
`MedicalProject.ini` et `paramprescription.ini` hors de `C:\Windows` : AlmaPro les recrée
alors en configuration monoposte, puis on remet les originaux. Un portable peut donc changer
de configuration d'un jour à l'autre : Vigie note le changement dans l'historique (« La
configuration réseau d'AlmaPro de ce poste a changé : serveur 192.168.1.10 → ce poste ») et
ne déclenche CAB-05 qu'au bout de 24 heures sans retour à l'ancienne configuration.

**Copie dans le profil (point 30).** Constatée sur le premier poste examiné (6 décembre 2026) :
`%LOCALAPPDATA%\VirtualStore\Windows\MedicalProject.ini` contient `VERSION=4.3.0` et des
préférences, **sans section `[CHEMIN]`**, alors que `C:\Windows\MedicalProject.ini` contient
4.4.1.3 et l'adresse du serveur. C'est la virtualisation de Windows : un programme 32 bits
sans manifeste, lancé sans droits d'administrateur, qui écrit dans `C:\Windows` écrit en
réalité dans cette copie, et la lit ensuite à la place de l'original. Ici, une ancienne version
d'AlmaPro (4.3.0) l'a laissée ; la version actuelle écrit dans `C:\Windows`, sinon la copie
serait passée en 4.4.1.3.

Règle de Vigie (contrôle en contexte session) :

1. Lire la copie de la session si elle existe (mêmes règles, même liste blanche).
2. Si `AlmaProV4.exe` tourne dans la session : lire l'état de virtualisation de son processus
   (`GetTokenInformation`, classes `TokenVirtualizationAllowed` et `TokenVirtualizationEnabled`,
   processus ouvert avec `PROCESS_QUERY_LIMITED_INFORMATION`). Ce sont les états que montre la
   colonne « Virtualisation UAC » du Gestionnaire des tâches : « Non autorisée » (pas
   autorisée), « Désactivée » (autorisée, non activée), « Activée ». Constaté le 6 décembre 2026
   avec AlmaPro 4.4.1.3 : « Non autorisée ». Activée → la copie est la configuration réellement
   lue par AlmaPro : NET-09, CAB-02 et CAB-03 l'utilisent, et NET-09 rend « Problème » si elle
   diffère de l'original (« AlmaPro lit, dans cette session, une ancienne copie de sa
   configuration »). Non autorisée ou désactivée → la copie est un reste sans effet sur AlmaPro : simple
   mention dans le détail d'ALM-07 (« Ancienne copie 4.3.0 gardée par Windows dans le profil ;
   elle peut tromper une personne qui modifie le fichier »).
3. AlmaPro fermé : garder le dernier état de virtualisation observé ; jamais observé →
   mention seulement, jamais « Problème ».
4. Vigie ne supprime ni ne modifie jamais cette copie. Le guide explique comment la mettre
   de côté, AlmaPro fermé.

Exemple : `tests/fixtures/almapro/reel-4.4.1.3/VirtualStore-MedicalProject.ini`.

**Écriture par AlmaPro lui-même (constaté le 12 décembre 2026).** La fenêtre « Configuration
du réseau » d'AlmaPro écrit dans `C:\Windows\MedicalProject.ini`. Lancé sans droits
d'administrateur (et non redirigé vers la copie du profil), AlmaPro échoue sans message : le
fichier garde sa configuration de poste unique, sans `[CHEMIN]`. Règle de Vigie :

- poste appairé comme client et `SERVERNAME` absent ou désignant ce poste → NET-09
  « Problème » (sur le poste) et CAB-05 (sur le serveur) ;
- le détail précise si la session Windows peut écrire dans ce fichier (droits NTFS du fichier
  pour l'utilisateur de la session), pour expliquer pourquoi l'enregistrement d'AlmaPro a échoué ;
- le guide propose de relancer AlmaPro une fois par « Exécuter en tant qu'administrateur »,
  ou l'éditeur protégé de Vigie ; jamais de laisser AlmaPro tourner en administrateur.

## 4. Interpréter `SERVERNAME`

1. Adresse IPv4 : dans `100.64.0.0/10` → adresse Tailscale ; sinon adresse du réseau local.
2. `SERVERNAME` absent (pas de section `[CHEMIN]`, cas réel du serveur) → la base est sur ce
   poste. `localhost`, `127.0.0.1`, `.` → même conclusion (valeurs non encore vues).
3. Sinon un nom : résolu (DNS, NetBIOS, nom Tailscale) avec un délai de 2 secondes ; non
   résolu → NET-06 dit « nom introuvable » plutôt que « serveur éteint ».
4. Rôle : base sur ce poste (cas 2, ou adresse et nom qui désignent ce poste, Tailscale
   comprise) → serveur si le dossier AlmaPro est partagé ou si un autre poste appairé désigne
   ce poste ; sinon poste unique (un MedicalProject.ini de poste unique reste à voir,
   point 29). Une adresse ou un nom qui désigne une autre machine → client, sauf adresse
   publique (ni privée, ni Tailscale) sans serveur Vigie joignable → « Poste en accès distant »
   (accès distant d'AlmaPro, section 11 ; signes à confirmer, point 32). Jamais déduit de
   la présence de MySQL.
   Exception à l'installation : base sur ce poste selon MedicalProject.ini, mais un serveur
   Vigie répond sur le réseau → demander à l'utilisateur si ce poste est un client de ce serveur ;
   si oui, rôle client et NET-09 « Problème » (configuration d'AlmaPro restée locale).
5. Un poste du cabinet (même réseau que le serveur) dont `SERVERNAME` est une adresse
   Tailscale → TSN-07.

## 5. `<AlmaPro>\almaver.ini`

| Section | Clé | Exemple réel | Sens | Utilisé par |
| --- | --- | --- | --- | --- |
| `ALMAPRO` | `VERSION` | `4.4.1.3` | Version du programme installé dans ce dossier | ALM-07, CAB-02 |

Les deux versions (almaver.ini et MedicalProject.ini) figurent dans le détail d'ALM-07.
Un écart y est signalé au niveau Information, en attendant de savoir laquelle change quand
(point 33). CAB-02 compare la version d'`almaver.ini`, à défaut celle de MedicalProject.ini.

## 6. Versions

Quatre nombres séparés par des points, parfois trois (`4.3.0` dans la copie du profil). « 4.4.0 révision 9 » du manuel s'écrit `4.4.0.9`.
Comparaison nombre par nombre (4.4.10.0 > 4.4.9.0), une partie absente vaut 0, une partie
non numérique → « Non vérifié ». Affichage : « 4.4.1 révision 3 ». Seuil de TEL-03 : 4.4.0.9.

## 7. `<AlmaPro>\annuaire.ini`

| Section | Clé | Exemple réel | Sens | Utilisé par |
| --- | --- | --- | --- | --- |
| `ANNUAIRE` | `DATEMAJ` | `20250626` | Date de la dernière mise à jour de l'annuaire (AAAAMMJJ) | TEL-06 |
| `ANNUAIRE` | `PERIODEMAJJOUR` | `30` | Intervalle prévu entre deux mises à jour, en jours | TEL-06 |

TEL-06 (Information tant que le point 31 n'est pas réglé) : âge = aujourd'hui − DATEMAJ ;
signalé au-delà de 2 × PERIODEMAJJOUR. Date impossible ou période ≤ 0 → « Non vérifié ».
Ce que contient cet annuaire (annuaire santé, adresses MSSanté ?) reste à confirmer avec
ALMA (point 31) : d'ici là, le message dit seulement « l'annuaire d'AlmaPro ».

## 8. `<AlmaPro>\dmpconnect_params.ini`

Une seule ligne, sans section : `DmpFrameDumpPath=.\TraceDMP`, chemin relatif à `<AlmaPro>`.
C'est le dossier où le connecteur DMP peut enregistrer ses échanges, qui peuvent contenir
des données de santé. Vigie ne lit cette clé que pour **ajouter ce dossier aux dossiers
interdits** (section 12).

## 9. `<AlmaPro>\uninstall.ini`

Journal de l'installateur WinDev, complété à chaque installation et mise à jour. UTF-8 sans
BOM, CRLF, commence par une ligne vide ; une ligne vide sépare deux installations (20 blocs
dans l'exemple réel).

| Début | Exemple | Sens |
| --- | --- | --- |
| `Q0` | `Q0,"c:\almapro\AlmaProV4.exe",0` | fichier installé |
| `V0` | `V0,"c:\almapro\assets",0` | dossier créé |
| `E0` | `E0,"C:\windows\system32\toc13.ocx",DllUnregisterServer,0` | composant enregistré dans Windows |
| `I0` | `I0,2,"Software\Microsoft\Windows\CurrentVersion\Uninstall\AlmaProWD","DisplayName"` | valeur du registre (2 = HKEY_LOCAL_MACHINE) |
| `N0` | `N0,"C:\Program Files\MySQL\MySQL Server 5.0\my.ini",mysqld,max_allowed_packet` | clé écrite dans un .ini |

Usages :

- **Liste de référence** pour ALM-06 et ALM-11 (famille WinDev courante seulement : voir
  ALM-11 dans `knowledge/controles-lot-a.md`) : chemins uniques (casse ignorée) des `.exe`,
  `.dll` et `.ocx` situés directement dans `<AlmaPro>`. Un fichier de cette liste absent du
  disque est un fait ; seuls `AlmaProV4.exe`, `dmp-connect.dll`, `mssconnect.dll` et les
  `wd*.dll` de `<AlmaPro>` rendent ALM-06 ou ALM-11 « Problème », les autres restent dans le
  détail (une mise à jour peut en retirer légitimement).
- **Dossier de MySQL** : le chemin du `my.ini` des lignes `N0` (exemple réel : MySQL 5.0.87,
  `C:\Program Files\MySQL\MySQL Server 5.0\my.ini`). À défaut, chemin du programme du
  service MySQL.

Confidentialité : ce fichier contient le nom de la session Windows et peut lister des
documents de patients (`exportalma\imageexterne\REP_…\IMG_….pdf`). Le lecteur filtre ligne par
ligne, en mémoire, et ne garde que les lignes `Q0` des `.exe`, `.dll`, `.ocx` de `<AlmaPro>`
et les lignes `N0` de `my.ini`. Le fichier n'est jamais copié, journalisé, joint au rapport
ni au zip des journaux, ni affiché dans l'éditeur protégé.

## 10. Autres fichiers de réglage

### `C:\Windows\paramprescription.ini`

| Section | Clé | Exemple réel | Sens | Utilisé par |
| --- | --- | --- | --- | --- |
| `ConfigBCB` | `CheminMED` | `\\100.64.12.34\BDMED\` | Dossier des posologies personnelles, sur le partage `BDMED` du serveur | BCB-05 |

BCB-05 teste ce chemin tel quel (contexte session). Il compare aussi la machine qu'il désigne
à `SERVERNAME` de MedicalProject.ini (après résolution des noms) : si elles diffèrent, le
détail le dit (« Après un changement d'adresse du serveur, les deux fichiers doivent être
corrigés »). Ce fichier est déplacé avec MedicalProject.ini lors de la bascule en accès
distant (section 3).

### `<AlmaPro>\config.xml` (connecteur DMP d'Icanopée)

XML UTF-8, fins de ligne LF dans l'exemple. Lecture avec `XmlReader` : `DtdProcessing =
Prohibit`, `XmlResolver = null`, taille maximale 64 Ko. Chemins lus :

| Élément | Exemple réel | Sens | Utilisé par |
| --- | --- | --- | --- |
| `config/ntp/server`, `config/ntp/port` | vides | Serveur d'heure ; vide = réglage par défaut du connecteur | TEL-02, TEL-04 |
| `config/service/log_level` | `1` | Journal de DmpConnect-JSON : 1 FATAL … 6 INFORMATION, 7 DEBUG | ALM-13 (6 ou plus) |
| `config/dmpconnect/log_level` | `0` | Journal de dmp-connect : 0 désactivé … 4 Infos, 5 Dev | ALM-13 (4 ou plus) |
| `config/dmpconnect/transactionDumpDirectory` | `TransactionJS` | Dossier d'enregistrement des échanges avec le DMP (relatif à `<AlmaPro>`) | dossier interdit (section 12) |
| `config/proxy/server`, `config/proxy/port` | vides | Proxy utilisé pour Internet | TEL-01 (détail) |

Jamais lus : `config/proxy/login`, `config/proxy/password` et tout `config/psc/*`
(identifiants et secrets Pro Santé Connect). Dans l'éditeur protégé, leurs valeurs sont
masquées et réécrites telles quelles à l'enregistrement.

### `<MySQL>\my.ini`

Format MySQL : `[section]`, `cle=valeur`, commentaires `#`, valeurs parfois entre
guillemets avec des `/`. Les tirets et les soulignés d'un nom de clé sont équivalents.

| Section | Clé | Exemple réel | Utilisé par |
| --- | --- | --- | --- |
| `mysqld` | `port` | `3306` | ALM-01, ALM-02, NET-07 (port réellement testé et attendu dans la règle de pare-feu) |
| `mysqld` | `datadir` | `"c:/Program Files/MySQL/MySQL Server 5.0/Data/"` | mesure de la taille de la base (somme des tailles, aucun fichier ouvert) |
| `mysqld` | `bind-address` | absente | détail de TSN-08 : absente = MySQL écoute sur toutes les adresses du serveur, Tailscale comprise |

Aucune autre clé n'est lue. `datadir` est un dossier interdit au même titre que les
documents des patients (section 12).

### `<AlmaPro>\.versinfo\JSON\…\.versinfo` (versions des composants Icanopée)

Lignes `Nom:` + espaces + valeur. Clés lues : `Product Name`, `Product Version`,
`Product Configuration`, `Product Hash`, `Product Architecture`. Exemple réel : DmpConnect-JSON
1.8.14, dmp-connect 3.16.3 (deux copies), MssConnect 1.7.26, tous x64. Fichiers attendus :
`JSON\.versinfo`, `JSON\DMPC\.versinfo`, `JSON\MSS\.versinfo`, `JSON\MSS\DMPC\.versinfo`
(correspondance entre dossier et produit à confirmer, point 13). C'est la source des
versions pour TEL-04 et CAB-11 : CAB-11 compare la version et l'empreinte (`Product Hash`),
qui distingue deux fabrications d'un même numéro.

### `<AlmaPro>\sedica.ini`

| Section | Clé | Exemple réel | Sens |
| --- | --- | --- | --- |
| `Config` | `NbLecteur`, `Mode` | `2`, `NORMAL` | Nombre de lecteurs déclarés |
| `LECTEUR01`, `LECTEUR02`… | `TypeLecteur`, `NumCoupleur`, `NomRessource` | `SEDGAPSS`, `1` (externe) ou `2` (interne), `TRANSPA1` | Lecteur, fente, ressource |

`TRANSPA1` et `TRANSPA2` sont des noms de ressources du GALSS (alias définis dans
`galss.ini`, ci-dessous). Tant que `sedica.ini` en désigne une, CAR-07 ne propose pas de
retirer `galss.ini` : il guide seulement (point 34). Détail affiché par CAR-09.

### `C:\Windows\galss.ini`

Ancien fichier de réglage du GALSS (gestionnaire d'accès aux lecteurs, plus distribué ni
pris en charge par l'ANS depuis fin 2021). Exemplaire réel retrouvé dans une archive :
`tests/fixtures/galss/galss-ancien-pss-com1.ini` (lecteur série sur COM1). Sans le programme
GALSS installé (ALM-09), ce fichier est sans effet et peut rester en place.

| Section | Clé | Exemple réel | Sens |
| --- | --- | --- | --- |
| `CONFIG` | `NbCanaux` | `1` | Nombre de liaisons vers des lecteurs |
| `PROTOCOLE<n>` | `NomLib` | `PSSINW32.DLL` | Protocole : `PSSINW32.DLL` = lecteur série (PSS), `PCSCW32.DLL` = PC/SC |
| `CANAL<n>` | `TCanal` | `1` | `1` = port série, `3` = PC/SC |
| `CANAL<n>` | `Index` | `1` | Si `TCanal=1` : numéro du port COM (1 = COM1) |
| `CANAL<n>` | `Caracteristiques` | `9600,1,8,0,0` | Si `TCanal=1` : vitesse et format du port ; si `TCanal=3` : nom du lecteur PC/SC puis un numéro |
| `CANAL<n>.PAD<m>.LAD<k>` | `NomLAD`, `NomAlias<i>` | `Vitale` / `TRANSPA1`, `Log_SV` / `TRANSPA2`, `CPS` | Fente du lecteur et noms de ressources repris par `sedica.ini` |
| `DIR` | `DirEXE` | `c:\` | ignoré |

Lecture : toutes les sections `CANAL<n>` (pas seulement la première). Aucune autre donnée.
Règles de CAR-07 : `knowledge/controles-lot-a.md`.

### `<AlmaPro>\alma_params.ini` (fonctions en essai)

Copié à la main pour tester une fonction de la bêta. Exemple réel : `[PARAMS_PRESCRIPTION]
CONVERSION_POSOS_BCB=TRUE` (conversion des posologies proposées par la BCB). Vigie liste
les couples section/clé à valeur vraie dans le détail d'ALM-07 (« Fonction en essai
active : CONVERSION_POSOS_BCB »), sans les interpréter.

### Fichiers connus, jamais lus

`paramalma.ini` (réglages HPRIM des résultats de laboratoire), `ClearMed.ini`,
`majalmarecente.ini` (rôle à confirmer, point 33), `AlmaPro2018\Almapro2018.ini` (thème).

### Module de sauvegarde autonome (serveur)

Relevé sur un vrai serveur le 11 décembre 2026. Dossier :
`C:\Program Files (x86)\Sauvegarde autonome AlmaPro MySQL\`, programme
`Sauvegarde autonome AlmaPro MySQL.exe` (32 bits, WinDev 30 comme AlmaPro : mêmes `wd300*.dll`,
`libmySQL.dll`, désinstallateur `WDUNINST.exe`). Fichiers lus :

| Fichier | Contenu réel | Usage |
| --- | --- | --- |
| `version.txt` | `Date de sauvegarde : 08/12/2026` puis `Version AlmaPro : 4.4.0.9` | SAV-01 : date de la dernière sauvegarde (format JJ/MM/AAAA, heure prise dans la date de modification du fichier) ; version d'AlmaPro sauvegardée, comparée à celle du serveur |
| `sauvegarde.txt` | une liste de numéros, un par ligne, de 1 à 50 avec des trous | jamais interprété tant que son sens n'est pas connu (point 41) ; sa date de modification seulement |

Lecture : lignes `Libellé : valeur`, encodage comme les .ini (section 1), date invalide →
« Non vérifié ». Présence du programme et de son processus → SAV-11. Jamais lus : le fichier
`Sauvegarde autonome AlmaPro MySQL.wx` (réglages probables, peut-être des identifiants
AlmaPro, à confirmer, point 41) et le sous-dossier `Sauvegarde`.

Exemple : `tests/fixtures/almapro/reel-serveur-4.4.0.9/sauvegarde-autonome/`.

### Dossier de la BCB (`C:\BCB`)

Relevé réel du 12 décembre 2026 (premier niveau seulement, sans tailles ni dates) :
`tests/fixtures/bcb/liste-C-BCB.txt`. Ce sont les tables de la base des médicaments, sans
aucune donnée de patient : leurs noms peuvent être listés.

| Élément | Constat | Usage par Vigie |
| --- | --- | --- |
| Tables `BCB*.DAT` et `BCB*.NDX` | 186 `.DAT`, 185 `.NDX` ; chaque `.DAT` a son `.NDX`, sauf `BCBPRONL.DAT` | BCB-01 : nombre de tables et paires ; la plus récente date de modification des `.DAT` sert à BCB-04 (à confirmer : point 42) |
| `BCBUpdate\` | dossier ; `bcbupd.exe` (outil de mise à jour) | BCB-01 : présence ; ouvert par l'icône pour BCB-03 et BCB-04 |
| `BDMED\` | dossier des posologies personnelles (partagé depuis le serveur) | ALM-04, BCB-05, BCB-06 : présence et accès seulement, jamais listé |
| `update\` | dossier | ignoré |
| `Licence.exe`, `pbcb.inf`, `inca.xml` | outil et réglages de la licence | présence seulement ; jamais lus (ils peuvent contenir le code d'abonnement) |
| `TeamViewerQS.exe` | outil d'assistance à distance lancé à la demande (pas un service) | inventaire des outils de prise en main à distance du rapport (« Information ») |

Aucune bibliothèque à la racine de `C:\BCB`. Relevé réel des bibliothèques
(`tests/fixtures/bcb/releve-bibliotheques.txt`), sur un poste où la prescription fonctionne :

| Fichier | Version | Architecture | Rôle |
| --- | --- | --- | --- |
| `C:\Windows\System32\bcb64.dll` | 5.2.1.5 | 64 bits | celle que charge AlmaPro 64 bits (dossier système des programmes 64 bits) |
| `C:\Windows\SysWOW64\BCB32.dll` | 5.2.1.5 | 32 bits | pour un AlmaPro 32 bits (manuel 2.13.9 et 2.13.13 à 2.13.16) |
| `<AlmaPro>\PatchBCB\bcb64.dll` | 5.2.1.3 | 64 bits | copie livrée par AlmaPro, hors du chemin de recherche de Windows : non chargée |
| `C:\Windows\SysWOW64\BCB16.dll` | 3.6.8.0 | 16 bits | reste d'une très ancienne installation, ignoré |

Ordre de recherche de Windows pour une bibliothèque chargée par son nom : dossier du
programme (`<AlmaPro>`), puis dossier système de son architecture (`System32` pour 64 bits,
`SysWOW64` pour 32 bits). Une copie de `bcb64.dll` posée dans `<AlmaPro>` passerait donc
avant celle de `System32`.

Lecture de l'architecture : en-tête PE seulement (4 premiers Ko), jamais le fichier entier ;
un fichier sans en-tête PE (16 bits) est ignoré.

Dates des tables (relevé du 12 décembre 2026) : la plus ancienne le 1er février 2026, la plus
récente le 8 mars 2026, alors que BCBUpdate affiche une base du 1er février 2026, jamais mise
à jour depuis. La date de la table la plus récente ne donne donc **pas** la date de la base :
des tables changent après la mise à jour. BCB-04 ne s'en sert pas. La date de la base doit
venir du champ `dateMAJ` de `BCBUpdate\bcbVersions.bin` (ci-dessous).

Dossiers de mise à jour (relevé `tests/fixtures/bcb/releve-bcbupdate-et-update.txt`) :

| Élément | Constat | Usage par Vigie |
| --- | --- | --- |
| `BCBUpdate\bcbupd.exe`, `bcbmanager.exe`, `bcbversions.exe`, `lib\*.jar`, `jre7\` | outil Java de RESIP avec son propre Java 7 de 2013 | présence (BCB-01) ; jamais lancé par Vigie, seulement ouvert à la demande de l'utilisateur |
| `BCBUpdate\AAAAMMJJ.log` | un journal par jour où BCBUpdate a tourné ; BCBUpdate efface lui-même les anciens. Une ligne par étape (`AAAAMMJJ HH:MM:SS - message`) ; il se lance seul sans fenêtre (`-noihm`), calcule les mois écoulés depuis la dernière mise à jour et note un code d'action (sens inconnu). Exemplaire : `tests/fixtures/bcb/bcbupdate-20261212.log` | **nom seulement** : date du dernier passage de BCBUpdate, affichée dans le détail de BCB-04. Contenu jamais ouvert en V1 |
| `BCBUpdate\bcbVersions.bin`, `bcbVersions_x86.bin` | 349 octets, réécrits à chaque passage | état de l'abonnement et de la base : lu selon les règles ci-dessous (BCB-03, BCB-04) |
| `BCBUpdate\bcbLockL.bin`, `bcbManagerLog.bin`, `launcher.ver`, `launchFile_*.bat` | fichiers de fonctionnement | ignorés |
| `update\update_<n>.act` | objet Java sérialisé `fr.resip.exchange.BcbAction` (556 octets, 8 mars 2026) : paquet `CDBCB_PC_FEVRIER_2026.zip`, « Mise à jour de FEVRIER 2026 », édition `versionDate` = `20260120`, programme à lancer `Setup.exe`, taille téléchargée égale à la taille du fichier. Exemplaire synthétique : `tests/fixtures/bcb/update_1-synthetique.act` | BCB-04 : comparer `versionDate` à `dateFichiers` de `bcbVersions.bin` (règle ci-dessous) |
| `update\data_<n>\` | contenu décompressé du paquet (`bcb_standard.7z` 371 Mo, installateurs, `Support\bcb64.dll` de même taille que celle de `System32`), environ 560 Mo | taille comptée dans l'espace disque ; « Information » si le paquet est déjà installé |

#### `C:\BCB\BCBUpdate\bcbVersions.bin`

Objet Java sérialisé (`fr.resip.exchange.BcbInfo`) que BCBUpdate réécrit à chaque passage.
Structure confirmée sur un vrai fichier le 12 décembre 2026 ; exemplaire **synthétique**, aux
valeurs secrètes remplacées, de même taille (349 octets) :
`tests/fixtures/bcb/bcbVersions-synthetique.bin`.

| Champ | Exemple | Usage par Vigie |
| --- | --- | --- |
| `dateExpiration` | `05/2027` (mois/année) | BCB-03 : l'abonnement court jusqu'au dernier jour du mois |
| `dateMAJ` | `01/02/2026` (jour/mois/année) | BCB-04 : date de la dernière mise à jour de la base, celle qu'affiche BCBUpdate |
| `dateFichiers` | `20/01/2026` | date d'édition des données, affichée dans le détail |
| `versionDLL` | `5.2.1.5` | comparée à la version de `bcb64.dll` / `bcb32.dll` (BCB-02, détail) |
| `typeAbonnement` | `Medecin` | détail |
| `cheminCtree` | `C:\BCB` | comparé au dossier de la BCB (BCB-01) |
| `codeBcb` | code d'abonnement | **secret : sauté, jamais gardé, affiché, journalisé ni joint** |
| `noAdeli` | numéro ADELI du praticien | **identifiant personnel : sauté de la même façon** |
| `generatedTime` | millisecondes depuis le 1er janvier 1970 (`1797086160670` = 12 décembre 2026 18:36, fermeture de BCBUpdate) | date du dernier passage de BCBUpdate (détail de BCB-04) |
| `erreurConnexion` | `1` sur un poste dont BCBUpdate ne trouve plus aucune édition depuis dix mois | probablement « dernière connexion au serveur de Claude Bernard (RESIP) en échec » : quand la base a dépassé le seuil « À surveiller » de BCB-04, le message principal devient « BCBUpdate n'arrive plus à joindre Claude Bernard : vérifiez l'accès à Internet de ce poste, puis appelez-les » ; ne change pas le niveau, qui dépend de l'âge de la base (points 42 et 49) |

Règles de lecture :

- **Jamais de désérialisation Java** ni d'outil générique : un lecteur strict de quelques
  dizaines de lignes, sur 4 Ko au plus. En-tête `AC ED 00 05`, objet (`0x73`), description
  de classe (`0x72`) dont le nom doit être exactement `fr.resip.exchange.BcbInfo`, puis la
  liste des champs (type, nom), la fin de bloc (`0x78`), l'absence de classe parente
  (`0x70`), les valeurs des champs simples (8 octets par `J`), puis une valeur par champ
  objet, dans l'ordre de la description : chaîne (`0x74`, longueur sur 2 octets, UTF-8
  modifié) ou vide (`0x70`).
- Lecture **dans l'ordre de la structure**, jamais en cherchant un marqueur dans les octets :
  le nom de champ `dateExpiration` contient lui-même les octets `78 70` (« xp ») de la fin de
  bloc (erreur faite lors du relevé du 12 décembre 2026).
- Les valeurs sont associées **par nom de champ**, jamais par position : un changement
  d'ordre de RESIP ne doit pas faire lire le code d'abonnement à la place d'une date.
- Les champs absents de la liste ci-dessus sont lus pour avancer puis oubliés aussitôt.
- Tout écart (autre nom de classe, autre marqueur, chaîne trop longue, fin de fichier) :
  « Non vérifié », sans message d'erreur citant le contenu.
- Le fichier est lu en partage complet ; s'il est en cours d'écriture (BCBUpdate ouvert),
  nouvel essai plus tard.

Règle de BCB-04 pour le paquet téléchargé : lire `update_<n>.act` avec le même lecteur strict
que `bcbVersions.bin` (classe `fr.resip.exchange.BcbAction`, champs gardés : `versionDate`,
`updateDescription`, `downloadedSize`, `fileSize`, `fileToLaunch`).

- `versionDate` plus récente que `dateFichiers` et `downloadedSize` = `fileSize` : « Une mise à
  jour a été téléchargée mais pas installée (Mise à jour de …) : fermez AlmaPro et relancez
  BCBUpdate » (« À surveiller »).
- `versionDate` égale ou plus ancienne : le paquet est déjà installé ; seule sa place sur le
  disque est signalée (« Information »).
- Téléchargement incomplet : « Information », BCBUpdate le reprendra.

Constat sur le poste relevé : le paquet de février 2026 (édition du 20 janvier) est celui qui
est installé (`dateFichiers` = 20/01/2026). Rien n'attend donc : BCBUpdate n'a trouvé aucune
édition plus récente depuis dix mois, alors que l'abonnement court jusqu'en mai 2027. BCB-04
signale l'ancienneté de la base ; la cause est à voir avec Claude Bernard (RESIP).

Attention aux relevés faits avec PowerShell : une date convertie en texte par `+` s'affiche
au format mois/jour/année, quelle que soit la langue de Windows.

## 11. Accès distant d'AlmaPro (FileZilla Server)

Sources : manuel 1.12.2 et documentation d'ALMA « Configuration de l'accès distant dans
AlmaPro » du 8 novembre 2021. La méthode, sur le serveur du cabinet :

- serveur FTP FileZilla Server 0.9.59 (demandé par ALMA, téléchargé sur almapro.org ; pas
  la version 1.x, dont l'installation est différente). AlmaPro livre aussi
  `<AlmaPro>\Utilitaire\FileZilla Server v0.9.41.exe`. Un compte FTP partage `C:\almapro`
  avec tous les droits ; FTP en mode actif, sans chiffrement ;
- règles d'entrée du pare-feu sur les trois profils : TCP 21 (nommée « FPT » dans la
  documentation) et TCP 3306 (« MySQL ») ;
- deux redirections NAT/PAT faites à la main dans la box (21 et 3306 vers le serveur) ;
- `C:\almapro` partagé pour « Tout le monde » en lecture et écriture (déjà le cas en réseau) ;
- serveur allumé ; sans IP fixe, AlmaPro ouvert sur le serveur après « Activer l'accès
  distant » : il envoie l'adresse publique à un service d'ALMA tant qu'il reste ouvert.

Sur le poste distant : même version d'AlmaPro que le serveur et sa propre BCB ; connexion avec
les identifiants d'accès distant fournis par ALMA ; `[ACCES_DISTANT] RECONNEXION_AUTOMATIQUE`
dans `MedicalProject.ini` relance l'accès distant à chaque ouverture.

Ce que Vigie lit (SEC-06, ALM-14), et rien d'autre :

- présence et état du service FileZilla Server, version de son programme, ports sur lesquels
  il écoute (nom exact du service à confirmer, point 32) ;
- règles d'entrée du pare-feu qui autorisent TCP 21 ou le port de MySQL (lu dans my.ini),
  reconnues par port, protocole, profils et adresses distantes, jamais par leur nom ;
- liaisons TCP établies vers le port de MySQL depuis une adresse qui n'est ni du réseau local
  ni Tailscale (100.64.0.0/10) ni le poste lui-même : `GetExtendedTcpTable`, échantillonné
  avec les tâches de fond. Seuls un nombre et la date de la dernière liaison vue sont gardés ;
  l'adresse distante n'est jamais enregistrée ni journalisée ;
- sur un poste distant : `SERVERNAME` et `RECONNEXION_AUTOMATIQUE` de `MedicalProject.ini`,
  pour reconnaître le rôle « Poste en accès distant » (signes à confirmer, point 32).

Jamais lus : la configuration de FileZilla Server (`FileZilla Server.xml` : mots de passe FTP),
ses journaux (noms d'utilisateurs, noms de fichiers), les identifiants d'accès distant.

Ce que Vigie ne fait jamais : supprimer ou restreindre ces règles ou ces redirections, arrêter
FileZilla Server, conseiller de le mettre à jour vers la 1.x, conseiller de désactiver
l'antivirus (la documentation le suggère en cas d'échec : Vigie renvoie vers ALM-05).

Également livrés, inventoriés pour le rapport (rubrique 4.6 du rapport, information) : `AnyDeskAlmaPro.exe`
et le raccourci « TeamViewer AlmaPro » (prise en main à distance par l'assistance),
`Contacter_Support\Contacter_Support_AlmaPro.exe`.

## 12. Dossiers et fichiers interdits

Jamais ouverts ni copiés. Trois exceptions de parcours, sans jamais lire le contenu d'un
fichier :

- `imageexterne` : tailles et types (extensions) des fichiers seulement, pour la mesure du
  stockage ; aucun nom gardé ni journalisé ;
- dossier des données de MySQL : taille totale seulement ;
- sauvegardes : nom, date et taille des fichiers (SAV-01 à SAV-04).

Liste :

- `<AlmaPro>\imageexterne\` (documents des patients, rangés en `REP_<n>\IMG_<n>.<ext>`) ;
- `<AlmaPro>\exportalma\` ;
- le dossier de `DmpFrameDumpPath` (`<AlmaPro>\TraceDMP` par défaut) et celui de
  `transactionDumpDirectory` de config.xml (`<AlmaPro>\TransactionJS`) ;
- le dossier des données de MySQL (`datadir` de my.ini) ;
- `<AlmaPro>\DUMP\` ;
- la configuration de FileZilla Server ;
- les sauvegardes d'AlmaPro, dont le dossier par défaut du module de sauvegarde autonome
  `C:\svgalmapromysql-physique` et ses sous-dossiers `ARCHIVE1` à `ARCHIVE7` (Vigie n'en lit
  que le nom, la date et la taille ; section 7 du cahier des charges).

Le zip « Préparer les journaux » ne contient que `dmp-connect.log`, `dmpconnect-json.log`
et les journaux de Vigie.
