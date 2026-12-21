# Arbitrages de l'étape 0

Décisions prises le 21 décembre 2026 sur les questions ouvertes des quatre fiches
(`canal-local.md` : 14, `protocole.md` : 24, `roles.md` : 16, `stockage.md` : 21, soit 75).
Chaque décision remplace la question du même numéro. Une fois reportées dans les fiches,
les sections « Questions » disparaissent ; ce fichier reste comme trace.

Principe suivi : la solution la plus simple qui respecte le cahier des charges. Rien
de ce qui suit n'ajoute de fonction visible ; tout texte montré à l'utilisateur suit
`knowledge/textes-interface.md`.

## Règles communes aux quatre fiches

- **Tailles** : en octets binaires. 1 Mo = 1 048 576 octets, 1 Ko = 1 024 octets. Un
  plafond porte sur le JSON en UTF-8 seul, jamais sur l'en-tête de longueur.
- **Horodatage** : ISO 8601 avec décalage, à la seconde, sans fraction
  (`2026-12-04T16:42:07+04:00`).
- **Empreinte SHA-256** : 64 caractères hexadécimaux en minuscules.
- **Octets dans le JSON** : Base64 standard avec remplissage (RFC 4648, §4).
- **Identifiant de message `id`** : UUID version 4, format `D` en minuscules
  (`Guid.NewGuid().ToString("D")`).
- **Fuseau horaire du cabinet** : identifiant de fuseau Windows (`Romance Standard Time`,
  `Mauritius Standard Time`…), jamais un décalage fixe comme `UTC+04:00`, qui ignore
  l'heure d'été. L'écran affiche le nom lisible de Windows.
- **Noms des rôles** (partout, JSON et code) : `serveur`, `posteCabinet`,
  `posteADistance`, `posteAccesDistant`, `posteUnique`.
