# Méthode de détection des contrôles du lot A

Définition unique de ce que chaque contrôle du lot A (cahier des charges, section 17) vérifie,
avec quelles sources, et quand il rend chaque niveau. Les messages affichés sont ceux du
catalogue (section 7) ; ce fichier dit comment les déclencher. Les choix techniques communs
sont dans la section 16, « Décisions techniques ». Toute API citée se vérifie sur Microsoft
Learn (documentation officielle) avant d'être codée ; en cas d'écart, Microsoft Learn l'emporte et ce
fichier est corrigé.

## Règles communes

- **Niveaux** : OK, Information, À surveiller, Problème, Non vérifié (le contrôle n'a pas pu
  conclure : jamais compté comme réussi), Sans objet (ne concerne pas ce poste), Non vérifié à
  distance (contrôle de session lancé depuis un autre poste).
- **Délais** : contrôle léger 10 s, contrôle lourd 60 s ; au-delà, « Non vérifié ».
- **Réseau actif** : sur un client, la carte réseau qu'emprunte la route vers l'adresse du
  serveur ; sur le serveur, celle de la route par défaut. Les cartes virtuelles (Hyper-V, VPN
  autres que Tailscale, cartes déconnectées) sont ignorées. La carte Tailscale est traitée par
  les contrôles TSN.
- **Port de MySQL** : lu dans `my.ini` (`knowledge/fichiers-almapro.md`), 3306 par défaut. Le
  serveur transmet le sien aux clients avec ses résultats.
- **Identifier MySQL** : le service dont le programme (`PathName` de `Win32_Service`) est un
  `mysqld*.exe` lancé avec `--defaults-file` vers le `my.ini` retenu ; à défaut, le service
  nommé `MySQL`. Aucun trouvé sur le serveur → ALM-01 « Problème » (base absente), jamais
  « Sans objet ».
- **Rôle** : serveur, client (poste du cabinet ou poste à distance par Tailscale), poste en
  accès distant d'AlmaPro ou poste unique (section 4 du cahier des charges et
  `fichiers-almapro.md`, section 4). Un contrôle marqué « Serveur » rend « Sans objet » sur un
  client, et l'inverse. Le poste unique compte comme serveur et comme poste ; le poste en accès
  distant comme un poste sans serveur joignable (contrôles du serveur et croisés : « Ne
  concerne pas ce poste »).

## Sauvegarde

| Code | Sources | Règle |
| --- | --- | --- |
| SAV-01 | Sources de sauvegarde, dans cet ordre : module autonome (`version.txt` + date de modification), `[Sauvegarde] Path` de MedicalProject.ini du serveur, dossier choisi dans les réglages. Fichier le plus récent de chaque dossier et de ses sous-dossiers directs (nom, date, taille). | Dernière sauvegarde = la plus récente toutes sources confondues. Âge compté en jours d'ouverture (jour où `AlmaProV4.exe` a tourné au moins 10 minutes sur un poste). « À surveiller » dès 1 jour, « Problème » à 3 (réglables). Pendant les 14 premiers jours sans historique d'activité : jours calendaires, plafonné à « À surveiller ». |
| SAV-02 | Dossier de chaque source annoncée | Dossier absent, disque débranché ou accès refusé → « Problème ». Chemin réseau : testé par le service ; accès refusé au compte système → « Non vérifié » (pas « Problème »), avec explication. |
| SAV-03 | Espace libre du volume de destination ; taille de la dernière sauvegarde | « À surveiller » si l'espace libre est inférieur à 1,5 fois la dernière sauvegarde, « Problème » s'il est inférieur à une sauvegarde. Taille inconnue → « Non vérifié ». |
| SAV-04 | Les trois sources | Aucune source connue ou aucune ne contient de fichier → « Problème » (jamais gris). Vigie propose les dossiers trouvés (`C:\svgalmapromysql-physique`, `[Sauvegarde] Path`). |
| SAV-06 | Volume et disque physique du dossier de sauvegarde et du dossier des données MySQL (`datadir`) ; racines de synchronisation enregistrées dans Windows (OneDrive, Dropbox, Google Drive) | Même disque physique (numéro de disque du volume, pas seulement la lettre) → « Problème ». Dossier sous une racine de synchronisation → « Problème » (message HDS). |
| SAV-11 | Programme `C:\Program Files (x86)\Sauvegarde autonome AlmaPro MySQL\Sauvegarde autonome AlmaPro MySQL.exe` ; son processus ; son lancement à l'ouverture de session (clés Run de l'ordinateur et des utilisateurs, dossiers Démarrage) | Absent → « À surveiller » (conseil). Présent mais ni lancé au démarrage ni en cours d'exécution → « Problème ». Présent, inscrit au démarrage, mais aucun processus alors qu'aucune session n'est ouverte sur le serveur → « Problème » avec le message « la sauvegarde de la nuit sera perdue ». |

