# 01 — Architecture et technologies

[Sommaire](README.md) · État observé : 11 octobre 2026.

## Les trois chaînes

```mermaid
flowchart LR
    A[IGN et Métropole : données préparées dans gabian-style] --> B[Python et Node : conversion hors jeu]
    B --> C[ExternalData/Marseille : secteurs et crédits]
    D[Modèles et textures sources] --> E[Blender et bakers Unity]
    E --> F[Prefabs et LOD Unity]
    C --> G[Serveur local ou assets Cloudflare]
    F --> H[Build Unity Web]
    H --> G
    G --> I[Navigateur : WebAssembly et WebGL2]
    I <--> J[WebSocket : Worker et Durable Object par salon]
```

La préparation géographique a lieu hors jeu. Unity crée les objets des secteurs téléchargés autour du joueur. Le serveur multijoueur relaie la présence ; il n’exécute pas la physique Unity.

## Technologies effectivement présentes

| Couche | Technologie / version | Usage et preuve locale |
|---|---|---|
| Moteur | Unity **6000.6.5f1**, C# | `ProjectSettings/ProjectVersion.txt`, `Assets/Gabian/Scripts/` |
| Rendu | URP **17.6.0**, shaders HLSL/ShaderLab | `Packages/manifest.json`, `Assets/Gabian/Shaders/` |
| Entrées | Input System **1.20.0** | clavier Unity, gestes transmis par le template web |
| Joueur | contrôleurs C# spécifiques, CharacterController, requêtes PhysX | vol, conduite, marche et collisions |
| Web | WebAssembly, WebGL2, HTML/CSS/JavaScript | `Assets/WebGLTemplates/Gabian/`, pont `.jslib` |
| Terrain | binaires little-endian, JSON, JPEG, PNG | `ExternalData/Marseille`, `MarseilleWorld.cs` |
| Préparation | Python 3, Pillow, NumPy, Shapely ; Node **≥24** | scripts `Tools/prepare-*.py` et `.mjs`, selon l’étape |
| Modèles | Blender/bpy, conversion FBX et prefabs | préparation hors runtime, bakers dans `Assets/Gabian/Editor/` |
| Local | Node, **ws** | `Tools/serve.mjs`, `Tools/multiplayer-local.mjs` |
| Hébergement | Cloudflare Workers Static Assets, Wrangler | `wrangler.jsonc`, `Tools/build-pages.mjs` |
| Salons | Durable Objects SQLite, WebSocket | `Tools/multiplayer-worker.mjs`, protocole partagé |
| Invitations | qrcode, jsQR, esbuild | QR local, lecture QR et bundling JavaScript |
| Vérification | Unity Test Framework **1.8.0**, tests Node, scripts navigateur | rapports dans `Docs/`, tests dans le dépôt |

Les versions Node de dépendances sont des plages dans `package.json` ; `package-lock.json` fixe les installations reproductibles. AI Navigation **2.0.15** est installé, mais les circulations examinées utilisent des graphes et trajectoires spécifiques ; sa présence ne prouve pas une navigation NavMesh active. Pipeline **0.8.0-exp.1** sert aux outils de l’éditeur.

## Responsabilités et contraintes

`GabianGame` coordonne les modes, entrées et transitions. `MarseilleWorld` détient les secteurs. Les scripts de physique calculent leurs états ; les rigs donnent les poses visuelles. `CityTraffic`, `MarineFleet` et `CityRecreation` animent la vie locale. `GabianMultiplayer` reconstruit des représentations distantes.

Les géodata sont hors `Assets` pour éviter leur incorporation dans le fichier Unity initial. Les JSON de trafic présents dans `Assets/Gabian/Resources` sont, eux, embarqués. Toute croissance de ces ressources augmente donc le build de départ.

Le projet Unity reste séparé de `gabian-style` et du dépôt de données/API `patrimoine-publique`. Les outils Unity utilisent actuellement des caches de `../gabian-style` : la séparation des dépôts ne rend pas encore la préparation autonome. Une chaîne CI doit fournir ces entrées ou un artefact géographique versionné.

Le build Linux possède un chemin de terrain natif (`MarseilleWorld.Native.cs`, `NativeTerrainSector.cs`) ; les budgets et chargements décrits dans ce dossier concernent surtout le chemin Web. Les rapports existants sont des preuves datées, pas une mesure du poste actuel.
