# Suivi — saccades Web (16 novembre 2026)

## Mesure de départ (site publié, Chrome réel, 40 s de vol)
Médiane 33 ms, p95 83 ms, 37 images > 100 ms, 6 > 250 ms, gel max 2,9 s.
Cause principale (build avec symboles, profil CPU) : compilation des shaders à la première utilisation
(`CreateGpuProgram`, `getProgramParameter`, attentes GPU `WaitForCmd` jusqu'à 1 s).

## Fait (compilé, non publié)
- `ShaderWarmup.cs` : dessine une fois chaque variante shader + mots-clés pendant l'écran titre ; le bouton
  « décoller » attend la fin (`ready` de la télémétrie). Mesure suivante : plus de compilation dans les pics.
- `MarineFleet.Maintain` : postes/trajets hors portée écartés avant le tri, modèles indexés (2 927 postes).
- `MarinaDisplay.Rebuild` : modèle et pose de chaque poste en cache tant que `world.Revision` ne change pas.
- `CityTrees` / `StreetLighting` : rafraîchissement sauté si le joueur a bougé de moins de 30 m et que le terrain
  est inchangé.
- `GabianAmbience` : sons chargés à la demande (déjà publié), plafond mémoire WebGL 2 Go (publié).
- Outil : `GabianProfileBuild.BuildWeb` (build Web avec noms de fonctions pour le profileur du navigateur).

## Vérifié
- Compilation OK. Tests EditMode : 122/126 ; 4 échecs `VieuxPortRenderingTests.WaterHidesPhotographedBoats…`
  (rendu GPU du shader photo en `-nographics`, sans lien avec ces fichiers).

## Mesure après corrections (local, build avec symboles, 40 s de vol)
Médiane 33 ms, p95 67 ms, 22 images > 100 ms, 4 > 250 ms, gel max 0,8 s (contre 2,9 s). Pics restants : chargement
des secteurs (`MarseilleWorld.Load` 27 % dont `Physics.BakeMesh` 24 %, `BuildBuildings` 12 %,
`CommunityLandmarks`/`PhotoBuildings.Replaced` 6 % chacun, `CityRoadSurface.CarvePortals` 5 %).

## Reste
1. (fait) Mesurer la version avec symboles (scripts de mesure dans le scratchpad de session : `profile.mjs`,
   `analyze.mjs`, `hot3.mjs`).
2. (fait) Publié le 17 novembre : version `b1e53971`, cache `ef5a4fb1cbfe013b`.
3. Pistes suivantes : chargement des secteurs (`Physics.BakeMesh` des colliders, `BuildBuildings`, remplacement photo).
