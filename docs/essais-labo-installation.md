# Essais laboratoire — installation (jalon 1)

À faire sur Windows 11 (x64, et ARM64 si une machine est disponible) et sur Windows 10 22H2 x64 (accepté sans garantie). Instantané de machine virtuelle avant chaque série.

Aucun dossier patient. AlmaPro peut rester ouvert.

## Installation

1. Compte Windows standard : lancer l’installateur. Windows demande un administrateur. Refuser : aucun fichier dans `Program Files\Vigie`, aucun service `Vigie`, aucune règle de pare-feu Vigie.
2. Relancer, accepter. L’avertissement s’affiche. Sans « J’ai compris », on ne peut pas continuer.
3. Vérifier le rôle proposé. « Ce n’est pas le cas » permet de choisir un autre rôle.
4. Sur le serveur : indiquer le nom du cabinet (par exemple Cabinet des Lilas). Le code cabinet s’affiche. Le noter. Il ne doit pas apparaître dans le titre de la fenêtre.
5. L’écran « Installation vérifiée » liste les points en mots simples. « Détails techniques » reste replié.
6. Installation silencieuse pour la maintenance : `/SILENT /ACCEPTE /CODE=…` pendant que l’ajout de postes est ouvert. Code de sortie 0 si tout est bon.
7. `Vigie.App.exe --installer` sans droits d’administrateur : refus, code différent de 0, rien n’est modifié.

## Désinstallation

1. Depuis Applications de Windows. Les rapports de `Documents\Vigie\Rapports` restent. Les réglages faits pour AlmaPro restent.
2. Fichiers mis de côté : le choix par défaut est de les garder. « Remettre » n’est pas encore proposé.
3. Après désinstallation : plus de service Vigie, plus de règle Vigie, plus de `ProgramData\Vigie`, plus de `Program Files\Vigie`, plus de valeur Run `Vigie`.
4. Silencieux : `/VERYSILENT`. Code de sortie 0.

## Vérification de l’installation

Provoquer chaque échec (service arrêté, règle de pare-feu retirée, droits du dossier du programme élargis) et lire le message. En silencieux, le code de sortie est différent de 0.

## Poste à distance

Si Tailscale est installé dans Program Files : un poste à distance trouve le serveur. Vigie n’utilise que `tailscale.exe status --json`, lu depuis l’installation Tailscale.
