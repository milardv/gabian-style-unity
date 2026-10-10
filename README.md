# Gabian Style — Unity Web
Projet séparé du jeu JavaScript existant. Unity 6000.6.5f1, URP, WebGL2/WebAssembly, géodata ouvertes externes, interface et commandes françaises.

Après préparation des données et génération du build : `npm start`, puis http://localhost:4184.

- [Build, données et hébergement](Docs/build-hebergement.md)
- [Fonctions portées et limites](Docs/etat-portage.md)
- [Sources, licences et compatibilité](Docs/licences-sources.md)
- [Mesures et tests](Docs/validation.md)

Gabian : flèches/ZQSD, +/- vitesse, Espace planer, Maj accélération, N nitro, C cri, V vue, R reprise. Scooter et voilier : choisir le véhicule dans les commandes ; flèches pour conduite/bordage, mistral réglable. La version Unity est une prévisualisation ; gabian-style.fr n'est pas remplacé.

Dans les commandes, « Aller directement à » permet de rejoindre Vieux-Port, Calanques, Frioul, Corniche et Vélodrome. Le décor se charge avant la reprise ; le véhicule est conservé si un sol ou une mise à l’eau proche est disponible, sinon le trajet reprend en gabian.


Piéton : choisir **Piéton en maillot OM** dans « Ta balade ». ↑/Z marche, ←/→ tourne, Maj court, Espace saute ; G maintenu graffe un mur à moins de 3,5 m. Le panneau propose cinq couleurs et un bouton tactile de bombe. Les 128 dernières traces sont conservées localement. Le maillot fourni suit les animations du modèle CC0 de Quaternius. Chapelle au Panier et pont au Vallon des Auffes : modèles communautaires intégrés et simplifiés, crédits dans le jeu et Docs/licences-sources.md.

Graffitis : maintenir G ou « Graffer » pour lever le bras droit et peindre avec la bombe. Glisser sur le décor avec la souris ou un doigt pour viser le centre de l’écran ; sur mobile, un autre doigt peut maintenir « Graffer ». V change de point de vue.

Trottinettes TIER : emplacements issus des rues IGN BD TOPO (autoroutes et ferries exclus), chargés à proximité en nombre limité. À pied, approche une trottinette et utilise E ou le bouton Monter. Même physique que le scooter : accélération, freinage, direction, dérapage, nitro et bosses. E / Descendre remet le personnage à pied et garde la trottinette sur place durant la session.

Roue arrière en TIER : accélère, puis maintiens Espace ou le bouton « Roue arrière ». La commande déplace le poids vers l’arrière ; accélération et gravité déterminent l’angle. Relâche pour reporter le poids vers l’avant, ou freine pour retomber. Tirer trop longtemps provoque une chute (R / Repartir). La direction perd son efficacité quand la roue avant quitte le sol.

Réglage TIER : relâcher Espace / « Roue arrière » déclenche immédiatement une assistance de retour vers l’avant, même en accélérant. Direction renforcée de 25 %, réaction de la direction, de l’accélérateur et du frein accélérée de 80 %.
