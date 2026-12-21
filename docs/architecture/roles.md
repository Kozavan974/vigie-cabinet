# Rôles d'un poste

## Décidé

### Les rôles

| Rôle | Signe principal | Appairage | Ports en écoute |
| --- | --- | --- | --- |
| Serveur | Base AlmaPro ici (aucun serveur désigné, ou ce poste désigné) et postes clients | Il porte l'autorité du cabinet | TCP 47851, UDP 47852 |
| Poste du cabinet | Un autre poste désigné, sur le réseau du cabinet | Oui, au serveur | Aucun |
| Poste à distance | Poste du cabinet joint par Tailscale | Oui, au serveur | Aucun |
| Poste en accès distant | Adresse publique désignée, aucun serveur Vigie joignable | Non | Aucun |
| Poste unique | Base ici, sans dossier partagé ni autre poste | Non | Aucun |

### Détection (à l'installation, dans cet ordre)

Règles de lecture de `MedicalProject.ini` : `knowledge/fichiers-almapro.md`, section 4.

1. Un serveur Vigie répond déjà sur le réseau alors que ce poste se croit serveur : le dire
   et demander (« Ce poste est-il le serveur du cabinet ? »), ne rien deviner.
2. Base ici et dossier AlmaPro partagé → **Serveur**.
3. Base ici, pas de partage → **Poste unique**.
4. Un autre poste désigné, et le serveur Vigie répond → **Poste du cabinet** si le
   serveur est trouvé sur le réseau local, **Poste à distance** si le serveur n'est
   joignable que par Tailscale. Le rôle suit le chemin par lequel le serveur Vigie
   répond, pas la forme de l'adresse dans SERVERNAME.
5. Adresse publique désignée (ni privée, ni Tailscale), aucun serveur Vigie joignable →
   **Poste en accès distant** (signes à confirmer, point 32).
6. Rien de sûr → poser la question simple de `install.role.question`.

Le rôle détecté est toujours affiché avec « Ce n'est pas le cas » pour le corriger.

### Changements de rôle

- Un rôle ne change **jamais tout seul**. Si `MedicalProject.ini` change d'une façon qui
  désigne un autre rôle, Vigie le signale (Information) et propose le changement ; un
  administrateur confirme.
- **Portable appairé hors du cabinet** : ce n'est pas un changement de rôle. Il reste
  « Poste du cabinet », avec l'état « hors du cabinet » : il ne cherche pas le serveur, il
  garde sa dernière version d'AlmaPro connue du serveur (ALM-14), et retrouve le serveur
  seul à son retour.
- « Ce poste devient le serveur du cabinet » (poste unique qui accueille un deuxième poste)
  crée l'autorité et le code cabinet.
- Changement de serveur : export chiffré des réglages (section 4 du cahier des charges).

### Ce que chaque rôle fait

- Contrôles marqués « Serveur » : serveur et poste unique. Contrôles marqués « Client » :
  postes du cabinet et à distance. Contrôles croisés : seulement là où un serveur et des
  postes appairés existent ; ailleurs « Ne concerne pas ce poste ».
- Pannes connues et mises à jour de Vigie : téléchargées par le serveur, par le poste
  unique et par le poste en accès distant.

## À compléter

Référence : cahier des charges, sections 4, 7, 8 et 16 ; `knowledge/fichiers-almapro.md`
(section 4) ; `knowledge/controles-lot-a.md` ; `knowledge/controles-lot-b.md` ;
`tests/fixtures/almapro/LISEZMOI.md` ; `docs/architecture/arbitrages-etape-0.md`. Les
parties « Décidé » ci-dessus l’emportent. Les décisions du 21 décembre 2026 sont
reportées ci-dessous.

### Lecture du tableau

Cinq rôles : **S** serveur, **C** poste du cabinet, **D** poste à distance, **A** poste
en accès distant, **U** poste unique.

Valeurs des cases, et seulement celles-ci :

- **Exécuté** : le contrôle tourne sur ce rôle.
- **Exécuté (si …)** : il tourne seulement si la condition du catalogue est vraie ;
  sinon le niveau est `sansObjet`.
- **Ne concerne pas ce poste** : le contrôle ne s’applique pas. Une seule valeur JSON,
  `sansObjet`, toujours affichée « Ne concerne pas ce poste ». Le libellé « Sans objet »
  n’existe plus. En mode Simple, les contrôles `sansObjet` ne sont pas listés dans le
  diagnostic ; en mode Expert, ils le sont. Le rapport garde la rubrique avec la mention
  (cahier des charges, section 10).
- **Calculé par le serveur, affiché ici** : contrôles croisés sur un poste du cabinet
  ou à distance.

Règles déjà décidées, appliquées telles quelles :