- **Noms des tâches de fond** (partout) : `controlesLegers`, `controlesLourds`,
  `pannesConnues`, `mesureTailles`, `miseAJour`, `copiesConfiguration`,
  `reveilProgramme`, `extinctionProgrammee`. « Lancer maintenant » accepte les six
  premières seulement : le réveil et l'extinction ne se lancent jamais à la main par ce
  bouton (on n'éteint pas un cabinet par erreur depuis les Paramètres).
- **Niveau « ne concerne pas »** : une seule valeur, `sansObjet`, toujours affichée
  « Ne concerne pas ce poste ». Le libellé « Sans objet » n'existe plus nulle part.
  En mode Simple, les contrôles `sansObjet` ne sont pas listés dans le diagnostic (moins
  de lignes pour un utilisateur novice) ; en mode Expert, ils le sont. Le rapport garde
  la rubrique avec la mention, comme le prévoit le cahier des charges (section 10).
- **Moment calme** : 15 minutes sans clavier ni souris (section 3, « Sobriété »). Le
  « 10 minutes » de la section 3 est corrigé dans le cahier des charges.

## `canal-local.md`

1. **Contenus de plus de 64 Ko** : en morceaux sur le canal, type `morceau`, avec
   `reponseA` = `id` de la demande, `index` à partir de 0, 32 768 octets de données au
   plus par morceau (64 Ko une fois en Base64 et dans l'enveloppe), SHA-256 du tout dans
   le premier message, 16 Mo au plus par transfert. Exception : le zip des journaux.
   Le service lit les journaux en tant que Système, puis écrit le zip **sous l'identité
   de l'appelant** (`ImpersonateNamedPipeClient`) dans `Documents\Vigie\Journaux\` ; il ne
   renvoie que le chemin.
2. **Une seule connexion duplex** par icône, ouverte à l'ouverture de session, gardée
   tant que la session dure ; demandes et réponses des deux sens reliées par `id` et
   `reponseA`, comme entre postes. La fenêtre ouvre sa propre connexion tant qu'elle est
   ouverte. Une instance `--admin` ouvre une connexion pour un seul échange, puis la
   ferme.
3. **`code.cabinet.lire`** : niveau 3 (administrateur Windows, jeton élevé), sur le
   serveur seulement. Le code de protection n'est pas demandé pour la simple
   consultation (le cahier des charges protège le changement, pas la lecture).
4. **`tache.lancer`, `carte.tester`, `bcbupdate.ouvrir`** : niveau 2, confirmé.
5. **Ligne de commande `--admin`** : `Vigie.App.exe --admin <type> [<action>]`. Elle sert
   seulement à l'affichage (quel écran de confirmation montrer). **Le service ne lit pas
   la ligne de commande** de l'appelant : la sécurité repose sur le programme reconnu,
   le jeton élevé, le code de protection et la revérification des paramètres, dans le
   même échange. Le cas de test « `--admin` avec une autre action que la demande » est
   retiré.
6. **Réglages du poste** :
   - nom du poste et rôle : niveau 3, type `reglage.poste` ;
   - mode Simple ou Expert : niveau 2, mais refusé avec `codeRequis` si le code de
     protection est actif et que cette session n'a pas l'autorisation de 10 minutes ;
   - « Ne pas déranger » : niveau 2, libre.
7. **Nouveau code cabinet** : généré par le service, même format (deux lettres sans I ni
   O, quatre chiffres). L'administrateur ne le choisit jamais (pas de code faible).
8. **Moment calme** : 15 minutes (voir les règles communes).
9. **Version de test non signée** : le canal accepte un appelant non signé **seulement si
   le service lui-même n'est pas signé**. Un service signé exige que l'appelant porte la
   même signature que lui.
10. **« 64 Ko »** : 65 536 octets de JSON en UTF-8 (le canal est en mode message, sans
    en-tête de longueur).
11. **Installation et appairage par le canal** :
    - `Vigie.App.exe --installer` est lancé élevé par l'installateur : ses demandes sont
      de niveau 3 ;
    - nouveaux `type` de niveau 3 : `installation.terminer` (rôle confirmé, nom du
      cabinet et fuseau sur le serveur), `appairage.rejoindre` (« Rejoindre le cabinet »
      et « Rejoindre un autre serveur » : porte le code cabinet saisi, seul message du
      canal où il passe, oublié aussitôt l'échange fini), `role.devenirServeur` (« Ce
      poste devient le serveur du cabinet »), `desinstallation.autoriser` (vérifie le
      code de protection pour le programme de désinstallation, ou `/PROTECTION=…`).
12. **`reponseA`** : obligatoire dans l'enveloppe, `null` hors réponse, comme entre postes.
13. **Après 10 rejets** : connexion fermée, événement noté, et les nouvelles connexions du
    même processus refusées pendant 1 minute. Rien de plus : un programme Vigie reconnu
    qui envoie des messages faux est une anomalie à journaliser, pas un utilisateur à
    punir.
14. **PDF au registre** : oui. Après avoir créé le PDF, la fenêtre envoie
    `rapport.pdf.enregistrer` (niveau 2) avec l'identifiant du rapport et le SHA-256 des
    octets du PDF. Le service l'inscrit au registre local et le transmet au serveur
    (`rapport.pdf`, protocole). Un PDF a **sa propre empreinte**, différente de celle du
    HTML (voir les corrections en fin de fichier).

## `protocole.md`

1. **`id`** : UUID version 4 (règles communes).
2. **Demande de certificat** : PKCS#10 en DER, Base64 ; clé ECDSA P-256 créée dans le
   magasin de clés de Windows (CNG), non exportable (`CertificateRequest`).
3. **Reprise après coupure** : le serveur recommence à l'index 0. Simple et sûr ; les
   fichiers sont petits et distribués à un moment calme.
4. **Taille maximale d'un installateur** : 200 Mo (209 715 200 octets). Au-delà, le
   serveur ne l'annonce pas et le note dans le journal.
5. **Débit de distribution** : 1 Mo/s au total depuis le serveur, un poste à la fois.
6. **Nom de session dans `presence`** : toujours envoyé quand une session est ouverte.
   La rubrique « Postes du cabinet » montre l'utilisateur connecté (section 5) ; le
   réglage « Masquer les noms d'utilisateurs » ne concerne que le rapport.
7. **Identité SRP** : valeur fixe `vigie-cabinet`. Un seul vérificateur par cabinet ; le
   code est le seul secret.
8. **`tache.demande` / `tache.reponse`** (C→S) : ajoutés, pour « Lancer maintenant » d'une
   tâche du serveur depuis un client. `id` de tâche parmi `pannesConnues`, `miseAJour`,
   `mesureTailles` ; toute autre valeur : rejet.
9. **`alerte.poste` / `alerte.poste.accuse`** : ajoutés. Le serveur choisit le poste
   d'alerte (section 5) et envoie `code`, `niveau`, `nomPosteConcerne`, `heure` ; le
   poste répond `affichee` ou `retenue` (AlmaPro utilisé, plein écran, aucune session).
   Le texte est reconstruit depuis `Vigie.Texts`.
10. **Consultation d'un fichier d'un autre poste** : oui en V1, lecture seule, depuis le
    serveur. `fichier.consultation` (S→C) et `fichier.consultation.reponse` (C→S).
    Secrets masqués **sur le poste source** avant l'envoi ; `uninstall.ini` refusé ;
    1 Mo au plus, sinon morceaux comme les autres fichiers.
11. **Plan du réseau** : pas de message propre. Les adresses déjà listées suffisent ; le
    balayage des appareils non Vigie se fait sur le serveur seul, à la demande ; la
    personnalisation reste sur le serveur.
12. **Cadence de `cabinet.etat`** : un envoi complet après `ouverture.reponse`, puis à
    chaque changement (état d'un poste, résultat, croisé), regroupé : un envoi toutes
    les 5 secondes au plus.
13. **Dossier de sauvegarde AlmaPro** : jamais envoyé aux clients. Le champ
    `dossierSauvegardeAlmapro` sort du message `reglages` ; il reste dans l'état du
    serveur.
14. **Ancien certificat après renouvellement** : accepté jusqu'à sa date de fin, sauf
    révocation.
15. **Réponse de découverte** : celle du cahier des charges (section 16) : nom Windows du
    serveur et version de Vigie. Ni port (il est fixe), ni empreinte de l'autorité : la
    confiance vient seulement du TLS. Le « Décidé » de la fiche est corrigé en ce sens.
16. **`veille` et `arret`** : sans réponse. Le client attend au plus 2 secondes que
    l'envoi parte, puis laisse Windows continuer.
17. **Rejeu d'appairage** : toute `appairage.preuve` refusée compte comme un essai, rejeu
    compris. Une connexion abandonnée avant la preuve ne compte pas.
18. **Format de la découverte UDP** : JSON en UTF-8, 512 octets au plus dans chaque sens.
    Demande `{"vigie":"decouverte","v":1}` ; réponse
    `{"vigie":"serveur","v":1,"nomWindows":"SERVEUR-CAB","versionVigie":"0.1.0"}`. Tout
    autre paquet est ignoré sans réponse. Le « Décidé » de la fiche est corrigé.
19. **Encodages** : règles communes.
20. **HMAC d'appairage**, sans séparateur (champs de longueur fixe) :
    - client : HMAC-SHA-256(K, `"vigie-appairage-client-v1"` ‖ liaison TLS ‖
      SHA-256(certificat de l'autorité, DER) ‖ SHA-256(demande de certificat, DER)) ;
    - serveur : HMAC-SHA-256(K, `"vigie-appairage-serveur-v1"` ‖ liaison TLS ‖
      SHA-256(certificat de l'autorité, DER) ‖ SHA-256(certificat du poste, DER)) ;
    - « liaison TLS » = liaison de canal `tls-server-end-point` (RFC 5929, 32 octets,
      `ChannelBindingKind.Endpoint`), identique des deux côtés ; K = clé de session SRP.
21. **« 1 Mo » et « 64 Ko »** : 1 048 576 octets de JSON (sans les 4 octets de longueur) ;
    un morceau de fichier = 65 536 octets de données **avant** Base64.
22. **10 rejets en 1 minute** : fenêtre glissante de 60 secondes.
23. **Renouvellement trop tôt** : le client ne demande qu'à 30 jours ou moins de la fin ;
    le serveur accepte jusqu'à 32 jours (écart d'horloge). Plus tôt : rejet sans détail,
    compté comme un rejet.
24. **Premier `index`** : 0.

Nouveaux `type` à ajouter à la liste fermée : `tache.demande`, `tache.reponse`,
`alerte.poste`, `alerte.poste.accuse`, `fichier.consultation`,
`fichier.consultation.reponse`, `rapport.pdf`, `rapport.pdf.accuse`.

## `roles.md`

1. **ALM-12** : postes du cabinet seulement. Ailleurs : `sansObjet`.
2. **ALM-14 sur un poste à distance** : `sansObjet` ; il joint le serveur, CAB-02 compare
   les versions.
3. **NET-04** : ne s'affiche que si NET-08 échoue ; NET-08 n'existe que sur les clients.
   Serveur, poste unique, poste en accès distant : `sansObjet`.
4. **NET-06 à NET-09 sur le poste en accès distant** : `sansObjet` (pas de serveur Vigie
   joignable ; l'accès distant est suivi par ALM-14, TEL-07 et TEL-08).
5. **NET-10** : exécuté sur les postes du cabinet et à distance. Serveur (c'est la
   référence ; CAB-01 compare), poste unique et poste en accès distant : `sansObjet`.
6. **TSN-03** : serveur, et poste à distance utilisé par plusieurs comptes Windows,
   comme le catalogue. Ailleurs : `sansObjet`.
7. **TSN-04** : serveur et postes à distance seulement. Ailleurs : `sansObjet`, même si
   Tailscale est installé.
8. **TSN-05, TSN-06, TSN-07 sur le poste en accès distant** : `sansObjet` (il passe par
   l'accès distant d'AlmaPro, pas par Tailscale).
9. **BCB-06 sur le poste en accès distant** : exécuté. Sans partage de BDMED à travers
   Internet, ses posologies personnelles restent sur le poste, hors de la sauvegarde du
   serveur : c'est exactement le risque que BCB-06 signale.
10. **Libellé** : une seule valeur, `sansObjet`, affichée « Ne concerne pas ce poste »
    (règles communes). Le tableau ne garde que « Exécuté », « Exécuté (si …) » et
    « Ne concerne pas ce poste ».
11. **Contrôles croisés sur un poste du cabinet ou à distance** : calculés par le serveur
    seul, reçus par `cabinet.etat`, affichés dans « Postes du cabinet » et sur l'Accueil.
    Valeur de la case : « Calculé par le serveur, affiché ici ».
12. **Adresse publique dans SERVERNAME, serveur Vigie joignable** : le poste est dans le
    cabinet (ou relié par Tailscale). Rôle : poste du cabinet (ou à distance), et ALM-12
    « À surveiller » : AlmaPro passe par l'accès distant alors que le réseau du cabinet
    est là.
13. **SYS-05** : exécuté sur le serveur et les postes du cabinet (un client peut réveiller
    le serveur, le serveur réveille les postes). Poste à distance, poste en accès
    distant, poste unique : `sansObjet`.
14. **Fichiers d'essai** : oui, avant le jalon 2, deux fichiers synthétiques :
    `MedicalProject-poste-unique.ini` (base ici, pas de `[CHEMIN]` ; l'absence de partage
    est un fait Windows simulé dans le test) et `MedicalProject-adresse-publique.ini`
    (SERVERNAME `203.0.113.10`, adresse réservée à la documentation, RFC 5737). Les
    fichiers réels les remplaceront quand ils arriveront (points 29 et 32).
15. **ALM-14 sur le serveur et le poste unique** : `sansObjet`.
16. **TSN-07** : selon le réseau du moment, pas selon le rôle enregistré. Et la détection
    est précisée : **le rôle suit le chemin par lequel le serveur Vigie répond**, pas la
    forme de l'adresse dans SERVERNAME. Serveur trouvé sur le réseau local → poste du
    cabinet (avec TSN-07 si SERVERNAME est une adresse Tailscale) ; serveur joignable
    seulement par Tailscale → poste à distance. Le cas réel `reel-4.4.1.3` au cabinet
    donne donc « Poste du cabinet » et TSN-07 « À surveiller ». TSN-07 s'exécute sur les
    postes du cabinet et les postes à distance présents au cabinet. L'étape 4 du
    « Décidé » de la fiche est corrigée en ce sens.

## `stockage.md`

1. **Tailles maximales** : `etat.json` 1 Mo ; un fichier de `resultats\` 1 Mo ; une ligne
   d'historique 8 Ko ; `rapports-registre.json` 2 Mo. Au-delà : écriture refusée et
   notée ; à la lecture, fichier mis de côté `.illisible`.
2. **Unités** : binaires (règles communes). Le seuil de 90 % porte sur 104 857 600
   octets.
3. **Blobs DPAPI** : un fichier par secret, `ProgramData\Vigie\secrets\<reference>.bin`.
   Dossier réservé au compte Système (pas aux Administrateurs). Chaque secret est chiffré
   avec une entropie propre à son usage.
4. **Code cabinet** : chiffré DPAPI (portée machine) en plus du vérificateur SRP, sur le
   serveur seulement : le cahier des charges veut qu'un administrateur puisse le
   consulter.
5. **`planReseau`** :
   `{"appareils":[{"adresseMaterielle":"…","nom":"Imprimante accueil","masque":false,"position":{"x":3,"y":1}}]}`.
   Clé : adresse matérielle. Position en cases de grille. 200 appareils au plus.
6. **« Résumés compacts »** : la même ligne JSON, réduite aux champs utiles (aucun texte,
   aucun détail technique superflu). Pas de second format.
7. **`resultats\`** : un dossier par poste. `dernier.json` = dernier résultat de chaque
   contrôle (source de l'affichage). `AAAA-MM-JJ.jsonl` = une ligne seulement quand le
   niveau d'un contrôle change (pas toutes les 15 minutes). Ce sont ces fichiers datés
   qui partent après 30 jours si le budget l'exige.
8. **`file.exists` et `file.version`** : `arg` pris dans une liste fermée de chemins
   (avec jetons `<AlmaPro>`, `<BCB>`, `<ProgramFiles>`…), tenue dans
   `knowledge/schema.json`. Un fichier de pannes connues ne peut pas faire sonder un
   chemin quelconque (un nom de fichier peut contenir un nom de patient).
9. **`windows.edition`** : ajouté aux faits du moteur (Famille et Pro ne se soignent pas
   pareil). Le cahier des charges (section 11) et `knowledge/schema.json` sont mis à jour.
10. **`api_lec.ini`** : aucun fait tant que le fichier n'a pas été vu (point 1 de la
    section 18). En attendant, la partie concernée de CAR-08 rend « Non vérifié ».
11. **Ligne illisible au milieu d'un `.jsonl`** : ignorée et notée ; les autres lignes
    sont lues ; le fichier n'est pas mis de côté.
12. **Historique de plus de 12 mois** : effacé à l'échéance, au moment calme, même sous
    le budget (conservation limitée à ce qui sert).
13. **Plafond encore dépassé après l'ordre d'effacement** : Vigie ne garde plus que
    `dernier.json` pour chaque poste (plus de fichiers datés), garde tout l'historique de
    12 mois, et affiche l'Information une fois. Il n'efface jamais l'historique de moins
    de 12 mois.
14. **Dernière copie valide** : oui, `etat.json.bak`, produite à chaque écriture réussie
    par le paramètre de sauvegarde de `File.Replace`. Même règle pour
    `rapports-registre.json`.
15. **Faits locaux hors liste d'envoi** : internes à `Vigie.Checks`, sans clé de fait
    stockée ; ils n'apparaissent que dans `details` des résultats, en liste blanche.
16. **`windows.updates`** :
    `{"installees":[{"kb":"KB5048667","date":"2026-12-10"}],"enAttente":2,"redemarrageEnAttente":true}`,
    mises à jour installées depuis 90 jours.
17. **`apps.installed`** : tous les logiciels déclarés à Windows (nom affiché, éditeur,
    version), **sur le poste seulement** : jamais envoyés au serveur, jamais dans le
    rapport, sauf le nom d'un logiciel cité par une panne connue qui s'applique.
18. **Fichier temporaire resté après une coupure** : supprimé au démarrage (suffixe
    `.vigie-tmp`), jamais chargé.
19. **Identifiants de l'historique** :
    - `genre` : `reparation`, `annulation`, `verification`, `reglage`, `extinction`,
      `alerte`, `protection`, `tache`, `miseAJour`, `fichier`, `role`, `appairage`,
      `service`, `rapport` ;
    - `resultat` : `fait`, `echec`, `refuse`, `annule`, `sansEffet` ;
    - `action` hors section 9 : le `type` du canal local ou du protocole qui l'a
      déclenchée (`reglage.cabinet`, `tache.lancer`, `poste.retirer`…), plus
      `extinction.programmee`, `protection.echec`, `protection.alerte`,
      `service.demarrage`, `miseAJour.installee` ;
    - `raison` d'extinction : les mêmes valeurs que `extinction.retour` du protocole.
20. **`schema`** : entier, `1`. Il augmente seulement pour un changement incompatible ;
    Vigie sait lire la version précédente et la convertit.
21. **`service.state`**, liste fermée : `mysql` (nom réel lu dans `uninstall.ini` /
    `my.ini`), `carteAPuce` (SCardSvr), `detectionCarte` (ScDeviceEnum), `impression`
    (Spooler), `heure` (W32Time), `filezilla` (FileZilla Server), `tailscale`,
    `defender` (WinDefend). Un nouveau service exige d'abord un contrôle du catalogue qui
    s'en sert.

## Corrections relevées hors des questions

- `canal-local.md`, `rapport.creer` : l'exemple porte `"format": "deux"`, absent de la
  liste ; mettre `pdfEtHtml`.
- `canal-local.md`, `etat.lire` : `accesDistant` devient `posteAccesDistant` (règles
  communes). Même chose dans `stockage.md`.
- `canal-local.md`, `taches.lire` et `tache.lancer` : noms de tâches alignés sur les
  règles communes ; réveil et extinction exclus de `tache.lancer`.
- `protocole.md`, `presence` : `nomSession` envoyé dès qu'une session est ouverte
  (question 6).
- `protocole.md`, `reglages` et `stockage.md`, `etat.json` : `fuseau` = identifiant de
  fuseau Windows.
- `protocole.md`, `rapport.demande` : retirer « PDF : même identifiant et même
  empreinte » ; le PDF passe par `rapport.pdf` avec sa propre empreinte.
- `stockage.md`, `rapports-registre.json` : `empreinteSha256` est remplacé par
  `empreinteHtml` et `empreintePdf` (`null` tant que le PDF n'existe pas). Vérifier un
  PDF compare ses octets à `empreintePdf`, un HTML à `empreinteHtml`.
- `roles.md` : le tableau n'utilise plus « Sans objet » (question 10) et les cases
  « À trancher » reçoivent les valeurs ci-dessus.
- Les quatre fiches : les sections « Questions » disparaissent après report, et le
  « Décidé » de `protocole.md` (découverte) et de `roles.md` (étape 4 de la détection)
  est corrigé comme indiqué. Le cahier des charges ne fixait pas ces deux points :
  la correction ne le contredit pas.
