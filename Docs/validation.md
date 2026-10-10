# Validation du prototype — 9 octobre 2026

## Résultats effectivement obtenus
- Build Unity Web réussi (6000.6.5f1, URP, WebGL2/WASM, Gzip). Dernier build : 225,9 s, moteur compressé ≈13,6 Mio, données géographiques externalisées ≈734 Mio (≈741 Mio alloués sur disque).
- Quatre tests EditMode passent : six scénarios de 10 secondes comparés aux équations JavaScript originales, virages opposés, collisions/limites, plané sans poussée avec arrêt progressif des battements. Détails dans flight-tests-results.json.
- 236 secteurs vérifiés : grilles finies, fichiers présents, 74 697 bâtiments répartis sur les 60 secteurs disposant de données en cache et 338 lieux nommés. Aucun fichier manquant/invalide (data-validation.json).
- Chromium réel avec WebGL2 : gabian et bâtiments visibles sur captures ; virage gauche et orientation de caméra, ailes/plané, accélération et ralentissement, pause, cri sans erreur, collision et reprise, changement vers scooter/voilier/gabian. Aucune erreur console/réseau dans les scénarios achevés.
- Commandes de pointeur tactile émulation Android, paysage 844×390 et portrait 390×844 : interface sans débordement horizontal, contrôles repliables/restaurables ; service worker actif. Ce sont des viewports sur PC, pas des téléphones physiques.

## Mesures locales (échantillons courts, pas un benchmark de toute la ville)
| Exécution | Premier secteur jouable | Images/s relevées pendant le vol | Mémoire Unity allouée relevée |
| --- | --- | --- | --- |
| PC 1440×900, Intel Iris Xe / ANGLE OpenGL ES | 4,67 s | ≈32–60 | ≈107–120 Mio |
| Viewport Android sur le même GPU PC | 3,34 s | ≈60 après chargement | ≈71–81 Mio |
| PC 1440×900, SwiftShader logiciel | 23,29 s | ≈1,4–3,8 | jusqu'à ≈140 Mio |
| Viewport Android sur SwiftShader logiciel | 6,72 s | ≈5,4–10,4 | ≈80–82 Mio |

Chargement depuis localhost, fichiers déjà présents ; les secondes dépendent du cache HTTP/navigateur, pas d'un réseau mobile réel. Les deux viewports successifs partagent potentiellement le cache réseau : ne pas appeler la seconde mesure un chargement à froid. L'échantillon FPS juste au démarrage inclut une phase bloquante de chargement et ne décrit pas la fluidité en vol. Profiler.GetTotalAllocatedMemoryLong mesure les allocations Unity : pas la mémoire totale du processus, du GPU ou du navigateur. Les transferSize de Performance API sous service worker peuvent omettre des transferts ; ils ne servent pas à annoncer un poids réseau total.

## Bornes et correctifs vérifiés dans le code
12 secteurs actifs/3 détaillés sur PC, 8/1 sur mobile ; les secteurs qui sortent de la proximité sont rétrogradés, puis libérés à la sortie de l'ensemble actif. Terrain et bâtiments d'un secteur deviennent visibles ensemble lors du remplacement, l'ancienne racine est masquée avant destruction. Heap Unity initial 128 Mio, plafond 512 Mio ; ces bornes ne garantissent pas le budget global d'un téléphone. Cache des ressources ≈160 Mio de contenu décodé, quotas/évictions gérés sans bloquer le jeu ; cache versionné par empreinte du build. L'interface est servie en réseau avec repli hors ligne.

Le premier build perdait des primitives à cause du stripping et des variantes de brouillard : primitives/colliders et brouillard sont maintenant référencés dans la scène de build. L'affichage du gabian, des façades et l'absence de ces erreurs ont été confirmés dans le navigateur corrigé.

## Reproduire
```sh
unity command run_tests --mode editor --filter FlightTests --project-path "$PWD" --json
# Serveur local démarré sur 4184, puis :
GABIAN_GPU=1 GABIAN_SCREENSHOTS=0 node Tools/web-smoke.cjs /tmp/gabian-unity-check
```
La commande de navigateur utilise le Playwright/Chromium déjà installés sur cette machine. Ailleurs, fournir PLAYWRIGHT_MODULE et CHROMIUM_PATH. GABIAN_GPU=1 demande ANGLE OpenGL ES matériel ; vérifier le renderer effectivement retourné, le nom d'option ne prouve pas le matériel. Sans cette option, scénario logiciel SwiftShader. Les fichiers browser-gpu-results.json et browser-software-results.json contiennent les relevés.

