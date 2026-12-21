# Avion Saint-Exupéry

Modèle fourni : `ExternalModels/lockheed-p-38-lightning.zip`, P-38 Lightning. Conversion reproductible : `Tools/prepare-aircraft-model.py` (Blender bpy), puis `AircraftBaker.Bake()` dans Unity. Préfab chargé au choix de l’avion, conservé sur place après la sortie du pilote. 37 609 triangles, textures de 512 à 1024 pixels avec mipmaps ; pièces mobiles séparées et 21 matériaux distincts.

## Pilotage

Choisir **Avion Saint-Exupéry** charge Borély et place le pilote dans le cockpit, à l’arrêt sur la ligne droite en herbe orientée vers le nord-ouest. Gaz à zéro, moteur au ralenti, train sorti et volets à 50 %. Mettre les gaz à fond puis cabrer vers 175 km/h. Flèches/ZQSD : cabrer, piquer et incliner ; **+/−** : gaz ; **G** : train ; **F** : volets (rentrés, manœuvre, atterrissage) ; **Espace** : frein au sol ; **V** : cockpit / poursuite. Sur téléphone, glisser sur le décor : gauche/droite pour incliner, haut/bas pour cabrer/piquer. Relâcher remet les commandes au neutre. Les gaz, le train, les volets et le frein sont accessibles directement ; en paysage, les commandes restent visibles en dehors du panneau de réglages.

Approche vers 190 km/h sur un terrain plat, large et dégagé. Sortir le train sous 280 km/h, les volets sous 240 km/h, réduire les gaz et arrondir doucement. Le toucher exige le train sorti, peu d’inclinaison et une descente inférieure à 5 m/s. Les obstacles et l’eau font échouer l’atterrissage. Après le toucher, couper les gaz, freiner puis **E** pour descendre. Approcher de l’avion et **E** pour remonter ; remettre les volets en position manœuvre et les gaz, rouler puis cabrer vers 180 km/h. **R** replace l’avion à l’arrêt à Borély après accident.

Les hélices tournent en sens opposés. Volets, ailerons, profondeur, dérives, roues, train et verrière sont animés. La verrière s’ouvre quand le pilote descend.

## Références et adaptation

- [National Museum of the US Air Force, fiche P-38L](https://www.nationalmuseum.af.mil/Visit/Museum-Exhibits/Fact-Sheets/Display/Article/196280/AFmuseum/lockheed-p-38l-lightning/) : envergure 52 pieds, masse chargée 17 500 livres, deux moteurs de 1 475 hp. Échelle retenue : 15,85 m ; masse 7 940 kg ; puissance totale arrondie à 2,2 MW.
- [Pilot Operating Instructions, reproduction du manuel original](https://www.scribd.com/doc/220399848/Pilots-Manual-for-Lockheed-P-38-Lightning), pages 6–9 : décollage après accélération, hélices contrarotatives, décrochage plus lent avec volets, limitations du train et des volets, approche et arrondi. Les limites de sortie retenues arrondissent 175 mph et 150 mph.

Physique assistée pour le jeu : poussée liée à la puissance et à la vitesse, densité variable avec l’altitude, traînée quadratique et induite, traînée du train/volets, virage incliné, gravité en montée et perte de sustentation sous la vitesse de décrochage. Le trim longitudinal est automatique ; les seuils de décrochage (49 à 36 m/s), surface effective (30,43 m²), temps de réponse et tolérances au toucher sont des réglages de jeu. Pas de simulation complète des moteurs, carburant ou compressibilité.

## Départ à Borély

Position locale : x=928,56 m, z=4481,85 m ; cap −0,353198 rad. Choisie sur l’orthophoto AMP 2022 : environ 385 m de ligne droite devant le nez, sol IGN de 4,51 à 2,77 m, sans bâtiment sur l’axe. Le terrain réel reste utilisé, sans aplatir la ville. Le [gestionnaire de Borély](https://www.hippodromesmarseille.fr/fr/hippodromes/borely/presentation) décrit une piste de galop en gazon de 1 600 m. Le départ aérien est un aménagement de jeu, pas une désignation de l’hippodrome comme aérodrome actuel.
