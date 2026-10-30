# Notre-Dame-de-la-Garde

Modèle fourni : `ExternalModels/bonne mère 3d.zip`, FBX Tripo accompagné de textures 4096 px. Original préservé ; conversion reproductible dans `Tools/prepare-bonne-mere.py`, import et préfab via `BonneMereBaker.Bake()`.

## Recalage

- Ancrage du clocher : **x=101,292803 m, z=1379,621085 m** dans le repère Marseille du projet, soit environ 5,371030° E / 43,284088° N. Point `CONSPONC0000000040301425` de l’extraction locale IGN BD TOPO.
- Orientation : **−49,226°**, façade principale au nord-ouest, axe déterminé entre le clocher et le chevet des polygones BD TOPO, contrôlé sur l’orthophoto AMP 2022 `16872-12005-near.jpg`.
- Emprise principale, mesurée sur les polygones IGN de la basilique et de son socle : **67,30 × 81,64 m** dans les axes du bâtiment. Hauteur du modèle importé avec socle : **72,70 m**.
- Implantation verticale (octobre 2026) : pied à **128,4 m** et étirement vertical **× 1,1324** appliqué au placement (`CommunityLandmarks.BonneMereFoot`, `BonneMereHeightScale`). Le parvis nord-ouest du modèle (11,5 m au-dessus de son pied) repose ainsi sur l’esplanade IGN (**141,4 m**, MNT et tronçons BD TOPO « VC BASIL N-D DE LA GARDE »), le sommet de la statue reste à **210,70 m**, altitude du point IGN du clocher, et la terrasse de l’église arrive vers **154 m**, en accord avec le MNS. L’ancien pied à 138 m laissait le parvis en dalle suspendue à environ 9 m au-dessus de l’esplanade, avec les routes passant dessous.
- Raccord au relief : `MonumentGround` lit le dessous et les sols les plus bas du modèle détaillé (cellules de 2 m), puis borne le sol IGN de chaque secteur entre ces deux surfaces avant la création du maillage, avec un retour progressif au relief d’origine sur 10 m autour de l’emprise. Le modèle ne flotte plus et le relief ne traverse plus ses terrasses ; routes drapées et physique utilisent ce même sol. Les secteurs natifs Linux déjà cuits doivent être recuits pour en bénéficier.
- Partie supérieure de la statue recalée à **11,20 m**, dimension donnée par la [Ville de Marseille](https://www.marseille.fr/sites/default/files/contenu/decouvrir-marseille/PDF/depliant-ndg_marseilleenmaquette_v3-1.pdf) et l’[Office de Tourisme](https://www.marseille-tourisme.com/decouvrez-marseille/culture-et-patrimoine/sites-et-monuments/la-basilique-notre-dame-de-la-garde/).

Le FBX fourni est une restitution stylisée, sans coordonnées ni unité exploitable. Recalage de son emprise et de ses niveaux verticaux, pas une revendication de relevé architectural exact de tous les détails. Le pied, le niveau de terrasse et le départ de statue sont repérés sur la géométrie fournie. La colline IGN reste utilisée. Les anciens volumes de bâtiments, clocher et statue générés dans l’emprise du modèle sont retirés pour éviter les doubles silhouettes.

## Vérification et performances

Bounds lus sur les Renderer après import Unity : **67,28165 × 72,70000 × 81,62164 m**. Après orientation et implantation de 2026-10-11 (pied à 138 m, sans étirement), bounds monde : min (55,98 ; 137,97 ; −1435,98), max (161,76 ; 210,70 ; −1331,70), socle inclus ; l’implantation actuelle donne en hauteur 128,4 à 210,7 m. Contrôle visuel dans la vue de jeu native.

Le modèle de 501 334 triangles dispose de deux niveaux de détail : environ **80 000 / 12 000 triangles**. Les collisions utilisent la version simple. Texture couleur 2048 px, normales 1024 px, mipmaps et compression ; ressources incluses dans le cache versionné du build Web. La destination « Notre-Dame-de-la-Garde » permet de rejoindre le monument.
