Tu reprends un travail en cours sur le jeu Unity `/home/valm/IdeaProjects/gabian-style-unity` et sa
reconstruction photo du Vieux-Port `/home/valm/IdeaProjects/vieux-port-3d`. Réponses courtes,
pas de redites, en français.

Lis d'abord, et seulement ça :
- `vieux-port-3d/CLAUDE.md` et `python3 vieux-port-3d/outils/etat.py` (dernières mesures). Skills :
  `vieux-port-calibrer`, `vieux-port-unity`, `vieux-port-linux` — les charger plutôt que redécouvrir les scripts.
- `gabian-style-unity/AGENTS.md` (règles de la boucle de modification : ne pas parcourir
  `Library/`, `Builds/`, `ExternalData/` ; ne jamais réinitialiser ni nettoyer le dépôt).
- `gabian-style-unity/Docs/reprise-vieux-port.md` (où on en est, à jour au 14/11 13 h).
- `vieux-port-3d/ETAT.md` (état de la reconstruction Blender et commandes pour la reproduire).
- `gabian-style-unity/Docs/linux-export.md`, section « Build du 14 novembre 2026 » (build,
  régénération d'un secteur, mode capture `--gabian-verify … --gabian-capture`).
- `marseille-photos/AGENTS.md` : règles d'usage du corpus photo (point EXIF ≠ sujet,
  `adresse_point_source` non confirmée, validation visuelle avant tout calage, pas de texture
  avant identification de la façade, panoramas à part, licences et attributions).
- La consigne de fond reste `marseille-photos/PROMPT-CLAUDE-VIEUX-PORT.md` : fidélité aux vrais
  bâtiments, localisations confrontées aux photos, hypothèses documentées, licences respectées.

Outils : l'éditeur Unity 6000.6.5f1 est ouvert sur le projet (MCP Unity ; il refuse les
suppressions de fichiers, les faire autrement). Blender 5.2.3 en ligne de commande
(`blender -b --python …`) ; le Blender connecté par MCP contient un autre projet, ne pas l'utiliser
pour vieux-port-3d. Le build Linux et les captures de l'exécutable sont autorisés pour ce travail.

À faire, dans l'ordre :
1. Le build Linux n°3 est vérifié (façades du Quai du Port texturées, planche
   `Docs/validation/linux/vieux-port-photo-buildings-build3.jpg`) : sers-t'en de référence pour
   les captures suivantes (2 quai du Port, hôtel de ville, Quai du Port depuis le bassin et au
   niveau de la rue).
2. `commons-69084856` est calée et intégrée (vérifiée dans l'éditeur Unity, pas dans le build Linux).
   Pour les retours rapides : Blender GUI avec MCP (`blender --addons blender_mcp vieux-port.blend`),
   puis cuisson et captures depuis les caméras calibrées dans l'éditeur Unity par MCP
   (`VieuxPortOutils.CuireEtCapturer`, skill `vieux-port-unity`) ; le build Linux seulement pour livrer.
3. Cale `commons-125822583` sur l'hôtel de ville : façade est réelle et contrôle chiffré indépendant
   de la hauteur (égout supposé à 22,0 m).
4. Modélise les immeubles Pouillon 42–66 quai du Port (`commons-134843015`, `commons-35551832`) :
   rythme des arcades et travées, puis intègre-les comme les deux bâtiments existants
   (`scripts/exporter_gabian.py` → `PhotoBuildingBaker` → `Resources/PhotoBuildings`).
5. Après chaque bâtiment : vérifie dans l'éditeur Unity (skill `vieux-port-unity`, ~2 min) ; build Linux
   (skill `vieux-port-linux`) seulement pour livrer un lot. Mets à jour `vieux-port-3d/ETAT.md`, `correspondances.json`,
   `attributions.csv` et `Docs/reprise-vieux-port.md`.

Ne commite rien sans demande explicite. Ne rebuild pas le WebGL sauf demande. Ne présente pas une
capture automatique comme une session de jeu. Signale en fin de tour ce qui est vérifié, ce qui
reste hypothétique, et le prochain pas.
