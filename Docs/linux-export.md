# Gabian Style — Linux natif

L’application Linux x86_64 embarque le décor. Le jeu solo fonctionne sans serveur ni téléchargement de quartier. Internet est nécessaire pour les salons multijoueurs, compatibles avec le site web.

## Chargement et mémoire

- Les 236 secteurs en qualité lointaine sont chargés au démarrage : le relief reste visible dans toute la carte.
- Huit secteurs proches sont affichés en détail. Quatre secteurs supplémentaires sont anticipés dans le sens du déplacement (six secondes d’avance, jusqu’à 1 500 m).
- Les quartiers récents sont conservés : 40 secteurs détaillés à partir de 16 Go de RAM, 24 à partir de 8 Go, 12 en dessous. Les retours utilisent ces objets et ressources déjà chargés.
- Reliefs, bâtiments, normales, matériaux et collisions sont préparés dans Unity avant l’export. Les photos sont stockées en DXT1 avec mipmaps, au lieu d’être décodées depuis des JPEG pendant la partie.
- Les shaders et matériaux communs sont regroupés dans un bundle partagé, pour éviter leur duplication entre quartiers. Les bundles locaux utilisent LZ4 et `AssetBundle.LoadFromFileAsync`. Les copies CPU des meshes de rendu sont libérées après activation de leurs collisions.

Un chargement initial reste nécessaire. Un déplacement instantané vers un quartier encore absent du cache nécessite une lecture disque ; la qualité lointaine reste disponible. La fluidité dépend du processeur, du GPU et du disque.

## Lancement

Extraire toute l’archive puis lancer `Jouer.sh` (ou `GabianStyle.x86_64`). Conserver le dossier `GabianStyle_Data`, `UnityPlayer.so` et les bibliothèques à côté de l’exécutable. `Jouer.sh` utilise OpenGL Core ; les pilotes graphiques de la machine doivent le prendre en charge.

Entrée démarre la balade. Flèches / ZQSD pilotent ; F1 ouvre les commandes et le choix du véhicule ou de la destination. V change de vue, R replace le véhicule, E permet de monter/descendre, N active la nitro. À pied, Maj court, Espace saute et G graffe ; maintenir le clic droit et déplacer la souris permet de viser. Les commandes propres à l’avion et aux bateaux apparaissent dans le panneau.

« À plusieurs » crée ou rejoint les mêmes salons de huit joueurs que le site. Le QR code et le lien invitent un ami depuis son navigateur ; un autre joueur Linux peut saisir le code. Les limites du premier multijoueur sont décrites dans `multijoueur.md`.

## Reproduire l’export

Le projet requiert Unity 6000.6.5f1 avec Linux Build Support et les données `ExternalData/Marseille`. `GabianLinuxBuild.PrepareTerrain()` prépare les bundles, puis `GabianLinuxBuild.Build()` exporte la scène existante sans la régénérer. Les fichiers générés sont dans `Builds/` et `Assets/Gabian/Generated/NativeTerrain/`.

Le probe du véritable exécutable s’active uniquement avec `--gabian-verify dossier` : il mesure le démarrage, un trajet froid puis un retour en cache, vérifie les véhicules et les connexions, et capture le rendu. Les résultats mesurés sont archivés dans `linux-export-results.json`.

