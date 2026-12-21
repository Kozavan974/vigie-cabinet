# Confidentialité

Vigie n’est pas un logiciel de dossier patient.

## Données

- Aucune donnée patient n’est lue, conservée ni envoyée.
- Aucune télémétrie.
- Les journaux techniques de Vigie restent sur le poste, dans un dossier réservé au système et aux administrateurs. Ils ne contiennent ni nom de patient, ni secret.

## Clés

Les clés du cabinet sont créées sur le poste et gardées par Windows (magasin CNG de l’ordinateur). Elles ne sont pas exportables. Elles sont effacées à la désinstallation.

## Réseau

Les échanges entre postes du cabinet restent sur le réseau local (ou Tailscale pour un poste à distance). Deux tests vers Internet peuvent être faits sur chaque poste, et chacun peut être désactivé : un test de joignabilité déjà utilisé par AlmaPro, et une demande d’heure. Aucune donnée n’est envoyée.

Les pannes connues et les mises à jour sont téléchargées par le serveur du cabinet, après vérification de leur signature.

## Contact

Dr L. Cruanes — [laurent.cruanes@gmail.com](mailto:laurent.cruanes@gmail.com)  
N’envoyez aucune donnée de patient.
