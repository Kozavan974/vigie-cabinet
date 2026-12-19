# Méthode de détection des contrôles du lot B déjà fixés

Même rôle que `knowledge/controles-lot-a.md` (mêmes règles communes : niveaux, délais,
« Non vérifié »), pour les contrôles du lot B dont la méthode est arrêtée. Les autres
contrôles du lot B suivent le catalogue du cahier des charges (section 7) et seront décrits
ici avant d'être codés. Toute API citée se vérifie d'abord sur Microsoft Learn.

## SYS-14 — Santé des disques

Contexte : service. Coût : léger (une fois par jour, et à chaque « Vérifier ce poste »).

| Source | Lecture |
| --- | --- |
| `MSFT_PhysicalDisk` (espace de noms `root\Microsoft\Windows\Storage`) | `FriendlyName`, `MediaType`, `BusType`, `HealthStatus` (0 sain, 1 avertissement, 2 défaillant), `OperationalStatus` |
| `MSFT_StorageReliabilityCounter` (associé à chaque disque physique) | `Wear` (%), `ReadErrorsUncorrected`, `Temperature`, `TemperatureMax`, `PowerOnHours` |
| Journal Système de Windows | nombre d'événements d'erreur disque sur 7 jours : sources `disk` (7, 51, 153) et `Ntfs` (55), par disque si possible ; jamais le texte des messages |

Règles, disque par disque (disques internes et disques USB qui répondent) :

- « Problème » : `HealthStatus` = 2 (Windows déclare le disque défaillant).
- « À surveiller » : `HealthStatus` = 1 ; ou `Wear` ≥ 90 % ; ou `ReadErrorsUncorrected` en
  hausse depuis la mesure précédente ; ou `Temperature` ≥ `TemperatureMax` ; ou au moins
  3 erreurs disque dans le journal sur 7 jours.
- Compteurs absents (contrôleur RAID, certains boîtiers USB, machine virtuelle) : la règle
  qui en dépend est ignorée, sans alerte. Si rien n'est lisible : « Non vérifié ».
- Les valeurs mesurées vont dans « Détails techniques » et dans le rapport (section 4.8).
- Sur le serveur, le texte rappelle la date de la dernière sauvegarde (SAV-01) et conseille
  d'en vérifier une aujourd'hui.
- Seuils (90 %, 3 erreurs, 7 jours) dans les valeurs de référence.

## SYS-15 — Impression

Contexte : service pour le service d'impression, les imprimantes et la file ; session (icône)
pour l'imprimante par défaut, qui dépend de la personne connectée.

| Source | Lecture |
| --- | --- |
| Service `Spooler` | état, type de démarrage |
| `Win32_Printer` | `Name`, `Default` (en session), `WorkOffline`, `PrinterStatus`, `DetectedErrorState` |
| `Win32_PrintJob` | **seulement** `JobId`, `TimeSubmitted`, `JobStatus`, `StatusMask` et le nom de l'imprimante, par une requête qui ne demande que ces propriétés. Jamais `Document`, `Owner`, `Notify`, `DataType` ni le contenu : le titre d'un document peut contenir un nom de patient |

Règles :

- « Problème » : service `Spooler` arrêté alors qu'au moins une imprimante est installée
  (réparation simple `print.restart_spooler`) ; ou un document est dans la file depuis plus de
  10 minutes (réglable) en erreur ou sans progresser entre deux mesures.
- « À surveiller » : aucune imprimante par défaut pour la personne connectée alors que des
  imprimantes sont installées.
- « Information » : imprimante par défaut hors ligne ou en erreur, sans document en attente
  (beaucoup d'imprimantes s'endorment ou sont éteintes le soir).
- Aucune imprimante installée : « Ne concerne pas ce poste ».
- La réparation ne supprime jamais un document : elle relance le service. Si le document
  reste bloqué, le guide ouvre la file d'attente de Windows (`ms-settings:printers`) pour
  que l'utilisateur annule lui-même le document.

## SEC-01 — Antivirus actif et à jour

Contexte : service. Coût : léger.

| Source | Lecture |
| --- | --- |
| Centre de sécurité Windows, API documentée `IWSCProductList` (`wscapi.h`, fournisseur antivirus) — Windows client seulement | pour chaque produit : nom, `ProductState` (actif, désactivé, en pause, expiré), `SignatureStatus` (à jour ou non) |
| Antivirus de Windows : `MSFT_MpComputerStatus` (`root\Microsoft\Windows\Defender`) | `AMRunningMode` (normal, passif…), `AntivirusEnabled`, `RealTimeProtectionEnabled`, `IsTamperProtected`, `AntivirusSignatureAge` (jours) |

