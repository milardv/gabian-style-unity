# 06 — Physique des véhicules : réalisme perceptible et limites

[Sommaire](README.md) · [Interactions](07-interactions-collisions.md).

## Socle commun

Les états locaux utilisent mètres, secondes et principalement radians ; certains rigs et paramètres marins utilisent des degrés. La vitesse multijoueur est envoyée en km/h puis reconvertie. Toute nouvelle force doit respecter ces unités.

Le joueur est intégré dans `GabianGame.Update` par un accumulateur à **1/60 s** ; le delta ajouté est plafonné à 0,1 s. La vie ambiante utilise ses propres pas d’Update plafonnés. Ce dispositif stabilise la conduite, sans rendre toutes les simulations synchrones ou déterministes entre machines.

Le projet emploie des modèles physiques spécifiques, combinés à des requêtes PhysX. Ajouter un Rigidbody dynamique sur un véhicule déjà piloté par son état peut créer deux autorités contradictoires.

## Règles actuelles

| Mode | Règles réellement présentes | Limites |
|---|---|---|
| Gabian | portance/traînée, inclinaison, poussée, plané, décrochage, gravité | paramètres illustratifs ; nitro et boost de jeu, pas mesures biologiques |
| Scooter / TIER | accélération, freinage, résistance, pente, direction dépendant de la vitesse, inclinaison, glissade, appuis avant/arrière, saut et réception | assistance sur petits défauts et nitro ; caractéristiques TIER réelles non reproduites |
| TIER roue arrière | transfert de poids, angle/retour amorti, perte de direction et chute | modèle dédié, sans dynamique complète du corps du pilote |
| Mustang | modèle vélo de direction, adhérence bornée, forces longitudinales/latérales, puissance, traînée, gravité sur pente, quatre appuis, frein à main | paramètres de jeu, pas suspension multibras ou moteur historique calibrés |
| Voilier | vent apparent, polaire simplifiée, zone sans propulsion près du vent, réglage des voiles, dérive, traînée et gouvernail | pas de CFD, de houle mesurée ou de gréement physique complet |
| Bateau moteur | inertie selon longueur, traînée quadratique, marche arrière, autorité de direction, déjaugeage, trim/relevage et ventilation simulée | vitesse cible et réponses simplifiées ; pas de poussée hydrostatique distribuée ou bathymétrie |
| Avion | densité avec altitude, poussée selon puissance/vitesse, traînée, virage incliné, décrochage, train/volets, conditions d’atterrissage | vol assisté ; coefficients et réponses longitudinales simplifiés |

Sources : `FlightModel.cs`, `VehicleModels.cs`, `TierWheelie.cs`, `CarPhysics.cs`, `MotorBoatPhysics.cs`, `AircraftPhysics.cs`. Voir [bateaux moteur](../bateaux-moteur.md) et [avion](../avion-saint-exupery.md).

## Équations utiles pour raisonner

- Inertie : `accélération = somme des forces / masse` ; relâcher les gaz ne doit pas arrêter instantanément.
- Traînée : `F ≈ 0,5 × densité × Cd × surface × vitesse²`.
- Virage au sol : `taux de lacet ≈ vitesse / empattement × tan(direction)` ; borner l’accélération latérale selon l’adhérence.
- Inclinaison d’un deux-roues : `tan(angle) ≈ accélération latérale / g`.
- Vol : `portance ≈ 0,5 × densité × vitesse² × surface alaire × Cl` ; vitesse insuffisante implique perte de portance.
- Voile : calculer le vent apparent comme différence entre vent et vitesse du bateau, puis appliquer une efficacité selon son angle.

Ces relations expliquent les modèles. Elles ne suffisent pas à certifier leurs paramètres ni à reproduire un véhicule réel.

## Garder une conduite crédible

Priorité aux distances d’arrêt, rayons de virage, reprise sur pente, temps d’accélération, inertie et contact visible. Une limite de vitesse plausible ne compense pas un arrêt instantané ou une roue qui traverse le sol. Séparer les réglages de jeu (nitro, aide au retour, stabilité) des paramètres censés décrire le véhicule.

Pour calibrer, fixer une surface plane et une pente connues, noter masse/empattement, mesurer 0→v, freinage depuis v, cercle à vitesse constante, saut/réception et contact quai/coque. Comparer des pas de 1/60 et 1/120 s et des rendus à 30/60 FPS. Ce protocole est proposé ; il n’a pas été exécuté pour cette documentation.

Pour le marin, garder distincts niveau de contact, effet visuel des vagues et flottaison. Pour l’aérien, tester décollage, décrochage et atterrissage sans confondre succès du build et validité des trajectoires.