## Restant avant production
iPhone/Safari et Android physiques, réseau mobile lent, session longue et transitions à grande distance, chauffe/mémoire globale, digues/ponts et classification eau/terre. Les véhicules sont sélectionnables et leurs règles portées ; les essais navigateur ne valident pas exhaustivement leur conduite, les sauts ou toute la polaire du voilier. Le cri est déclenché sans erreur mais son écoute réelle reste un contrôle humain. Les missions/adresses/colis du backend, les plongeurs Corniche et plusieurs scènes du jeu web restent à porter (etat-portage.md). La Maison diamantée téléchargée reste à calibrer/importer. Aucun déploiement et aucune modification du dépôt web actuel.

Release autonome de prévisualisation générée dans Builds/Release (≈747 Mio, SHA-256 par fichier). Serveur testé depuis ce paquet : accueil, WASM gzip et manifest géographique répondent HTTP 200 avec types MIME attendus.

## Voilier ancien — intégration du 9 octobre 2026
- FBX « Low Poly Sloop Sailing Ship » de Ship Builder 9000, CC BY 4.0 : modèle réel dans le prefab et le build, 10 699 triangles conservés, coque 6 m, trois voiles écrues animées et deux espars articulés. Crédits accessibles dans le jeu.
- Play mode Unity : frames réellement avançantes (118 contre 111), bôme orientée par sailState, bordage/choquage et gîte observés.
- Chromium WebGL2 sur Intel Iris Xe : sélection du modèle, bordage/choquage clavier et pointeurs tactiles, mistral 100 km/h, déplacement et virage, bôme/gîte, pause, vues extérieure/embarquée, reprise et viewport portrait sans débordement. Zéro erreur console/réseau. Résultats : sloop-browser-results.json ; reproduction : node Tools/sloop-smoke.cjs.
- Pendant l'échantillon sous voile : ≈60 images/s, ≈120 Mio Unity sur PC ; ≈60 images/s et ≈82 Mio dans le viewport Android sur ce même GPU (8 secteurs). Ces chiffres ne constituent pas un test sur téléphone physique.
- Ligne de flottaison visuelle alignée sur le MNS rendu du port, sans changer les règles de navigation. L'empreinte physique de 6 m est conservée : beaupré et cordages n'ont pas de collisions fines séparées. Toute la polaire et les échouages sur chaque digue ne sont pas validés.
- Régression du build final : vol et caméra, plané, accélération/ralentissement, pause, contrôles repliables, passage scooter/voilier/gabian, collision/reprise du gabian et PWA validés sur PC et viewport Android. Zéro erreur ; sloop-regression-results.json.

## Accès direct aux cinq secteurs
- Build web final réussi ; les cinq destinations Vieux-Port, Calanques, Frioul, Corniche et Vélodrome testées dans Chromium WebGL2 sur PC et viewport Android tactile. Positions d’arrivée vérifiées, terrain effectivement téléchargé, reprise sans collision ; aller vers la Corniche en voilier conserve le modèle communautaire. Zéro erreur console/réseau.
- Contrôle visible dans le panneau repliable, sélecteur natif associé à son libellé, progression pendant le chargement, panneau déroulant si la hauteur est limitée. Captures paysage/portrait sans débordement horizontal ; chevauchement du panneau avec les statistiques en paysage corrigé.
- Mesures localhost : environ 0,75–1,70 s par trajet PC, 0,51–1,13 s en viewport Android sur PC ; cache réseau possible entre les scénarios. Aucun téléphone physique testé. Reproduction : node Tools/sector-smoke.cjs. Données : sector-browser-results.json.


## Piéton OM, graffitis et monuments — 9 octobre 2026
- Build web final : succès. Piéton adulte CC0 de Quaternius, maillot fourni remaillé sur le corps avec sa texture ; source complète conservée. Quatre clips réels vérifiés par déplacement des os dans Unity : Idle, Walk, Run, Jump (pas seulement des libellés de télémétrie). Taille debout calée à 1,80 m avec les sommets déformés et les matrices de peau, pour éviter les erreurs de bounds d’import.
- Chromium WebGL2 : marche au clavier, course avec Maj, saut avec Espace, retour au sol, pause, passage humain/gabian et téléportation à la Corniche en mode piéton. Viewport tactile : marche, course avec deux touches simultanées et saut, paysage et portrait sans débordement horizontal. Zéro erreur console/réseau. Aucun téléphone physique testé.
- Graffiti : trajet piloté jusqu’à une vraie façade chargée du Vieux-Port, cinq couleurs sélectionnées et peinture avec le bouton ; 23 marques générées, **23 retrouvées après rechargement de la page**. Ordre des traits contrôlé pour que la dernière couleur recouvre les précédentes ; sauvegarde à la fin du geste. Raycast vertical réel également vérifié dans l’éditeur, sans mur artificiel de test.
- Échantillons du build final : marche environ 40 images/s puis course 60 images/s, mémoire Unity environ 155–157 Mio avec 12 secteurs, sur le GPU du PC utilisé aussi pour l’émulation tactile. Début de scène autour de 17–20 images/s pendant les préparations ; ce n’est pas une mesure sur téléphone ni sur connexion distante.
- Chapelle : largeur 24 m, hauteur du modèle redressé 16,95 m, profondeur 31,12 m, 54 999 triangles. Pont : largeur 34 m, hauteur native 9,25 m, profondeur 8,85 m, 27 999 triangles ; hauteur verticale ajustée au MNT/MNS en jeu. Normal dominante du sol du scan redressé : z ≈0,99994. Positions mesurées dans l’éditeur et issues des repères existants. Dimensions/orientation approximatives ; pont déclaré comme interprétation IA.
- Rapports : community-native-check.json, community-browser-results.json, ExternalModels/unity-community-report.json et community-sources.json. Reproduction : node Tools/community-smoke.cjs ; vérification des clips : AgentScripts/SampleCommunity.cs, façade/peinture : AgentScripts/CheckCommunity.cs en Play mode chargé avec piéton sélectionné.