Sur Windows Server (pas de Centre de sécurité) : seulement l'antivirus de Windows.

- « Problème » : aucun antivirus actif ; produit désactivé, en pause ou expiré ; antivirus de
  Windows en mode normal avec protection en temps réel coupée ; définitions de plus de 7 jours.
- « À surveiller » : définitions de 4 à 7 jours (ou `SignatureStatus` « pas à jour ») ;
  antivirus de Windows actif sans protection contre les modifications.
- Un autre antivirus actif et à jour met l'antivirus de Windows en mode passif : c'est normal,
  aucune alerte sur ce dernier.
- Seuils (3 et 7 jours) dans les valeurs de référence.

## BPR-11 — Verrouillage de la session et sortie de veille

Contexte : session (icône), réglages de la personne connectée.

| Source | Lecture |
| --- | --- |
| Stratégie `InactivityTimeoutSecs` (`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System`) | délai de verrouillage imposé à l'ordinateur |
| Écran de veille de la personne (`HKCU\Control Panel\Desktop` et sa stratégie dans `HKCU\Software\Policies\Microsoft\Windows\Control Panel\Desktop`) | `ScreenSaveActive`, `ScreenSaverIsSecure`, `ScreenSaveTimeOut` |
| Plan d'alimentation actif, réglage « Exiger un mot de passe à la sortie de veille » (`CONSOLELOCK`), sur secteur et sur batterie | 0 = pas de mot de passe |

- « À surveiller » : aucun verrouillage automatique (ni stratégie, ni écran de veille avec mot
  de passe), ou délai le plus court supérieur à 15 minutes ; ou pas de mot de passe à la sortie
  de veille.
- Le délai retenu est le plus court des deux mécanismes.

## BPR-14 — Comptes sans mot de passe et ouverture automatique

Contexte : service. Coût : léger ; essai des comptes une fois par semaine au plus.

**Ouverture automatique de session** (`HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon`) :

