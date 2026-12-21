# Exemples de fichiers AlmaPro pour les tests

Règles de lecture : `knowledge/fichiers-almapro.md`. Chaque fichier ci-dessous a un test
qui vérifie exactement le résultat attendu. Ne jamais « nettoyer » ces fichiers : leurs
encodages, fins de ligne et défauts sont voulus (ouvrir et réenregistrer avec un éditeur
peut les changer ; les modifier seulement par script, octet par octet).

## `reel-4.4.1.3/` — vraie installation, anonymisée

Fichiers reçus les 5 et 6 décembre 2026, AlmaPro 4.4.1.3, poste client relié au serveur
par Tailscale. Seules modifications : l'adresse Tailscale du serveur remplacée par
`100.64.12.34`, le nom de la session Windows par `utilisateur`, le nom de l'organisation
OneDrive par `CABINET`.

| Fichier | Particularité | Résultat attendu |
| --- | --- | --- |
| `MedicalProject.ini` | ASCII, CRLF ; sections de préférences à ignorer | version 4.4.1.3 ; SERVERNAME `100.64.12.34` (adresse Tailscale) ; CHEMIN_RESEAU `\\100.64.12.34\almapro` ; NOM_PARTAGE_DISQUE_SERVEUR `C` ; REP_ALMAPRO_PARTAGE vrai ; REP_BDMED_PARTAGE vrai ; RECONNEXION_AUTOMATIQUE faux ; mode verbeux absent ; aucune autre clé dans le résultat |
| `almaver.ini` | ASCII, CRLF | version 4.4.1.3, égale à celle de MedicalProject.ini |
| `annuaire.ini` | ASCII, CRLF | DATEMAJ 2025-06-26, période 30 jours ; au 2026-12-05 : 527 jours, TEL-06 au niveau Information |
| `dmpconnect_params.ini` | une ligne, sans section, sans fin de ligne | DmpFrameDumpPath `.\TraceDMP`, résolu en `<dossier AlmaPro>\TraceDMP`, ajouté aux dossiers interdits |
| `uninstall.ini` | UTF-8 sans BOM, CRLF, commence par une ligne vide, 20 blocs dont 19 non vides | dossier MySQL `C:\Program Files\MySQL\MySQL Server 5.0` (ligne N0) ; liste de référence contenant `AlmaProV4.exe`, `dmp-connect.dll`, `mssconnect.dll`, `wd300msql64.DLL` ; aucune ligne de `exportalma\`, `imageexterne\` ni `C:\Users\` dans le résultat |

| `paramprescription.INI` | extension en majuscules | CheminMED `\\100.64.12.34\BDMED\`, même machine que SERVERNAME |
| `config.xml` | XML UTF-8, fins de ligne LF, éléments vides | serveur d'heure vide (réglage par défaut → TEL-02 « À surveiller ») ; niveaux de journal 1 et 0 (ALM-13 OK) ; dossier TransactionJS interdit ; proxy vide ; aucune valeur de `proxy/login`, `proxy/password` ni `psc/*` dans le résultat |
| `my.ini` | commentaires `#`, valeurs entre guillemets avec `/` | port 3306 ; datadir `c:/Program Files/MySQL/MySQL Server 5.0/Data/` ; bind-address absente ; aucune autre clé dans le résultat |
| `versinfo/*.versinfo` | lignes `Nom: valeur` ; nommés ici d'après leur dossier (correspondance à confirmer) | DmpConnect-JSON 1.8.14 (ae56ad92c1f0), dmp-connect 3.16.3 (2347d698ff15) deux fois, MssConnect 1.7.26 (d9c6e86c7705), x64 |
| `sedica.ini` | commentaires `;`, ligne faite d'un seul espace | 2 lecteurs SEDGAPSS, ressources TRANSPA1 (coupleur 1) et TRANSPA2 (coupleur 2) → CAR-07 ne propose pas le retrait de galss.ini |
| `alma_params.ini` | fichier de la bêta, copié à la main | fonction en essai CONVERSION_POSOS_BCB dans le détail d'ALM-07 |
| `VirtualStore-MedicalProject.ini` | copie trouvée dans `%LOCALAPPDATA%\VirtualStore\Windows\` du même poste ; version en trois nombres, pas de section `[CHEMIN]` | version 4.3.0 (= 4.3.0.0) ; aucun serveur ; comparée à `MedicalProject.ini` : différente → mention dans ALM-07 si AlmaPro n'est pas virtualisé (cas réel : « Non autorisée »), NET-09 « Problème » s'il l'est |
| `paramalma.ini` | fichier connu, jamais lu | le lecteur refuse de le lire (pas dans la liste) |

## `reel-serveur-4.4.0.9/` — serveur du même cabinet, anonymisé

| Fichier | Particularité | Résultat attendu |
| --- | --- | --- |
| `MedicalProject.ini` | pas de section `[CHEMIN]` ; section `[Sauvegarde]` en casse mixte ; nom de session remplacé par `utilisateur` | version 4.4.0.9 ; SERVERNAME absent → base sur ce poste (serveur si le dossier AlmaPro est partagé) ; dossier de sauvegarde `C:\Users\utilisateur\Desktop\Sauvegarde`, abrégé `C:\Users\…\Desktop\Sauvegarde` dans le rapport ; SAV-06 « Problème » si ce dossier est sur le même disque que la base ; avec le client de `reel-4.4.1.3/`, CAB-02 « À surveiller » (4.4.0.9 contre 4.4.1.3) |

Sous-dossier `sauvegarde-autonome/` (module de sauvegarde autonome du même serveur, contenus
retapés à l'identique, encodage Windows-1252 et CRLF supposés) :

| Fichier | Résultat attendu |
| --- | --- |
| `version.txt` | dernière sauvegarde le 2026-12-08 ; version d'AlmaPro sauvegardée 4.4.0.9 |
| `sauvegarde.txt` | aucun contenu interprété ; seule sa date de modification est retenue |

## `synthetiques/` — fabriqués pour les cas limites

À remplacer par de vrais fichiers dès que le cabinet pilote en fournit (points 29 à 33 de
la section 18 du cahier des charges).

| Fichier | Cas | Résultat attendu |
| --- | --- | --- |
| `MedicalProject-cabinet-lan.ini` | serveur à son adresse du cabinet | SERVERNAME `192.168.1.10`, pas une adresse Tailscale |
| `MedicalProject-acces-distant.ini` | RECONNEXION_AUTOMATIQUE=TRUE | ALM-12 « À surveiller » si le poste est sur le réseau du cabinet |
| `MedicalProject-verbeux.ini` | section `[DMP]` NIVEAUERREUR=5 | ALM-13 « À surveiller » |
| `MedicalProject-cle-double.ini` | SERVERNAME deux fois | première valeur gardée (`192.168.1.10`), comme Windows ; fait « clé en double » |
| `MedicalProject-ansi-casse.ini` | Windows-1252 avec accent, sections et clés en minuscules, espaces autour de `=`, booléens `true` et `False` | version 4.4.0.9 ; SERVERNAME `SERVEUR-CAB` (nom, à résoudre) ; REP_ALMAPRO_PARTAGE vrai ; REP_BDMED_PARTAGE faux ; la valeur accentuée n'apparaît pas dans le résultat |
| `MedicalProject-tronque.ini` | dernière ligne sans fin de ligne | SERVERNAME `192.168.1.1` lu normalement |
| `MedicalProject-poste-unique.ini` | pas de section `[CHEMIN]` ; base ici, partage simulé dans le test | SERVERNAME absent → base sur ce poste ; sans partage → poste unique |
| `MedicalProject-adresse-publique.ini` | SERVERNAME `203.0.113.10` (RFC 5737) | adresse publique ; sans serveur Vigie joignable → poste en accès distant |
| `almaver-ecart.ini` | 4.4.0.9 face à 4.4.1.3 | écart signalé dans le détail d'ALM-07 (Information) |
| `annuaire-a-jour.ini` | mise à jour récente | TEL-06 OK au 2026-12-05 |
| `annuaire-date-invalide.ini` | DATEMAJ impossible (mois 13) | TEL-06 « Non vérifié », jamais une fausse alerte |
