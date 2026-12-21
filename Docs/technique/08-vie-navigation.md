# 08 — Vie de la carte et algorithmes de navigation

[Sommaire](README.md) · La vie ambiante est fictive et locale à chaque client.

## Circulation routière : voitures, scooters et trottinettes

`Tools/prepare-traffic-roads.py` extrait les routes IGN déjà présentes dans les caches. Il filtre notamment les routes à une chaussée et les largeurs insuffisantes, puis crée des nœuds d’extrémité et des arêtes polylignes. Le rapprochement des nœuds utilise une grille spatiale et une tolérance horizontale de 5 m, avec contrôle d’écart de hauteur inférieur à 3 m : c’est une reconstruction approximative de connectivité.

`RoadNetwork` échantillonne position et tangente le long des segments. `CityTraffic` crée progressivement un nombre borné d’acteurs près du joueur. Chaque acteur avance sur son arête avec décalage de voie, vise un point devant lui, ralentit dans les virages et devant obstacles/acteurs, puis choisit une connexion au carrefour. Une réservation temporaire du nœud évite de faire entrer tous les acteurs simultanément ; les réservations sont nettoyées pour limiter les blocages.

Les poses épousent le terrain aux appuis, avec amortissement et animation des roues/pilotes. Après un impact, une phase de récupération s’applique. Ce trafic n’exécute pas toute la physique du joueur.

**Limites** : trafic bidirectionnel fictif, sans tous les sens uniques, feux, priorités, horaires ni règles de circulation réelle. Il ne faut pas présenter cette animation comme un modèle de trafic de Marseille. Un graphe spatialement proche peut relier à tort des voies superposées ; vérifier ponts et tunnels.

## Bateaux : planification hors jeu et suivi local

`Tools/prepare-marine-routes.py` construit la mer jouable en soustrayant les polygones terrestres de la zone d’eau avec Shapely. Les amarrages sont recherchés selon l’enveloppe de la coque, l’absence de recouvrement et des chenaux réservés.

La fonction `route` utilise **A\*** : grille par défaut de **15 m**, coût accumulé, file de priorité `heapq` et heuristique euclidienne vers l’arrivée. Les passages doivent respecter la marge prévue autour des terres. La planification se fait lors de la préparation, pas à chaque frame Unity.

`MarineFleet` suit ensuite les polylignes avec distances cumulées. La position est interpolée sur le segment ; un point en avant donne le cap désiré. La rotation est limitée selon la taille du bateau, la vitesse diminue avec virage/proximité de fin, et un aller-retour avec attente anime les trajets. Une détection des bateaux devant freine la progression. L’empreinte de coque est contrôlée par plusieurs points dans l’eau ; flottaison et sillages sont ajoutés visuellement.

Les trajectoires, phases et navires sont inventés. Pas de données AIS, d’horaires portuaires réels, de profondeur mesurée ni d’application complète du règlement maritime. A\* sur une grille et quelques contrôles d’empreinte ne garantissent pas qu’un grand navire franchit physiquement chaque virage.

## Personnages, sports et ambiance

`CityRecreation` sélectionne des terrains et groupes de plongeurs proches. Les scènes de football/tennis combinent trajectoires, poursuites et phases d’animation ; les plongeurs suivent attente, élan, trajectoire balistique, impact et nage. Les particules, rides et foule synthétique ajoutent l’ambiance. Les données OSM localisent les terrains ; elles ne décrivent pas les matchs en cours.

`MarseilleLife`, `MarseilleTime`, végétation et éclairage complètent l’environnement. Il s’agit de logique de jeu et de génération procédurale, pas d’une IA générative connectée. AI Navigation est installé, mais les mécanismes ci-dessus ne reposent pas sur une preuve de NavMesh actif.

## Améliorations proposées

1. **Qualité du graphe** : intégrer sens de circulation, vitesses et accès quand leur provenance/licence est maîtrisée ; garder une validation manuelle des zones complexes.
2. **Planification maritime** : gonfler les obstacles selon coque et marge, vérifier tout segment et rayon de giration ; une bathymétrie autorisée serait nécessaire pour le tirant d’eau.
3. **Comportement** : machines à états explicites (croisière, attente, évitement, bloqué, reprise), temps de décision échelonnés et récupération d’impasse.
4. **Coût CPU** : pooling proposé, grille spatiale pour voisins ; éviter les comparaisons toutes paires quand les flottes grandissent. Pour n acteurs, une recherche exhaustive de voisins tend vers O(n²).
5. **Multijoueur** : pour une ambiance commune, partager graine/temps/version ou états serveur. Une graine identique seule ne garantit pas le même résultat si les secteurs et pas de temps diffèrent.

Mesurer blocages, contacts avec terre, passages de carrefour, durée d’évitement et apparitions visibles. Les contrôles géométriques hors jeu doivent être complétés par une observation dans Unity.
