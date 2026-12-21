# Reprise — bâtiments d'après photo du Vieux-Port (14 novembre 2026, 13 h)

Projet source : `../vieux-port-3d` (état détaillé : `../vieux-port-3d/ETAT.md`).
Consigne d'origine : `../marseille-photos/PROMPT-CLAUDE-VIEUX-PORT.md`.
Procédure de build Linux : `Docs/linux-export.md` (section « Build du 14 novembre 2026 »).

## Où on en est

- **Build Linux n°3 vérifié** (Succeeded, 14/11 12:54 ; capture de l'exécutable 12:55) : les
  immeubles Pouillon du Quai du Port portent bien la photo Panoramax (loggias, piliers), plus de
  blanc. 236 secteurs, 516 Mo, 53–59 images/s, aucune erreur. Planche :
  `Docs/validation/linux/vieux-port-photo-buildings-build3.jpg`.
- Build n°2 vérifié par captures de l'exécutable : 236 secteurs, 516 Mo, 53–59 images/s
  (Intel Iris Xe), aucune erreur. Goéland animé, 2 quai du Port (véranda comprise) et hôtel
  de ville en place. Défaut : immeubles Pouillon du Quai du Port blancs.
- Build n°1 : écran noir, car SSAO de `PC_Renderer` désactivée → réactivée (doit rester active
  au moment du build).
- Bâtiments intégrés via `vieux-port-3d/scripts/exporter_gabian.py` → `PhotoBuildingBaker`
  → prefabs `Resources/PhotoBuildings` ; volume IGN masqué par l'emprise BD TOPO.
- Fichiers cuits de deux secteurs supprimés à la main pour régénération (le MCP Unity refuse
  les suppressions).

## Hypothèses à remplacer par du réel

- 2 quai du Port : fin de rotonde côté République par symétrie, façade République en miroir,
  véranda estimée, bandeau neutre sous 6,5 m sur la moitié ouest du RDC.
- Hôtel de ville : égout supposé à 22,0 m (IGN, sans contrôle indépendant), faces est/nord/ouest
  = travées du pavillon est répétées, drapeaux peints dans la texture.
- Étiquettes de lieux qui encombrent les vues rapprochées.

## Non fait

- Rien n'est commité (nombreux changements locaux préexistants : ne pas tout committer en vrac).
- WebGL pas rebuildé depuis ces ajouts.
- Aucune session de jeu réelle ; les contrôles reposent sur des captures automatiques.

## Suite prévue, dans l'ordre

1. ~~Vérifier le build n°3~~ : fait, façades corrigées.
2. ~~Caler `commons-69084856`~~ : fait (voir `../vieux-port-3d/ETAT.md`), cuit dans Unity et vérifié en
   éditeur ; pas encore embarqué dans le build Linux.
   Boucle rapide : Blender GUI + MCP (`blender --addons blender_mcp vieux-port.blend`), cuisson et
   capture calibrée dans l'éditeur Unity (`VieuxPortOutils.CuireEtCapturer`, skill `vieux-port-unity`).
3. Caler `commons-125822583` (2022, CC0) : façade est de l'hôtel de ville + contrôle chiffré de hauteur.
4. Immeubles Pouillon 42–66 quai du Port : `commons-134843015` (galerie), `commons-35551832` (vue lointaine).
5. Puis quai des Belges, Rive-Neuve, forts (454 références textuelles du catalogue à trier).

## Mise à jour du 14 novembre 2026 (soir)

- Build Linux refait avec le quartier (196 bâtiments photo), le mobilier et la galerie du 42-66 ; vérifié par
  captures de l'exécutable (voir `Docs/linux-export.md`). Rien n'est commité.
- Suite : forts Saint-Jean et Saint-Nicolas, entrée du port ; façades non vues (arrière, cours) ; éclairage des
  façades photo à contre-jour ; WebGL non rebuildé.
