# Vieux-Port et Quai du Port

## Changements du 14 novembre 2026

- Amarrages décoratifs du Vieux-Port : sélection stable d'un emplacement sur deux,
  partagée entre les instances et les candidats à l'embarquement (1 402 → 701).
  Les bateaux occupés ou déjà déplacés restent conservés par la flotte.
- Maximum de 24 bateaux amarrés détaillés simultanés dans le bassin sur ordinateur,
  12 sur mobile ; les autres utilisent les instances simplifiées existantes.
- Eau du Vieux-Port : le shader du terrain remplace les pixels de l'orthophoto
  identifiés par le masque côtier par la mer animée. Les bateaux photographiés ne
  doublonnent plus avec les modèles. Les orthophotos sources restent intactes.
- Quai du Port : module de façade photographique rectifié sur les faces orientées
  vers le bassin des immeubles du front nord-ouest. Loggias, piliers en pierre et
  garde-corps proviennent de la photo ; arcades du rez-de-chaussée interprétées.
- Les seules surfaces routières nommées « Quai du port » utilisent les nouvelles
  palettes d'asphalte et de revêtement minéral échantillonnées dans la même vue.

## Réalisme des quais — 14 novembre 2026

- Sol : orthophoto Métropole 2022 à 22 cm/px pour le secteur du Vieux-Port sur ordinateur
  (`16872-12003-hd.jpg`, 4 096 px) ; mobile et build Linux gardent la photo standard.
- Chaussées : matériaux `Resources/Sols/*.mat` (asphalte, dalles, pavés Poly Haven CC0)
  avec relief et reflets du soleil dans `RoadSurface.shader`. Taille du motif, force du
  relief et reflets se règlent sur le matériau. Le quai de Rive Neuve est pavé.
- Façades : relief cuit dans Blender (`FacadeEtageRelief`, `FacadeBoutiqueRelief`) lu par
  `MarseilleFacade.shader` : parallaxe des embrasures, éclairage et ombre du soleil,
  occlusion, reflets du ciel dans les vitres. Parallaxe coupée sur mobile.
- Commerces : devantures cuites au rez-de-chaussée du Quai du Port et d’environ une
  façade sur deux autour du bassin ; vitrines éclairées la nuit.
- Quai du Port : la photo Panoramax habille toujours les étages, avec un relief déduit
  de sa luminosité. Quai de Rive Neuve : enduit beige relevé sur Panoramax.
- Contrôle : vrai maillage du secteur reconstruit en mode édition par le MCP Unity,
  captures `validation/vieux-port-realisme-*.jpg`. 23 tests EditMode ciblés passés.
  Non vérifié : build WebGL et session de jeu.

## Source Panoramax

Photo `61bbf402-2201-40ea-a11c-3b769706bac6`, prise le 21 octobre 2025,
Région Provence-Alpes-Côte d'Azur / Immergis, hébergée par l'instance IGN.
Licence Ouverte 2.0, indiquée dans la réponse de l'API.

- [Métadonnées de la photo](https://api.panoramax.xyz/api/collections/cd0b48d7-d718-4ed2-b704-ae8bc73a8487/items/61bbf402-2201-40ea-a11c-3b769706bac6)
- Original, vue rectiligne et provenance : `ExternalData/Sources/Panoramax/`.
- Reproduction ciblée : `python3 Tools/prepare-quai-port.py` (Pillow requis).
- Textures intégrées : `Assets/Gabian/Resources/QuaiPort*.png`.
- Crédit visible dans « Données ouvertes & crédits ».

Le module de façade est répété et limité géographiquement. Ce travail améliore
les matériaux à partir d'une photo réelle ; ce n'est pas une photogrammétrie ni
un relevé exact de chaque immeuble, commerce ou élément de mobilier.

## Validation

Les deux tests `VieuxPortRenderingTests` vérifient la sélection des amarrages et
le rendu du masque : l'eau ne dépend plus de la couleur photographique, tandis
que le sol et les secteurs extérieurs au bassin conservent leurs photos.
Les trois tests existants `MarinaCullingTests` passent également.

Inventaire des maillages réellement utilisés par le décor : 1 200 348 → 594 935
triangles pour les amarrages du Vieux-Port (`vieux-port-geometry.json`). Ce chiffre
ne mesure pas le gain de FPS. Le navigateur de vérification utilise SwiftShader,
qui ne représente pas les performances sur le GPU de l'utilisateur.

Build WebGL ciblé `AgentWebBuild.Build` réussi en 304,53 secondes ; shaders
contrôlés sans message de compilation. Le cache Web a été renouvelé après le build.

Contrôle navigateur local : moteur prêt, 530 images atteintes, huit secteurs
chargés et aucune erreur de page ni erreur de données. Capture :
`validation/vieux-port-after.png`. Contrôle rapproché des matériaux sur le vrai
maillage du secteur dans une scène de prévisualisation isolée :
`validation/quai-port-after.png`. Le chargement des secteurs éloignés continuait
pendant la capture Web ; aucune mesure comparative de FPS n’en est déduite.

## Correction du fond du bassin

La première limite de rendu s’arrêtait à X=285 m ; le masque côtier identifie
encore de l’eau jusqu’à X=340,08 m. Le shader couvre désormais tout le bassin,
avec le masque côtier préservant les quais. La couleur bleu-vert sombre et les
ridules abritées sont partagées entre le terrain et les surfaces d’eau, avec
une transition progressive vers la sortie. Les cinq tests de rendu/sélection
passent, dont trois contrôles à l’est de l’ancienne limite.

Contrôle visuel à 15 m effectué par le MCP Unity sur quatre secteurs réels
dans une scène isolée : `validation/port-water-dark.png`. Résultats détaillés :
`port-water-dark-validation.json`.

Build WebGL de cette correction réussi en 54,71 secondes. Version locale lancée
dans le navigateur : moteur prêt, images qui avancent et aucune erreur de page
ou de chargement. Capture intégrée : `validation/port-water-web.png`.

## Mobilier et bâtiments relevés (vieux-port-3d, 14 novembre 2026)

- `MobilierVieuxPort` (créé par `CommunityLandmarks`) lit `Resources/MobilierVieuxPort.json` produit par
  `vieux-port-3d/scripts/rue.py` : bornes (OSM + rangées détectées sur l'orthophoto AMP 2022 à 5 cm),
  lampadaires, bancs, feux, corbeilles, bornes à incendie, arrêts de bus, arceaux, fontaines, mâts, boîtes
  postales, panneaux ; passages piétons et bordures construits par tuiles de 100 m sur `GroundHeight`.
  Positions © contributeurs OpenStreetMap (ODbL) ; modèles génériques. Dessin à moins de 450 m.
- Dans le périmètre du Vieux-Port, les lampadaires générés le long des routes (`StreetLamps.json`) sont
  retirés au profit des lampadaires relevés. Les arbres du jeu (orthophoto + canopée) sont conservés.
- Bâtiments `Q_*` (`Resources/PhotoBuildings`) : emprise BD TOPO, toit MNS LiDAR HD, façades projetées
  depuis les panoramas Panoramax Région Sud 2025 (Licence Ouverte 2.0) calés sur la ligne de ciel du MNS.
  `PhotoBuilding.sol` fixe l'altitude du pied. Cuisson : `VieuxPortOutils.CuireQuartier()`.
- Non vérifié en session de jeu ni en build Linux.
