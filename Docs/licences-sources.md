# Sources et licences — vérification du 9 octobre 2026

## Moteur et dépendances
- Unity 6000.6.5f1 stable : https://unity.com/releases/editor/whats-new/6000.6.5f1 ; support LTS/Update : https://unity.com/releases/unity-6/support . La version installée est retenue pour le prototype ; ne pas la présenter comme une LTS.
- Unity Personal : https://unity.com/products et https://unity.com/legal/editor-terms-of-service/software . Gratuit sous les seuils et conditions applicables (200 000 USD de revenus/financement, calcul dépendant de l'activité et des clients). Les anciens Runtime Fees sont supprimés. L'éligibilité de l'utilisateur n'est pas inférée.
- Packages épinglés dans Packages/packages-lock.json. URP/Input System/uGUI et autres packages Unity : leurs LICENSE.md sont archivés automatiquement depuis PackageCache par Tools/archive-licenses.py. Unity Companion License n'est pas une licence de données tierces. Pipeline 0.8.0-exp.1 est expérimental et destiné au contrôle local de l'éditeur, pas une dépendance géographique.
- Préparation seulement : Pillow (licence HPND) via Python installé ; Three.js existant (MIT), code de reconstruction du jeu réutilisé localement. Aucun service payant requis pour exécuter le prototype. Runtime serveur Node sans nouvelle dépendance.
- DM Sans et DM Serif Display : SIL Open Font License, fichiers OFL conservés dans Docs.

## Géographie intégrée
236 secteurs du Vieux-Port aux Calanques. IGN LiDAR HD MNT/MNS (sol/sursol), IGN BD TOPO (bâtiments/toponymes) et IGN BD ORTHO (repli photo). Métropole Aix-Marseille-Provence : orthophoto 2022, acquisitions 14 avril–4 juillet 2022, métadonnées mises à jour le 23 novembre 2023, résolution source 5 cm, dérivés rééchantillonnés. Co-financeurs : Enedis et Région Sud.
- https://geoservices.ign.fr/lidarhd
- https://data.geopf.fr/wms-r
- https://data.geopf.fr/wfs/ows
- https://data.ampmetropole.fr/explore/assets/fr-orthophoto-mamp-2022/
- Licence Ouverte 2.0 : https://github.com/etalab/licence-ouverte/blob/master/LO.md
Sources et transformations exactes conservées : ExternalData/Marseille/sources.json et LICENSE.txt. Les crédits sont disponibles dans l'accueil web. Aucun soutien officiel suggéré. Les grilles produisent du relief et des toitures mesurées ; les photos verticales ne fournissent pas de façades photographiques.

## Modèles communautaires recherchés
- « seagull v1 », Julian Johnson-Mortimer : https://sketchfab.com/3d-models/seagull-v1-f3fa166ff6bd4ffe8133f6f6eed74d64 ; CC Attribution affichée, ~224 300 triangles. Candidat nécessitant téléchargement autorisé via compte/API puis optimisation/rig ; aucun fichier téléchargé ni intégré.
- « Flying Seagull », The lighthouse keeper : https://sketchfab.com/3d-models/flying-seagull-07dde3ea7d9048588d3c4edfd37ac20d ; CC Attribution-ShareAlike affichée. Obligations d'attribution/partage du modèle dérivé à traiter avant intégration ; non intégré.
- Aucune maquette complète Marseille texturée ouverte confirmée. Le service Luciad/Airbus est une démonstration sans droit de redistribution confirmé et reste exclu. Google Photorealistic Tiles n'est pas un jeu de données ouvert et n'est pas activé.

- Maison diamantée : https://zenodo.org/records/10294387 ; photogrammétrie de fre3darchi, CC-BY-4.0 vérifiée via API Zenodo. GLB de 3,6 Mo téléchargé dans ExternalModels/MaisonDiamantee avec source, empreinte et attribution. Modèle non géoréférencé : conservé pour calibration, pas encore intégré au décor.
- Gabian statique CC0 sur 3dassets.dev : téléchargement refusé (HTTP 403). Aucun fichier importé, aucun contournement.

## Direction graphique
https://cagnard.tv/ et https://cagnard-shop.com/pages/qui-sommes-nous : inspiration solaire/pop marseillaise. Aucun téléchargement ou réemploi de leurs photographies, logos, illustrations ou produits. Gabian et fenêtre : créations originales.

