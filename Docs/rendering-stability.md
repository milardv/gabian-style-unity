# Stabilité du rendu Web — 14 octobre 2026

Les nouvelles chaussées pouvaient traverser les triangles du terrain entre leurs
sommets. Les intersections superposaient également des textures orientées
différemment. Les bâtiments recevaient des ombres solaires calculées à nouveau,
alors que les photos contiennent déjà leur propre éclairage.

- Chaussées et dessus des trottoirs découpés sur les triangles du terrain, avec
  découpe des surfaces à la frontière de chaque secteur.
- Texture des routes en coordonnées du monde : même motif aux intersections,
  indépendamment de la direction de chaque tronçon ; biais de profondeur et
  filtrage anisotrope pour les surfaces proches du sol.
- Palette des photos et façades indépendante des normales, des cascades d'ombres
  et des lampes proches. Jour/nuit et fenêtres éclairées restent disponibles.
- Secteur activé et physique synchronisée avant de libérer la copie CPU des
  maillages : les colliders des secteurs inactifs ne sont pas encore cuits.
- Ombres dynamiques du soleil désactivées ; ancien secteur masqué avant
  l'activation de son remplacement (Destroy est différé à la fin de l'image).
- Génération des routes répartie par budget de 3 ms, contrôlé tous les 16
  tronçons, et pauses entre groupes de bâtiments et colliders. Ce budget ne
  borne pas la durée d'un tronçon ni le temps de cuisson d'un collider.
- Tests terre/mer exacts avec rejet par bornes et index des segments de côte
  par bandes de latitude locale : suppression des parcours complets et des
  allocations LINQ dans les requêtes répétées.
- Recherche des lieux par grille spatiale ; candidats des étiquettes mis en
  cache, buffers réutilisés et sauvegardes de visites regroupées.
- Liste des 4 521 lieux chargée une fois par le navigateur depuis le manifeste,
  au lieu d'être sérialisée toutes les 250 ms dans la télémétrie.
- Conducteurs décoratifs du trafic : posture cuite et géométrie partagée par
  type de véhicule, regroupée par matériau ; squelettes et IK arrêtés après
  cuisson. Les personnages pilotés conservent leur animation.
- Points de la minicarte dessinés en un seul chemin par mise à jour.
- Densité des arbres et du trafic adaptée à la cadence mesurée : démarrage
  à 60 %, baisse après trois secondes sous 32 images/s, remontée lente après
  quinze secondes au-dessus de 55 images/s. Les acteurs proches sont conservés.
- Marina découpée en cellules de 200 m, avec bornes calculées sur les
  maillages transformés et rejet des lots hors champ. Les transformations
  statiques et accès aux pontons sont recalculés seulement après déplacement,
  changement de flotte ou de terrain.
- Après rejet hors champ, matrices des cellules visibles regroupées par
  maillage et matériau avant envoi au GPU ; les frontières des cellules ne
  créent plus chacune un appel de dessin. Lots limités à 1 023 instances,
  sans allocation par image.
- Nombre de bateaux détaillés adapté à la charge ; le bateau piloté et le
  navire sur lequel se trouve le joueur sont conservés. Les autres bateaux
  amarrés restent représentés par les lots de la marina.
- Vignette de caméra supprimée pour éviter un assombrissement des immeubles
  lorsqu’ils passent au bord de l’image.
- Cadence Web laissée au navigateur (`targetFrameRate = -1`).

Validation : 83 tests EditMode réussis, dont terrain irrégulier, largeur des
surfaces aux limites de secteur, génération progressive et marche sur les
bordures. Carte testée en 1440×900, 667×375 et 390×844.

La télémétrie précédente mesurait 643 020 caractères sur le scénario voiture.
Le contrôle navigateur doit distinguer le rendu logiciel SwiftShader du GPU
réel ; les fréquences obtenues avec ces deux modes ne sont pas comparables.

Références Unity : [biais de profondeur](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/shaders/reference/sl-reference/sl-commands/sl-offset),
[cadence Web](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/performance).

Contrôle Web final du 14 octobre : cache `fc4e906f5df6a419`, GPU Intel Iris Xe,
1440×900, 12 secteurs. Aucun message `CollisionMeshData` ou exception détecté ;
la voiture parcourt environ 26 m en trois secondes. Les appels de dessin passent
d'environ 908 à 691 par image (−24 %). La référence ayant été relevée pendant
une compilation, elle ne permet pas de comparer les cadences. La fluidité reste
insuffisante : médiane 43,7 ms, percentile 95 à 94,2 ms ; la cadence rapportée
descend à 13,7 images/s pendant la courte conduite. Les autres applications
chargent fortement la machine ; cette observation ne suffit pas à attribuer
toutes les saccades à cette charge. Résultats :
[`rendering-stability-validation.json`](rendering-stability-validation.json).

## Reprise du 14 octobre — saccades pendant la conduite

Profil CPU Web sur un trajet de 15 secondes : environ 1 050 ms cumulées dans
le chargement de secteurs, dont 402 ms dans la construction des bâtiments et
303 ms dans le décodage manuel des photos ; 495 ms dans le solveur des impacts.
Le rendu reste le principal coût continu. Ces temps sont cumulés, pas des durées
maximales d'image.

- Arbres Web dessinés par instances partagées, avec rejet hors champ par arbre
  et conservation des colliders des troncs. Nombre et positions inchangés.
- Axes des collisions recalculés lors du changement d'angle ; rejet des paires
  lointaines par cercles conservateurs incluant le décalage du centre.
