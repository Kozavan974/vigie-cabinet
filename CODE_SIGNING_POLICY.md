# Politique de signature du code

Les programmes de Vigie destinés aux cabinets seront signés. Tant que cette signature n’est pas en place, seules des versions d’essai non signées sont publiées.

## Qui peut demander une signature

Seul l’éditeur du projet, Dr L. Cruanes, peut demander une signature. Chaque demande est relue et approuvée à la main avant publication.

## D’où viennent les fichiers

Les fichiers à signer sont fabriqués uniquement par GitHub Actions, à partir du code source de [github.com/Kozavan974/vigie-cabinet](https://github.com/Kozavan974/vigie-cabinet). Aucun exécutable fabriqué sur un poste de développement n’est signé ni publié.

## Fichiers concernés

- `Vigie.Service.exe`, `Vigie.Tray.exe`, `Vigie.App.exe`
- les bibliothèques `Vigie.*.dll` produites par le projet
- les installateurs Inno Setup `win-x64` et `win-arm64`

Les bibliothèques du runtime .NET fournies avec la publication autonome ne sont pas des fichiers du projet.

## Enchaînement

1. Publication autonome des programmes.
2. Signature des exécutables et des bibliothèques `Vigie.*.dll`.
3. Fabrication des installateurs Inno Setup à partir des fichiers déjà signés.
4. Signature des deux installateurs.
5. Relecture, puis publication.

Deux demandes de signature s’enchaînent. Chacune peut demander une approbation manuelle avant que la suivante ne commence.
