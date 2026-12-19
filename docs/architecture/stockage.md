# Stockage des données de Vigie

## Décidé

### Emplacement et droits

- `C:\ProgramData\Vigie\` ; droits explicites, non hérités : Système et Administrateurs
  seulement. Rien n'est jamais chargé depuis un dossier modifiable par un utilisateur.
- Rapports : `Documents\Vigie\Rapports` de l'utilisateur qui les crée (à part du budget).

```
ProgramData\Vigie\
  etat.json              réglages, rôle, appairage, fenêtre d'appairage (heure de fin, essais)
  autorite\              certificats du cabinet et des postes (serveur), liste de révocation ;
                         les clés privées restent dans le magasin de clés de Windows (CNG,
                         non exportables), jamais ici
  historique\AAAA-MM.jsonl   actions, réparations, alertes : une ligne par événement
  resultats\             résultats détaillés des contrôles
  copies\<fichier>\      copies des fichiers de configuration, secrets masqués
  journaux\              journaux techniques
  rapports-registre.json identifiant et empreinte de chaque rapport (12 mois)
  pannes-connues.json    dernière copie valide reçue
```

### Budget : 100 Mo

| Données | Place | Règle |
| --- | --- | --- |
| Historique (actions, réparations, alertes) | quelques Mo | 12 mois toujours gardés, jamais effacés pour faire de la place |
| Journaux techniques | 10 Mo | rotation par fichiers de 1 Mo |
| Copies des fichiers de configuration | 20 Mo | 20 versions au plus par fichier ; la plus récente toujours gardée |
| Résultats détaillés | le reste | ceux de plus de 30 jours partent en premier |

Ordre d'effacement quand le plafond approche (à 90 %) : journaux techniques les plus
anciens → copies de fichiers les plus anciennes → résultats détaillés de plus de 30 jours.
Si l'historique de 12 mois ne tient plus, Vigie le signale (Information) sans l'effacer.
Le contrôle du budget se fait à chaque écriture d'historique et au moment calme quotidien.

### Écriture sûre

- Écriture dans un fichier temporaire du même dossier, puis remplacement atomique
  (`File.Replace` ou `MoveFileEx` avec écriture forcée sur le disque) : une coupure de
  courant ne laisse jamais un fichier à moitié écrit.
- Un fichier illisible au démarrage est mis de côté (`.illisible`), noté dans le journal,
  et remplacé par la dernière copie valide ou les valeurs par défaut. Jamais de plantage.
- Historique en ajout seulement (une ligne JSON par événement) ; une ligne coupée en fin
  de fichier est ignorée.

### Secrets

- Mot de passe de la messagerie, code de protection (empreinte), vérificateur SRP :
  chiffrés par Windows (DPAPI, portée machine) ; jamais dans un journal, un rapport ou une
  copie de fichier.
- Copies des fichiers de configuration : chaque valeur sensible remplacée par « •••• » et
  une empreinte HMAC-SHA-256 calculée avec une clé propre au poste (chiffrée DPAPI), avant
  d'être écrite.

## À compléter

- Schéma JSON de `etat.json`, d'une ligne d'historique et d'un résultat de contrôle.
- Tests : coupure pendant l'écriture, disque plein, fichier corrompu, budget dépassé.
