# 07 — Interactions entre joueur, objets et carte

[Sommaire](README.md) · [Physique](06-physique-vehicules.md) · [Réseau](04-reseau-multijoueur.md).

## Matrice actuelle

| Rencontre | Mécanisme | Limite à connaître |
|---|---|---|
| Gabian ↔ terrain / bâtiments | balayage de déplacement dans `FlightCollision` et colliders des meshes | visibilité, échelle et surfaces chargées doivent correspondre |
| Piéton ↔ sol / obstacles | CharacterController, gravité et corrections par hauteur triangulaire du sol | grille limitée en détail ; support absent pendant déchargement |
| Piéton ↔ ponton / escalier | `WalkablePier`, géométrie dédiée du transbordeur | continuité des paliers et seuils à tester à pied |
| Piéton ↔ pont de bateau | `ShipDeck`, coordonnées de pont et transport du passager | marche libre dans les limites du pont ; décor intérieur parfois traversable |
| Véhicule ↔ terrain | hauteurs aux appuis et limites eau/terre | un changement de LOD peut changer brutalement le support |
| Voiture ↔ obstacle | BoxCast et filtrage des contacts dans `CarPhysics` | traitement spécifique, pas simulation automobile complète PhysX |
| Véhicules routiers ↔ trafic | `VehicleImpacts`, enveloppes orientées, correction et impulsions | solveur horizontal simplifié, pas dégâts ni déformation détaillée |
| Bateau ↔ côte / autres coques | validation de l’empreinte d’eau et volumes de coque dans `MarineFleet` | pas de bathymétrie ni d’interaction fluide complète |
| Bombe ↔ mur | visée et traces dans `GraffitiPainter` | traces locales, nombre borné ; pas synchronisées aux amis |
| Joueur ↔ véhicule | proximité, commande E et transitions spécialisées | embarquement exige un état cohérent et un point de sortie praticable |
| Joueur ↔ joueur distant | représentation interpolée, colliders désactivés | aucune collision commune autoritaire |

## Le terrain est une ressource active

`Height` interpole bilinéairement la grille ; `GroundHeight` suit les triangles du maillage affiché. Le piéton doit utiliser la seconde pour ne pas passer sous la diagonale d’une cellule. Le correctif documenté maintient sa capsule au-dessus du terrain et suspend sa chute quand le support courant manque.

Les colliders des secteurs restent actifs pour les balayages et la visée des murs ; `SetFootPhysics` ne signifie pas que tous les colliders sont créés uniquement à pied. Les colliders sont cuits avant libération des copies CPU du mesh.

Une grille donne une hauteur par point : elle ne représente pas simultanément sol, tablier et dessous d’un pont. Les objets dédiés du transbordeur, pontons et ponts de bateau compensent cette limite. Les vagues visuelles des ports n’ont pas de collider ondulant.

## Impacts routiers

`VehicleImpacts` traite des corps horizontaux par axes séparateurs sur rectangles orientés, avec sous-pas le long du mouvement. Il corrige les pénétrations puis applique impulsion normale et frottement en tenant compte de masse/inertie. Les coefficients actuels sont restitution **0,12** et friction **0,45**. Les contrôleurs gardent leur autorité ; le trafic peut entrer en récupération après impact.

Ces coefficients sont des réglages du jeu. Le solveur ne remplace pas une dynamique 3D complète, ni la validation de chaque paire de véhicules. Les copies multijoueurs sont exclues de ce système.

## Architecture proposée pour de nouvelles interactions

Donner aux objets interactifs un identifiant stable et une interface commune : conditions d’usage, points d’accès/sortie, commande et état. Exemple de transition : libre → réservé → occupé → libération, avec retour sûr si le secteur se décharge. Cette structure n’est pas uniformément implémentée aujourd’hui.

Séparer trois volumes : rendu, collision et déclenchement d’interaction. Une coque visuellement fine peut avoir un collider simplifié ; un trigger d’embarquement doit être assez accessible sans bloquer le passage. Les ombres, particules et reflets ne doivent pas ajouter de collision par défaut.

Pour un vrai monde partagé, le serveur devrait décider réservation/propriété et effets communs. Les appels locaux existants ne constituent pas ce protocole.

## Cas de vérification

Traverser une frontière de secteur à pied et en véhicule ; marcher sur un pont au-dessus du sol ; embarquer et sortir pendant une rotation ; heurter de biais deux véhicules ; freiner près d’un quai ; graffer au changement de secteur ; rejoindre un ami près d’un obstacle. Tester aussi un chargement manquant : l’absence de support doit mener à une attente ou reprise maîtrisée, pas à une chute infinie.
