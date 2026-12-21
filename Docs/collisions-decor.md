# Collisions du décor

Les collisions ne dépendent plus du véhicule sélectionné, de la présence d'une étiquette `FlightObstacle`, ni de l'activation d'un MeshRenderer utilisé pour l'instanciation.

- Arbres : capsules toujours actives, pour les piétons, le gabian et les véhicules.
- Gabian : balayage sphérique sur tous les colliders solides ; les objets instanciés restent solides même avec leur renderer individuel désactivé.
- Voiture, Vespa, TIER et trafic : contrôle du décor sur le déplacement normal, et pas seulement après une impulsion entre véhicules. Balayage d'une boîte sur la trajectoire ; conservation du solveur des chocs entre véhicules.
- Bateaux à moteur et voiliers, pilotés ou en navigation ambiante : contrôle du décor à partir de l'enveloppe du modèle. Le support reste au-dessus du niveau de l'eau pour éviter les contacts avec le terrain marin de repli.
- Avion : arrêt à la dernière position avant un obstacle détecté par balayage.
- Personnage : collisions et récupération des chevauchements activées au placement, obstacles contrôlés aussi pendant la marche sur un navire. Les passants décoratifs de la plage ont une capsule solide.

Le sol praticable, les rampes, les ponts et les tunnels restent accessibles : les normales des surfaces de support sont distinguées des murs. Le grand plan d'eau de repli reste ignoré par le piéton dans le solveur physique, l'accès à l'eau étant contrôlé par `Driveable`. Les triggers restent réservés aux interactions.

Requêtes non allouantes sur les déplacements courants ; repli sur une requête complète seulement si le tampon de contacts est saturé. Pas de synchronisation globale des transforms à chaque image.

Version Web compilée. Aucun test automatique ni parcours en jeu exécuté, conformément à la demande précédente de l'utilisateur. Les contacts restent à vérifier manuellement dans chaque mode.
