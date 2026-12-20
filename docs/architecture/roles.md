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
4. Un autre poste désigné, joignable sur le réseau du cabinet ou par Tailscale → **Poste
   du cabinet** ou **Poste à distance** (selon l'adresse du serveur : Tailscale
   100.64.0.0/10 ou non).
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
`tests/fixtures/almapro/LISEZMOI.md`. Les parties « Décidé » ci-dessus l’emportent.
Une affectation absente du cahier des charges n’est pas tranchée ici : la case porte
« À trancher » et le point figure dans « Questions pour Laurent ».

### Lecture du tableau

Cinq rôles : **S** serveur, **C** poste du cabinet, **D** poste à distance, **A** poste
en accès distant, **U** poste unique.

Valeurs des cases :

- **Exécuté** : le contrôle tourne sur ce rôle.
- **Exécuté (si …)** : il tourne seulement si la condition du catalogue est vraie ;
  sinon **Sans objet**, sauf SYS-15 sans imprimante : **Ne concerne pas ce poste**
  (`knowledge/controles-lot-b.md`).
- **Sans objet** : le contrôle ne s’applique pas (lot A : un contrôle « Serveur » sur un
  client, et l’inverse).
- **Ne concerne pas ce poste** : libellé du cahier des charges (section 4, et rapport
  section 10) pour le poste unique (contrôles client et croisés), le poste en accès
  distant (contrôles du serveur et croisés) et la sauvegarde sur un client.
- **À trancher** : le catalogue ne dit pas l’affectation.

Règles déjà décidées, appliquées telles quelles :

- Contrôles marqués « Serveur » : serveur et poste unique.
- Contrôles marqués « Client » : postes du cabinet et à distance.
- Contrôles croisés : seulement là où un serveur et des postes reliés existent ;
  ailleurs « Ne concerne pas ce poste ».
- Contrôles marqués « Tous » : les cinq rôles, sauf condition contraire du catalogue.
- Poste à distance : NET-01, NET-02, NET-05 et NET-10 portent sur la carte Tailscale.

Décompte : 14 ALM + 8 TEL + 11 NET + 10 TSN + 6 SEC + 14 BPR + 11 SAV + 15 SYS + 14 CAR
+ 7 BCB = **110** contrôles, plus **12** contrôles croisés CAB-01 à CAB-12. Aucun oubli,
aucun doublon, ordre du catalogue.

### Tableau contrôles × rôles

| Code | S | C | D | A | U |
| --- | --- | --- | --- | --- | --- |
| ALM-01 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| ALM-02 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| ALM-03 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| ALM-04 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| ALM-05 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| ALM-06 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-10 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-11 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-12 | À trancher | Exécuté | À trancher | À trancher | À trancher |
| ALM-13 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| ALM-14 | À trancher | Exécuté (si hors du cabinet) | À trancher | Exécuté | À trancher |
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
| NET-04 | À trancher | Exécuté (si NET-08 échoue) | Exécuté (si NET-08 échoue) | À trancher | À trancher |
| NET-05 | Exécuté | Exécuté | Exécuté (carte Tailscale) | Exécuté | Exécuté |
| NET-06 | Sans objet | Exécuté | Exécuté | À trancher | Ne concerne pas ce poste |
| NET-07 | Sans objet | Exécuté | Exécuté | À trancher | Ne concerne pas ce poste |
| NET-08 | Sans objet | Exécuté (session) | Exécuté (session) | À trancher | Ne concerne pas ce poste |
| NET-09 | Sans objet | Exécuté | Exécuté | À trancher | Ne concerne pas ce poste |
| NET-10 | Exécuté | Exécuté | Exécuté (carte Tailscale) | À trancher | À trancher |
| NET-11 | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) |
| TSN-01 | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) |
| TSN-02 | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) |
| TSN-03 | Exécuté (si Tailscale) | À trancher | Exécuté (si Tailscale et plusieurs comptes Windows) | À trancher | À trancher |
| TSN-04 | Exécuté (si Tailscale) | À trancher | Exécuté (si Tailscale) | À trancher | À trancher |
| TSN-05 | Sans objet | Sans objet | Exécuté | À trancher | Ne concerne pas ce poste |
| TSN-06 | Sans objet | Sans objet | Exécuté | À trancher | Ne concerne pas ce poste |
| TSN-07 | Sans objet | Exécuté | Sans objet | À trancher | Ne concerne pas ce poste |
| TSN-08 | Exécuté (si Tailscale) | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté (si Tailscale) |
| TSN-09 | Exécuté (si Tailscale) | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté (si Tailscale) |
| TSN-10 | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) | Exécuté (si Tailscale) |
| SEC-01 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SEC-02 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SEC-03 | Exécuté (si portable) | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté (si portable) |
| SEC-04 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SEC-05 | Exécuté (si portable) | Exécuté (si portable) | Exécuté | Exécuté (si portable) | Exécuté (si portable) |
| SEC-06 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-01 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-02 | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) | Exécuté (si Wi-Fi) |
| BPR-03 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-04 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-05 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BPR-06 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-07 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BPR-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| BPR-10 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| BPR-11 | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) |
| BPR-12 | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) | Exécuté (session) |
| BPR-13 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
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
| SYS-05 | Exécuté | Exécuté | À trancher | Exécuté | Exécuté |
| SYS-06 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-08 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-09 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-10 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| SYS-11 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
| SYS-12 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| SYS-13 | Exécuté | Sans objet | Sans objet | Ne concerne pas ce poste | Exécuté |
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
| BCB-06 | Sans objet | Exécuté | Exécuté | À trancher | Ne concerne pas ce poste |
| BCB-07 | Exécuté | Exécuté | Exécuté | Exécuté | Exécuté |
| CAB-01 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-02 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-03 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-04 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-05 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-06 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-07 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-08 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-09 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-10 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-11 | Exécuté (si postes appairés) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |
| CAB-12 | Exécuté (si postes à distance) | À trancher | À trancher | Ne concerne pas ce poste | Ne concerne pas ce poste |

