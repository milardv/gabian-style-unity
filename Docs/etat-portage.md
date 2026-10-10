# Analyse et étapes de portage
Source : ../gabian-style, inspectée le 9 octobre 2026. Le dépôt source et la production ne sont pas modifiés.

## Jeu existant
Babylon/Three en JavaScript, Node 24, backend Marseille. Physiques séparées pour gabian, scooter et voilier ; missions par API, colis balistique, visites persistées en localStorage, scènes de plage/Corniche/Vélodrome, mini-cartes, PWA et cache borné. Les fichiers public/flight/physics.js, scooter-physics.js, sailboat-physics.js, bird.js, buildings.js et measured-roofs.js constituent les références.

## Implémentation Unity
- Projet séparé URP : 6000.6.5f1, version stable publiée le 8 octobre 2026 ; module Web installé. Unity 6.3 LTS reste une alternative pour figer la production ; ne pas rétrograder ce projet créé en 6.6 sans conversion validée.
- Gabian original procédural articulé ; port physique à pas fixe 60 Hz, ailes, plané, vitesse, cri synthétique, nitro, collisions/reprise. Caméra suit cap et inclinaison, première personne possible.
- Scooter et règles du voilier repris du jeu web : port des règles d'accélération, direction amortie, inclinaison, glisse, sauts, vent apparent, polaire, trim, gîte/bôme/voile, mistral 0–200 km/h. La recherche locale de mise à l'eau reprend le principe des anneaux de 20 m et contrôle l'empreinte de coque.
- Voilier communautaire CC BY 4.0 de Ship Builder 9000 intégré : coque 6 m, 10 699 triangles, trois voiles écrues déformables, bôme/pic articulés, écoute/barre animées, caméra adaptée. Physique du voilier conservée.
- Terrain mesuré et photo non rééclairée. Bâtiments convertis par les fonctions existantes buildings.js/measured-roofs.js, triangulation des cours conservée. Le sol de la physique reste le MNT ; le MNS sert au gabian/toitures. Conversion séparée hors Assets pour ne pas embarquer 741 Mo dans le téléchargement initial.
- Chargement séquentiel par secteurs : 12 secteurs/3 détaillés ordinateur, 8/1 sur mobile. Grilles 33² de repli, 257² détaillées ; 512/2048 px ; remplacement atomique avec libération des textures/maillages/matériaux, jupes de raccord. Les bordures restent des murs verticaux, elles ne déplacent pas le littoral.
- Visites IGN, 100 points/lieu, sauvegarde PlayerPrefs. Missions de sardine vers des lieux nommés, 250 points à proximité. Interface française, contrôles repliables, carte, collision, tactile, plein écran si autorisé, accueil animé original, cache navigateur borné.
- Ambiance originale : souffle marin synthétique, habitants de plage, fumigènes bleus pour un match fictif au Vélodrome. Pas de nom/écusson de club utilisé.

## Limites explicites et validation à compléter
- Le modèle de gabian est celui du jeu reconstruit dans Unity, pas un modèle communautaire photoréaliste. Pas de maquette de toute Marseille photogrammétrique ouverte vérifiée ; une Maison diamantée CC-BY-4.0 est téléchargée pour calibration ultérieure. Les façades restent générées.
- Données MNT réduites à 257² pour la physique Unity : précision de la grille source 513² non conservée intégralement à l'exécution. Orthophotos 2022, pas une image actuelle de la ville.
- Bâtiments disponibles dans le cache local sur 60 des 236 secteurs (93 fichiers de bâtiments en cache, dont 33 hors de cette emprise) ; terrain et photo sur 236. Hors secteur chargé, le gabian suspend la translation sur terre le temps du chargement ; ce n'est pas encore un streaming de production avec prévision de trajectoire.
- Le scooter utilise le MNT et n'a pas encore le raccord aux enveloppes des routes/ponts du moteur web. La reconnaissance de l'eau s'appuie sur MNT bas + emprise maritime, pas une classification IGN dédiée : ports/digues/plages doivent être vérifiés.
- Les missions ne reprennent pas encore le colis balistique ni les adresses de l'API. Les visites Unity sont séparées de celles du jeu web et aucune migration localStorage n'est activée.
- Les plongeurs Corniche, l'ensemble des scènes/sounds du jeu web, le trafic maritime et les versions détaillées des véhicules restent à porter. Pas de serveur de scores/Analytics ajouté.
- Aucun téléphone physique connecté : les tests de viewport/tactile Chromium sont de l'émulation ; ni Safari réel ni chauffe/autonomie mobile ne sont validés. WebGL2/WebAssembly, mémoire et audio soumis aux limitations du navigateur ; première activation audio par un geste utilisateur.
- Cache PWA opportuniste, quota/effacement décidé par le navigateur. La carte hors cache et le jeu complet ne sont pas garantis hors ligne.
- Étapes 1 et 2 : prototype et streaming implémentés, mesures consignées dans validation.md. Étape 3 : véhicules initiaux implémentés, écarts ci-dessus à terminer avant remplacement. Étape 4 : serveur de prévisualisation et build ; production maintenue.