Sources techniques : [compression des bundles Unity](https://docs.unity3d.com/6000.0/Documentation/Manual/assetbundles-compression-format.html), [chargement local asynchrone](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AssetBundle.LoadFromFileAsync.html), [collisions préparées à la compilation](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings-bakeCollisionMeshes.html). QR : [Net.Codecrete.QrCodeGenerator 2.1.0](https://github.com/manuelbl/QrCodeGenerator/tree/v2.1.0), MIT ; le DLL .NET Standard 2.0 est embarqué.

## Validation du 12 octobre 2026

Le véritable exécutable a été lancé à 1280 × 720 sur Intel Iris Xe, sous OpenGL Core. Les 236 secteurs sont disponibles ; le retour dans une zone du cache a pris environ 16 ms sans nouveau chargement de quartier (trajet absent du cache : 617 ms). Le chargement du décor après ouverture de la scène a pris 2,17 s ; ce chiffre exclut le démarrage du moteur Unity. La mémoire allouée mesurée est de 585 Mo et le 95e percentile des durées de frame est de 24,4 ms sur ce scénario, pas une garantie pour toutes les machines.

Le piéton et le départ avion à Borély, les commandes natives, la réception d’un autre joueur par le relais public et le QR code ont été vérifiés. Le même exécutable fonctionne dans un espace réseau isolé (`unshare -Urn`) : décor, déplacements et véhicules sans erreur de gameplay ; le multijoueur reste indisponible sans Internet. Les 55 tests EditMode passent. Les preuves figurent dans `linux-export-results.json`, `linux-tests.json` et `validation/linux/`.

Après changement des données géographiques ou des générateurs de géométrie, supprimer le dossier généré `Assets/Gabian/Generated/NativeTerrain` depuis la fenêtre Project de Unity, puis refaire la préparation. Les bundles existants ne recalculent pas automatiquement les données sources modifiées.

## Build du 14 novembre 2026 — bâtiments d'après photo

- 2 quai du Port et hôtel de ville (`Resources/PhotoBuildings`, source `../vieux-port-3d`) remplacent leur volume IGN ; relief des façades, sols PBR, orthophoto 22 cm du secteur 16872-12003 et goéland animé sont embarqués.
- Le matériau `Facades.mat` et ses textures sont dans le bundle partagé : les secteurs cuits utilisent le matériau de l'asset, pas celui réglé à l'exécution.
- Après ajout ou modification d'un bâtiment : supprimer les quatre fichiers `<secteur>-near/-far` du secteur concerné dans `Generated/NativeTerrain`, puis `PrepareTerrain()` et `Build()`.
- La fonction ScreenSpaceAmbientOcclusion de `PC_Renderer` doit être active au moment du build, sinon ses ressources sont retirées et le joueur affiche un écran noir.
- Contrôle : `GabianStyle.x86_64 --gabian-verify <dossier> --gabian-capture "x,z,altitude,cap;…"` place le goéland, capture `vue-N.png` et quitte, sans réseau. Résultat du jour : 236 secteurs, 516 Mo, 53 à 59 images/s sur Intel Iris Xe, aucune erreur ; captures dans `validation/linux/vieux-port-photo-buildings.jpg`, puis `-build3.jpg` après correction des façades du Quai du Port (photo Panoramax visible). Ce contrôle ne remplace pas une session de jeu.


## Build du 14 novembre 2026 (soir) — quartier, mobilier, 42-66

- Embarqués : 196 bâtiments photo (`QuaiDuPort002`, `HotelDeVille`, `QuaiDuPort42_66` et 193 `Q_*` texturés depuis
  Panoramax), mobilier et marquages (`MobilierVieuxPort`). Secteurs régénérés : 16871-12004, 16872-12003,
  16872-12004, 16873-12003, 16873-12004.
- Corrigés en route : marquages et bordures en éclats blancs et traits noirs (faces doublées aux normales nulles ;
  normales désormais explicites) ; 42-66 masqué par le volume générique, qui déborde de 2 à 3 m de l'emprise
  BD TOPO (marge de coupe par bâtiment, `PhotoBuilding.marge`, 4 m pour cet îlot isolé, 1,5 m ailleurs).
- Contrôle : `--gabian-capture` sur six vues (quai du Port, Belges, Rive-Neuve, République, hôtel de ville) :
  236 secteurs, 597 Mo, 57 à 59 images/s sur Intel Iris Xe, aucune erreur. Planche :
  `Docs/validation/linux/vieux-port-quartier-build4.jpg`. Pas de session de jeu.
- Éclairage : les bâtiments photo utilisent `Gabian/PhotoFacade` (même modèle que `MarseilleFacade` : jour uniforme,
  soleil de 0,70 à 1,22) au lieu de URP Lit, qui les assombrissait à contre-jour. Planche après correction :
  `Docs/validation/linux/vieux-port-quartier-build5.jpg` (581 Mo, 57 à 59 images/s, aucune erreur).

## Interface de jeu Linux (14 novembre 2026)

`GabianNativeHud` réécrit en interface de jeu (uGUI construite en code, verre sombre et or, DM Serif italique /
DM Sans, `Resources/Fonts`) :
- écran titre sur la vue réelle : Décoller (actif quand le décor est prêt, barre de chargement), sélecteurs
  ◂ ▸ Monture et Destination, À plusieurs, Options, Quitter ; navigation clavier, souris et manette ;
- HUD : lieu (rue en mode piéton/véhicule), boussole, vitesse/altitude/monture, points, images/s en option,
  aide contextuelle en touches (10 s après le décollage ou un changement de monture), chargement de quartier ;
- Échap / Start : menu pause (Reprendre, Commandes, À plusieurs, Options, Plein écran, Quitter), le jeu est
  mis en pause pendant les menus ; F1 : panneau « Ta balade » ;
- Options enregistrées (`PlayerPrefs`) : qualité d'image, volume, sensibilité souris, heure, noms des lieux
  (`GabianGame.showPlaceLabels`), images/s, plein écran.
Le probe `--gabian-capture` photographie aussi `titre.png`, `pause.png`, `options.png`, `commandes.png`.
Planche : `Docs/validation/linux/interface-jeu.jpg`. Non testé avec une vraie manette ni en session de jeu.

## Build du 14 novembre 2026 (soir) — façades modulaires, terrasses, sons

- Correctif : pendant l'ouverture du décor natif (plus longue avec les façades modulaires), `MarseilleWorld.Update`
  lançait le chargement web (`Native terrain unavailable: …-near.bin: 404`). Drapeau `nativeStarting` : plus de
  chargement web en mode natif. Contrôle : `Terrain natif prêt : 236 secteurs lointains`, aucune exception.
- Façades modulaires 3D (`vieux-port-3d/scripts/kit_facade.py`, shader `Gabian/KitFacade`) et terrasses à parasols :
  `Docs/validation/linux/kit-planche.jpg`.
- Sons générés par ElevenLabs (API sound-generation) : `Resources/Audio/VentAltitude.ogg` (vent en boucle, 20 s) et
  `Resources/Audio/CriGoeland.ogg` (touche C). Ressac, cigales et grillons restent synthétiques. Quota gratuit épuisé
  (10 000 crédits/mois) ; l'API musique d'ElevenLabs exige un forfait payant : pas de musique de fond pour l'instant.
  Conditions : les sorties du forfait gratuit ElevenLabs demandent une attribution et n'autorisent pas l'usage
  commercial — à remplacer avant toute diffusion commerciale.
- Musique de fond (CC0, OpenGameArt) jouée en alternance dès l'écran titre, volume réglable (Options › Musique,
  `gabian-native:music`, 0,35 par défaut), atténuée en pause :
  - `Resources/Audio/MusiqueVillageMarin.ogg` — « Sea side Village », KarateStudios,
    https://opengameart.org/content/seaside-village (CC0) ;
  - `Resources/Audio/MusiqueGuitare.ogg` — « LaDaDa Guitar », Alex McCulloch (Pro Sensory),
    https://opengameart.org/content/ladada-guitar (CC0, attribution appréciée).
  Normalisées à -20 LUFS, importées en streaming.

