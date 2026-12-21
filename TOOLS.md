# Outils de fabrication

Liste des outils utilisés pour fabriquer, installer et, plus tard, signer Vigie.

| Outil | Rôle |
| --- | --- |
| GitHub Actions (`windows-latest`) | Fabrication reproductible |
| SDK .NET 10 (`global.json`) | Compilation et tests |
| Inno Setup | Installateur Windows (un fichier par architecture) |
| CycloneDX (`dotnet` outil global, publication seulement) | Liste des composants (SBOM) |
| SignPath Foundation | Signature du code, lorsque la demande sera acceptée |

Les actions GitHub sont épinglées par empreinte de commit dans `.github/workflows/`. L’installateur Inno Setup téléchargé pour une publication est vérifié par empreinte SHA-256 et par signature de l’éditeur avant d’être lancé.

Aucun exécutable publié n’est fabriqué sur un poste de développement.