## Accès direct aux secteurs
Sélecteur dans les commandes : Vieux-Port, Calanques, Frioul, Corniche et Vélodrome. Positions reprises de public/flight/app.js du jeu web, converties avec la même origine géographique. Chargement de la destination avant reprise, mouvements suspendus, caméra repositionnée, récupération d’une arrivée sûre selon le véhicule et retour en gabian si nécessaire. Une erreur de chargement restaure la position précédente ; aucune remise à zéro des récompenses.

## Piéton et modèles communautaires
Piéton CC0 Quaternius équipé de la texture du maillot OM fourni : déplacement au sol, course, saut, clips squelettiques Idle/Walk/Run/Jump, caméra suiveuse, clavier et boutons tactiles. Vêtement remaillé sur le corps pour éviter les pénétrations ; panneaux d’origine conservés dans l’asset importé. Façades/terrain chargés possèdent des colliders uniquement en mode piéton. Eau interdite au piéton ; aucun intérieur ni système d’escalade.

Graffiti : bombe à 3,5 m sur une surface verticale détectée par raycast ; cinq couleurs, traces rondes de 36 cm, 128 traces maximum, sauvegarde locale via PlayerPrefs. Pas de texte libre ni de partage en ligne. Les traces peuvent rester seules si leur secteur est déchargé, jusqu’à son retour.

Chapelle de la Vieille Charité : scan fourni redressé, largeur 24 m, sol calé au MNT, géométrie de substitution dans l’emprise centrale pour éviter les doublons. Pont du Vallon des Auffes : interprétation IA fournie, largeur approximative 34 m, hauteur recalée sur MNT/MNS ; aucune fidélité photogrammétrique revendiquée. Les positions sont issues des repères déjà présents dans les données du jeu. Licences/crédits détaillés dans licences-sources.md et le jeu.

### Livraison : destination et rayon lumineux (10 octobre 2026)

- La mini-carte affiche la destination et sa distance pendant toute la mission, même réduite.
- Libellés issus des lieux et de la voirie IGN préparée : lieu, rue nommée proche à moins de 150 m lorsqu'elle existe, Marseille. Aucun numéro de rue inventé.
- `python3 Tools/prepare-delivery-targets.py` régénère `Resources/DeliveryTargets.json` après une actualisation du relief, des lieux ou de `streets.json`.
- Rayon doré vertical de 2 600 m, indépendant du chargement des secteurs, largeur ajustée à la distance ; base issue du relief IGN puis ajustée au terrain chargé. Retiré à la livraison, déplacé si une nouvelle mission remplace la précédente.
- Build web généré sans tests ni validation visuelle, conformément à la consigne.


### Heure, soleil et lampadaires (10 octobre 2026)

- Réglage de 00:00 à 23:55 dans les commandes, conservé localement. Journée d’été fixe (21 juin), heure civile UTC+2 ; position solaire approchée NOAA à 43,29648° N / 5,36978° E. Le réglage fonctionne aussi en pause.
- Soleil et ombres de géométrie dynamiques, palette de crépuscule, ciel nocturne avec étoiles et lune décorative, éclairage ambiant et mer adaptés. Une lumière lunaire d’ambiance remplace le soleil sous l’horizon ; ce n’est pas une éphéméride lunaire.
- Orthophotos inchangées : leurs ombres photographiques ne peuvent pas être déplacées ; de nouvelles ombres se superposent sur la géométrie proche (distance d’ombres 200 m). Sol et toits reçoivent maintenant l’éclairage, façades et toits projettent les ombres.
- Modèle `ExternalModels/lampadaire.zip` importé en FBX, pied et luminaire calés depuis leurs bounds mesurés, taille normalisée à 6,50 m. Source préservée ; rapport `ExternalModels/lampadaire-import.txt`.
- 10 777 emplacements de décor générés sur les côtés des routes IGN, tous les 45 m environ, côtés alternés. Ni relevé réel de mobilier ni lampadaires ajoutés dans les Calanques sans route. Eau, toit et forte pente exclus au chargement.
- Budget borné : 384 halos / 48 modèles proches sur ordinateur, 192 / 24 sur mobile. Chargement dans les secteurs de terrain disponibles ; les points lumineux éloignés remplacent le modèle complet. 4 spots proches (2 mobile), sans ombres de spots ; halos chauds au sol pour les autres modèles proches.
- Allumage progressif au crépuscule selon la hauteur solaire ; extinction après le lever. `python3 Tools/prepare-street-lamps.py` régénère les emplacements après un changement de voirie.
- Build web généré sans tests ni vérification du rendu ou des performances en jeu, conformément à la consigne.
- Sources techniques : https://gml.noaa.gov/grad/solcalc/solareqns.PDF et https://docs.unity3d.com/6000.0/Documentation/Manual/urp/lighting/light-limits-in-urp.html .