## Ouvrages du fond du port, pontons et navettes (14 novembre 2026)

- `vieux-port-3d/scripts/ouvrages.py` (numpy seul) → `Models/VieuxPort/O_*.json`, cuits par `PhotoBuildingBaker` :
  ombrière (emprise OSM, hauteur MNS, sous-face `Gabian/MiroirOmbriere` : rayon réfléchi prolongé jusqu'au sol de
  l'orthophoto, dallage plaqué au sol qui masque le toit de l'ombrière photographié sur l'orthophoto, marge de coupe 4 m),
  église Saint-Ferréol (façade baroque, clocher à flèche, hauteurs MNS), immeubles au nord de l'hôtel de ville (BD TOPO
  258927777/778, effacés jusque-là par la marge de l'HdV), quatre plateformes flottantes à grue dont le chantier UNCDVMB,
  embarcadère et abri flottant des navettes du Frioul (relevés orthophoto 2022). Les Q_ 012108822 (ombrière) et
  258929721 (église) sont exclus de `quartier.py`. Sol des ouvrages flottants : 0,01 (0 = posé sur le relief).
- `Gabian/KitFacade` convertit les couleurs de sommet sRVB en linéaire (les façades modulaires étaient trop pâles) et
  accepte l'instanciation GPU.
- Pontons : `Tools/vieux_port_pontons.py` remplace les pontons générés du bassin par les 90 segments OSM
  (`man_made=pier`, conformes à l'orthophoto), place 2 633 amarrages perpendiculaires (eau = surface hydrographique BD TOPO)
  et ajoute les trajets Ferry Boat (tracé OSM), Frioul If Express (quai des Belges → Frioul) et vedette des Calanques.
  Shader `Gabian/Pontoon` : caissons béton gris. Contrôle : `Docs/validation/linux/pontons-osm-orthophoto.jpg`.
- Bateaux : `vieux-port-3d/scripts/navettes.py` → `Models/Navettes/*.json`, `NavettesBaker.Bake()` (catalogue du port) :
  frioul-if-express, vedette-calanques, ferry-boat, vedette-plaisance.
- Sonde : `GabianLinuxProbe` écrit `vue-N-objets.txt` (objets touchés au centre de chaque vue).
- Reste : les voiliers `boat-a` gardent leurs voiles hissées (modèle externe) ; les façades de l'église et du clocher
  sont génériques (proportions estimées sur photos, non calées).

## Monuments de l'entrée du port (15 novembre 2026)

- `vieux-port-3d/scripts/monuments.py` (LiDAR/orthophoto `donnees/monuments-*`, OSM `donnees/osm-monuments.json`,
  photos Commons libres comme références, pierre CC0 Poly Haven recolorée) → `O_*.json` :
  forts Saint-Jean et Saint-Nicolas (relief MNT 1 m / 1,5 m dilaté de 3 m pour couvrir les talus du terrain du jeu,
  shader `Gabian/Rempart` : orthophoto dessus, pierre sur les parois), tours du Roi René et du Fanal, MuCEM (boîte
  vitrée, résille ajourée URP/Lit à découpe, texture alpha générée), passerelles (tracé OSM, hauteurs MNS), Villa
  Méditerranée / Cosquer Méditerranée (porte-à-faux), palais du Pharo (façades à trois niveaux, toit MNS).
- `PhotoBuildingBaker` : maillages > 65 000 sommets, textures répétées (`repeter`), propriétés de matériau
  (`proprietes`), résille découpée (`shader: URP/Lit-decoupe`). Emprise vide = aucune coupe de volume générique.
- Correctif : les façades modulaires `ouvrages.py` (immeubles derrière l'HdV) étaient tournées vers l'intérieur
  (le kit attend une emprise dans le sens trigonométrique).
- Contrôle : `Docs/validation/linux/monuments-planche.jpg`.

## Ambiance sonore et musique adaptative (15 novembre 2026)

- Clé ElevenLabs dans `~/.claude/settings.json` (env `ELEVENLABS_API_KEY`). Générés (sound-generation, boucles) :
  `Amb_port, rue, foule, circulation, cigales, nuit, ressac, clapot, large`, `Sfx_cloches, corne, goelands, moteur,
  scooter`, `Boucle_jour, soir, vol, nuit` (boucles musicales 30 s) ; normalisés -24 LUFS (ambiances), -20 LUFS.
- `GabianAmbience` : couches dosées selon le contexte (bassin du Vieux-Port, bord de l'eau à moins de 20 m, côte,
  large, terre, altitude, vitesse, jour/nuit) ; sons ponctuels aléatoires avec conditions ; musique : deux pistes en
  fondu de 4 s, humeur nuit / vol (> 90 m) / soir (après 18 h 30) / jour, boucle jouée deux fois puis relève, morceaux
  CC0 intercalés le jour. Repli sur la synthèse d'origine si un fichier manque.
- Sonde : `vue-N-objets.txt` liste aussi les sources audibles après 5 s de vol (contrôle du mixage sans écoute).
- Licence : sorties ElevenLabs selon l'offre du compte utilisé (gratuite : attribution, pas d'usage commercial).

## Ambiances du port et musique en couches (15 novembre 2026)

- Nouvelles couches ElevenLabs (`Tools/generate-sounds.py`) : `Amb_drisses` (marinas du Vieux-Port, plus présentes
  la nuit), `Amb_terrasse` (quais, 8 h - minuit), `Amb_marche` (marché aux poissons, 7 h - 13 h), `Amb_rochers`
  (côte rocheuse : sol qui se relève à moins de 40 m de l'eau ; le ressac baisse d'autant). Quota gratuit de nouveau
  épuisé : `Amb_soiree`, `Amb_martinets`, `Amb_altitude`, sons ponctuels (pétanque, klaxon, sirène, chien, enfants,
  cloche de bord, avion, drisse) et variantes ElevenLabs des phrases restent à générer : relancer le script au
  prochain quota (il saute les fichiers déjà présents). Gain constant + limiteur compensé : les boucles raccordent.
- Musique en couches (`Tools/synth-music.py`, synthèse locale, sans licence tierce) : une nappe en boucle par humeur
  (`Nappe_jour, soir, vol, nuit`, 32 s, quatre accords) et 8 phrases par humeur (`Phrase_<humeur>_<n>` : guitare et
  harpe en Karplus-Strong, mandoline en trémolo, piano, célesta, réverbération intégrée), toutes en ré pentatonique
  (majeur le jour, mineur la nuit). `GabianAmbience` pose une phrase au hasard toutes les 3 à 11 s sur la nappe,
  puis après 2 m 30 à 4 m 20 laisse la place en fondu à un morceau (Boucle_* ou CC0), et revient aux couches.
- Corrigé : `Random.Range` dans l'initialiseur des sons ponctuels faisait échouer la construction du composant.

## Sons en attente branchés (16 novembre 2026)

- `GabianAmbience` charge déjà les sons ElevenLabs encore à générer ; tant qu'un fichier manque, la couche ou
  l'événement reste muet. Couches : `Amb_soiree` (bars du port, 20 h - 2 h), `Amb_martinets` (au-dessus des toits,
  18 h - 21 h 45), `Amb_altitude` (en vol au-delà de 150 m). Ponctuels : pétanque (10 h - 21 h, au sol), klaxon,
  sirène lointaine, chien, enfants (8 h 30 - 18 h, hors port), cloche de bord et drisse (port), avion de ligne.
- Générés le 16 novembre (nouvelle clé) et importés : les 3 couches et les 8 sons ponctuels ci-dessus.