- `AutoAdminLogon` = `1` : « À surveiller » (« la session s'ouvre toute seule au démarrage »).
- En plus, une valeur `DefaultPassword` **existe** : « Problème » (« le mot de passe est
  enregistré en clair »). Vigie vérifie seulement que la valeur existe (taille et type, par une
  lecture sans tampon) : **il ne lit jamais son contenu**, ne le garde ni ne le journalise.
- Le conseil rappelle le lien avec SAV-11 et TSN-03 : garder une session ouverte et
  verrouillée sur le serveur, plutôt qu'une ouverture automatique.

**Comptes locaux sans mot de passe** (désactivé par défaut ; réglage avancé du cabinet
« Essai des comptes Windows sans mot de passe », à activer par la maintenance). Raisons,
vérifiées le 13 décembre 2026 : un essai avec mot de passe vide sur un compte qui en a un
compte comme une erreur de mot de passe, et les installations récentes de Windows 11 bloquent
un compte après 10 erreurs en 10 minutes ; un outil de surveillance d'entreprise peut prendre
des essais répétés pour une attaque. Réglage désactivé : seule la partie « ouverture
automatique » est contrôlée, et la ligne « comptes » du rapport dit « Non vérifié (essai
désactivé) ».

- Liste : comptes locaux activés (`NetUserEnum`, niveau 1), sauf les comptes intégrés
  désactivés ou de service (`Invité`, `DefaultAccount`, `WDAGUtilityAccount`). Jamais un
  compte de domaine. Un compte lié à un compte Microsoft, ou qui a un code PIN, n'est pas
  testé (il a forcément une protection).
- Essai : `LogonUser` avec un mot de passe vide, type de connexion réseau
  (`LOGON32_LOGON_NETWORK`), aucune session ouverte ni gardée.
  - `ERROR_ACCOUNT_RESTRICTION` (1327) : le compte n'a pas de mot de passe → « Problème » ;
  - `ERROR_LOGON_FAILURE` (1326) : le compte a un mot de passe → en ordre ;
  - réussite (la restriction des mots de passe vides a été désactivée) : « Problème », plus
    grave (accès par le réseau sans mot de passe) ;
  - autre réponse : « Non vérifié ».
- Précautions : une fois par semaine au plus et par compte ; jamais si une stratégie de
  blocage après erreurs est réglée et que le compte a déjà des erreurs récentes ; chaque essai
  laisse un « échec de connexion » dans le journal de sécurité de Windows : Vigie le note dans
  ses propres journaux et dans « Détails techniques » pour que la maintenance ne s'en inquiète
  pas. À confirmer au jalon 2 (point 45 du cahier des charges).
- Texte affiché : le nom du compte tel que Windows le montre à l'écran de connexion, jamais
  autre chose.

## BCB-04 — Âge de la BCB et mise à jour en attente

Contexte : service. Coût : léger (lecture de `bcbVersions.bin` et des `update_<n>.act`, règles
de `knowledge/fichiers-almapro.md`).

- Âge de la base = aujourd'hui − `dateMAJ` (jour/mois/année). La date des tables ne sert pas.
- « À surveiller » au-delà de `bcbWarnAgeDays` (45 jours par défaut), « Problème » au-delà de
  `bcbProblemAgeDays` (90 jours par défaut), valeurs de référence du fichier des pannes connues.
  Raison : la BCB installée reçoit une édition par mois, et un défaut de sécurité peut n'être
  corrigé que par elle (avis de sécurité de l'ANSM, mai 2025 : alerte d'interaction manquante
  corrigée par l'édition de mai).
- Paquet téléchargé et pas installé (`update_<n>.act` plus récent que `dateFichiers`,
  téléchargement complet) : « À surveiller » au moins, texte « mise à jour en attente ».
- Base trop ancienne et `erreurConnexion` = 1 : texte « BCBUpdate n'arrive plus à joindre Claude
  Bernard » avec le bouton « Contacter Claude Bernard » en plus de « Ouvrir BCBUpdate ».
- Aucune connexion de Vigie vers les serveurs de Claude Bernard (choix du 17 décembre 2026).


## SEC-06 — Accès distant d'AlmaPro en place sur le serveur

Contexte : service. Coût : léger (une fois par heure ; liaisons relevées à chaque contrôle
léger, toutes les 15 minutes : une connexion très courte peut échapper au relevé, la date
est donc indicative). Lectures : `knowledge/fichiers-almapro.md`, section 11.

- « Accès distant d'AlmaPro en place » = service FileZilla Server présent (en service ou non).
  En service : « À surveiller ». Arrêté et désactivé : « Information » (installé, pas utilisé).
- La carte regroupe ce qui relève de cette méthode : version de FileZilla Server, règles
  d'entrée ouvertes à toutes les adresses sur TCP 21 et sur le port de MySQL (profil Public
  compris), date de la dernière liaison à la base venue d'Internet (« jamais vue depuis
  l'installation de Vigie » possible : c'est l'indice qu'il ne sert plus).
- Tant que l'accès distant d'AlmaPro est en place, BPR-06 et BPR-07 ne créent pas de carte pour
  les ports 21 et de MySQL : leur constat apparaît dans « Détails techniques » de SEC-06.
  Les autres ports (445, 3389) restent à BPR-06 et BPR-08.
