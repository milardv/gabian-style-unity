# Tunnels et collisions

- `CityRoadSurface.PrepareApproaches` prépare une seule fois les données du secteur **avant** le terrain : parvis aplatis, raccords évasés de 12 m. `CityRoadStructures` utilise les mêmes triangles pour le rendu et les hauteurs de conduite ; ne pas réintroduire une distance à un segment arrondi.
- Seules les approches ouvertes découpent le terrain et la voirie. Les UV de voirie restent en coordonnées monde. Les murs et plafonds doivent être orientés vers l'intérieur pour les requêtes PhysX, même si le shader est double face.
- `SceneryCollision` résout les pénétrations sur les faces réelles, jamais depuis le centre d'un MeshCollider regroupant plusieurs bâtiments. La forme de requête est un trigger isolé sous le monde. `VehicleImpacts` effectue un seul dégagement par véhicule actif/image et présélectionne les paires avant les sous-pas.
- `RoadTollPlaza` charge `RoadTolls.json`. `AutomaticTunnelGate` gère les capteurs et deux bras télescopiques sans îlot central. La collision est désactivée dès détection et réactivée seulement après fermeture complète. Le capteur ignore la circulation au-dessus du plafond.
- Après modification du profil souterrain uniquement : `python3 Tools/prepare-road-tolls.py`. Les 17 emplacements actuels sont fictifs, choisis dans les sections couvertes à au moins 45 m des approches et embranchements.

Régression ciblée :

```sh
unity test . --mode EditMode --filter 'MajorTunnelTests|TunnelAccessTests|SceneryCollisionEscapeTests|AutomaticTunnelGateTests|RoadSurfaceTests|ScooterTerrainTests|VehicleDriftTests|VehicleImpactBroadphaseTests' --output /tmp/gabian-tunnel-tests.xml
```

`MajorTunnelTests` utilise les données locales du secteur `16872-12002`. Les tests vérifient géométrie, requêtes physiques, bordures et barrières ; ils ne mesurent pas les FPS en navigation réelle. Pour rendre le C# disponible sur localhost:4184, construire uniquement avec `AgentWebBuild.Build`, puis `node Tools/stamp-web.mjs`.
