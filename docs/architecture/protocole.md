# Protocole entre postes

## Décidé

### Transport

- **TCP 47851**, toujours du client vers le serveur. Le serveur n'ouvre jamais de connexion
  vers un client. Chaque client garde **une seule connexion** ouverte vers le serveur ; les
  demandes du serveur (vérification à distance, extinction, distribution d'un fichier)
  passent par elle.
- **TLS mutuel** (`SslStream`), TLS 1.2 au minimum, TLS 1.3 quand les deux postes le
  permettent (Windows 11, Windows Server 2022). Certificats ECDSA P-256 émis par l'autorité
  du cabinet, gardée par le serveur. Le client vérifie que le certificat du serveur est
  signé par l'autorité du cabinet enregistrée à l'appairage (pas de magasin de Windows) ;
  le serveur exige le certificat du client à la poignée de main et refuse un certificat
  révoqué.
- **Reconnexion** : délai croissant (2 s, 4 s, 8 s… jusqu'à 5 minutes), remis à zéro
  après une connexion réussie. Une coupure n'est jamais une alerte en soi : seuls les états
  de la section 6 du cahier des charges comptent.

### Trames

- Chaque message = 4 octets (longueur, gros-boutiste) + un objet JSON en UTF-8.
- **1 Mo au plus par message**. Un fichier (mise à jour, pannes connues) voyage en morceaux
  de 64 Ko avec son empreinte SHA-256, vérifiée à l'arrivée avant tout usage.
- Enveloppe :

```json
{ "v": 1, "type": "presence", "id": "3f2a…", "reponseA": null, "donnees": { } }
```

- `v` : version du protocole (entier). `type` : liste fermée (ci-dessous). `id` :
  identifiant unique du message. `reponseA` : `id` de la demande, pour une réponse.
- Tout message mal formé, trop long, d'un type inconnu ou aux données hors schéma est
  rejeté et noté dans le journal technique, sans réponse détaillée. Après 10 rejets en
  1 minute, la connexion est fermée.

### Versions

- Le serveur accepte les clients de **même version de protocole ou de la précédente
  (N et N-1)**. Un client de version plus ancienne reçoit un refus poli et le dit à
  l'utilisateur (« Ce poste attend sa mise à jour de Vigie »).
- La mise à jour se fait d'abord sur le serveur, puis sur les postes : c'est ce qui rend
  N-1 suffisant.
- Champ inconnu : ignoré (pour la compatibilité). Champ obligatoire manquant : rejet.

### Présence

- `presence` toutes les **30 secondes** : état (allumé, session ouverte ou non, nom de la
  session si le cabinet ne l'a pas masqué), version de Vigie, rôle.
- Allumé = `presence` reçue depuis moins de 90 secondes. `veille` et `arret` sont annoncés
  juste avant (section 6 du cahier des charges).

### Découverte (UDP 47852)

- Diffusion seulement au démarrage, à l'appairage et quand le serveur ne répond plus,
  avec délai croissant.
- Demande : `VIGIE-DECOUVERTE` + version. Réponse du serveur : nom du serveur, port TCP,
  empreinte courte de l'autorité du cabinet.
- La découverte ne prouve rien : seule la connexion TLS, vérifiée contre l'autorité
  enregistrée, établit la confiance.

### Appairage (SRP-6a)

1. Le client ouvre une connexion TLS **sans certificat client** ; il ne fait pas encore
   confiance au certificat du serveur.
2. Échange SRP-6a (RFC 5054, groupe 3072 bits, SHA-256) sur le code cabinet. Le code n'est
   jamais transmis. Le vérificateur SRP est calculé à la création du code et gardé chiffré
   sur le serveur.
3. Avec la clé de session SRP, chacun authentifie (HMAC-SHA-256) l'empreinte de l'autorité
   du cabinet et la demande de certificat du client : un faux serveur qui ne connaît pas le
   code échoue, et l'échange est lié à cette connexion TLS précise.
4. Le serveur émet le certificat du client, l'annonce sur le serveur (« Nouveau poste
   relié : Accueil »), et ferme la connexion ; le client se reconnecte en TLS mutuel.
- Fenêtre : 1 heure après l'installation du serveur, 15 minutes après chaque « Ajouter un
  poste ». Heure de fin et nombre d'essais **gardés sur le disque** : un redémarrage du
  service ne rouvre pas une fenêtre close et ne remet pas le compteur à zéro.
- 5 essais par fenêtre, puis fermeture annoncée. Chaque essai utilise de nouvelles valeurs
  aléatoires (pas de rejeu possible).
- Règle de pare-feu Tailscale de la fenêtre : voir la section 16 du cahier des charges
  (retirée à la fin, à l'arrêt du service et au redémarrage après un arrêt brutal).

### Révocation

- « Retirer ce poste » ajoute l'empreinte de son certificat à la liste de révocation du
  serveur (fichier de `ProgramData\Vigie`) et coupe sa connexion. Le serveur vérifie cette
  liste à chaque connexion. Pas de liste publiée : seul le serveur en a besoin.
- Certificats des postes valables 5 ans, renouvelés automatiquement par la connexion
  existante 30 jours avant la fin.

## À compléter

- Liste fermée des `type` et le schéma JSON des `donnees` de chacun (présence, résultats des
  contrôles, demande de vérification, extinction, réveil, distribution de fichier, réglages
  du cabinet, historique, rapport à signer…).
- Liste des faits collectés par poste et envoyés au serveur (ce qui sert aux contrôles
  croisés), en respectant la liste blanche de `knowledge/fichiers-almapro.md`.
- Tests : trames limites, rejet des versions N-2, rejeu d'appairage, poste révoqué.