- Contrôles marqués « Serveur » : serveur et poste unique.
- Contrôles marqués « Client » : postes du cabinet et à distance.
- Contrôles croisés : seulement là où un serveur et des postes reliés existent ;
  ailleurs « Ne concerne pas ce poste ». Sur un poste du cabinet ou à distance, ils
  sont calculés par le serveur seul, reçus par `cabinet.etat`, affichés dans « Postes
  du cabinet » et sur l’Accueil.
- Contrôles marqués « Tous » : les cinq rôles, sauf condition contraire du catalogue.
- Poste à distance : NET-01, NET-02, NET-05 et NET-10 portent sur la carte Tailscale.
- Le rôle suit le chemin par lequel le serveur Vigie répond, pas la forme de l’adresse
  dans SERVERNAME. TSN-07 s’exécute selon le réseau du moment, pas selon le rôle
  enregistré.
- Noms JSON des rôles : `serveur`, `posteCabinet`, `posteADistance`,
  `posteAccesDistant`, `posteUnique`.

Décompte : 14 ALM + 8 TEL + 11 NET + 10 TSN + 6 SEC + 14 BPR + 11 SAV + 15 SYS + 14 CAR
+ 7 BCB = **110** contrôles, plus **12** contrôles croisés CAB-01 à CAB-12. Aucun oubli,
aucun doublon, ordre du catalogue.

### Tableau contrôles × rôles

| Code | S | C | D | A | U |
| --- | --- | --- | --- | --- | --- |
| ALM-01 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| ALM-02 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| ALM-03 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| ALM-04 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| ALM-05 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| ALM-06 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-10 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-11 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-12 | Ne concerne pas ce poste | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste |
| ALM-13 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-14 | Ne concerne pas ce poste | Exécuté (si hors du cabinet) | Ne concerne pas ce poste | Exécuté | Ne concerne pas ce poste |
| TEL-01 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| TEL-02 | Exécuté (si fuseau loin de la métropole) | Exécuté (si fuseau loin de la métropole) | Exécuté (si fuseau loin de la métropole) | Exécuté (si fuseau loin de la métropole) | Exécuté (si fuseau loin de la métropole) |
| TEL-03 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| TEL-04 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| TEL-05 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| TEL-06 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| TEL-07 | Exécuté (si Wi-Fi pour Internet) | Exécuté (si Wi-Fi pour Internet) | Exécuté (si Wi-Fi pour Internet) | Exécuté (si Wi-Fi pour Internet) | Exécuté (si Wi-Fi pour Internet) |
| TEL-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| NET-01 | Exécuté | Exécuté | Exécuté (carte Tailscale) | Exécuté | Exécuté |
| NET-02 | Exécuté | Exécuté | Exécuté (carte Tailscale) | Exécuté | Exécuté |
| NET-03 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| NET-04 | Ne concerne pas ce poste | Exécuté (si NET-08 échoue) | Exécuté (si NET-08 échoue) | Ne concerne pas ce poste | Ne concerne pas ce poste |
| NET-05 | Exécuté | Exécuté | Exécuté (carte Tailscale) | Exécuté | Exécuté |
| NET-06 | Ne concerne pas ce poste | Exécuté | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste |
| NET-07 | Ne concerne pas ce poste | Exécuté | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste |
| NET-08 | Ne concerne pas ce poste | Exécuté (session) | Exécuté (session) | Ne concerne pas ce poste | Ne concerne pas ce poste |
| NET-09 | Ne concerne pas ce poste | Exécuté | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste |
| NET-10 | Ne concerne pas ce poste | Exécuté | Exécuté (carte Tailscale) | Ne concerne pas ce poste | Ne concerne pas ce poste |
| NET-11 | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) |
| TSN-01 | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) |
| TSN-02 | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) |
| TSN-03 | Exécuté (si Tailscale) | Ne concerne pas ce poste | Exécuté (si Tailscale et plusieurs comptes Windows) | Ne concerne pas ce poste | Ne concerne pas ce poste |
| TSN-04 | Exécuté (si Tailscale) | Ne concerne pas ce poste | Exécuté (si Tailscale) | Ne concerne pas ce poste | Ne concerne pas ce poste |
| TSN-05 | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste |
| TSN-06 | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste |
| TSN-07 | Ne concerne pas ce poste | Exécuté (si SERVERNAME Tailscale) | Exécuté (si présent au cabinet) | Ne concerne pas ce poste | Ne concerne pas ce poste |
| TSN-08 | Exécuté (si Tailscale) | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté (si Tailscale) |
| TSN-09 | Exécuté (si Tailscale) | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté (si Tailscale) |
| TSN-10 | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) |
| SEC-01 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SEC-02 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SEC-03 | Exécuté (si portable) | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté (si portable) |
| SEC-04 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SEC-05 | Exécuté (si portable) | Exécuté (si portable) | Exécuté | Exécuté (si portable) | Exécuté (si portable) |
| SEC-06 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-01 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-02 | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) |
| BPR-03 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-04 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-05 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BPR-06 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-07 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BPR-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BPR-10 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-11 | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) |
| BPR-12 | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) |
| BPR-13 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| BPR-14 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SAV-01 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-02 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-03 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-04 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-05 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-06 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-07 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-08 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-09 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-10 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SAV-11 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SYS-01 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-02 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-03 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-04 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-05 | Exécuté | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste |
| SYS-06 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-10 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SYS-11 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SYS-12 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-13 | Exécuté | Ne concerne pas ce poste | Ne concerne pas ce poste | Ne concerne pas ce poste | Exécuté |
| SYS-14 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-15 | Exécuté (si imprimante) | Exécuté (si imprimante) | Exécuté (si imprimante) | Exécuté (si imprimante) | Exécuté (si imprimante) |
| CAR-01 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAR-02 | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) |
| CAR-03 | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) |
| CAR-04 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAR-05 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAR-06 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAR-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAR-08 | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) |
| CAR-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAR-10 | Exécuté (à la demande, si lecteur) | Exécuté (à la demande, si lecteur) | Exécuté (à la demande, si lecteur) | Exécuté (à la demande, si lecteur) | Exécuté (à la demande, si lecteur) |
| CAR-11 | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) |
| CAR-12 | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) |
| CAR-13 | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) | Exécuté (si lecteur) |
| CAR-14 | Exécuté (si plusieurs lecteurs) | Exécuté (si plusieurs lecteurs) | Exécuté (si plusieurs lecteurs) | Exécuté (si plusieurs lecteurs) | Exécuté (si plusieurs lecteurs) |
| BCB-01 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BCB-02 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BCB-03 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BCB-04 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BCB-05 | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) |
| BCB-06 | Ne concerne pas ce poste | Exécuté | Exécuté | Exécuté | Ne concerne pas ce poste |
| BCB-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAB-01 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-02 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-03 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-04 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-05 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-06 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-07 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-08 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-09 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-10 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-11 | Exécuté (si postes appairés) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-12 | Exécuté (si postes à distance) | Calculé par le serveur, affiché ici | Calculé par le serveur, affiché ici | Ne concerne pas ce poste | Ne concerne pas ce poste |

