# Installateur Vigie

L’installateur copie les programmes, puis lance `Vigie.App.exe --installer`.
Les écrans (avertissement, rôle, nom du cabinet, code, vérification) sont ceux de Vigie.

## Fabrication

1. Publier les trois programmes autonomes (`win-x64` et `win-arm64`) dans `artifacts/publish/`.
2. Compiler `installer/vigie.iss` avec Inno Setup (`ISCC`), une fois par architecture.

```
dotnet publish src/Vigie.Service/Vigie.Service.csproj -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o artifacts/publish/win-x64
dotnet publish src/Vigie.Tray/Vigie.Tray.csproj -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o artifacts/publish/win-x64
dotnet publish src/Vigie.App/Vigie.App.csproj -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o artifacts/publish/win-x64
ISCC /DARCH=x64 /DPubDir=..\artifacts\publish\win-x64 /DAppVersion=0.1.0 /DAppVersionNumeric=0.1.0.0 installer\vigie.iss
```

Même suite pour `win-arm64`. `AppVersion` est la chaîne affichée (y compris un suffixe `-alpha.1`). `AppVersionNumeric` est le numéro `X.Y.Z.0` exigé par Inno Setup. Sans ces paramètres, l’installateur reprend `0.1.0` et `0.1.0.0`.

Droits d’administrateur exigés (`PrivilegesRequired=admin`). Un identifiant d’application stable (`AppId`) permet la mise à jour sans doublon.

À la mise à jour, `--preparer-fichiers` arrête le service et demande la fermeture de l’icône, sans forcer l’arrêt. À la désinstallation, `Vigie.App.exe --desinstaller` retire le service, l’icône, les règles et les données ; Inno Setup retire ensuite le dossier du programme.

Éditeur : Dr L. Cruanes. Contact : `laurent.cruanes@gmail.com`.
Dépôt : https://github.com/Kozavan974/vigie-cabinet

## Tailles (publication autonome, ReadyToRun, 21 décembre 2026)

Les trois exécutables coexistent dans le même dossier, chacun avec son `.runtimeconfig.json`.

| Élément | win-x64 | win-arm64 |
| --- | --- | --- |
| Dossier publié (service + icône + fenêtre, runtime inclus) | 154,8 Mo | 167,9 Mo |
| `Vigie.Service.exe` | 162 304 o | 139 776 o |
| `Vigie.Tray.exe` | 162 304 o | 139 776 o |
| `Vigie.App.exe` | 162 304 o | 139 776 o |
| Installateur | 50,04 Mo | 44,37 Mo |

Le dossier installé reste sous le plafond de 200 Mo. La fenêtre ouverte seule (`Vigie.App.exe`) lit le canal nommé ; elle ne démarre pas le service.
