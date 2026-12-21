# Ponts, tunnels et péage

## Cause du problème

`prepare-data.py` conserve deux grilles LiDAR (sol et sursol), puis génère un terrain à une seule hauteur par position. Le sursol sert aux bâtiments, pas à reconstruire des ouvrages à plusieurs niveaux. Le dessous des ponts et les volumes souterrains ne sont donc pas décrits par ce maillage. `prepare-road-surfaces.py` ignorait même les altitudes des axes routiers : `CityRoadSurface.Point` plaquait toutes les chaussées sur le sol.

Le cache historique des routes de `gabian-style` ne contient pas `position_par_rapport_au_sol`. Le complément IGN est désormais conservé dans `ExternalData/Infrastructure/ign-road-levels.geojson`. Les niveaux négatifs sont des routes souterraines, les positifs des ouvrages au-dessus du sol. Les altitudes initiales proviennent de la géométrie Z de la BD TOPO. Le profil souterrain est ensuite adapté au terrain du jeu pour conserver le plafond sous les deux niveaux de détail du sol, avec des rampes aux entrées ; ce profil corrigé n'est pas un relevé de l'intérieur réel.

Sources : [IGN BD TOPO, descriptif 3.3](https://geoservices.ign.fr/sites/default/files/2024-05/DC_BDTOPO_3-3.pdf), [programme LiDAR HD](https://www.ign.fr/institut/programme-lidar-hd-vers-une-nouvelle-cartographie-3d-du-territoire), [service WFS IGN](https://data.geopf.fr/wfs/ows).

## Comportement ajouté

- Chaussées et tabliers à l'altitude IGN, garde-corps et piles simplifiées. Les ouvrages séparés ne reçoivent plus le revêtement plaqué au sol.
- Plancher, murs, plafond et bandes lumineuses des tunnels ; découpe précise des seules rampes d’entrée dans les triangles de terrain. Le terrain reste intact sur tout le parcours couvert, sans tranchée au-dessus du tunnel. Les plafonds et luminaires commencent après la rampe, sous le sol ; les murs des rampes rejoignent le terrain.
- Choix de la chaussée selon l'altitude du véhicule : une route en surface ne devient pas automatiquement la route souterraine située dessous. Adaptation de la voiture, des deux-roues, des piétons, des impacts, du stationnement et du trafic ambiant.
- Caméra resserrée en tunnel et phares automatiques pour le véhicule conduit, de nuit et dans les tunnels. Deux projecteurs proches et faisceau sur le revêtement, sans multiplier les lumières dynamiques du décor.
- Péage du Prado issu de l'emprise IGN : trois passages stylisés, cabines, panneaux et barrières levantes avec collision. Ouverture à l'approche, maintien pendant le passage, fermeture après dégagement.

## Préparation et limites

```
python3 Tools/sync-road-structures.py
python3 Tools/prepare-road-surfaces.py
python3 Tools/prepare-road-tolls.py
```

Les largeurs des trottoirs, le gabarit intérieur de 5,4 m, les piles, cabines, barrières et luminaires sont des approximations pour le jeu, pas un relevé architectural. Les données récupérées couvrent la zone Marseille préparée ; les ouvrages absents de la BD TOPO ne sont pas inventés. Les axes souterrains dont le Z IGN est absent ou vaut -1000 sont conservés ; leur profil est estimé à partir du terrain et du réseau connecté, et reste une approximation de jeu. Le péage automatique ne simule pas de paiement.

Compilation Web demandée. Aucun test ni parcours en jeu lancé : la circulation effective aux entrées, aux sorties, aux intersections superposées et au péage reste à vérifier manuellement.

Correction de l’enfouissement : `Tools/tunnel_profiles.py` relie les axes souterrains et crée un plancher plat par réseau, 9 m sous le terrain le plus bas, avec des rampes d’accès limitées à 10 %. Les chaussées font au moins 12 m de large ; l’intérieur conserve 5,4 m de hauteur. La zone ouverte suit chaque rampe jusqu’à une couverture suffisante pour le plafond. Les découpes suivent les polygones des seules approches ; les cellules de terrain entières ne sont plus supprimées. À pied comme en véhicule, le support des rampes est choisi au niveau de la chaussée inférieure, sans ramener le joueur sur le terrain supérieur.

Correction des accès du Prado : les valeurs IGN Z=-1000 ne provoquent plus la suppression de tronçons entiers du Prado Sud. Le raccordement du graphe utilise les positions XY précises plutôt que des classes de Z qui déconnectaient les jonctions. Les planchers sont lissés sur les arêtes et les arrivées restent au sol ; cela retire les sauts de plusieurs mètres entre l’arrivée et le premier segment. Les chaussées et trottoirs plaqués sur les rampes sont découpés avec le terrain, y compris les jupes de terrain aux limites des secteurs. Panneaux à chaque arrivée et encadrement à la transition rampe/partie couverte. Préparation : 129 axes souterrains, 141 extrémités connectées.

Le contrôleur piéton ignore le collider du grand plan de mer de repli : il traversait les routes souterraines et pouvait arrêter la descente à -0,35 m. Le contrôle d’accès à l’eau reste assuré par `Driveable` et les supports de ponton. La caméra du tunnel ignore également ce plan pour son raccourcissement. Aucun test ni parcours automatique exécuté à la demande de l’utilisateur.