## Compatibilité web
Documentation versionnée : https://docs.unity3d.com/6000.6/Documentation/Manual/webgl-browsercompatibility.html . Support annoncé : WebGL2/WebAssembly ordinateur ; Safari iOS ≥15 et Chrome Android ≥58. Ce support documentaire n'est pas une preuve de performances de ce jeu sur un appareil réel. WebGL2 choisi, pas WebGPU exclusif ; build mono-thread, pas de dépendance obligatoire à SharedArrayBuffer/COOP/COEP. Gzip servi avec Content-Encoding et WASM application/wasm ; données externalisées.

## Voilier communautaire intégré
« Low Poly Sloop Sailing Ship » — [Ship Builder 9000](https://sketchfab.com/Razer820).
[Modèle original](https://sketchfab.com/3d-models/low-poly-sloop-sailing-ship-1b27f1f60e0e49f886984ea099977757) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

Adaptation Gabian Style : coque bleu-bois par shader, voiles écrues sans texture pirate, trois voiles animées, bôme/pic articulés, barre et écoute animées, coque ramenée à 6 m et ajustement de la ligne de flottaison. Les 10 699 triangles et les UV d'origine sont conservés. Aucune animation n'était fournie : les mouvements sont créés dans Unity.

Ces crédits figurent aussi dans « Données ouvertes & crédits » du jeu et doivent rester dans toute distribution.


## Piéton et monuments intégrés le 10 octobre 2026
- **Animated Human Low Poly**, Quaternius, CC0 : https://opengameart.org/content/animated-human-low-poly . Archive originale et License.txt conservées dans ExternalModels/AdultMan. Animations Idle, Walk, Run, Jump réutilisées ; rotation, taille 1,80 m et vêtement adapté.
- **Maillot Olympique de Marseille**, marie.cruciani, CC Attribution : https://sketchfab.com/3d-models/maillot-olympique-de-marseille-563b2a7f3ee840f39988dddf6f942610 . Archive fournie, couture et doublon retirés, 9 parties simplifiées (11 130 faces) conservées dans l’asset importé. Pour le personnage jouable, le vêtement est remaillé sur son corps (98 faces) et utilise la texture diffuse fournie, avec les poids du squelette ; les panneaux d’origine sont masqués pour éviter les pénétrations. Les marques visibles appartiennent à leurs titulaires ; aucun partenariat suggéré.
- **Pont de la Vallée des Auffes Marseille**, tho071088, CC Attribution : https://sketchfab.com/3d-models/pont-de-la-vallee-des-auffes-marseille-8ebbb53f4cad43539548becf14fbda43 . Source déclarée MeshyAI, **interprétation et non relevé mesuré**. 382 839 triangles réduits à 27 999 ; pierre générée, aucune texture fournie. Position issue du repère Vallon des Auffes déjà utilisé dans le jeu ; largeur 34 m approximative ; hauteur recalée sur l’écart MNT/MNS au droit du pont.
- **Chapelle de la Vieille Charité** : archive fournie par l’utilisateur, **auteur et licence non renseignés**. Utilisation demandée explicitement malgré cette absence. Aucun droit de réutilisation publique confirmé par cette demande. Photo fournie conservée, 999 996 faces réduites à 55 000, scan redressé sur la normale dominante du sol, largeur calée à 24 m sur l’emprise BD TOPO, placement sur le repère IGN. Orientation et dimensions restantes approximatives.
- Conversion hors runtime avec Blender/bpy 4.5 LTS (GPL, non embarqué dans le jeu), FBX importés par Unity. Sources préservées ; rapports ExternalModels/preparation-report.json et unity-community-report.json. Script Tools/prepare-community-models.py, puis CommunityBaker.Bake() dans Unity et génération du build.

### Trottinette TIER fournie

Source locale : `ExternalModels/tier-scooter.zip`, GLB et textures originaux conservés. Auteur et licence absents de l’archive, non vérifiés. Adaptation : conversion FBX, réduction de 83 323 à environ 14 000 triangles, matériaux URP et repères de prise du guidon / plateau. Emplacements générés depuis les routes IGN BD TOPO déjà préparées (Licence Ouverte 2.0), aucune flotte TIER réelle représentée.


### Lampadaire fourni (10 octobre 2026)

`ExternalModels/lampadaire.zip` contient uniquement `source/lampadaire.fbx` : aucun auteur, lien ni licence dans l’archive. Modèle fourni et intégration demandée par l’utilisateur ; ces métadonnées restent non renseignées. Source et empreinte conservées dans `ExternalModels/community-sources.json`. Adaptation : matériaux de métal URP, dimensions normalisées à 6,50 m, halo et éclairage ajoutés. Les emplacements sont générés depuis la voirie IGN BD TOPO (Licence Ouverte 2.0), et ne sont pas des positions mesurées de lampadaires réels.


### Textures procédurales de façades

Shader `Gabian/MarseilleFacade` : motifs originaux générés (enduit, pierre, volets, fenêtres, rideaux et éclairage nocturne), sans image tierce téléchargée. Décor visuel synthétique sur la géométrie existante ; ni photographie ni mesure réelle des façades ou de l’occupation des logements. Les toitures et orthophotos restent issues des sources IGN / métropolitaines déjà créditées.

### Vespa et arbres fournis

Archives `ExternalModels/vespa.zip` et `ExternalModels/tree-low-poly-lowpoly.zip`, fournies par l’utilisateur. Auteur et licence non renseignés dans les archives ; aucune licence de réutilisation supposée. Originaux conservés, textures Vespa réduites pour le web. Arbres : deux variantes séparées, recentrées et dimensionnées. Emplacements : données déjà préparées IGN BD TOPO, IGN LiDAR HD et orthophotos métropolitaines 2022 / BD ORTHO, Licence Ouverte 2.0 ; placements estimés et non relevés de véhicules ou d’arbres réels.

### Mustang décapotable 1965

Archive fournie `ExternalModels/65-ford-mustang-convertible.zip`. Auteur et licence non renseignés ; aucune autorisation générale de redistribution n’est supposée. Archives imbriquées et OBJ d’origine conservés dans `ExternalModels/Mustang`. MTL manquant reconstitué pour importer les noms des quatre matériaux ; textures fournies adaptées à URP et réduites à 2 048 / 1 024 pixels pour le web. Quatre roues séparées par composantes du maillage ; versions joueur et trafic simplifiées. Trafic fictif sur données IGN BD TOPO déjà préparées, Licence Ouverte 2.0. Conducteurs : modèle Quaternius CC0 et maillot fourni déjà crédités ci-dessus.

### Flotte portuaire — archives fournies le 10 octobre 2026

Les douze archives de bateaux ont été copiées de `/home/valm/Downloads` vers `ExternalModels/Harbor`, en conservant les originaux et leurs noms. Liste : bateau-riva-boat, boat-03b, boat-4d, boat-a, boat-fishing, boat, fishing-boat, rowing-boat, titanic, tow-boat, type-054a-class-frigate, viking-drakkar-long-boat-low-poly. Aucun auteur ni licence explicite trouvés dans ces archives : fichiers fournis par le propriétaire du projet, sans attribution inventée ni affirmation de licence ouverte. Le voilier historique existant conserve sa licence CC BY 4.0 et les crédits Ship Builder 9000.

Adaptations : conversion OBJ/FBX/GLB/Collada/3DS, réparation des indices Collada et de chemins de textures, reconstruction du MTL absent de la frégate avec les textures jointes, réduction des images et de la géométrie, niveaux de détail, normalisation des dimensions et ligne de flottaison. Les originaux restent conservés. Les trajectoires sont fictives, sans données AIS ni horaires réels ; le Titanic et le drakkar relèvent du décor de fantaisie demandé.

Le placement utilise les polygones de littoral déjà préparés IGN / BD TOPO (Licence Ouverte 2.0) et le [plan des bassins Est du port](https://mti-marseille.fr/wp-content/uploads/2020/10/Plan_Bassins_Est_bd.pdf). Aucun contenu graphique du PDF n’est incorporé au jeu.

### Implantation des ports et flotte fictive

Les centres des bassins et leurs chenaux sont des placements générés à partir des polygones littoraux déjà préparés. Référence descriptive consultée le 10 octobre 2026 : [Métropole AMP — liste des ports et coordonnées des capitaineries](https://ampmetropole.fr/wp-content/uploads/2022/09/listes-des-ports-et-ccordonne%CC%81es-des-capitaineries.pdf). La densité, les horaires, les trajectoires et les silhouettes présentes sont fictifs ; ce placement ne décrit pas la flotte réelle. Les licences des modèles restent celles du catalogue ci-dessus.

Texture de rides des ports : génération procédurale originale par `Tools/prepare-port-water.py`, sans image tierce. Masques limités aux ports, dérivés du littoral préparé ; les sources et licences des données cartographiques restent inchangées.

Terrains de foot et de tennis : © contributeurs OpenStreetMap, ODbL 1.0 (https://www.openstreetmap.org/copyright). Extraction Overpass du 11 octobre 2026, brut conservé dans `ExternalData/Sources/marseille-sports-osm.json`. Base dérivée publique `StreamingAssets/Marseille/sports-osm.json`, sous ODbL 1.0, avec identifiants et liens des objets OSM. Données séparées de la géométrie IGN. Personnages, animations, parties et ambiance sonore générés, scènes fictives, sans retransmission ni chant enregistré. Points de plongeon déduits du littoral et du relief pour le jeu, sans donnée de profondeur ni recommandation réelle.

### Goéland animé

« Seagull » par Dayvable, [Sketchfab](https://sketchfab.com/3d-models/seagull-dc42ffc81c86480e9e7f7752fa134174), CC BY 4.0, téléchargé le 14 novembre 2026. Licence d’origine : `Assets/Gabian/Models/Goeland/LICENCE.txt`. Adaptations : export FBX depuis Blender, prise unique découpée en « Battement » (boucle de 29 images) et « Plane », réorientation et mise à l’échelle par `GoelandBaker`. Le goéland en primitives reste le secours si le prefab manque.

### Réalisme du Vieux-Port — 14 novembre 2026

- Orthophoto du secteur 16872-12003 à 22 cm/px : Métropole Aix-Marseille-Provence, orthophoto 2022, WMS DataSud couche `MAMP`, même source et même licence que les photos de secteur. Rééchantillonnée en 4 096 px.
- Sols : Poly Haven `asphalt_02`, `concrete_pavement_02`, `cobblestone_pavement` et enduit `painted_plaster_wall`, CC0, cartes 1k conservées dans `ExternalData/Sources/Materiaux`. Couleurs ramenées sur les palettes existantes ; rugosité rangée dans le canal alpha.
- Relief des façades : deux modules originaux (étage, devanture) modélisés et cuits dans Blender par `Tools/blender/bake-facade-relief.py` ; sources et fichier `.blend` dans `ExternalData/Sources/Facade`. Ce ne sont pas des relevés d’immeubles ou de commerces réels.
- Quai de Rive Neuve : teinte d’enduit et de pavés relevée sur la photo Panoramax `f88c1204-0c47-4b72-b4a1-470431ec4143` (Région Provence-Alpes-Côte d’Azur / Immergis, 21 octobre 2025, Licence Ouverte 2.0). La photo, trop peu définie, n’est pas plaquée sur les façades.
- Reproduction : `python3 Tools/prepare-vieux-port.py` ; bilan dans `ExternalData/Sources/vieux-port-realisme.json`.


### Bâtiments reconstruits d'après photo — 14 novembre 2026

Projet source : `../vieux-port-3d` (scène Blender, calibrations, correspondances, attributions). Emprises et hauteurs : IGN BD TOPO V3, Licence Ouverte 2.0.

- 2 quai du Port : texture dérivée de « Immeuble 2 Quai Port - Marseille II (FR13) - 2023-07-22 - 1.jpg », Chabe01, Wikimedia Commons, CC BY-SA 4.0. Photo projetée par caméra calibrée ; rez-de-chaussée, fin de rotonde, façade rue de la République et véranda reconstitués par hypothèse.
- Hôtel de ville : texture dérivée de « Hôtel de Ville de Marseille janvier 2017.jpg », Superbenjamin, Wikimedia Commons, CC BY-SA 4.0. Façade sud redressée ; bâche et passants remplacés par symétrie ; autres faces par répétition.

Les textures dérivées et les modèles qui les portent restent sous CC BY-SA 4.0 (`Assets/Gabian/Models/VieuxPort/LICENCE.txt`). Ce ne sont pas des relevés : les parties non photographiées sont des hypothèses documentées dans `vieux-port-3d/correspondances.json`.