### Éclairage renforcé et façades habitées (10 octobre 2026)

- Spots de rue : intensité 85 au lieu de 3,2, portée 36 m ; 8 spots proches (4 mobile), sélection dans un rayon horizontal de 180 m. Ils restent actifs lorsque le gabian vole au-dessus des rues. Limite URP portée à 8 lumières par objet ; pas d’ombres supplémentaires de spots.
- Halos de chaussée plus larges (rayon 14 m) et plus lumineux, indépendants de la présence du modèle proche : jusqu’à 128 halos au sol (64 mobile), dans un rayon de 450 m. Les ampoules éloignées restent visibles.
- Façades générées par shader : enduit nuancé, grain, pierres, encadrements, fenêtres hautes, croisillons, volets verts / bleus et appuis. Dimensions des motifs : travée 3,4 m, étage 3,2 m, selon les UV existants des murs. Réduction des détails fins à distance.
- Fenêtres nocturnes : émission chaude, variations de teinte et rideaux, appartements allumés ou éteints de manière déterministe ; chaleur sur les encadrements. Transition liée à l’heure, sans clignotement aléatoire. Effet visuel de pièces habitées, sans simulation d’éclairage intérieur ni lumière physique émise par chaque fenêtre.
- Les motifs de façade sont une création procédurale originale, pas des façades photographiées ou relevées. Toitures et orthophotos inchangées ; les monuments communautaires et les ornements ne reçoivent pas ces fenêtres générées.
- Build web généré sans tests de jeu ni validation visuelle, conformément à la consigne.

### Vespa et végétation (10 octobre 2026)

Le FBX Vespa fourni remplace le scooter procédural. Conduite, freinage, inclinaison, nitro et sauts utilisent `VehicleModels.Scooter` existant. Pilote assis avec ajustement des bras au guidon et jambes au repose-pied. Depuis la marche : bouton contextuel à gauche ou E pour monter/descendre ; le véhicule reste à son dernier emplacement. TIER conserve sa flotte et sa physique. 3 541 candidats de stationnement sur voirie IGN, côté opposé aux TIER ; seulement 10 Vespas proches sur ordinateur, 5 sur mobile. Ce ne sont pas des positions réelles.

Deux arbres importés du FBX utilisateur : 207 769 positions estimées, pas un inventaire d’arbres. Détection du vert sur orthophotos et hauteur du sursol LiDAR (2,7 à 24 m), exclusion des empreintes de bâtiments et chaussées ; silhouettes et espèces génériques, arbres secs ou en ombre profonde possiblement manquants. Hauteur visuelle entre 4 et 18 m. Données par secteur, maximum 900 arbres dans un rayon de 1 km sur ordinateur / 350 dans 650 m sur mobile. Création progressive limitée à 40 par seconde ; ombres natives, collisions des troncs à pied. Génération : `python3 Tools/prepare-vespa-stations.py` et `python3 Tools/prepare-vegetation.py`.

Aucun test exécuté, conformément à la préférence donnée ; compilation et génération du build web uniquement.

### Collisions du gabian et obstacles invisibles

La collision de vol utilisait le MNS LiDAR interpolé et une marge verticale de 1,2 m : végétation absente, bâtiments non chargés, tabliers de ponts et interpolation grossière pouvaient arrêter le gabian dans un espace visuellement libre. Ce MNS est conservé pour les données géographiques et les hauteurs de mise en place, mais n’est plus utilisé comme volume de collision de vol.

Le gabian utilise désormais un balayage sphérique de son trajet à chaque pas de vol (rayon du corps 45 cm), uniquement contre les maillages actifs et affichés : terrain, bâtiments, arbres chargés, pont, chapelle et mer. Les arbres non affichés ne bloquent plus ; les ouvertures suivent la géométrie du modèle. Les colliders non convexes correspondent aux meshes rendus, sans boîte englobante ni enveloppe de sursol. Les colliders du décor restent actifs quel que soit le véhicule. Le balayage couvre le trajet entier, y compris en nitro, puis arrête immédiatement la simulation sur le premier obstacle. Le message indique le type de surface touchée. Aucun test exécuté ; compilation et nouveau build web uniquement.

