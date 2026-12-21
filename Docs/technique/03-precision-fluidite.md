# 03 — Où placer la précision pour garder la fluidité ?

[Sommaire](README.md) · [Données](02-donnees-lidar-laz.md) · [Validation](09-production-validation.md).

## Trois notions différentes

**Résolution** : espacement entre échantillons ou pixels. **Précision** : écart avec la réalité, qui dépend aussi du relevé et du placement. **Fidélité visuelle** : impression donnée par les silhouettes, textures et animations. Une texture fine sur une mauvaise emprise ne corrige pas le bâtiment.

Mesure faite sur le secteur `16868-12004` : largeur locale ≈ **890,11 m** ; grille `near` **257 × 257**, soit **3,48 m** entre sommets ; grille `far` **33 × 33**, soit **27,82 m**. Formule : `(e − w) / (n − 1)`. Les mêmes dimensions doivent être contrôlées lors d’une nouvelle préparation ; ces valeurs ne sont pas la précision absolue IGN.

Une image 2048 pixels couvrant ce secteur représente ≈ **43,5 cm/pixel** ; 512 pixels, ≈ **1,74 m/pixel**. La source AMP à 5 cm/pixel ne signifie donc pas que le jeu affiche cette résolution. Les détails inférieurs à la grille peuvent exister dans la photo sans avoir de relief ou collider correspondant.

## Budgets actuellement codés pour le Web

| Élément | Ordinateur | Mobile | Référence |
|---|---:|---:|---|
| Secteurs actifs | 12 | 8 | `MarseilleWorld.Start` |
| Secteurs au relief détaillé | 3 | 1 | `MarseilleWorld.Refresh` |
| Secteurs aux bâtiments détaillés | 1 | 1 | secteur le plus proche ; les autres proches utilisent les toits simplifiés `-far.mesh` |
| Réévaluation secteurs | toutes les 2 s environ | idem | `MarseilleWorld.Update` |
| Trafic routier maximum | 36 | 15 | `CityTraffic.Maintain` |
| Rayon de création du trafic | 750 m | 430 m | `CityTraffic.Maintain` |
| Parties sportives proches | 5 | 3 | `CityRecreation.Refresh` |
| Groupes de plongeurs proches | 8 | 4 | `CityRecreation.Refresh` |

La sélection des secteurs trie leur distance au joueur, départage les bords par la distance au centre, charge les plus proches en détail avant les autres, puis conserve des bâtiments simplifiés dans les secteurs d’horizon ; ce n’est pas encore une sélection selon vitesse, altitude ou champ de vision. La détection `Application.isMobilePlatform` doit être vérifiée sur chaque navigateur ciblé.

## Répartir le détail : recommandation

| Zone / usage | Détail à préserver | Détail à réduire en premier |
|---|---|---|
| Contact à pied, roue, quai, escalier | hauteur cohérente, largeur praticable, collider stable, raccords | microdétails visuels hors contact |
| Proximité d’un monument | silhouette, échelle, orientation, entrées et repères reconnaissables | faces cachées et petits accessoires |
| Vol bas / conduite | chaussée, obstacles visibles, continuité et anticipation | intérieurs et objets invisibles |
| Horizon / vol haut | relief et masses urbaines, couleur globale | façades, personnages, collisions éloignées |
| Ports | chenaux, volumes de coque, pontons, flottaison | foule distante, sillages et matériaux multiples |

Ces règles proposent une hiérarchie, pas de nouveaux seuils déjà implémentés. Ne pas augmenter tout le terrain à 50 cm : créer des surfaces locales fiables pour chaussées, ponts et escaliers est souvent plus utile. Un toit ou un pont doit rester un objet explicite quand une grille de hauteur ne décrit pas ses niveaux.

Une extension utile serait d’anticiper la trajectoire : `distance de préchargement ≥ vitesse × temps de chargement + marge`. À 100 m/s avec 3 s de chargement mesurées, il faut déjà au moins 300 m devant le joueur, avant marge. Ajouter hystérésis et conservation du support courant pour éviter les allers-retours de LOD.

## Mémoire et temps de frame

Un JPEG léger devient une texture bien plus lourde en mémoire. À titre de calcul RGBA32, 2048² représente **16 Mio**, environ **21,3 Mio** avec mipmaps ; l’allocation réelle dépend du format GPU choisi. Additionner géométrie, indices, grilles sol/sursol, textures, colliders et buffers temporaires. Le plafond WASM documenté de 1024 Mo n’est ni une allocation initiale ni le budget total du navigateur.

Le code libère les copies CPU des meshes après cuisson des colliders avec `UploadMeshData(true)`, conserve les grilles nécessaires à la conduite et détruit les ressources des secteurs déchargés. Une montée en qualité peut temporairement garder ancien et nouveau secteur ; la décompression initiale Cloudflare constitue un autre pic.

**Objectifs proposés** : 60 FPS sur ordinateur de référence (16,7 ms/frame), 30 FPS stables sur mobile de référence (33,3 ms/frame). Aucun résultat nouveau ne démontre ici ces objectifs. Mesurer le percentile 95 du temps de frame, les pics au changement de secteur, mémoire CPU/GPU, appels de rendu et chargement initial sur appareils identifiés.

Optimiser d’après le goulot observé : CPU → diminuer acteurs et requêtes de collision, puis réutiliser les objets ; GPU → LOD, matériaux partagés, ombres et transparence ; mémoire → textures/secteurs et allocations temporaires ; réseau → anticiper et versionner les téléchargements. Le pooling et les budgets adaptatifs sont des pistes, pas des acquis universels du projet.