CAB-03 sur un poste à distance : le serveur accepte l’adresse Tailscale du serveur.
CAB-09 ne s’applique pas à un poste à distance. Ces deux règles sont celles du serveur
qui calcule le croisé.

Sur un poste du cabinet ou à distance, la case des croisés reste « À trancher »
(question 11) : le cahier des charges dit qu’ils s’affichent dans « Postes du cabinet »
et sur l’Accueil, sans dire si le poste les calcule.

### Cas de test de détection et de changement de rôle

Pas de code à cette étape. Les fichiers d’AlmaPro se lisent en octets, sans les
réenregistrer. Aucune donnée patient : `uninstall.ini` n’entre pas dans la détection
du rôle. MySQL présent ne dit rien du rôle.

#### Fichiers réels

| Cas | Fichier | Contexte | Attendu |
| --- | --- | --- | --- |
| Client Tailscale réel | `reel-4.4.1.3/MedicalProject.ini` | SERVERNAME `100.64.12.34` | Base ailleurs ; adresse Tailscale → **Poste à distance** si le serveur est joignable par Tailscale |
| Même fichier, poste encore au cabinet | même fichier | poste sur le réseau du cabinet | TSN-07 (SERVERNAME Tailscale alors que le poste est au cabinet). Le rôle suit l’adresse du serveur (Décidé, étape 4) : **Poste à distance**. TSN-07 est marqué « Poste du cabinet » : question 16 |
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

#### Cas limites et échecs

