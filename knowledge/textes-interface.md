# Textes de l'interface

Référence des textes que lit l'utilisateur de Vigie : règles, lexique, textes communs et
textes des contrôles du lot A. Les fichiers de `src/Vigie.Texts` en sont la transcription
(une clé par texte). Le cahier des charges décrit ce que Vigie fait ; ce fichier dit
**comment il le dit**. En cas d'écart de sens, le cahier des charges l'emporte ; en cas
d'écart de mots, ce fichier l'emporte.

Les détails techniques (fichiers, adresses, codes d'erreur, noms de services) ne vont que
dans « Détails techniques », replié, et dans le rapport. Leur source est
`knowledge/controles-lot-a.md`.

## 1. Pour qui on écrit

Un médecin, une secrétaire, un remplaçant, entre deux patients. Il ne connaît pas
l'informatique, il a peur de « casser quelque chose », il lit vite. Il doit comprendre en
une lecture :

1. **ce qui se passe**, en mots de cabinet ;
2. **si c'est grave**, maintenant ;
3. **quoi faire**, ou s'il n'y a rien à faire ;
4. **ce qui ne risque rien** (ses dossiers patients), quand c'est vrai.

## 2. Règles

Les règles de rédaction du cahier des charges (section 5) s'appliquent toutes. En plus :

- **Un message = quatre parties** : constat, conséquence (« Pourquoi c'est important »),
  « Que faire ? », et, si c'est vrai, une phrase qui rassure. Jamais un constat seul.
- **La gravité se dit en mots**, avec la pastille :
  - Problème : « AlmaPro ne fonctionne pas bien à cause de ce point. »
  - À surveiller : « Rien ne bloque aujourd'hui, mais il faudra s'en occuper. »
  - Information : « Rien à faire. »
  - Non vérifié : « Vigie n'a pas pu regarder ce point. Ce n'est pas forcément un problème. »
- **Jamais dans un constat, une conséquence ou une étape** : adresse IP, chemin de dossier,
  nom de fichier, code d'erreur, nom de service, numéro de port, nom de protocole, code de
  contrôle. Exception : ce que l'utilisateur doit lire ou taper tel quel à l'écran (le nom
  d'un bouton de Windows, le nom d'un poste, le code cabinet).
- **Jamais de reproche** : « Le réseau de ce poste est réglé sur Public », pas « Vous avez
  mal réglé le réseau ».
- **Toujours une sortie** : chaque fiche « Que faire ? » se termine par « Vous n'y arrivez
  pas ? Créez un rapport et envoyez-le à votre maintenance. » (et, quand le contact est
  rempli, « Appeler [nom de la maintenance] »).
- **Une seule chose à la fois** : une carte ne demande qu'une action. Si deux réparations
  sont nécessaires, Vigie les présente l'une après l'autre.
- **Les noms montrés sont ceux que l'utilisateur voit** : le nom choisi pour le poste
  (« Accueil »), pas le nom Windows ; « le serveur », pas « SERVEUR-CAB », sauf si le cabinet
  n'a pas donné de nom.
- **Les heures et dates en clair** : « aujourd'hui à 10 h 12 », « hier », « depuis 3 jours »,
  « le 4 décembre ». Jamais « 2026-12-04T10:12:00 ».

### Mots à remplacer

| Ne pas écrire | Écrire |
| --- | --- |
| appairage, appairer, réappairer | relier ce poste au cabinet, relier à nouveau |
| client, poste client | poste, poste du cabinet |
| service, service Windows (pour Vigie) | Vigie, la veille de Vigie |
| MySQL, base de données, instance | la base AlmaPro |
| port, règle de pare-feu, entrée TCP | autorisation dans le pare-feu |
| partage SMB, SMB1 | partage de dossiers, ancienne version du partage |
| profil réseau | type de réseau (Privé ou Public) |
| adresse IP | adresse du serveur (et seulement si nécessaire) |
| synchronisation NTP, serveur NTP | mise à l'heure automatique, serveur d'heure |
| fuseau horaire | heure locale du cabinet (« heure de La Réunion ») |
| PC/SC, GALSS, PSS, port COM | lecteur moderne, ancien système de lecture des cartes |
| Cryptolib CPS | logiciel de la carte CPS (Cryptolib CPS) |
| DLL, bibliothèque | un fichier d'AlmaPro, un fichier de la BCB |
| architecture 32 / 64 bits | version qui ne correspond pas à AlmaPro |
| session, ouverture de session | quand quelqu'un se connecte à Windows sur ce poste |
| droits d'administrateur, élévation, UAC | autorisation de Windows, mot de passe administrateur |
| certificat, signature, empreinte, révocation | (rien à l'écran ; « rapport authentique » pour un rapport) |
| journaux, logs | journaux de Vigie (seulement dans « Préparer les journaux ») |
| erreur, échec, invalide, corrompu, fatal, critique, attaque | ne fonctionne pas, ne répond pas, à corriger, risque |
| redémarrer le service | relancer |
| OK, Valider, Appliquer, Exécuter (boutons) | un verbe et un objet : « Démarrer la base AlmaPro » |

### Liste vérifiée par un test

Le test automatique des textes refuse ces mots, sans tenir compte des majuscules, partout sauf
dans les clés `.technique` : `appairage`, `appairer`, `appairé`, `MySQL`, `SMB`, `PC/SC`,
`GALSS`, `DLL`, `NTP`, `UAC`, `TCP`, `localhost`, `VirtualStore`, `registre`, `invalide`,
`corrompu`, `fatal`, `critique`, `échec`, `échoué`. Il refuse aussi : un chemin (`C:\`, `\\`),
une extension de fichier (`.ini`, `.exe`, `.dll`, `.bin`, `.xml`), une adresse IP, un code
de contrôle (`NET-01`), et le mot `port` sauf dans « port USB ». Il signale (sans refuser)
`erreur`, `service` et `Tailscale` pour relecture : ils sont permis quand ils citent ce que
l'utilisateur voit à l'écran.

## 3. Lexique

Accessible depuis chaque carte (« Qu'est-ce que c'est ? ») et dans Aide et assistance.
Une ou deux phrases, sans autre mot du lexique si possible.

| Mot | Explication |
| --- | --- |
| Serveur | L'ordinateur du cabinet qui garde la base AlmaPro. Les autres postes vont y chercher les dossiers patients ; il doit rester allumé quand le cabinet travaille. |
| Poste | Un ordinateur du cabinet où l'on utilise AlmaPro. |
| Poste à distance | Un ordinateur hors du cabinet (à la maison, par exemple) qui utilise AlmaPro par Internet, grâce à Tailscale. |
| Base AlmaPro | L'endroit, sur le serveur, où AlmaPro range tous les dossiers patients. |
| Dossier partagé | Un dossier du serveur que les autres postes peuvent ouvrir par le réseau. AlmaPro en a besoin pour les en-têtes, les documents scannés et les posologies. |
| Réseau Privé ou Public | Un réglage de Windows. « Public » (café, gare) bloque le partage de dossiers ; le réseau du cabinet doit être « Privé ». |
| Pare-feu | Le gardien de Windows qui décide quelles connexions sont acceptées. Il doit laisser passer AlmaPro, et rien de plus. |
| Découverte du réseau | Un réglage de Windows qui permet aux postes de se voir entre eux. |
| Sauvegarde | Une copie de la base AlmaPro faite chaque jour, pour tout retrouver après une panne, un vol ou un rançongiciel. |
| Support de sauvegarde | Le disque externe, la clé ou l'appareil réseau qui reçoit les sauvegardes. |
| Module de sauvegarde autonome | Le petit programme fourni avec AlmaPro qui fait la sauvegarde automatique sur le serveur. |
| Rançongiciel | Un virus qui rend les fichiers illisibles et réclame de l'argent. Une sauvegarde débranchée permet de s'en remettre. |
| Lecteur de cartes | L'appareil où l'on insère la carte Vitale et la carte CPS. |
| Logiciel de la carte CPS (Cryptolib CPS) | Le logiciel officiel, publié par l'Agence du numérique en santé, qui permet de lire la carte CPS. |
| BCB | La Banque Claude Bernard : la base des médicaments qu'AlmaPro utilise pour les ordonnances. |
| BCBUpdate | Le programme qui met à jour la BCB chaque mois. |
| DMP | Le Dossier Médical Partagé, joint par Internet depuis AlmaPro. |
| Tailscale | Le logiciel qui relie un poste à distance au serveur du cabinet, de façon chiffrée. |
| Box | L'appareil de votre fournisseur d'accès qui relie le cabinet à Internet. |
| Code cabinet | Le code affiché sur le serveur, qui sert à relier un nouveau poste au cabinet. Il ne sert qu'à ce moment-là. |
| Code de protection | Un code choisi par le responsable du cabinet, demandé avant toute modification dans Vigie. Il n'a rien à voir avec le code cabinet. |
| Autorisation de Windows | La fenêtre de Windows qui demande « Voulez-vous autoriser cette application à apporter des modifications ? ». Elle protège l'ordinateur ; Vigie l'annonce toujours avant qu'elle n'apparaisse. |
| Administrateur | Un compte Windows qui a le droit de modifier les réglages de l'ordinateur. |
| Heure locale du cabinet | L'heure de l'endroit où se trouve le cabinet (La Réunion, Paris…). Tous les postes doivent l'utiliser. |
| Rapport | Un document qui décrit l'état des postes, à envoyer à la maintenance. Il ne contient aucune donnée patient. |
| Maintenance | La personne ou la société qui s'occupe de l'informatique du cabinet, ou l'assistance AlmaPro. |
| Mode Expert | Un affichage pour la maintenance, avec les détails techniques et la modification des fichiers de réglage. |

## 4. Textes communs

### États

| Clé | Texte |
| --- | --- |
| `etat.ok` | En ordre |
| `etat.information` | Information |
| `etat.surveiller` | À surveiller |
| `etat.probleme` | Problème |
| `etat.non_verifie` | Non vérifié |
| `etat.sans_objet` | Ne concerne pas ce poste |
| `etat.non_verifie_distance` | À vérifier sur le poste lui-même |
| `etat.non_verifie.aide` | Vigie n'a pas pu regarder ce point. Ce n'est pas forcément un problème. |
| `etat.non_verifie_distance.aide` | Ce point se vérifie seulement devant le poste, quand quelqu'un y est connecté. |
| `accueil.tout_va_bien` | Tout fonctionne normalement sur ce poste. |
| `accueil.problemes` | {n} problèmes empêchent AlmaPro de bien fonctionner sur ce poste. |
| `accueil.un_probleme` | 1 problème empêche AlmaPro de bien fonctionner sur ce poste. |
| `accueil.a_surveiller` | AlmaPro fonctionne. {n} points sont à surveiller. |

### Fenêtre de confirmation

Toujours dans cet ordre (section 5 du cahier des charges), plus deux lignes nouvelles :
ce qui ne change pas, et l'annonce de la fenêtre de Windows.

| Clé | Texte (exemple pour NET-01) |
| --- | --- |
| `confirmation.ce_qui_change` | Ce qui va changer : le réseau de ce poste passera de Public à Privé. |
| `confirmation.pourquoi` | Pourquoi : Windows bloque le partage de dossiers sur un réseau Public. |
| `confirmation.retour` | Peut-on revenir en arrière ? Oui, avec « Annuler cette modification » dans l'historique. |
| `confirmation.redemarrage` | Faudra-t-il redémarrer ? Non. |
| `confirmation.ne_touche_pas` | Ce qui ne change pas : vos dossiers patients, la base AlmaPro et vos sauvegardes. |
| `confirmation.autorisation_windows` | Windows va ensuite vous demander l'autorisation. C'est normal : cliquez sur « Oui ». |
| `confirmation.sauvegarde` | Dernière sauvegarde : hier à 22 h 00. |
| `confirmation.sauvegarde_ancienne` | Dernière sauvegarde : il y a 5 jours. Nous vous conseillons d'en faire une avant. |
| `confirmation.avertissement` | Vigie est fourni en l'état ; vous restez responsable de cette action. |
| `confirmation.annuler` | Ne rien changer |

`confirmation.ne_touche_pas` n'apparaît que pour les réparations qui, en effet, ne touchent
ni AlmaPro, ni sa base, ni les sauvegardes (toutes celles de la V1, sauf l'éditeur protégé).
Pour l'éditeur protégé : « Une copie du fichier est faite avant l'enregistrement. Vous
pourrez revenir à la version d'avant. »

### Avant d'agir : ce qui peut bloquer

| Clé | Texte |
| --- | --- |
| `avant.almapro_ouvert` | AlmaPro est ouvert sur ce poste. Enregistrez votre travail, fermez AlmaPro, puis cliquez sur « Continuer ». |
| `avant.almapro_ouvert.bouton` | Continuer (grisé tant qu'AlmaPro est ouvert ; Vigie le détecte seul) |
| `avant.bcbupdate_ouvert` | BCBUpdate est ouvert sur ce poste. Fermez-le, puis cliquez sur « Continuer ». |
| `avant.pas_administrateur` | Cette action demande le mot de passe d'un administrateur de cet ordinateur. Si vous ne l'avez pas, ce n'est pas grave : créez un rapport et envoyez-le à votre maintenance, qui fera la modification. |
| `avant.autorisation_refusee` | Rien n'a été changé : l'autorisation de Windows n'a pas été donnée. |
| `avant.code_protection` | Cette modification est protégée par le code du cabinet. Saisissez le code de protection. Demandez-le à : {detenteur}. |
| `avant.code_protection.faux` | Ce code n'est pas le bon. Il vous reste {n} essais avant une courte attente. |
| `avant.code_protection.attente` | Trop d'essais. Vous pourrez réessayer dans {duree}. Le responsable du cabinet a été prévenu. |
| `avant.poste_distant` | Cette réparation se fait sur le poste concerné, devant l'écran. Allez sur le poste {poste} et ouvrez Vigie. |
| `avant.serveur.deconnexion` | {n} postes utilisent AlmaPro en ce moment, dont {n_dehors} depuis l'extérieur du cabinet : ils seront déconnectés pendant le redémarrage du serveur. Prévenez-les avant de continuer. |
| `avant.serveur.rouvrir_almapro` | Après la réparation, rouvrez AlmaPro sur le serveur : l'accès distant d'AlmaPro en a besoin. (Ajouté à la fin de `avant.almapro_ouvert` sur un serveur où l'accès distant d'AlmaPro est en place.) |

### Après une action

| Clé | Texte |
| --- | --- |
| `apres.reussi` | C'est fait : {ce qui a changé}. Vigie a vérifié à nouveau : ce point est en ordre. |
| `apres.reussi_partiel` | C'est fait, mais ce point n'est pas encore en ordre. Suivez l'étape suivante. |
| `apres.echec` | La modification n'a pas pu être faite. Rien n'a été changé sur ce poste. Créez un rapport pour votre maintenance : il contient le détail. |
| `apres.redemarrer` | Pour terminer, ce poste doit redémarrer. Enregistrez votre travail, puis cliquez sur « Redémarrer maintenant », ou faites-le ce soir. |
| `apres.annule` | La modification a été annulée. Ce poste est revenu comme avant. |

### Vigie lui-même

| Clé | Texte |
| --- | --- |
| `vigie.ne_surveille_plus` | Vigie ne veille plus sur ce poste. Cliquez sur « Relancer Vigie ». Si cela revient, créez un rapport. |
| `vigie.serveur_injoignable` | Vigie n'a pas de nouvelles du serveur depuis {duree}. Le serveur est peut-être éteint, en veille, ou débranché du réseau. |
| `vigie.pas_relie` | Ce poste n'est pas encore relié au cabinet. Cliquez sur « Relier ce poste au cabinet ». |
| `vigie.erreur_interne` | Vigie a rencontré un imprévu et a annulé ce qu'il faisait. Vos dossiers et AlmaPro ne sont pas touchés. Vous pouvez réessayer ; si cela revient, créez un rapport. |
| `vigie.donnees_anciennes` | Dernières informations connues, du {date}. Ce poste est éteint ou injoignable depuis. |

Aucun texte ne montre un message d'erreur de Windows ou de .NET, une pile d'appels ou un code
d'erreur : ils vont dans les journaux de Vigie et dans « Détails techniques ».

## 5. Installation et relier un poste

### Serveur

| Clé | Texte |
| --- | --- |
| `install.bienvenue` | Vigie veille sur le réseau AlmaPro de votre cabinet. Il vous prévient quand quelque chose empêche AlmaPro de bien fonctionner, et vous aide à le corriger. |
| `install.autorisation` | Windows va vous demander l'autorisation : Vigie en a besoin pour veiller sur ce poste même quand personne n'est connecté. Cliquez sur « Oui ». |
| `install.avertissement` | (texte `commun.avertissement`) + case « J'ai compris » |
| `apropos.bonus.titre` | Bonus (volet replié par défaut) |
| `apropos.bonus.texte` | Lèv est une petite application gratuite et open source qui vous rappelle de vous lever et de bouger un peu quand vous restez longtemps devant un écran. (lien : « Découvrir Lèv ») |
| `commun.independance` | Vigie est un projet indépendant, non maintenu par l'association ALMA. (installateur, fenêtre de bienvenue, À propos) |
| `install.role.serveur` | Ce poste est le serveur AlmaPro du cabinet. (lien : « Ce n'est pas le cas ») |
| `install.role.poste` | Ce poste utilise AlmaPro avec le serveur {serveur}. (lien : « Ce n'est pas le cas ») |
| `install.role.poste_unique` | Ce poste utilise AlmaPro seul, sans serveur. (lien : « Ce n'est pas le cas ») |
| `install.role.acces_distant` | Ce poste se connecte au cabinet par l'accès distant d'AlmaPro. Vigie veillera sur ce poste seul, sans rien ouvrir sur Internet. (lien : « Ce n'est pas le cas ») |
| `install.role.question` | Ce poste est-il un poste du cabinet, relié au serveur {serveur} ? (« Oui » / « Non, c'est le serveur ») |
| `install.nom_cabinet` | Nom du cabinet, tel que vous voulez le voir dans Vigie et dans les rapports. Par exemple : Cabinet des Lilas. |
| `install.heure_locale` | Heure locale du cabinet : {heure locale}, il est {heure}. Est-ce juste ? |
| `install.nom_poste` | Comment appelez-vous ce poste au cabinet ? Par exemple : Accueil, Bureau Dr Martin. |
| `install.serveur_travail` | Utilise-t-on aussi ce serveur pour travailler (consultation, secrétariat) ? |
| `install.sauvegarde` | Où AlmaPro range-t-il ses sauvegardes ? Vigie a trouvé : {dossier}. (« C'est bien ça » / « Choisir un autre dossier » / « Je ne sais pas ») |
| `install.sauvegarde.inconnu` | Où AlmaPro range-t-il ses sauvegardes ? Cette indication est facultative. |
| `install.sauvegarde.facultatif` | Facultatif. Si vous ne savez pas, laissez vide : votre maintenance pourra l'indiquer plus tard. |
| `install.sauvegarde.parcourir` | Parcourir… |
| `install.sauvegarde.je_ne_sais_pas` | Pas de problème : Vigie vous le rappellera, et votre maintenance pourra l'indiquer plus tard. |
| `install.role.manquant` | Choisissez le rôle de ce poste pour continuer. |
| `install.heure.manquant` | Confirmez l'heure du cabinet pour continuer. |
| `install.serveur_travail.manquant` | Indiquez si l'on travaille aussi sur ce serveur, puis continuez. |
| `install.echec` | L'installation n'a pas pu se terminer. Vos dossiers patients et AlmaPro ne sont pas touchés. Vous pouvez réessayer, ou demander à votre maintenance. |
| `install.etape.progression` | Étape {n} sur {total} |
| `install.etape.accueil` | Bienvenue |
| `install.etape.role` | Rôle de ce poste |
| `install.etape.infos` | Informations du cabinet |
| `install.etape.relier` | Relier ce poste au cabinet |
| `install.etape.fin` | Installation |
| `install.fin.serveur` | Vigie est installé et prêt sur ce serveur. |
| `install.code_cabinet` | Voici le code cabinet : {code}. Notez-le ou imprimez-le : il servira à relier chaque poste du cabinet. Il est valable pour relier des postes pendant 1 heure. Plus tard, cliquez sur « Ajouter un poste » ici. |
| `install.code.rappel` | Valable 1 heure pour relier les autres postes. Ne le partagez qu'au cabinet. Plus tard : « Ajouter un poste » dans Vigie. |
| `install.code_non_verifie` | L'installation n'est pas encore complètement vérifiée. Notez quand même le code cabinet : {code}. Points à corriger : {clés}. Votre maintenance peut terminer l'installation. |
| `install.code_illisible` | Vigie a trouvé une installation commencée, mais le code cabinet n'est plus lisible. Aucun nouveau code n'a été créé. Votre maintenance peut vous aider. |

### Poste du cabinet

| Clé | Texte |
| --- | --- |
| `relier.recherche` | Vigie cherche le serveur du cabinet… |
| `relier.trouve` | Serveur trouvé : {serveur}. Saisissez le code cabinet affiché sur le serveur. |
| `relier.plusieurs` | Vigie a trouvé plusieurs serveurs. Choisissez celui de votre cabinet : {liste}. |
| `relier.introuvable` | Vigie ne trouve pas le serveur. Vérifiez que le serveur est allumé et que ce poste est branché au réseau du cabinet. (« Chercher à nouveau » / « Ce poste travaille à distance » / « Continuer sans relier ce poste ») |
| `relier.distance` | Vigie cherche le serveur par Tailscale… |
| `relier.distance.trouve` | Serveur trouvé par Tailscale : {serveur}. Saisissez le code cabinet affiché sur le serveur. |
| `relier.distance.introuvable` | Vigie ne trouve pas le serveur par Tailscale. Vérifiez que Tailscale est connecté sur ce poste et sur le serveur. (« Chercher à nouveau » / « Saisir le nom du serveur ») |
| `relier.relier` | Relier ce poste au cabinet |
| `relier.reessayer` | Réessayer l'appairage |
| `relier.afficher_code` | Afficher le code |
| `relier.code.manquant` | Saisissez le code cabinet affiché sur le serveur, puis réessayez. |
| `relier.code_faux` | Ce code ne correspond pas. Vérifiez-le sur le serveur (Paramètres, Code cabinet) et saisissez-le à nouveau. |
| `relier.reseau` | Ce poste n'a pas pu joindre le serveur. Vérifiez que le serveur est allumé et que l'adresse est juste, puis réessayez. Votre maintenance peut le faire pour vous. |
| `relier.enregistrement` | Ce poste n'a pas pu enregistrer la liaison avec le cabinet. Réessayez. Votre maintenance peut le faire pour vous. |
| `relier.technique` | La liaison avec le serveur n'a pas pu se terminer. Réessayez. Votre maintenance peut le faire pour vous. |
| `relier.tls` | La liaison sécurisée avec le serveur n'a pas pu s'établir. Vérifiez que le serveur est allumé, puis réessayez. Votre maintenance peut le faire pour vous. |
| `relier.autorite` | Ce serveur n'est pas reconnu comme celui du cabinet. Vérifiez l'adresse du serveur, puis réessayez. Votre maintenance peut le faire pour vous. |
| `relier.essais_epuises` | Trop d'essais. Sur le serveur, cliquez sur « Ajouter un poste », puis saisissez le code ici. |
| `relier.fenetre_fermee` | L'ajout de postes n'est plus ouvert. Sur le serveur, cliquez sur « Ajouter un poste », puis saisissez le code ici. |
| `relier.reussi` | Ce poste est relié au cabinet. Vigie fait une première vérification… |
| `relier.plus_tard` | Ce poste n'est pas encore relié au cabinet. Vous pourrez le relier plus tard : Paramètres, « Relier ce poste au cabinet ». |

### Vérification de l'installation

La liste affichée est en mots simples ; le détail technique (service, compte système,
dossiers protégés, règles de pare-feu, canal nommé) est dans « Détails techniques ».

| Clé | Texte |
| --- | --- |
| `verif.titre_ok` | Installation vérifiée. |
| `verif.veille` | Vigie veille sur ce poste, même quand personne n'est connecté. |
| `verif.demarrage` | Vigie démarre tout seul avec Windows. |
| `verif.veille_demarrage` | Vigie veille sur ce poste, même quand personne n'est connecté, et démarre tout seul avec Windows. |
| `verif.protege` | Les fichiers de Vigie sont protégés contre les modifications. |
| `verif.reseau_serveur` | Les postes du cabinet peuvent joindre Vigie sur ce serveur. (serveur seulement) |
| `verif.icone` | L'icône de Vigie apparaîtra à chaque connexion à Windows. |
| `verif.titre_probleme` | L'installation n'est pas complète : {point en mots simples}. |
| `verif.reparer` | Réparer l'installation |
| `verif.ports_occupes` | Vigie ne peut pas s'installer sur ce poste : un autre logiciel utilise déjà la place dont Vigie a besoin pour communiquer. Rien n'a été modifié. Transmettez ce message à votre maintenance. |
| `verif.version_test` | Version d'essai, non signée. (version de test seulement) |

### Désinstallation

| Clé | Texte |
| --- | --- |
| `desinstall.etape` | Retirer Vigie de ce poste |
| `desinstall.resume` | Vous pouvez retirer Vigie de ce poste. Vos dossiers patients et AlmaPro ne sont pas touchés. |
| `desinstall.titre_retire` | Ce qui sera retiré |
| `desinstall.retire.veille` | La veille de Vigie sur ce poste |
| `desinstall.retire.icone` | L'icône de Vigie près de l'heure |
| `desinstall.retire.donnees` | Les données de Vigie sur ce poste |
| `desinstall.titre_reste` | Ce qui reste en sécurité |
| `desinstall.rapports` | Vos rapports, dans Documents › Vigie › Rapports |
| `desinstall.reste.reseau` | Le réseau Privé, utile à AlmaPro |
| `desinstall.reste.almapro` | Les autorisations d'AlmaPro |
| `desinstall.titre_serveur` | Attention : ce poste est le serveur du cabinet |
| `desinstall.serveur` | Si vous retirez Vigie ici, les autres postes ne seront plus reliés. Il faudra retirer Vigie partout, ou l'installer sur un nouveau serveur et relier à nouveau les postes. |
| `desinstall.fichiers_origine` | Ces fichiers ont été mis de côté par Vigie. Ils restent ici, accessibles aux seuls administrateurs, pour que votre maintenance puisse les remettre si besoin. |
| `desinstall.suite` | Le service et les données de Vigie sont retirés. Fermez cette fenêtre pour terminer le retrait du programme. Vos rapports et les réglages d'AlmaPro restent en place. |
| `desinstall.fermer` | Fermer |
| `desinstall.incomplet` | Vigie n'a pas pu tout retirer de ce poste. Votre maintenance peut vous aider. |
| `desinstall.programmes_ouverts` | Vigie n'a pas pu se retirer : un programme Vigie est encore ouvert. Fermez la fenêtre et l'icône, puis réessayez. Votre maintenance peut le faire pour vous. |

## 6. Textes des contrôles du lot A

Une ligne par contrôle et par cas. « Que faire ? » est résumé ici ; la fiche complète suit
les règles de la section 2 et se termine par la sortie commune (rapport, maintenance).
Bouton : texte exact du bouton de la carte ; « Voir comment faire » ouvre la fiche.

### Sauvegarde

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| SAV-01 | Aucune sauvegarde d'AlmaPro depuis {n} jours de travail. | En cas de panne, de vol ou de virus, tout ce qui a été saisi depuis serait perdu. | Vérifier que le disque de sauvegarde est branché ; lancer une sauvegarde depuis AlmaPro ; appeler la maintenance si cela recommence. | Voir comment faire |
| SAV-02 | Le disque de sauvegarde n'est pas branché, ou Windows ne le voit pas. | La prochaine sauvegarde ne pourra pas se faire. | Brancher le disque de sauvegarde sur le serveur ; attendre qu'il apparaisse ; cliquer sur « Vérifier à nouveau ». | Voir comment faire |
| SAV-03 | Il reste peu de place sur le disque de sauvegarde. | Bientôt, la sauvegarde ne pourra plus s'y faire. | Demander à la maintenance de libérer de la place ou de prévoir un disque plus grand. | Voir comment faire |
| SAV-04 | Vigie ne sait pas où AlmaPro range ses sauvegardes. | Vigie ne peut donc pas vérifier qu'elles existent. | Choisir le dossier proposé, ou demander à la maintenance de l'indiquer. | Indiquer le dossier des sauvegardes |
| SAV-06 (même disque) | La sauvegarde est sur le même disque que la base AlmaPro. | Si ce disque tombe en panne, la base et la sauvegarde disparaissent ensemble. | Sauvegarder sur un disque externe ou un appareil réseau ; en parler à la maintenance. | Voir comment faire |
| SAV-06 (stockage en ligne) | Le dossier de sauvegarde est copié automatiquement sur un service en ligne ({service}). | Des données de santé partent chez un hébergeur qui n'est peut-être pas autorisé à les garder. | Choisir un autre dossier pour les sauvegardes ; en parler à la maintenance. | Voir comment faire |
| SAV-11 (absent) | La sauvegarde automatique d'AlmaPro n'est pas installée sur ce serveur. | Sans elle, la sauvegarde dépend de quelqu'un qui pense à la lancer. | Demander à la maintenance ou à l'assistance AlmaPro de l'installer. | Voir comment faire |
| SAV-11 (arrêté) | La sauvegarde automatique d'AlmaPro ne tourne pas. | Aucune sauvegarde ne sera faite cette nuit. | Se connecter à Windows sur le serveur ; si elle ne repart pas, appeler la maintenance. | Voir comment faire |
| SAV-11 (personne connecté) | La sauvegarde automatique ne tourne que si quelqu'un est connecté à Windows sur le serveur. | Après une mise à jour de Windows la nuit, la sauvegarde ne se fait pas. | Laisser une session ouverte sur le serveur, verrouillée ; en parler à la maintenance. | Voir comment faire |

### AlmaPro

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| ALM-01 | La base AlmaPro est arrêtée. | Aucun poste ne peut ouvrir de dossier patient. | Cliquer sur « Démarrer la base AlmaPro ». | Démarrer la base AlmaPro |
| ALM-02 | Le pare-feu du serveur empêche les autres postes de joindre la base AlmaPro. | Les autres postes ne peuvent pas ouvrir AlmaPro. | Cliquer sur « Autoriser AlmaPro dans le pare-feu ». | Autoriser AlmaPro dans le pare-feu |
| ALM-03 | Le dossier AlmaPro du serveur n'est pas partagé comme AlmaPro le demande. | Sur les autres postes, les en-têtes et les documents scannés n'apparaissent pas. | Suivre le guide pas à pas (Vigie ne change pas lui-même les partages). | Voir comment faire |
| ALM-04 | Le dossier des posologies du serveur n'est pas partagé, ou n'existe pas. | Sur les autres postes, les posologies personnelles n'apparaissent pas. | Suivre le guide pas à pas. | Voir comment faire |
| ALM-06 | Un fichier d'AlmaPro est introuvable, ou l'antivirus l'a mis de côté. | AlmaPro peut ne pas démarrer, ou s'arrêter. | Suivre le guide : autoriser AlmaPro dans l'antivirus, puis récupérer le fichier. | Voir comment faire |
| ALM-07 | AlmaPro {version} est installé sur ce poste. | — | Rien à faire. | — |
| ALM-11 | Un fichier d'AlmaPro manque, ou ne correspond pas au reste du programme. | AlmaPro peut refuser de démarrer ou s'arrêter. | Réinstaller la même version d'AlmaPro par-dessus : vos données ne sont pas touchées. | Voir comment faire |

### Réseau

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| NET-01 | Le réseau de ce poste est réglé sur « Public ». | Windows bloque alors le partage de dossiers dont AlmaPro a besoin. | Cliquer sur « Passer en réseau Privé ». | Passer en réseau Privé |
| NET-02 | Ce poste est réglé pour ne pas voir les autres postes du cabinet. | Les postes ne se trouvent plus entre eux sur le réseau. | Cliquer sur « Activer la découverte du réseau ». | Activer la découverte du réseau |
| NET-05 | Le pare-feu de ce poste bloque le partage de dossiers. | Sur le serveur, les autres postes ne peuvent pas ouvrir ses dossiers. | Cliquer sur « Autoriser le partage de dossiers ». | Autoriser le partage de dossiers |
| NET-06 | Le serveur ne répond pas. | Ce poste ne peut pas utiliser AlmaPro. | Vérifier que le serveur est allumé et que le câble réseau de ce poste est branché. | Voir comment faire |
| NET-07 | Le serveur répond, mais pas sa base AlmaPro. | Ce poste ne peut pas ouvrir AlmaPro. | Regarder Vigie sur le serveur : il indique la cause. | Voir comment faire |
| NET-08 | Ce poste n'arrive pas à ouvrir les dossiers AlmaPro du serveur. | Les en-têtes, les documents scannés et les posologies n'apparaissent pas. | Suivre le guide pas à pas. | Voir comment faire |
| NET-09 (ancienne adresse) | AlmaPro cherche le serveur à une ancienne adresse. | AlmaPro ne trouve pas le serveur depuis ce poste. | Corriger la configuration du réseau d'AlmaPro, en ouvrant AlmaPro avec un clic droit, « Exécuter en tant qu'administrateur ». | Voir comment faire |
| NET-09 (aucun serveur) | Sur ce poste, AlmaPro n'est pas réglé pour utiliser le serveur. | AlmaPro y affiche une base vide, sans les dossiers du cabinet. | Ouvrir AlmaPro avec un clic droit, « Exécuter en tant qu'administrateur », puis régler la configuration du réseau. | Voir comment faire |
| NET-09 (ancienne copie) | Pour votre compte Windows, AlmaPro lit une ancienne copie de ses réglages. | AlmaPro peut chercher le serveur au mauvais endroit, seulement pour vous. | Suivre le guide, ou appeler la maintenance. | Voir comment faire |

### DMP et téléservices

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| TEL-01 (pare-feu du poste) | Le pare-feu de ce poste empêche AlmaPro de vérifier la connexion à Internet. | AlmaPro se croit hors ligne : pas de DMP, d'INSi ni de messagerie sécurisée. | Appeler la maintenance : le pare-feu de ce poste bloque la vérification. | Voir comment faire |
| TEL-01 (box) | Le réseau du cabinet empêche AlmaPro de vérifier la connexion à Internet. | AlmaPro se croit hors ligne : pas de DMP, d'INSi ni de messagerie sécurisée. | Appeler la maintenance : le réglage se fait sur la box ou l'appareil de sécurité du cabinet. | Voir comment faire |
| TEL-01 (coupé) | Ce poste n'a pas accès à Internet. | AlmaPro fonctionne, mais sans DMP, INSi ni messagerie sécurisée. | Vérifier la box ; si les autres postes ont Internet, vérifier le câble de ce poste. | Voir comment faire |
| TEL-02 | AlmaPro règle son heure sur des serveurs lointains, lents à joindre d'ici. | Au démarrage, le DMP peut afficher une erreur et ne pas s'ouvrir. | Appeler la maintenance pour indiquer un serveur d'heure plus proche. | Voir comment faire |
| TEL-02 (effacé par la mise à jour) | La dernière mise à jour d'AlmaPro a effacé le serveur d'heure que vous aviez indiqué ({ancien}). | Au démarrage, le DMP peut de nouveau afficher une erreur et ne pas s'ouvrir. | Appeler la maintenance : le serveur d'heure indiqué a disparu après la mise à jour. | Voir comment faire |
| TEL-02 (ne répond pas) | Le serveur d'heure indiqué pour AlmaPro ne répond pas. | Au démarrage, le DMP peut afficher une erreur et ne pas s'ouvrir. | Appeler la maintenance pour vérifier le serveur d'heure d'AlmaPro. | Voir comment faire |
| TEL-03 | Cette version d'AlmaPro est trop ancienne pour la carte Vitale. | La lecture des cartes Vitale peut ne plus fonctionner. | Demander à la maintenance de mettre à jour AlmaPro. | Voir comment faire |

### Cartes Vitale et CPS

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| CAR-01 | Le lecteur est branché, mais Windows ne le fait pas fonctionner. | Aucune carte ne peut être lue sur ce poste. | Cliquer sur « Faire fonctionner le lecteur ». | Faire fonctionner le lecteur |
| CAR-02 | Aucun lecteur de cartes n'est branché sur ce poste. | Les cartes Vitale et CPS ne peuvent pas être lues. | Vérifier le câble et le port USB, puis rebrancher le lecteur. | Voir comment faire |
| CAR-03 | Lecteur de cartes : {marque} {modèle}. | — | Rien à faire. | — |
| CAR-04 | Le logiciel de la carte CPS est absent ou trop ancien. | Les cartes CPS récentes ne peuvent pas être lues. | Installer la dernière version depuis le site officiel (lien). | Ouvrir la page de téléchargement |
| CAR-07 (sans effet) | Un ancien fichier de réglage des lecteurs est encore présent. | Il n'a plus d'effet ; il peut rester. | Rien à faire. | — |
| CAR-07 (gênant) | L'ancien système de lecture des cartes cherche un lecteur qui n'existe plus. | AlmaPro peut ralentir ou attendre longtemps au moment de lire une carte. | Suivre le guide, ou appeler la maintenance. | Voir comment faire |
| CAR-11 | Le lecteur de cartes a été débranché ou s'est éteint, aujourd'hui à {heure}. | Les cartes ne peuvent pas être lues tant qu'il n'est pas rebranché. | Rebrancher le lecteur, de préférence sur le même port USB. | Voir comment faire |
| CAR-12 | Le lecteur a été rebranché, et Windows lui a donné un autre nom. | AlmaPro risque de ne plus le trouver. | Fermer AlmaPro, cliquer sur « Relancer la détection des lecteurs », rouvrir AlmaPro. | Relancer la détection des lecteurs |

### BCB

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| BCB-01 | La base des médicaments (BCB) n'est pas installée sur ce poste. | Les ordonnances ne peuvent pas utiliser la base des médicaments. | Suivre la page du manuel AlmaPro « Installer la BCB », sans rien désinstaller avant. | Voir comment faire |
| BCB-02 | La BCB installée ne correspond pas à cette version d'AlmaPro. | La prescription peut afficher une erreur ou ne pas s'ouvrir. | Réinstaller la BCB. | Voir comment faire |
| BCB-03 (bientôt) | L'abonnement à la BCB se termine le {date}. | Après cette date, la base des médicaments ne sera plus mise à jour. | Renouveler l'abonnement auprès de Claude Bernard, l'éditeur de la BCB. | Contacter Claude Bernard |
| BCB-03 (terminé) | L'abonnement à la BCB est terminé depuis le {date}. | La base des médicaments n'est plus mise à jour : les nouveaux médicaments et alertes manquent. | Renouveler l'abonnement auprès de Claude Bernard, l'éditeur de la BCB. | Contacter Claude Bernard |
| BCB-03 (démonstration) | La BCB de ce poste est une version d'essai, utilisable deux mois. | Après ces deux mois, la base des médicaments ne fonctionnera plus. | Prendre un abonnement auprès de Claude Bernard, puis saisir le code reçu dans BCBUpdate. | Contacter Claude Bernard |

### Système

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| SYS-01 | Il reste {n} Go de libre sur ce poste. | Quand le disque est plein, AlmaPro et Windows ne fonctionnent plus correctement. | Cliquer sur « Ouvrir le nettoyage de disque » ; appeler la maintenance si cela ne suffit pas. | Ouvrir le nettoyage de disque |
| SYS-06 | L'heure de ce poste est décalée de {n} minutes. | Le DMP et la messagerie sécurisée peuvent refuser la connexion. | Cliquer sur « Remettre à l'heure ». | Remettre à l'heure |
| SYS-07 | Ce poste est réglé sur l'heure de {lieu}, pas sur celle du cabinet ({lieu cabinet}). | Les rendez-vous et les dates des documents peuvent être décalés. | Fermer AlmaPro, puis cliquer sur « Régler l'heure du cabinet ». | Régler l'heure du cabinet |
| SYS-08 | Ce poste ne se remet plus à l'heure tout seul. | Son heure va se décaler peu à peu. | Cliquer sur « Remettre la mise à l'heure automatique ». | Remettre la mise à l'heure automatique |
| SYS-13 | Le serveur se met en veille tout seul après {n} minutes. | Pendant sa veille, aucun poste ne peut utiliser AlmaPro. | Suivre le guide pour régler la mise en veille sur « Jamais ». | Voir comment faire |

### Accès à distance (Tailscale)

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| TSN-01 (poste) | Tailscale est déconnecté sur ce poste. | Ce poste ne peut pas joindre le serveur du cabinet. | Ouvrir Tailscale (icône près de l'horloge) et cliquer sur « Connect ». | Voir comment faire |
| TSN-01 (serveur) | Tailscale est déconnecté sur le serveur. | Les postes à distance ne peuvent pas utiliser AlmaPro. | Ouvrir Tailscale sur le serveur et le reconnecter. | Voir comment faire |
| TSN-02 | La connexion Tailscale de ce poste expire le {date}. | Ce jour-là, le poste sera coupé du cabinet. | Se reconnecter à Tailscale avant cette date ; pour le serveur, suivre le guide. | Voir comment faire |
| TSN-03 (serveur) | Sur le serveur, Tailscale ne marche que quand quelqu'un est connecté à Windows. | Après un redémarrage, les postes à distance n'ont plus accès. | Suivre le guide, ou demander à la maintenance de régler Tailscale. | Voir comment faire |
| TSN-03 (plusieurs comptes) | Sur ce poste, Tailscale ne marche que pour le compte Windows de {personne}. | Dans les autres comptes, AlmaPro ne trouve pas le serveur. | Suivre le guide, ou demander à la maintenance. | Voir comment faire |
| TSN-04 | Le réseau Tailscale de ce poste est réglé sur « Public ». | Windows bloque alors le partage de dossiers. | Cliquer sur « Passer Tailscale en réseau Privé ». | Passer Tailscale en réseau Privé |
| TSN-05 | La liaison avec le serveur est lente. | AlmaPro sera lent sur ce poste. | Se rapprocher de la box, brancher un câble, ou essayer une autre connexion. | Voir comment faire |

### Entre les postes

| Code | Texte affiché |
| --- | --- |
| CAB-01 | Le poste {poste} n'est pas réglé comme le serveur. Suivez le guide pour le corriger. |
| CAB-02 | Le poste {poste} utilise AlmaPro {version}, le serveur AlmaPro {version}. Mettez-le à jour. |
| CAB-03 | {n} postes cherchent encore le serveur à son ancienne adresse. |
| CAB-04 | Tableau : quels postes accèdent au serveur, à la base AlmaPro et aux dossiers partagés. |
| CAB-05 | Deux postes se présentent comme le serveur AlmaPro. Un seul doit l'être. |
| CAB-08 | Le poste {poste} n'est pas à l'heure du cabinet ({écart}). |

## 7. Textes des contrôles du lot B déjà fixés

Méthode : `knowledge/controles-lot-b.md`.

| Code | Constat | Pourquoi c'est important | Que faire ? (résumé) | Bouton |
| --- | --- | --- | --- | --- |
| SYS-14 (défaillant) | Windows signale que le disque de ce poste est en train de tomber en panne. | Il peut s'arrêter d'un jour à l'autre, avec tout ce qu'il contient. Sur le serveur, c'est la base AlmaPro qui est en danger. | Vérifier qu'une sauvegarde récente existe (dernière sauvegarde : {date}) ; appeler la maintenance aujourd'hui pour remplacer le disque. | Voir comment faire |
| SYS-14 (usure) | Le disque de ce poste montre des signes d'usure. | Rien ne bloque aujourd'hui, mais une panne devient plus probable. | Garder les sauvegardes à jour ; prévoir son remplacement avec la maintenance. | Voir comment faire |
| SYS-15 (service) | L'impression est arrêtée sur ce poste. | Aucun document ne peut sortir : ordonnances, arrêts de travail, courriers. | Cliquer sur « Relancer l'impression ». | Relancer l'impression |
| SYS-15 (bloqué) | Un document attend depuis {n} minutes dans la file de l'imprimante {imprimante}. | Les documents suivants restent bloqués derrière lui. | Vérifier que l'imprimante est allumée et a du papier ; cliquer sur « Relancer l'impression » ; si le document reste bloqué, l'annuler dans la file d'attente. | Relancer l'impression |
| SYS-15 (pas d'imprimante par défaut) | Aucune imprimante n'est choisie par défaut pour votre compte Windows. | AlmaPro peut ne pas savoir où imprimer. | Suivre le guide pour choisir l'imprimante habituelle. | Voir comment faire |
| SYS-15 (hors ligne) | L'imprimante {imprimante} est éteinte ou débranchée. | Rien à faire si c'est voulu ; il faudra l'allumer avant d'imprimer. | — | — |
| SEC-01 (désactivé) | L'antivirus de ce poste est arrêté. | Un virus ou un rançongiciel peut s'installer sans être arrêté. | Cliquer sur « Ouvrir Sécurité Windows » et réactiver la protection ; si cela ne marche pas, appeler la maintenance. | Ouvrir Sécurité Windows |
| SEC-01 (temps réel) | La protection en temps réel de l'antivirus est coupée. | Les fichiers ne sont plus surveillés au moment où on les ouvre. | Cliquer sur « Ouvrir Sécurité Windows » et réactiver la protection en temps réel. | Ouvrir Sécurité Windows |
| SEC-01 (pas à jour) | L'antivirus n'a pas été mis à jour depuis {n} jours. | Il ne reconnaît pas les virus les plus récents. | Vérifier que ce poste a accès à Internet ; lancer la mise à jour depuis Sécurité Windows. | Ouvrir Sécurité Windows |
| SEC-01 (modifications) | La protection de l'antivirus contre les modifications est désactivée. | Un programme malveillant pourrait couper l'antivirus sans que vous le voyiez. | Suivre le guide pour la réactiver dans Sécurité Windows. | Voir comment faire |
| BPR-11 (verrouillage) | Ce poste ne se verrouille pas tout seul quand on s'en éloigne. | Une personne de passage peut voir ou ouvrir les dossiers des patients. | Suivre le guide pour le verrouillage après 10 à 15 minutes ; prendre l'habitude de Windows + L en quittant le poste. | Voir comment faire |
| BPR-11 (veille) | Ce poste ne demande pas de mot de passe à la sortie de veille. | En réveillant le poste, n'importe qui retrouve la session ouverte. | Suivre le guide pour exiger le mot de passe au réveil. | Voir comment faire |
| BPR-14 (sans mot de passe) | Le compte Windows « {compte} » n'a pas de mot de passe. | N'importe qui peut ouvrir la session et accéder aux dossiers des patients. | Suivre le guide pour ajouter un mot de passe ou un code PIN. | Voir comment faire |
| BPR-14 (ouverture automatique) | La session s'ouvre toute seule au démarrage de ce poste. | Après une coupure de courant, le poste redémarre sans protection. | Sur le serveur, préférer une session ouverte et verrouillée ; suivre le guide ou appeler la maintenance. | Voir comment faire |
| BPR-14 (mot de passe en clair) | La session s'ouvre toute seule, et son mot de passe est enregistré en clair dans Windows. | Toute personne qui accède à ce poste peut le lire. | Appeler la maintenance pour retirer l'ouverture automatique ou la régler de façon sûre. | Voir comment faire |
| ALM-08 | Le contrôle intelligent des applications de Windows est actif sur ce poste. | Il peut bloquer AlmaPro après une mise à jour, ou la base des médicaments (BCB). Rien n'est bloqué aujourd'hui. | Suivre le guide avec la maintenance ; ne rien désactiver sans elle. | Voir comment faire |
| BCB-07 | Windows empêche la base des médicaments (BCB) de fonctionner sur ce poste. | AlmaPro affiche « Image incorrecte » et les ordonnances n'ont plus les informations de la BCB. Vos dossiers ne risquent rien. | Appeler Claude Bernard pour demander une version reconnue par Windows, prévenir l'association ALMA, et en parler à la maintenance. Ne téléchargez pas ce fichier sur un autre site. | Contacter Claude Bernard |
| SEC-06 (en service) | L'accès distant d'AlmaPro est en service sur ce serveur. | Il permet de travailler dans AlmaPro de chez soi, mais il ouvre sur Internet la base AlmaPro, qui contient les dossiers des patients, et le dossier AlmaPro ; les fichiers y passent sans chiffrement. Rien ne change tant que vous ne décidez rien. | En parler avec la maintenance. S'il sert : le garder, ou passer à Tailscale, qui fait la même chose sans rien ouvrir sur Internet. S'il ne sert plus : la maintenance peut l'arrêter. | Voir comment faire |
| SEC-06 (arrêté) | Le serveur de l'accès distant d'AlmaPro est installé mais arrêté. | Il n'ouvre rien tant qu'il est arrêté. | Rien à faire ; la maintenance peut le désinstaller s'il ne sert plus. | — |
| ALM-14 | Ce poste se connecte au cabinet par l'accès distant d'AlmaPro. | ALMA demande la même version d'AlmaPro ici et au cabinet ({version}). | Après chaque mise à jour d'AlmaPro au cabinet, faire la même sur ce poste. | — |
| ALM-14 (version différente) | AlmaPro {version_poste} est installé sur ce poste, et {version_serveur} au cabinet. | ALMA demande la même version des deux côtés : sinon, l'accès au cabinet peut mal fonctionner. | Mettre AlmaPro à jour sur ce poste. | Voir comment faire |
| TEL-07 | Ce poste reçoit Internet par un Wi-Fi de secours ({nom_wifi}) qui ne se connecte pas tout seul. | Si le poste redémarre sans ce Wi-Fi, AlmaPro peut ne plus lire les cartes Vitale, même si le reste fonctionne. | Vigie peut cocher « Se connecter automatiquement » pour ce Wi-Fi. Conseil : la 4G sert de secours à la box du cabinet, elle ne la remplace pas. | Se connecter automatiquement |
| TEL-08 | Internet est revenu (ou passe maintenant par {chemin}) alors qu'AlmaPro était déjà ouvert. | La lecture des cartes Vitale peut rester en erreur tant que le poste n'a pas redémarré. Vos dossiers ne risquent rien. | Si AlmaPro n'arrive plus à lire les cartes Vitale : enregistrez votre travail, fermez AlmaPro, puis redémarrez le poste. | Voir comment faire |

## 8. Extinction programmée

| Clé | Texte |
| --- | --- |
| `extinction.titre` | Extinction du soir |
| `extinction.explication` | Vigie peut éteindre les postes le soir, après avoir fermé proprement AlmaPro puis les autres programmes. Si un programme pose une question, par exemple pour un document non enregistré, le poste reste allumé : rien n'est jamais fermé de force. |
| `extinction.decompte` | Ce poste va s'éteindre à {heure}. Enregistrez votre travail : Vigie fermera AlmaPro et les autres programmes avant d'éteindre. |
| `extinction.decompte.attente` | Quelqu'un utilise encore ce poste : il s'éteindra après 10 minutes sans activité. |
| `extinction.decompte.rassurer` | Vigie ne ferme rien de force : si un programme pose une question, le poste reste allumé. |
| `extinction.bouton.maintenant` | Éteindre maintenant |
| `extinction.bouton.reporter` | Reporter d'une heure |
| `extinction.bouton.annuler` | Pas ce soir |
| `icone.menu.ouvrir` | Ouvrir Vigie |
| `icone.menu.verifier` | Vérifier ce poste |
| `icone.menu.fermer` | Fermer l'icône Vigie |
| `app.fermer` | Fermer la fenêtre |
| `icone.service_absent` | Vigie ne surveille plus ce poste |
| `extinction.menu.eteindre` | Éteindre ce poste proprement |
| `extinction.menu.pas_ce_soir` | Ne pas éteindre ce soir |
| `extinction.jamais` | Ne jamais éteindre ce poste |
| `extinction.pas_extinction` | Pas d'extinction |
| `extinction.confirmation.poste` | Vigie va fermer AlmaPro et les autres programmes, puis éteindre ce poste. Si un programme pose une question, Vigie s'arrête et le poste reste allumé. |
| `extinction.confirmation.cabinet` | Vigie va éteindre les postes du cabinet, puis le serveur si vous l'avez choisi. Chaque poste affiche un décompte de 10 minutes : la personne devant peut refuser. |
| `extinction.matin.non_faite` | Hier soir, ce poste ne s'est pas éteint : {raison}. Rien n'a été perdu. |
| `extinction.raison.question` | AlmaPro attendait une réponse |
| `extinction.raison.almapro` | AlmaPro ne s'est pas fermé |
| `extinction.raison.programme` | {programme} attendait une réponse (un document non enregistré, par exemple) |
| `extinction.raison.bloque` | l'arrêt a été bloqué par un programme |
| `extinction.raison.session` | une autre personne restait connectée à Windows sur ce poste, et Vigie n'a pas pu fermer AlmaPro pour elle |
| `extinction.raison.annulee` | l'extinction a été annulée sur ce poste |
| `extinction.raison.postes` | des postes étaient encore allumés ou reliés à AlmaPro |
| `extinction.raison.sauvegarde` | une sauvegarde était en cours ou prévue |
| `extinction.serveur.option` | Éteindre aussi le serveur, après les postes |
| `extinction.serveur.avertissement` | Le serveur fait la sauvegarde de la nuit, permet aux postes à distance de travailler et envoie le réveil du matin. S'il est éteint, il faudra l'allumer le matin et que quelqu'un s'y connecte à Windows, sinon la sauvegarde automatique ne se fera pas. Nous conseillons de le laisser allumé. |
| `extinction.serveur.sauvegarde` | Votre sauvegarde se fait vers {heure_sauvegarde} : si le serveur s'éteint à {heure}, elle ne se fera pas. Choisissez une heure plus tardive, ou laissez le serveur allumé. |
| `extinction.serveur.module` | Le module de sauvegarde d'AlmaPro éteint déjà le serveur après la sauvegarde : Vigie n'a pas besoin de le faire. |
| `extinction.distance` | Poste à distance : il n'est pas éteint avec le cabinet. |
| `extinction.reveil` | Le réveil du matin est envoyé par le serveur : il ne fonctionne pas si le serveur est éteint. |
| `extinction.serveur.acces_distant` | L'accès distant d'AlmaPro est en place : si le serveur est éteint, personne ne pourra utiliser AlmaPro de chez soi cette nuit. |
| `postes.seul` | Ce poste travaille seul : il n'y a pas d'autre poste à afficher. (rubrique « Postes du cabinet » du poste unique et du poste en accès distant) |
| `postes.serveur_ne_repond_pas` | Le serveur ne répond pas. AlmaPro ne fonctionnera pas tant qu'il n'est pas allumé. |
| `postes.mention.distance` | À distance (Tailscale) |
| `bouton.distant_allumer_sur_place` | Poste à distance : à allumer sur place |
| `rubrique.accueil` | Accueil |
| `rubrique.postes` | Postes du cabinet |
| `rubrique.diagnostic` | Diagnostic de ce poste |
| `rubrique.aide` | Aide et assistance |
| `rubrique.parametres` | Paramètres |
| `rubrique.a_propos` | À propos |
| `fenetre.titre` | {nomCabinet} — {nomPoste} |
| `fenetre.titre_sans_cabinet` | {nomPoste} |
| `fenetre.service_absent` | Vigie ne veille plus sur ce poste. Relancez Vigie, ou créez un rapport si cela revient. |
| `presence.allume` | Allumé |
| `presence.veille` | En veille |
| `presence.eteint` | Éteint |
| `presence.injoignable` | Injoignable |
| `postes.colonne.poste` | Poste |
| `postes.colonne.etat` | État |
| `postes.colonne.session` | Session ouverte |
| `postes.colonne.vu` | Ce que Vigie a vu |
| `postes.session.oui` | Oui |
| `postes.session.non` | Non |
| `postes.vu.inconnu` | Pas encore de nouvelle |
| `bouton.verifier_tout_cabinet` | Vérifier tout le cabinet |
| `bouton.verifier_ce_poste` | Vérifier ce poste |
| `bouton.reveiller_ce_poste` | Réveiller ce poste |
| `accueil.squelette` | L'état de ce poste s'affichera ici. |
| `diagnostic.squelette` | Les contrôles de ce poste s'afficheront ici. |
| `aide.squelette` | L'aide et la recherche s'afficheront ici. |
| `parametres.squelette` | Les réglages de ce poste et du cabinet s'afficheront ici. |
| `a_propos.squelette` | La version de Vigie et les informations sur le projet s'afficheront ici. |
| `a_propos.version` | Version {0} |
| `sauvegarde.acces_distant` | La sauvegarde se fait au cabinet : Vigie ne peut pas la voir d'ici. (première ligne de l'Accueil du poste en accès distant) |
| `bpr14.essai.reglage` | Essai des comptes Windows sans mot de passe |
| `bpr14.essai.explication` | Une fois par semaine, Vigie essaie d'ouvrir chaque compte de ce poste avec un mot de passe vide, sans jamais ouvrir de session. Un antivirus d'entreprise peut prendre cet essai pour une attaque : prévenez d'abord votre prestataire s'il surveille vos postes. Désactivé par défaut. |
| `tel02.confirmation.change` | Dans le réglage du DMP d'AlmaPro, le serveur d'heure deviendra {serveur}, celui qui répond le plus vite d'ici. Rien d'autre n'est changé dans ce fichier. |
| `tel02.confirmation.pourquoi` | Sans ce réglage, le DMP peut refuser de s'ouvrir au démarrage d'AlmaPro. Les mises à jour d'AlmaPro l'effacent parfois. |
| `tel02.apres` | C'est fait. Rouvrez AlmaPro pour qu'il en tienne compte. |
| BCB-04 (ancienne) | La base des médicaments de ce poste n'a pas été mise à jour depuis le {date}. | Les nouveaux médicaments et certaines alertes d'interaction peuvent manquer dans les ordonnances. | Fermer AlmaPro, puis cliquer sur « Ouvrir BCBUpdate » pour lancer la mise à jour. | Ouvrir BCBUpdate |
| BCB-04 (en attente) | Une mise à jour de la base des médicaments est téléchargée mais pas installée. | Elle ne sert à rien tant qu'elle n'est pas installée. | Fermer AlmaPro, puis cliquer sur « Ouvrir BCBUpdate ». | Ouvrir BCBUpdate |
| BCB-04 (injoignable) | La base des médicaments n'est plus mise à jour : BCBUpdate n'arrive plus à joindre Claude Bernard. | Les nouveaux médicaments et certaines alertes d'interaction peuvent manquer dans les ordonnances. | Vérifier que ce poste a accès à Internet, puis appeler Claude Bernard au 03 21 10 34 00. | Contacter Claude Bernard |
| `contact.bcb.titre` | Claude Bernard (éditeur de la BCB) |
| `contact.bcb.texte` | Pour l'abonnement, le code BCB et les mises à jour qui ne se font plus. |
| `contact.bcb.espace` | Espace client |
| `contact.maintenance.pourquoi` | Pour un problème de poste, de réseau ou de sauvegarde. |
| `contact.almapro.pourquoi` | Pour une question sur AlmaPro. |
| `contact.vigie.pourquoi` | Pour un défaut de Vigie lui-même. |
| `sauvegarde.autre_poste` | La sauvegarde du cabinet a un problème. La personne qui s'occupe du serveur est prévenue : vous pouvez continuer à travailler normalement. (en orange, sans notification, sur les postes qui ne reçoivent pas les alertes) |
| `journaux.avertissement` | Ces journaux peuvent contenir des informations sur des patients. Envoyez-les uniquement à votre maintenance ou à l'assistance AlmaPro, par votre messagerie de santé sécurisée (MSSanté), jamais par un e-mail ordinaire. |
| `editeur.sortie` | Vous n'êtes pas sûr ? Votre maintenance peut le faire pour vous. (bouton « Appeler la maintenance », placé avant « Déverrouiller pour modifier ») |
| `email.relais` | Si le serveur est éteint, un autre poste pourra prévenir à sa place. Il gardera alors lui aussi le mot de passe de la messagerie. Vous pouvez laisser cette option désactivée. |
| `protection.detenteur` | Qui détient le code ? Par exemple : Dr Martin, la maintenance. (demandé à l'activation du code) |
| `vigie.version_attendue` | Ce poste attend sa mise à jour de Vigie. Elle se fera toute seule, à un moment calme. |