Contrôle complémentaire des couleurs : cinq teintes distinctes retrouvées dans IndexedDB `/idbfs`, traits séparés bleu/rouge/jaune/violet/noir sur la façade et 25 marques restaurées après rechargement. Rapport : community-colors-check.json.

## Ajout de la visée et de la bombe — 10 octobre 2026

Animation procédurale du bras droit et bombe tenue en main pendant la peinture. Visée centrale par glissement de la souris ou du doigt, compatible avec le maintien du bouton Graffer par un second doigt. Caméra piéton en première personne ou vue arrière, avec limitation de la distance de peinture et sauvegarde existante.

Version web générée uniquement : aucun test de cette modification n’a été exécuté, conformément à la demande. Le comportement visuel et tactile reste à valider.

## Trottinettes TIER — 10 octobre 2026

Modèle fourni intégré, repères de plateau et guidon, personnage debout avec les deux mains au guidon. 4 578 emplacements candidats le long des routes urbaines existantes ; seulement 24 modèles au maximum dans un rayon de 180 m, sur sol chargé, sans eau et sans sursol de bâtiment. Invitation à monter à moins de 2,8 m, avec contrôle de visibilité. E ou bouton mobile pour monter / descendre. La conduite appelle directement `VehicleModels.Scooter` et conserve toutes ses règles. À la descente, recherche d’un emplacement latéral libre ; la trottinette reste garée au sol durant la session.

Aucun test exécuté, conformément à la préférence de la demande précédente. Version web générée uniquement ; rendu et interactions restent à valider en jeu.

## Roue arrière TIER — 10 octobre 2026

Modèle mécanique réduit dans le plan longitudinal : centre de masse combiné (pilote 75 kg, trottinette 22 kg), transfert de poids progressif, inertie et couple autour du contact arrière `a * hauteur - g * distance horizontale`. Intégration à 60 Hz, contacts mesurés sur les pneus du modèle, adhérence longitudinale limitée à 0,9 g. L’angle résulte du couple ; aucune inclinaison cible imposée. Freinage et déplacement du poids vers l’avant reposent la roue, avec dissipation à l’impact ; dépassement de 70 degrés traité comme une chute. Direction progressivement supprimée lorsque la roue avant est levée. En saut, la rotation conserve son inertie, sans couple de gravité autour d’un contact absent.

Approximation de jeu, sans simulation articulée complète du pilote ni paramètres constructeur certifiés. Aucun test exécuté selon la préférence précédente ; seule la version web est générée.

### Réglage des commandes TIER

Relâchement : impulsion de retour vers l’avant et couple de rappel amorti, prioritaire sur le couple moteur. Assistance de jeu explicite pour reposer la roue dès le relâchement, y compris avec l’accélérateur maintenu. Transfert de poids plus rapide. Direction renforcée de 25 %, avec limite d’accélération latérale conservée ; réponse de la direction, de l’accélération et du freinage multipliée par 1,8. Les réglages supplémentaires ne concernent que TIER. Aucun test lancé ; build web uniquement.

### Rue actuelle et bouton de descente

Bouton Monter / Descendre placé à gauche, sur fond transparent. Indication permanente de rue à pied et en TIER, y compris en pause et commandes repliées. Détection par proximité des segments de voirie IGN BD TOPO, avec petite hystérésis aux intersections. Affichage explicite hors voirie, pour une rue sans nom ou si les données sont indisponibles. Index spatial local, source exportée via `Tools/prepare-street-names.py`. Mise à jour du wrapper web et du cache sans recompiler le moteur Unity inchangé. Aucun test lancé.
