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

- Tableau complet : chaque contrôle × chaque rôle (exécuté, « Sans objet », « Ne concerne
  pas ce poste »), généré depuis le catalogue pour éviter les oublis.
- Tests sur les fichiers de `tests/fixtures/almapro` (réels et synthétiques).
