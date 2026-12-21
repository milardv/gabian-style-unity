# 05 — Droits d’utilisation et redistribution

[Sommaire](README.md) · Le registre détaillé reste [licences-sources.md](../licences-sources.md). Vérification des textes officiels : 11 octobre 2026 ; les licences attribuées aux fichiers viennent du registre et des métadonnées locales, sans nouvel audit de chaque archive.

## Statut par famille

| Ressource | Statut documenté | Conséquence pour une release |
|---|---|---|
| IGN / orthophoto AMP | Licence Ouverte 2.0 selon métadonnées archivées | conserver producteur, provenance, date de mise à jour et transformations |
| Terrains OSM | ODbL 1.0 | attribution © contributeurs OpenStreetMap et accès à la base dérivée sous ODbL ; conserver la séparation documentée |
| Quaternius Animated Human | CC0 selon registre | conserver la provenance pour traçabilité |
| Voilier Ship Builder 9000, pont des Auffes, maillot OM | CC Attribution selon registre | auteur, modèle original, licence applicable et modifications visibles dans les crédits |
| DM Sans / DM Serif Display | SIL OFL | conserver les notices accompagnant les polices |
| Chapelle, TIER, lampadaire, Vespa, arbres, Mustang, douze archives de bateaux | auteur/licence non renseignés dans le registre | droit de redistribution non confirmé ; obtenir la preuve ou remplacer/exclure les assets de la distribution |
| Bonne Mère Tripo et avion P-38 fournis | origine connue par les documents propres ; licence de ces exports non établie dans ces documents | retrouver forfait/date/conditions Tripo et licence de l’archive avion ; redistribution à confirmer |
| Shaders, fond marin, scènes générées | créations procédurales déclarées dans le projet | distinguer la création originale des données et modèles sur lesquels elle repose |
| Tripo | licence liée au forfait et à la génération | conserver version, date et conditions ; forfait gratuit annoncé non commercial |

Les références aux marques OM, TIER, Vespa ou Ford ne prouvent aucun partenariat. Une licence de modèle ne règle pas automatiquement tous les droits liés aux marques ou aux images qu’il contient.

## Obligations à conserver

La [Licence Ouverte 2.0](https://github.com/etalab/licence-ouverte/blob/master/LO.md) autorise adaptation et réutilisation commerciale avec attribution de la source et de sa mise à jour, sans suggérer de caution officielle. Ces mentions doivent suivre les données dérivées distribuées.

[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) demande notamment attribution, lien de licence et indication des modifications. Identifier la version exacte lorsqu’une fiche dit seulement « CC Attribution ». CC BY-SA ajoute des obligations sur les adaptations concernées : ne pas assimiler tous les modèles CC à une même licence.

[OpenStreetMap](https://www.openstreetmap.org/copyright) distingue l’attribution et les conditions de partage des bases dérivées. La présence de données OSM ne permet pas d’affirmer que tout le code Unity devient ODbL ; documenter séparément la base, ses transformations et sa distribution.

## Importer un nouveau modèle

Créer une fiche source avec nom, auteur, URL, licence/version, date de récupération, empreinte SHA-256, archive originale, preuve d’autorisation et modifications. Distinguer droit de télécharger, modifier, publier et utiliser commercialement. Garder les crédits dans le jeu et les fichiers distribués.

Un fichier fourni ou un bouton Export accessible ne constitue pas une licence publique. Convertir GLB vers FBX, réduire les triangles ou générer une texture ne supprime pas les obligations de l’original. Pour Tripo, la [page tarifaire actuelle](https://www.tripo3d.ai/pricing) annonce 15 exports H2.5 pour le gratuit et un usage non commercial ; ne pas supposer qu’un abonnement ultérieur modifie les droits d’une génération antérieure.

## Outils et moteur

Unity Personal dépend des conditions d’éligibilité financière et d’usage ; vérifier le cas du propriétaire dans les [conditions de l’éditeur](https://unity.com/legal/editor-terms-of-service/software) et la [fiche Personal](https://unity.com/products/unity-personal). Les licences Unity ne couvrent pas les données ou modèles tiers. Les notices de packages sont archivées dans `Docs/package-licenses/`.

Blender sert à préparer les assets hors jeu. Sa licence ne donne pas de droit sur un modèle importé. Node, ws, qrcode et les outils de préparation ont aussi leurs notices : `archive-licenses.py` archive les packages Unity, pas automatiquement tout l’écosystème Python/Node.

Avant une release publique ou commerciale, résoudre les lignes « non renseignées » et conserver les preuves dans le registre. Ce dossier signale les manques sans prétendre fournir une autorisation juridique générale.