CAB-03 sur un poste à distance : le serveur accepte l’adresse Tailscale du serveur.
CAB-09 ne s’applique pas à un poste à distance. Ces deux règles sont celles du serveur
qui calcule le croisé.

Sur un poste du cabinet ou à distance, les croisés sont calculés par le serveur seul,
reçus par `cabinet.etat`, affichés dans « Postes du cabinet » et sur l’Accueil.

### Cas de test de détection et de changement de rôle

Pas de code à cette étape. Les fichiers d’AlmaPro se lisent en octets, sans les
réenregistrer. Aucune donnée patient : `uninstall.ini` n’entre pas dans la détection
du rôle. MySQL présent ne dit rien du rôle.

#### Fichiers réels

| Cas | Fichier | Contexte | Attendu |
| --- | --- | --- | --- |
| Client Tailscale réel | `reel-4.4.1.3/MedicalProject.ini` | SERVERNAME `100.64.12.34` ; serveur joignable seulement par Tailscale | Base ailleurs → **Poste à distance** |
| Même fichier, poste encore au cabinet | même fichier | serveur trouvé sur le réseau local | **Poste du cabinet** ; TSN-07 « À surveiller » (SERVERNAME Tailscale alors que le poste est au cabinet) |
| Serveur réel | `reel-serveur-4.4.0.9/MedicalProject.ini` | pas de `[CHEMIN]`, dossier AlmaPro partagé | Base ici → **Serveur** |
| Même fichier serveur, dossier non partagé, aucun autre poste | même fichier | pas de partage | **Poste unique** (point 29 : MedicalProject.ini de poste unique encore à voir) |
| Copie VirtualStore | `reel-4.4.1.3/VirtualStore-MedicalProject.ini` | version 4.3.0, pas de `[CHEMIN]` | Ne sert pas seule à détecter le rôle ; NET-09 / ALM-07 selon la virtualisation |
| Serveur + client réels | les deux MedicalProject.ini | versions 4.4.0.9 et 4.4.1.3 | CAB-02 « À surveiller » une fois les deux postes reliés |

#### Fichiers synthétiques