## AlmaPro

| Code | Sources | Règle |
| --- | --- | --- |
| ALM-01 | Service MySQL identifié (règles communes) : état, type de démarrage | Arrêté → « Problème » (réparation simple `alm.start_mysql`). Démarrage manuel ou désactivé → « À surveiller » dans le détail. La disponibilité réseau du port relève de NET-07. |
| ALM-02 | Pare-feu Windows (`INetFwPolicy2`) : profils actifs, règles d'entrée activées | OK si une règle d'entrée active autorise, sur le profil actif, le port de MySQL (ou le programme `mysqld*.exe`) depuis au moins le sous-réseau local. Pare-feu Windows désactivé → OK ici, signalé par SEC-02. Pare-feu tiers actif (Centre de sécurité) → « Non vérifié ». Le nom « almapro (entrée TCP) » n'est qu'un indice dans le détail. |
| ALM-03 | Partages SMB (`Win32_Share`) ; droits du partage ; droits NTFS du dossier | OK si un partage a pour chemin le dossier d'installation d'AlmaPro, donne au moins « Modifier » à « Tout le monde » sur le partage, et que « Tout le monde » ou « Utilisateurs » ont « Modification » en NTFS. Sinon → « Problème » avec ce qui manque. |
| ALM-04 | Idem pour le dossier des posologies (`C:\BCB\BDMED`, ou le dossier partagé que désigne CheminMED des clients) | Même règle. Dossier absent → « Problème ». |
| ALM-06 | `AlmaProV4.exe` dans `<AlmaPro>` ; détections de Defender (`MSFT_MpThreatDetection`) dont la ressource est sous `<AlmaPro>` (chemin utilisé pour la comparaison, jamais conservé) | Programme absent ou mis en quarantaine → « Problème ». |
| ALM-07 | `almaver.ini`, `MedicalProject.ini`, `alma_params.ini`, copie du profil | Toujours « Information » ; écarts dans le détail (`fichiers-almapro.md`). |
| ALM-11 | `wd<NNN>*.dll` de `<AlmaPro>` ; liste de référence de `uninstall.ini` | Famille courante = le plus grand NNN parmi les `wd<NNN>vm.dll` présents. Seuls les fichiers de cette famille comptent (les `wd250*` d'anciens blocs sont ignorés). « Problème » si un `wd<NNN>*.dll` de la famille listé par `uninstall.ini` manque, ou si les versions de fichier de la famille ne sont pas toutes identiques ; `dmp-connect.dll` et `mssconnect.dll` absents → « Problème ». La comparaison entre postes est faite par CAB-11. |

## Réseau

| Code | Sources | Règle |
| --- | --- | --- |
| NET-01 | Catégorie du réseau actif (`MSFT_NetConnectionProfile`) | Public → « Problème ». Sur un poste à distance : catégorie de la carte Tailscale (TSN-04), le réseau de la maison est ignoré. |
| NET-02 | Groupe de règles « Découverte du réseau » activé sur le profil actif ; services `FDResPub` et `SSDPSRV` démarrés | L'un manque → « Problème ». |
| NET-05 | Groupe de règles « Partage de fichiers et d'imprimantes » activé sur le profil actif | Sur le serveur : désactivé → « Problème ». Sur un client : « Information » seulement (le client n'a pas besoin de recevoir de connexions). |
| NET-06 | Signal de présence de Vigie ; connexion TCP vers le port de MySQL et vers 445 du serveur | « Problème » seulement si les trois échouent pendant 90 s. Le ping n'est jamais utilisé (souvent bloqué). Nom du serveur non résolu → message « nom introuvable ». |
| NET-07 | Connexion TCP vers le port de MySQL du serveur (valeur transmise par le serveur) | Le serveur répond à Vigie mais le port est fermé → « Problème » ; renvoie vers ALM-01 et ALM-02. |
| NET-08 | Contexte session : lister la racine de `CHEMIN_RESEAU` et de `CheminMED` avec les droits de la personne | Échec → « Problème » (code d'erreur Windows dans le détail : 0x80070035 → NET-04). Aucune session ouverte → « Non vérifié ». Lecture seulement, jamais d'écriture de test. |
| NET-09 | `SERVERNAME` (et copie du profil) comparé à l'adresse réelle du serveur Vigie | Adresse différente, `SERVERNAME` absent ou local sur un client, ou copie du profil réellement lue et différente → « Problème » (`fichiers-almapro.md`, sections 3 et 4). |

## Téléservices

| Code | Sources | Règle |
| --- | --- | --- |
| TEL-01 | Ping vers 8.8.8.8 (3 essais, 2 s) ; politique de sortie du pare-feu du profil de la carte de la route par défaut ; serveur Vigie joignable | Si les tests Internet sont désactivés : « Sans objet », sans trafic. Ping OK → OK. Échec : pare-feu activé sur ce profil **et** sortie bloquée par défaut → cause « pare-feu de ce poste » (réparation `fw.allow_ping_check`, jalon 3) ; sinon serveur en ligne → cause « box ou pare-feu du réseau » ; sinon « Internet coupé ». Un masque combiné de profils n'est jamais passé à la politique de sortie. Jalon 3 : bouton « Autoriser cette vérification ». |
| TEL-02 | Fuseau du cabinet ; `config/ntp/server` et `config/ntp/port` de `config.xml` ; une requête SNTP (48 octets, 3 s) | Si les tests Internet sont désactivés : « Sans objet », sans trafic. Ne s'applique qu'aux fuseaux La Réunion, Mayotte, Antilles, Guyane et Pacifique (sinon « Sans objet »). Port vide → 123 ; port non numérique ou hors 1..65535 → « Problème ». Serveur vide → « À surveiller » (cas `vide`). Serveur indiqué qui ne répond pas ou dont la réponse SNTP est refusée → « Problème ». Serveurs conseillés par région : valeurs de référence `timeServersByRegion` ; sonde consultative bornée à 2 s, seulement si le serveur configuré n'est pas valide. Vigie garde le dernier `ntp/server` non vide vu (nom seulement) et la version d'AlmaPro associée ; n'écrase jamais ces valeurs par du vide. Cas `efface` : uniquement si un dernier nom non vide est gardé **et** que la version mémorisée est connue et différente de la version courante **et** que `ntp/server` est vide. Un serveur vide sans version mémorisée, ou avec la même version, reste le cas `vide`. Réparation simple `dmp.set_time_server` : jalon 3 : écrit le serveur conseillé le plus rapide et le port 123 dans `ntp`, rien d'autre, règle 10. Jalon 3 : bouton « Remettre le serveur d'heure ». |
| TEL-03 | Version d'AlmaPro (section 6 de `fichiers-almapro.md`) ; minimum des valeurs de référence (4.4.0.9) | Inférieure → « Problème ». |

## Cartes Vitale et CPS

| Code | Sources | Règle |
| --- | --- | --- |
| CAR-01 | Service `SCardSvr` ; lecteurs présents (périphériques de classe « SmartCardReader ») | Lecteur présent et service non démarré → « Problème » (réparation simple). Sans lecteur : service arrêté = normal. |
| CAR-02 | Poste « avec lecteur » (lecteur déjà vu ou `api_lec.ini` configuré) ; lecteurs présents | Aucun lecteur → « Problème » (après 2 minutes, pour ne pas confondre avec CAR-11). |
| CAR-03 | Lecteurs : nom PC/SC (`SCardListReaders`), fabricant et modèle (périphérique Windows) | « Information ». |
| CAR-04 | Logiciels installés (clés de désinstallation) : « Cryptolib CPS », version | Absente ou inférieure au minimum des valeurs de référence (5.2) → « Problème ». |
| CAR-07 | `C:\Windows\galss.ini` et copies des profils (`%LOCALAPPDATA%\VirtualStore\Windows\galss.ini`) ; présence du programme GALSS (fait d'ALM-09) ; ports série présents (`HKLM\HARDWARE\DEVICEMAP\SERIALCOMM`) ; lecteurs PC/SC ; `sedica.ini` | **GALSS non installé** : fichier ou copies présents → « Information » seulement (ancien fichier sans effet, il peut rester) ; aucune réparation recommandée. **GALSS installé** : pour chaque `CANAL<n>`, `TCanal=1` dont le port `COM<Index>` n'existe pas → « Problème » ; `TCanal=3` dont le lecteur nommé dans `Caracteristiques` n'est pas branché → « À surveiller » ; copie dans un profil → « À surveiller ». Le retrait réversible reste proposé en option dans le détail, seulement si tous les lecteurs sont en PC/SC et si `sedica.ini` ne désigne aucune ressource du GALSS. Exemplaire : `tests/fixtures/galss/`. |
| CAR-11 | Notifications d'arrivée et de départ des périphériques lecteurs de cartes ; chemin d'emplacement USB du périphérique (propriété « Location paths » du périphérique Windows) | Départ → « À surveiller », puis « Problème » s'il n'est pas revenu après 2 minutes. Aucune connexion au lecteur. |
| CAR-12 | Nom PC/SC et chemin d'emplacement à chaque arrivée ; nom habituel = nom observé de façon stable pendant 7 jours (ou le premier vu) | Revenu sous un autre nom ou sur un autre port → « Problème » (réparation simple `card.restart_detection`). La correspondance nom ↔ port passe par le périphérique Windows, jamais par une connexion au lecteur (`SCardConnect` est réservé à CAR-10). |

## BCB

| Code | Sources | Règle |
| --- | --- | --- |
| BCB-01 | Premier niveau de `C:\BCB` (noms et tailles) ; `C:\BCB\BCBUpdate\bcbupd.exe` ; dossier `C:\BCB\BDMED` sur le serveur et le poste unique | « Problème » si `C:\BCB` ou `bcbupd.exe` manque, si moins de 150 tables `BCB*.DAT` (186 sur le relevé réel), si une table `.DAT` est vide, ou si un `.DAT` n'a pas son `.NDX` hors exceptions des valeurs de référence (`BCBPRONL.DAT`). Seuil et exceptions dans les valeurs de référence, car la liste change avec les versions de la BCB. Relevé : `tests/fixtures/bcb/liste-C-BCB.txt`. |
| BCB-02 | Architecture d'`AlmaProV4.exe` (en-tête PE) ; bibliothèque attendue : `bcb64.dll` pour AlmaPro 64 bits, `bcb32.dll` pour 32 bits ; cherchée dans `<AlmaPro>` puis dans le dossier système de la même architecture (`System32` pour 64 bits, `SysWOW64` pour 32 bits) ; en-tête PE et version de fichier. Si AlmaPro tourne : chemin de la bibliothèque réellement chargée (modules du processus `AlmaProV4.exe`), qui prime | « Problème » si la bibliothèque attendue est introuvable dans ces deux dossiers, si la première trouvée n'a pas l'architecture d'AlmaPro, ou si une copie dans `<AlmaPro>` est plus ancienne que celle du dossier système (elle passe avant). « Information » : copie dans `<AlmaPro>\PatchBCB` (non chargée), `BCB16.dll` (ignorée). Relevé réel : `tests/fixtures/bcb/releve-bibliotheques.txt` (résultat attendu : OK). |
| BCB-03 | Champ `dateExpiration` (mois/année) de `C:\BCB\BCBUpdate\bcbVersions.bin`, lu selon `knowledge/fichiers-almapro.md` (code d'abonnement et numéro ADELI sautés) ; jamais `pbcb.inf` ni `inca.xml` | Fin d'abonnement = dernier jour du mois indiqué. « À surveiller » à 20 jours de cette date (réglable), « Problème » une fois passée. Fichier absent ou illisible → rappel « Information » qui ouvre BCBUpdate. Version de démonstration (champ `typeAbonnement` égal à une valeur de démonstration des valeurs de référence, à relever : point 49) → « À surveiller », avec la date de fin des deux mois si `dateExpiration` la donne. Exemplaire : `tests/fixtures/bcb/bcbVersions-synthetique.bin` (05/2027 → OK le 12 décembre 2026). |

## Système

| Code | Sources | Règle |
| --- | --- | --- |
| SYS-01 | Espace libre de C: | Moins de 10 Go → « À surveiller », moins de 3 Go → « Problème » (réglables). |
| SYS-06 | Client : écart avec l'heure du serveur, mesuré à chaque signal de présence (heure envoyée par le serveur, moitié du temps aller-retour retranchée). Serveur : réponse de la requête NTP de TEL-02 | Écart supérieur à 2 minutes → « À surveiller ». Pas de référence disponible → « Non vérifié ». |
| SYS-07 | Fuseau du poste (`TimeZoneInfo.Local`) : décalage et règles d'heure d'été, comparés au fuseau du cabinet | Différent → « Problème ». Même décalage mais nom différent → OK, conseil d'harmoniser dans le détail. |
| SYS-08 | Service `W32Time` (état) ; dernière synchronisation réussie (journal du service de temps de Windows) | Arrêté, ou dernière synchronisation de plus de 7 jours → « À surveiller ». Date introuvable → seul l'état du service compte. |
| SYS-13 | Mise en veille automatique sur secteur du plan d'alimentation actif (lecture du réglage de veille du plan actif) | Serveur avec mise en veille sur secteur différente de « Jamais » → « Problème ». |

## Tailscale

Source unique : `tailscale.exe status --json` (chemin complet, signature vérifiée), plus la
catégorie de la carte Tailscale et les temps d'aller-retour mesurés par Vigie lui-même.

| Code | Règle |
| --- | --- |
| TSN-01 | État du service Tailscale autre que « en marche » ou serveur absent des pairs en ligne → « Problème ». |
| TSN-02 | Expiration de la clé du poste dans moins de 14 jours → « À surveiller » ; expirée → « Problème ». |
| TSN-03 | Serveur : Tailscale non connecté au démarrage du service avant toute ouverture de session → « Problème ». Poste à distance : règle de la section 7. |
| TSN-04 | Carte Tailscale classée Public sur le serveur ou un poste à distance → « Problème » (réparation `tsn.set_private`). |
| TSN-05 | Liaison relayée (pas d'adresse directe vers le serveur dans l'état de Tailscale) ou temps d'aller-retour mesuré par Vigie au-dessus des seuils des valeurs de référence → « À surveiller » / « Problème ». |

## Contrôles croisés du lot A

| Code | Règle |
| --- | --- |
| CAB-01 | Groupe de travail de chaque poste comparé au serveur ; différent → « Problème ». |
| CAB-02 | Version d'AlmaPro (almaver.ini, à défaut MedicalProject.ini) différente de celle du serveur → « À surveiller ». |
| CAB-03 | Adresse du serveur inscrite sur chaque client (SERVERNAME résolu) comparée aux adresses réelles du serveur (cabinet et Tailscale) → « Problème » si aucune ne correspond. |
| CAB-04 | Tableau des résultats NET-06, NET-07, NET-08 de chaque client ; « Problème » si un client échoue. |
| CAB-05 | Plus d'un poste dont la configuration d'AlmaPro place la base sur lui-même → « Problème ». |
| CAB-08 | Décalage, règles d'heure d'été et heure de chaque poste comparés au serveur → « Problème » au-delà de 2 minutes ou si le décalage diffère. |