| Cas | Entrée | Attendu |
| --- | --- | --- |
| Serveur Vigie déjà présent, MedicalProject.ini local | pas de `[CHEMIN]` ou SERVERNAME = ce poste, et un serveur Vigie répond | Ne pas conclure serveur ni poste unique ; demander si ce poste est un client de ce serveur. Si oui : rôle client, NET-09 « Problème » |
| Fichier absent | pas de MedicalProject.ini (AlmaPro absent, laboratoire) | Demander le rôle ; ne rien deviner |
| `medicalprojet.ini` seul | MedicalProject.ini absent, `medicalprojet.ini` présent | Lire ce fichier ; le signaler dans ALM-07 |
| Adresse Tailscale | SERVERNAME dans `100.64.0.0/10` | Poste à distance si le serveur est joint par Tailscale |
| Adresse publique | SERVERNAME ni privée ni Tailscale, aucun serveur Vigie joignable | **Poste en accès distant** (signes à confirmer, point 32) |
| Adresse publique, serveur Vigie joignable | même adresse, serveur Vigie répond | À trancher (question 12) |
| `localhost`, `127.0.0.1`, `.` | SERVERNAME local | Base ici (valeurs non encore vues) ; serveur ou poste unique selon le partage |
| Nom non résolu | SERVERNAME nom, résolution > 2 s | Pas de rôle inventé ; NET-06 « nom introuvable » ; question `install.role.question` si rien n’est sûr |
| Portable hors du cabinet | poste déjà relié, serveur injoignable, hors réseau | Rôle inchangé : **Poste du cabinet**, état « hors du cabinet » ; pas de recherche du serveur ; ALM-14 avec la dernière version connue |
| Retour au cabinet | même portable, serveur de nouveau joignable | Retrouve le serveur seul ; rôle toujours Poste du cabinet |
| MedicalProject.ini change de rôle | SERVERNAME passe de local à une autre adresse | Information, proposition de changement ; le rôle ne change qu’après confirmation d’un administrateur |
| Poste unique + deuxième poste | « Ce poste devient le serveur du cabinet » | Crée l’autorité et le code cabinet ; rôle Serveur après confirmation |
| Correction utilisateur | « Ce n’est pas le cas » | Le rôle affiché peut être corrigé ; la détection seule ne l’impose pas |
| Fichier trop gros ou illisible | .ini > 64 Ko, ou illisible | « Non vérifié » pour les contrôles liés ; le fichier ne sert pas à détecter le rôle |
| Clé hors liste blanche | PREFERENCE_*, CONFIG, ePrescription | Ignorées ; absentes du résultat de détection |

### Questions pour Laurent

1. ALM-12 : s’applique-t-il au poste à distance, au serveur et au poste unique, ou
   seulement aux postes du cabinet comme l’écrit le catalogue ?
2. ALM-14 : un poste à distance hors du cabinet l’exécute-t-il, comme le portable
   déjà relié « hors du cabinet » ?
3. NET-04, marqué « Tous » mais affiché seulement si NET-08 échoue : que rendre sur
   le serveur, le poste unique et le poste en accès distant ?
4. NET-06 à NET-09, marqués « Client » : le poste en accès distant les exécute-t-il,
   ou « Ne concerne pas ce poste » faute de serveur Vigie ?
5. NET-10, marqué « Tous » : sur le poste unique et le poste en accès distant, sans
   serveur à comparer, Exécuté, Sans objet, ou Ne concerne pas ce poste ?
6. TSN-03 : le poste du cabinet, le poste unique et le poste en accès distant
   l’exécutent-ils si Tailscale est installé ?
7. TSN-04 : hors serveur et poste à distance, que rendre si Tailscale est installé ?
8. TSN-05, TSN-06, TSN-07 sur le poste en accès distant ?
9. BCB-06, marqué « Client » : le poste en accès distant l’exécute-t-il ?
10. Contrôles « Serveur » sur un client : le lot A dit « Sans objet », le rapport dit
    parfois « Ne concerne pas ce poste ». Quel libellé pour ALM-01 à ALM-05, SEC-03,
    SEC-06, BPR serveur, SYS-10, SYS-11, SYS-13 ?
11. Les contrôles CAB sont calculés sur le serveur et s’affichent dans « Postes du
    cabinet ». Sur un poste du cabinet ou à distance, la case du tableau est-elle
    « Exécuté », « Ne concerne pas ce poste », ou un affichage seulement ?
12. Adresse publique dans SERVERNAME alors qu’un serveur Vigie est joignable : quel
    rôle ?
13. SYS-05, marqué « Tous » : le poste à distance ne peut pas être réveillé. Le
    contrôle reste-t-il Exécuté ?
14. Aucun fichier de `tests/fixtures/almapro` ne montre encore un MedicalProject.ini
    de poste unique, ni un SERVERNAME d’adresse publique. Faut-il en ajouter avant
    le jalon 2 (points 29 et 32) ?
15. ALM-14, marqué « Poste en accès distant » : hors portable déjà relié « hors du
    cabinet », que rendre sur le serveur et le poste unique ?
16. `reel-4.4.1.3/MedicalProject.ini` a SERVERNAME Tailscale. Au cabinet, le rôle
    détecté est « Poste à distance » (adresse Tailscale), alors que TSN-07 est
    marqué « Poste du cabinet ». TSN-07 s’exécute-t-il selon le réseau actuel, ou
    selon le rôle enregistré ?