- Seul conseil : en parler avec la maintenance (garder s'il sert, l'arrêter sinon ; Tailscale
  comme autre méthode, qui n'ouvre rien). Aucune réparation, aucun bouton qui supprime ou
  restreint une règle. Jamais de conseil de mise à jour de FileZilla Server (ALMA demande la
  0.9.59 ; la 1.x s'installe autrement).
- Mémoire du rôle : le serveur garde « accès distant d'AlmaPro en place » pour l'extinction
  (`knowledge/extinction.md`) et pour la fenêtre des réparations (section 9 du cahier des
  charges : rappel de rouvrir AlmaPro sur le serveur).

## ALM-14 — Poste en accès distant d'AlmaPro

Contexte : service. Coût : léger (au démarrage, à chaque changement de réseau et de
`MedicalProject.ini`).

- Rôle « Poste en accès distant » (cahier des charges, section 4) : signes à confirmer
  (point 32) ; en attendant, `RECONNEXION_AUTOMATIQUE=TRUE` ou `SERVERNAME` qui désigne une
  adresse publique, alors que le poste n'est pas sur le réseau du cabinet (serveur Vigie
  injoignable, pas d'adresse Tailscale du cabinet).
- « Information » : version d'AlmaPro de ce poste (lecture comme ALM-07), rappel de garder la
  même qu'au cabinet. « À surveiller » si Vigie connaît la version du serveur (poste déjà
  appairé, dernière valeur reçue du serveur) et qu'elle diffère.
- BCB-01 à BCB-04 et BCB-07 s'appliquent normalement sur ce poste : c'est souvent un portable
  récent, où le contrôle intelligent des applications est actif.

## BCB-07 — Bibliothèque de la BCB bloquée par Windows

Contexte : service. Coût : léger (une fois par jour, et à chaque « Vérifier ce poste »).

| Source | Lecture |
| --- | --- |
| Registre `HKLM\SYSTEM\CurrentControlSet\Control\CI\Policy`, valeur `VerifiedAndReputablePolicyState` | 0 désactivé, 1 actif, 2 évaluation ; absente : contrôle inexistant sur ce Windows |
| Signature de `bcb64.dll` / `bcb.dll` (dossier de Windows et `C:\BCB`) | `WinVerifyTrust` (Authenticode), sans rien télécharger ; résultat : signée, non signée, signature invalide |
| Journal `Microsoft-Windows-CodeIntegrity/Operational` | événements 3033 et 3077 des 30 derniers jours dont le fichier visé est une bibliothèque de la BCB ; on garde le nom du fichier et la date, rien d'autre |

- « Problème » : au moins un événement 3033 ou 3077 visant une bibliothèque de la BCB.
- Pas d'événement, contrôle actif ou en évaluation, bibliothèque non signée : pas de carte
  BCB-07 ; le risque est ajouté au texte d'ALM-08 (une seule carte par cause).
- Contrôle désactivé ou absent : rien.
- Bouton « Contacter Claude Bernard » (demander une bibliothèque signée) ; le texte conseille
  aussi de prévenir ALMA et d'en parler à la maintenance. Jamais de désactivation du contrôle
  par Vigie (cahier des charges, section 9), jamais de lien vers une bibliothèque.
- Erreur affichée par AlmaPro dans ce cas : « Image incorrecte », code 0xc0e90002
  (STATUS_SYSTEM_INTEGRITY_POLICY_VIOLATION). À confirmer en laboratoire (point 50).

## TEL-07 — Wi-Fi de secours qui ne se connecte pas automatiquement

Contexte : service. Coût : léger (au démarrage, à chaque changement de réseau, une fois par
heure). Source : retour d'utilisateurs du forum AlmaPro (décembre 2026), à confirmer au
labo (point 51).

- Lecture : l'interface qui porte la route par défaut (Internet) ; si c'est une carte Wi-Fi,
  le profil du réseau utilisé (`WlanGetProfile`, champ `connectionMode`), sans jamais lire la
  clé. Indice « secours » : réseau signalé comme limité (coût de la connexion « metered » dans
  `INetworkCostManager`) ou nom d'un partage de connexion de téléphone ; à défaut, tout Wi-Fi
  qui apporte Internet est concerné.
- `connectionMode` = `manual` → « À surveiller ». `auto` → en ordre. Pas de Wi-Fi utilisé
  pour Internet → « Sans objet ».
- Réparation simple `net.wifi_autoconnect` : passe ce seul profil en `auto` (`WlanSetProfile`
  avec le profil relu juste avant, seule la valeur `connectionMode` changée) ; garde l'ancienne
  valeur pour l'annulation ; ne touche ni à l'ordre des réseaux ni aux autres profils.
- Le texte rappelle le bon montage : la box 4G/5G branchée en secours de la box du cabinet
  (ou le partage de connexion sur le seul poste qui en a besoin), pas à la place de la box :
  sinon les postes changent de réseau et ne voient plus le serveur (CAB-09).

## TEL-08 — Internet revenu ou changé alors qu'AlmaPro était ouvert

Contexte : service, avec l'aide de l'icône (heure de démarrage d'AlmaPro dans la session).
Coût : nul hors événement (abonnement aux changements de réseau déjà utilisé par Vigie).

- Événement : la connexion à Internet passe d'absente à présente, ou la route par défaut
  change d'interface ou de passerelle (fibre vers 4G, ou l'inverse), alors qu'un processus
  AlmaPro tourne depuis avant ce changement.
- → « À surveiller », sans notification. Le constat disparaît seul quand AlmaPro a été
  relancé après le changement, ou après un redémarrage du poste.
- Pas de réparation : un guide en trois gestes (enregistrer son travail, fermer AlmaPro,
  redémarrer le poste). Si le labo montre que rouvrir AlmaPro suffit (point 51), le guide
  devient « fermez puis rouvrez AlmaPro ».
- La recherche « erreur API carte Vitale », « 4G », « fibre coupée » doit mener au groupe
  « DMP et téléservices » (synonymes à ajouter dans l'atelier de la base du manuel).
