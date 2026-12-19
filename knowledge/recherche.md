# Moteur de recherche « Décrivez ce qui ne va pas » — définition unique

Référence : cahier des charges, section 10. Ce document est la seule définition du moteur.
Vigie l'implémente en C# (`src/Vigie.Core/Recherche/`), l'atelier en JavaScript
(`tools/atelier-base/index.html`). Toute différence entre les deux est un bug.

## 1. Données

- Base : `knowledge/manuel.json` (schéma : `knowledge/schema.json#/$defs/manuel`), publiée
  dans le fichier signé des pannes connues sous la clé `manuel`.
- Une entrée est cherchable si elle est dans `entrees` (les pages retirées et les pages de
  rubrique n'y sont pas). Les champs `resume`, `symptomes`, `motsCles` et `controles` n'existent
  que pour les pages relues (`relu: true`).
- Les synonymes viennent du champ `synonymes` du fichier, jamais d'une liste codée en dur.
  Si le champ manque, aucun synonyme.

## 2. Normalisation d'un texte en mots

1. Minuscules, puis décomposition Unicode (NFD) et suppression des accents.
2. Tout caractère hors `[a-z0-9x._-]` devient une espace.
3. Découpage sur les espaces ; on retire les `.`, `_`, `-` en début et fin de mot.
4. On retire les mots vides (liste ci-dessous).
5. Chaque mot est remplacé par son synonyme s'il en a un.

Mots vides : le la les de des du un une et ou a au aux en est sur pour pas ne plus mon ma
mes je j il elle on ca ce cet cette qui que quand avec sans dans par me se y d l n s t tres
trop marche fonctionne fonctionner marchent veut veux arrive arriver

## 3. Correspondance entre deux mots

Un mot de la recherche `q` correspond à un mot de la base `d` si :
- `q == d`, ou
- les deux font au moins 5 lettres et (ils ont les 5 mêmes premières lettres, ou une seule
  lettre d'écart : insertion, suppression ou substitution).

Un mot est un « code » s'il correspond à `^0x[0-9a-f]+$`, ou finit par `.dll`, `.ini` ou
`.exe`, ou commence par `apcv`, `er-`, `insi_` ou `kb` suivi d'un chiffre.

## 4. Score d'une entrée

- Message d'erreur exact : pour chaque `erreurs[i]` normalisé (minuscules, sans accents) de
  6 caractères au moins, contenu tel quel dans la recherche normalisée : **+12**.
- Pour chaque mot de la recherche, on regarde dans cet ordre et on s'arrête au premier trouvé :
  titre **+3** (**+10** si code), symptômes **+3** (+10), mots-clés **+2** (+10), résumé **+1**.
- Priorité 1 : **+0,5**.
- Vigie seulement (pas l'atelier) : **+2** si l'un des `controles` de l'entrée, ou son `groupe`,
  a un contrôle en défaut sur ce poste.
- Une entrée est retenue si son score atteint **2**. Tri par score décroissant, puis par
  numéro de page croissant (`2.1.10` avant `2.1.15`, comparaison nombre par nombre).

## 5. Contrôles relancés par une recherche (Vigie)

Groupes des trois premiers résultats dont le score atteint 60 % du meilleur. Vigie relance
les contrôles de ces groupes, en lecture seule, et affiche d'abord ceux en défaut.

## 6. Jeu d'essai

- Source : `knowledge/atelier-base.json`, champ `tests` : `{ "q": phrase, "attendu": id }`.
- Mesure : part des phrases dont la page attendue est dans les trois premiers résultats.
- Intégration continue : le test C# calcule cette part. Refus si elle baisse par rapport à la
  branche principale. Avant la version 1.0 : au moins 90 % sur au moins 50 phrases réelles.
- Point de départ (5 décembre 2026, base non enrichie) : 12 sur 15 (80 %).

## 7. Confidentialité

La phrase tapée ne quitte jamais la mémoire : pas de journal, pas d'historique, pas de fichier,
pas d'envoi. « Signaler que je n'ai pas trouvé » montre la phrase dans une zone modifiable avec
le rappel « N'y laissez aucun nom de patient », puis, seulement après un clic de l'utilisateur,
ouvre au choix le formulaire GitHub ou un e-mail préparé à l'adresse dédiée à Vigie.

## 8. Adresses

Vigie n'ouvre que des adresses https des domaines autorisés par le code (section 16, règle 4).
Le schéma les vérifie aussi. Adresses du projet : `github.com/vigie-cabinet` (dépôt) et
`vigie-cabinet.github.io` (page de téléchargement), décidées le 12 décembre 2026.
