# Dossier de candidature — SignPath Foundation

Document de préparation. Il ne déclenche aucune signature et ne contient aucun secret.

## Projet

| | |
| --- | --- |
| Nom | Vigie |
| Dépôt | [https://github.com/Kozavan974/vigie-cabinet](https://github.com/Kozavan974/vigie-cabinet) |
| Éditeur | Dr L. Cruanes |
| Contact | laurent.cruanes@gmail.com |
| Licence | EUPL 1.2 (approuvée OSI) |
| Nature | Projet open source, gratuit, non commercial |
| Fabrication | Uniquement GitHub Actions, à partir du code source public |

Vigie est un projet indépendant. Ce n’est pas un projet de l’association ALMA et il n’est pas maintenu par elle, ni par l’éditeur d’AlmaPro.

## Condition déjà prévue

Une première version 0.1 non signée doit être publiée (brouillon puis publication relue) pour que SignPath Foundation puisse étudier la demande. Cette version d’essai ne s’installe que sur des postes où le contrôle intelligent des applications est déjà désactivé. On ne demande jamais de désactiver une protection de Windows.

Vérifier lors de la candidature que l’installateur Inno Setup est accepté.

## Fichiers à signer

Programmes du dossier d’installation :

- `Vigie.Service.exe`
- `Vigie.Tray.exe`
- `Vigie.App.exe`
- les bibliothèques `Vigie.*.dll` produites par le projet (`Vigie.Core.dll`, `Vigie.Texts.dll`, `Vigie.Service.dll`, `Vigie.Tray.dll`, `Vigie.App.dll`, et le cas échéant `Vigie.Checks.dll`, `Vigie.Actions.dll`)

Installateurs :

- `Vigie-<version>-win-x64.exe`
- `Vigie-<version>-win-arm64.exe`

Les bibliothèques du runtime .NET de la publication autonome ne sont pas des fichiers du projet.

L’outil de laboratoire `Vigie.Releve` n’entre pas dans l’installateur et n’est pas destiné aux cabinets.

## Enchaînement de fabrication et de signature

1. GitHub Actions compile, teste, puis publie en autonome les programmes x64 et ARM64.
2. Première demande SignPath : signature des `Vigie*.exe` et `Vigie*.dll`.
3. Inno Setup fabrique les deux installateurs à partir des fichiers déjà signés.
4. Seconde demande SignPath : signature des deux installateurs.
5. SBOM CycloneDX et `SHA256SUMS.txt`.
6. Brouillon de Release GitHub. Relecture et approbation manuelle avant publication.

Deux demandes s’enchaînent. Si la politique SignPath exige une approbation manuelle, le workflow attend chaque approbation (jusqu’à 4 heures, dans la limite d’un travail GitHub hébergé) avant de continuer. Aucune signature n’est simulée.

Le workflow `.github/workflows/release.yml` contient ce bloc, désactivé tant que les secrets et variables SignPath ne sont pas configurés :

- secret `SIGNPATH_API_TOKEN`
- variables `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_SIGNING_POLICY_SLUG`
- variables optionnelles `SIGNPATH_ARTIFACT_BINAIRES`, `SIGNPATH_ARTIFACT_INSTALLATEURS`

Si une version publique (`est_version_de_test=false`) est demandée sans ces secrets, le workflow s’arrête : aucun binaire non signé n’est marqué comme version publique signée.

## Approbation

Toute publication reste un brouillon jusqu’à relecture. La signature, lorsqu’elle sera active, exige une approbation manuelle de l’éditeur. Voir aussi `CODE_SIGNING_POLICY.md`.

## Comptes

La double authentification est exigée sur GitHub et sur SignPath avant la candidature.
