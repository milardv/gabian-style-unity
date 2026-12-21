# 02 — Données, provenance, LiDAR et LAZ

[Sommaire](README.md) · Voir aussi [précision](03-precision-fluidite.md) et [droits](05-droits-ressources.md).

## Inventaire et provenance

| Donnée | Producteur / origine | Ce que le jeu en fait |
|---|---|---|
| MNT et MNS LiDAR HD | IGN, produits 50 cm via Géoplateforme WMS | relief du sol, hauteur du sursol et reconstruction des toitures |
| Emprises de bâtiments, voirie, toponymes | IGN BD TOPO, caches préparés du jeu web | bâtiments, lieux, graphes de circulation et placements |
| Orthophoto 2022 | Métropole Aix-Marseille-Provence ; acquisitions du 14 avril au 4 juillet 2022 | photographie verticale sur sol/toits ; source à 5 cm, dérivés rééchantillonnés |
| Repli image / relief | IGN BD ORTHO ; RGE ALTI dans la préparation amont hors couverture | combler certaines absences, sans garantir partout la même qualité |
| Football et tennis | contributeurs OpenStreetMap, extraction Overpass du 11 octobre 2026 | terrains et activités fictives ; données séparées sous ODbL |
| Modèles et animations | créations du projet, Quaternius, modèles communautaires et archives fournies | personnages, monuments, véhicules ; droits par asset |
| Flotte, arbres, plongeurs, lampadaires | placements générés à partir du relief, littoral et voirie | scènes fictives, sans inventaire réel de ces objets |

Les métadonnées locales indiquent **236 secteurs**, préparés initialement le 9 octobre 2026. Elles ne donnent pas une date d’acquisition LiDAR unique pour chaque secteur. Une date de téléchargement ne doit pas devenir une date de mesure.

Fichiers de traçabilité : `ExternalData/Marseille/sources.json`, `manifest.json`, `LICENSE.txt`, `ExternalData/Sources/marseille-sports-osm.json`, `ExternalModels/community-sources.json` et les rapports propres aux modèles. Les métadonnées AMP archivées indiquent une mise à jour du 23 novembre 2023 ; la fiche en ligne est dynamique et son contenu complet n’a pas été extrait lors de cette rédaction.

## LAZ : format source, pas format de rendu

LAS décrit un nuage de points LiDAR ; LAZ en est une compression sans perte. Un point peut porter coordonnées, classification, intensité et autres attributs. Un nuage n’est ni un maillage texturé ni un modèle de véhicule.

**Le chemin Unity actuel ne décode pas de LAZ.** Le script amont `gabian-style/scripts/build-coast.js` demande des rasters GeoTIFF de MNT/MNS via WMS, puis produit des grilles JSON. `Tools/prepare-data.py` lit ces grilles déjà préparées. Il serait trompeur de présenter PDAL ou un moteur de nuages de points comme une dépendance actuellement utilisée par Unity.

Une future chaîne LAZ pourrait employer PDAL pour sélectionner les classes, reprojeter, filtrer et rasteriser. C’est une proposition : vérifier systèmes horizontal/vertical, unités, points absents et raccords avant de remplacer la chaîne existante. Conserver les métadonnées originales et un échantillon de référence.

## Transformation réellement utilisée

1. La chaîne amont échantillonne MNT/MNS et images sur les secteurs du jeu web.
2. `prepare-data.py` réduit les grilles : pas d’index **2** pour `near`, **16** pour `far`. Les textures sont plafonnées à **2048²** et **512²** respectivement.
3. Un `.bin` contient un entier de taille de grille, quatre bornes float32, puis les tableaux sol et sursol float32 little-endian.
4. `sync-city-buildings.mjs` complète le cache IGN pour chaque secteur (reprise possible). Au 13 octobre 2026 : 236 secteurs vérifiés, dont 158 bâtis, 149 574 bâtiments. `prepare-buildings.mjs` produit aussi un `-far.mesh` aux toits simplifiés pour conserver les volumes à distance, et réutilise `public/flight/buildings.js` pour produire les `.mesh` des façades, toits et structures, et enrichir le manifeste.
5. Les autres scripts préparent végétation, voirie, ports, activités et masques d’eau. Unity charge les sorties par secteur.

L’origine locale est **longitude 5.36978, latitude 43.29648**. La conversion amont utilise Mercator corrigé par le cosinus de latitude ; Unity inverse le signe de l’axe cartographique z pour ses positions. Les états de jeu et objets Transform doivent respecter cette convention. Ce repère local convient au jeu ; il ne constitue pas une chaîne géodésique certifiée.

## Ce que les données ne permettent pas

Le MNT restitue le sol, le MNS le dessus des objets : ils ne décrivent pas tous les tunnels, intérieurs ou niveaux superposés. Une orthophoto fournit le dessus du décor, pas des façades photographiques. Les façades procédurales restent inventées. La mer masquée est nivelée ; le fond des ports est décoratif, sans bathymétrie mesurée. Les routes ne fournissent pas toute la signalisation ni le trafic réel.

## Références

[IGN — programme LiDAR HD](https://www.ign.fr/institut/programme-lidar-hd-vers-une-nouvelle-cartographie-3d-du-territoire), [descriptif LiDAR HD](https://geoservices.ign.fr/sites/default/files/2024-09/DC_LiDAR_HD_1-0.pdf), [orthophoto AMP 2022](https://data.ampmetropole.fr/explore/assets/fr-orthophoto-mamp-2022/). La précision des produits source ne vaut pas précision du décor dérivé.
