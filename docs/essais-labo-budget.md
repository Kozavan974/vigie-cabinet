# Essais laboratoire — budget de ressources (jalon 1)

Points 14 et 28 du cahier des charges. Aucun script : uniquement `tools/Vigie.Releve`.

Prérequis : Vigie installé, service démarré, machine virtuelle Windows 11 (4 Go, 2 cœurs) de préférence. Relancer l’outil **en administrateur** : le service tourne sous le compte Système.

## Relevé initial (point 14)

1. Laisser le poste au repos 2 minutes après le démarrage du service.
2. Dans un terminal administrateur, depuis la racine du dépôt :

```
dotnet run --project tools/Vigie.Releve -c Release -- --duree 0s --sortie releve-initial.json
```

3. Ouvrir puis fermer la fenêtre Vigie. Vérifier que la mémoire est rendue :

```
dotnet run --project tools/Vigie.Releve -c Release -- --apres-fermeture-fenetre
```

Code de sortie 0 : aucun `Vigie.App` restant. Code différent de 0 : la fenêtre n’est pas complètement fermée.

4. Noter `methodeMemoire` (`privateWorkingSet` ou `repliPrivateBytes`), min / moyenne / max.

## 24 heures au repos, puis journée simulée

```
dotnet run --project tools/Vigie.Releve -c Release -- --duree 24h --intervalle 10s --sortie releve-24h.json
```

Réussite : mémoire du service sous 40 Mo et de l’icône sous 25 Mo pour 95 % des relevés (`partSousBudgetService` et `partSousBudgetIcone` ≥ 0,95), processeur moyen sous 0,1 %. Un pic de plus de 2 secondes se constate au Gestionnaire des tâches pendant la journée simulée (AlmaPro ouvert, lecteur, changement de réseau) : le collecteur du service, toutes les 15 minutes, ne voit pas ces pics.

## Endurance d’une semaine (point 28)

Laisser Vigie tourner 7 jours. Chaque jour, un relevé court (`--duree 10m --intervalle 10s`). En fin de semaine : service toujours démarré, aucun dépassement durable du budget, journaux techniques sous 10 Mo.

## NativeAOT pour l’icône

Ne pas basculer `Vigie.Tray` en NativeAOT dans le jalon 1 tant que la mesure n’est pas faite.

Décision : si `partSousBudgetIcone` est inférieure à 0,95 (mémoire de l’icône au-dessus de 25 Mo pour plus de 5 % des relevés), alors seulement étudier la compilation NativeAOT de l’icône. Sinon, conserver la publication actuelle.