- Préparation explicite des collisions entre deux images, avant activation du
  secteur, avec les mêmes options de cuisson que les colliders.
- Lecture en bloc des coordonnées et UV binaires des bâtiments, avec contrôles
  de tailles et conservation de la conversion des coordonnées.
- Photos chargées par le gestionnaire de textures Unity, en conservant le chemin
  utilisé pour la préparation des données natives.
- Densité de pixels du canvas Unity plafonnée à 1 ; taille CSS et interface
  conservées. Contrôle du bootstrap avec écrans simulés DPR 2 et DPR 3.

87 tests EditMode réussis, dont rejet conservateur des paires et décodage des
maillages (coordonnées, UV, limites des groupes et données tronquées).

Références : [préparation et réutilisation des collisions](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/physics/bakemesh),
[chargement des textures](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/networking/unitywebrequesttexture/gettexture).

### Profil de rendu Web et résultat

L’audit a trouvé le profil PC Forward+, SSAO active et copies de profondeur
et de couleur actives. `WebRenderSettings` applique temporairement Forward,
sans SSAO ni ces copies pendant le build Web, puis restaure les assets PC/mobile
dans un bloc finally. HDR, MSAA et échelle de rendu restent conservés.
89 tests réussissent, dont la restauration en cas de succès et d’échec.
Les 472 fichiers de géométrie préparés respectent le format de lecture en bloc.

Le problème de saccades reste ouvert. Le trajet de 15 s avec les services
actifs était encore irrégulier. La comparaison avec services suspendus a aussi
montré des pauses ; son protocole utilise deux contextes Chromium gelés puis
réactivés et ne prouve pas la fluidité chez le joueur. `rule` et
`apps-import-export-1` ont été repris automatiquement et vérifiés non suspendus.

Les points des lieux sont maintenant masqués sur la petite carte uniquement ;
ils restent disponibles sur la carte agrandie. Limites et noms des quartiers
sont conservés. Cache local : `5beb3b517dfa95cf`.

Référence : [coût des passes SSAO](https://docs.unity.com/en-us/engine/6000.3/manual/lighting-overview/lighting/shadows-in-urp/post-processing-ssao/ssao-renderer-feature-reference).


## Dernière reprise — géométrie maritime et grands écrans

- Modèle partagé du voilier ancien réduit de 10 699 à 1 211 triangles dans
  la marina Web ; dimensions contrôlées à l'import. Le modèle pilotable détaillé
  reste présent. Génération : `Tools/prepare-sloop-marina-lod.py` puis
  `HistoricSloopBaker.BakeWebMarina`.
- Petites embarcations amarrées en modèle complet dans un rayon de 120 m sur
  Web ; les autres restent dessinées par la marina partagée. Les grands navires,
  les bateaux pilotés, les bateaux garés et l'embarquement gardent leurs protections.
- Rejet Web par bateau après le rejet des cellules, avant remplissage des lots
  d'instances. Le parcours natif conserve sa copie des cellules.
- Budget du framebuffer Web de 1,44 million de pixels, sans réduire la taille
  CSS de l'interface. Contrôlé sur 1440×900, mobile, 1920×1080 et 3840×2160 ;
  redimensionnement réel Unity 1920×1080 → 1600×900 également vérifié.
- Catalogue temporaire conservé pendant le déchargement des ressources du build,
  puis restauré avec les réglages natifs. Une régression reproduit ce déchargement.
  Les 90 tests EditMode passent.

Les essais de regroupement du trafic ont été retirés, faute de gain établi.
Les anciens essais de substitution de build pouvaient être court-circuités par
le service worker : leurs différences de cadence ne prouvent pas un gain.
La comparaison finale bloque les service workers et vérifie explicitement que
les anciens fichiers `Web.data.gz` et `Web.wasm.gz` sont bien chargés.
Les saccades ne sont pas déclarées résolues sur l'appareil de l'utilisateur.

Dernier build local : `8c81ea56b2f3c699`, compilation réussie et HTTP 200 sur
`http://localhost:4184/`. Comparaison vérifiée en 1920×1080 CSS :
32.2 → 33.9 images/s ; percentile 95
48.6 → 44.5 ms. Le gain reste insuffisant
pour conclure à une conduite fluide. Aucun message d'erreur Unity détecté.
Les points rouges restent absents de la minicarte ; les 111 quartiers et les
noms sur la carte agrandie restent présents. Les conteneurs `rule` et
`apps-import-export-1` ont été observés arrêtés et non suspendus lors du
contrôle final ; ils n'ont pas été modifiés pendant cette reprise.


## Virages du gabian — interpolation de la présentation

Le gabian et la cible de caméra utilisent maintenant la même pose interpolée
entre les deux derniers pas de vol à 60 Hz. Le calcul physique conserve ses
valeurs ; la présentation retarde le mouvement d'un pas (16,7 ms). Les angles
franchissent le nord par le chemin court. Pause, collision, retour en vol et
changements de position ne réutilisent pas une ancienne pose.

Les 95 tests passent, dont les rotations uniformes rendues à 35, 90 et 144 Hz,
le passage 359° → 1°, les discontinuités et les scénarios physiques existants.
Dans le navigateur, un virage continu de 12 secondes déplace la caméra de 282°,
sans collision ni erreur ; vue subjective, pause et reprise contrôlées.
La cadence mesurée reste de 37,7 images/s avec un percentile 95 à 50 ms : cette
correction vise les sauts liés aux pas physiques, sans promettre la disparition
des ralentissements de rendu. Build Web `21c4d3ee98a26637`, disponible sur 4184.
