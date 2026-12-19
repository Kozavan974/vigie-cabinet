# Architecture de Vigie : squelette

Ces quatre fiches fixent les décisions qui ne doivent pas être inventées pendant le
développement. Elles complètent le cahier des charges (`docs/cahier-des-charges.md`), qui
reste la référence en cas de doute.

| Fiche | Contenu |
| --- | --- |
| `protocole.md` | Échanges entre postes : découverte, appairage, messages, versions |
| `canal-local.md` | Canal entre l'icône, la fenêtre et le service sur un même poste ; droits |
| `roles.md` | Détection du rôle d'un poste et ses changements |
| `stockage.md` | Données de Vigie sur le disque : emplacement, budget, effacement, écriture sûre |

Dans chaque fiche :

- **Décidé** : à appliquer tel quel. Le changer demande de modifier d'abord le cahier des
  charges.
- **À compléter** : ces parties sont rédigées avant le code du jalon 1 (règle 13 de la
  section 16 du cahier des charges), puis relues.

Rappel permanent : tout texte vu par l'utilisateur suit `knowledge/textes-interface.md`
(bienveillance, simplicité, jamais de jargon ni de reproche).