### Mustang et circulation fictive (10 octobre 2026)

Modèle de Mustang décapotable fourni, OBJ conservé dans l’archive ; conversion en FBX avec textures URP, vitres transparentes et quatre roues réellement séparées. 111 817 triangles d’origine, environ 32 000 pour le joueur et 8 000 pour le trafic. Dimensions normalisées à 4,60 × 1,81 × 1,23 m ; empattement mesuré dans le modèle 2,71 m et voie 1,55 m, utilisés dans la direction et les points d’appui. Ce sont des dimensions du modèle et des réglages de jeu, pas une certification constructeur.

Mode Mustang disponible dans le sélecteur. Mise en place sur une route chargée de largeur suffisante. ↑ accélère, ↓ freine puis passe en marche arrière après 0,65 s à basse vitesse, ←/→ braquent, Maj / bouton tactile actionne le frein à main ; E / bouton pour descendre après ralentissement. La voiture reste garée ; à pied, on peut remonter à proximité. Caméra extérieure et vue conducteur avec orientation souris/tactile. Roues tournantes et braquage différencié selon le rayon de virage.

Physique spécifique : masse de jeu 1 450 kg, puissance motrice limitée, traînée, résistance au roulement et pente ; modèle de direction à deux essieux, vitesse de lacet limitée par l’adhérence, glisse latérale et frein à main, cercle d’adhérence, quatre points d’appui et suspension amortie, gravité lors d’un décollement. Collisions de carrosserie balayées contre les obstacles affichés et les véhicules du trafic, sans utiliser le MNS comme volume solide. Approximation de conduite de jeu, pas un solveur pneumatique ou de chocs complet.

Trafic local fictif : Mustang, Vespa et TIER, tous avec conducteur animé et mains aux commandes. Graphe généré depuis 6 459 tronçons et 5 507 nœuds IGN BD TOPO ; chaussées seulement, sans ferries ni autoroutes. Les voitures utilisent les routes d’au moins 4,6 m. Circulation à droite, suivi du réseau, choix des branches, ralentissement en courbe, distance de suivi, réservation des carrefours pour limiter les conflits et freinage devant le joueur ou un obstacle. Le sens unique, les feux, priorités et limitations réels ne sont pas disponibles dans les données préparées : ils ne sont pas reproduits. Pas de trafic connecté à un service réel.

Maximum 36 véhicules dans 750 m sur ordinateur et 15 dans 430 m sur mobile ; suppression des acteurs éloignés et recyclage des acteurs bloqués hors champ. Conducteur partagé sans contrôleur du joueur ni chargement/réplication des graffitis sauvegardés. Vespa de trafic allégée à 6 999 triangles ; scènes et progression existantes conservées. Génération du graphe : `python3 Tools/prepare-traffic-roads.py`. Préparation des modèles : `Tools/prepare-mustang.py`, `Tools/prepare-mustang-textures.py`, `Tools/prepare-vespa-traffic.py`, puis `MustangBaker.Bake()` dans Unity. Aucun test exécuté, conformément à la préférence donnée ; compilation et version web seulement.

### Impacts entre véhicules (10 octobre 2026)

La physique de conduite reste pilotée par les contrôleurs existants. `VehicleImpacts` ajoute un solveur horizontal partagé après leur mise à jour : volumes orientés, parcours subdivisé (12 cm maximum par véhicule, jusqu’à 96 subdivisions), séparation des contacts, impulsions linéaires et rotation selon le point d’impact. Les masses approximatives sont 1 450 kg pour la Mustang, 200 kg pour une Vespa avec conducteur (115 kg garée), 100 kg pour une TIER avec conducteur (25 kg garée). Restitution 0,12 et friction de contact 0,45. Les différences d’altitude empêchent les collisions entre routes superposées.

La Mustang, les scooters et trottinettes du joueur, la circulation et les véhicules garés partagent les contacts. Les chocs transfèrent du mouvement, provoquent un glissement et une rotation ; la vitesse du joueur est modifiée au lieu de figer la partie. Les conducteurs touchés suspendent brièvement leur guidage puis retrouvent progressivement leur voie. Les nouvelles positions des véhicules garés sont conservées dans la session par la flotte. Les poussées sont freinées par le sol et bloquées par les obstacles fixes visibles et les limites de terrain chargé. Les téléportations, changements de contrôleur et pauses ne génèrent pas d’impulsion.

Limites : modèle de jeu horizontal, sans déformation des carrosseries, dégâts ni chute/ragdoll des conducteurs. Aucun test automatisé, Play Mode ou navigateur exécuté, à la demande du joueur ; uniquement compilation et génération web.
