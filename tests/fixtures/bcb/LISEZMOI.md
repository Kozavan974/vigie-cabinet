# Relevés réels de la BCB

| Fichier | Origine | Résultat attendu |
| --- | --- | --- |
| `liste-C-BCB.txt` | premier niveau de `C:\BCB`, 12 décembre 2026 | BCB-01 OK (186 tables, seule exception `BCBPRONL.DAT`) |
| `releve-bibliotheques.txt` | bibliothèques de la BCB et dates des tables | BCB-02 OK (AlmaPro 64 bits, `bcb64.dll` 5.2.1.5 dans `System32`) |
| `releve-bcbupdate-et-update.txt` | dossiers `BCBUpdate` et `update` | BCB-04 : paquet de février 2026 (édition du 20 janvier) téléchargé et déjà installé : rien n'attend ; environ 560 Mo occupés |
| `bcbVersions-synthetique.bin` | **synthétique** : structure d'un vrai fichier, code d'abonnement et ADELI remplacés | BCB-03 OK le 12 décembre 2026 (05/2027) ; BCB-04 : base du 1er février 2026, dernier passage le 12 décembre 2026 à 18:36, `erreurConnexion` = 1 (conseil « appeler Claude Bernard » dans le détail) ; aucune trace de `XXXXXXXX` ni de `00 0 00000 0` dans les journaux ni le rapport |
| `update_1-synthetique.act` | **synthétique** : structure d'un vrai `update_1.act` (556 octets), sans donnée personnelle | `versionDate` 20260120 = `dateFichiers` de `bcbVersions-synthetique.bin` → paquet déjà installé, « Information » seulement |
| `bcbupdate-20261212.log` | journal réel de BCBUpdate, abrégé (sans code ni numéro) | sert à vérifier que Vigie n'utilise que le nom du fichier (date du dernier passage : 12 décembre 2026) |

Ne jamais ajouter ici un vrai `bcbVersions.bin` : il contient le code d'abonnement et le
numéro ADELI du praticien.