| Cas | Fichier | Contexte | Attendu |
| --- | --- | --- | --- |
| Client réseau du cabinet | `MedicalProject-cabinet-lan.ini` | SERVERNAME `192.168.1.10` | **Poste du cabinet** si le serveur est joignable sur le réseau |
| Accès distant AlmaPro, reconnexion | `MedicalProject-acces-distant.ini` | RECONNEXION_AUTOMATIQUE=TRUE, SERVERNAME Tailscale | Si le poste est au cabinet : ALM-12 « À surveiller ». Ce fichier ne porte **pas** d’adresse publique : il ne suffit pas à conclure « Poste en accès distant » (point 32). Si le serveur est joignable par Tailscale : **Poste à distance** |
| Nom de serveur | `MedicalProject-ansi-casse.ini` | SERVERNAME `SERVEUR-CAB` | Nom résolu en 2 s ; rôle selon que le nom désigne ce poste ou un autre |
| SERVERNAME en double | `MedicalProject-cle-double.ini` | première valeur `192.168.1.10` | Détection sur la première valeur, comme Windows |
| Fichier tronqué | `MedicalProject-tronque.ini` | SERVERNAME `192.168.1.1` | Lecture normale ; rôle client si cette adresse désigne un autre poste |
| Mode verbeux | `MedicalProject-verbeux.ini` | NIVEAUERREUR=5 | Pas d’effet sur le rôle |
| Poste unique synthétique | `MedicalProject-poste-unique.ini` | base ici, pas de `[CHEMIN]` ; absence de partage simulée dans le test | **Poste unique**. À ajouter avant le jalon 2 ; le fichier réel le remplacera (point 29) |
| Adresse publique synthétique | `MedicalProject-adresse-publique.ini` | SERVERNAME `203.0.113.10` (RFC 5737) | Sans serveur Vigie joignable : **Poste en accès distant**. À ajouter avant le jalon 2 ; le fichier réel le remplacera (point 32) |

#### Cas limites et échecs

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Serveur Vigie déjà présent, MedicalProject.ini local | pas de `[CHEMIN]` ou SERVERNAME = ce poste, et un serveur Vigie répond | Ne pas conclure serveur ni poste unique ; demander si ce poste est un client de ce serveur. Si oui : rôle client, NET-09 « Problème » |
| Fichier absent | pas de MedicalProject.ini (AlmaPro absent, laboratoire) | Demander le rôle ; ne rien deviner |
| `medicalprojet.ini` seul | MedicalProject.ini absent, `medicalprojet.ini` présent | Lire ce fichier ; le signaler dans ALM-07 |
| Adresse Tailscale | SERVERNAME dans `100.64.0.0/10` | Rôle selon le chemin : réseau local → **Poste du cabinet** et TSN-07 ; Tailscale seulement → **Poste à distance** |
| Adresse publique | SERVERNAME ni privée ni Tailscale, aucun serveur Vigie joignable | **Poste en accès distant** (signes à confirmer, point 32) |
| Adresse publique, serveur Vigie joignable | même adresse, serveur Vigie répond | Poste dans le cabinet ou relié par Tailscale. Rôle : **Poste du cabinet** (ou **Poste à distance**). ALM-12 « À surveiller » : AlmaPro passe par l’accès distant alors que le réseau du cabinet est là |
| `localhost`, `127.0.0.1`, `.` | SERVERNAME local | Base ici (valeurs non encore vues) ; serveur ou poste unique selon le partage |
| Nom non résolu | SERVERNAME nom, résolution > 2 s | Pas de rôle inventé ; NET-06 « nom introuvable » ; question `install.role.question` si rien n’est sûr |
| Portable hors du cabinet | poste déjà relié, serveur injoignable, hors réseau | Rôle inchangé : **Poste du cabinet**, état « hors du cabinet » ; pas de recherche du serveur ; ALM-14 avec la dernière version connue |
| Retour au cabinet | même portable, serveur de nouveau joignable | Retrouve le serveur seul ; rôle toujours Poste du cabinet |
| MedicalProject.ini change de rôle | SERVERNAME passe de local à une autre adresse | Information, proposition de changement ; le rôle ne change qu’après confirmation d’un administrateur |
| Poste unique + deuxième poste | « Ce poste devient le serveur du cabinet » | Crée l’autorité et le code cabinet ; rôle Serveur après confirmation |
| Correction utilisateur | « Ce n’est pas le cas » | Le rôle affiché peut être corrigé ; la détection seule ne l’impose pas |
| Fichier trop gros ou illisible | .ini > 64 Ko, ou illisible | « Non vérifié » pour les contrôles liés ; le fichier ne sert pas à détecter le rôle |
| Clé hors liste blanche | PREFERENCE_*, CONFIG, ePrescription | Ignorées ; absentes du résultat de détection |
