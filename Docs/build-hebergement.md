# Build et hébergement web de prévisualisation

## Préparer les données
Depuis gabian-style-unity, avec Node >=24 et Python 3 + Pillow :
```
python3 Tools/prepare-data.py --source ../gabian-style
node Tools/sync-city-buildings.mjs ../gabian-style
node Tools/prepare-buildings.mjs ../gabian-style
node Tools/sync-city-roads.mjs ../gabian-style
python3 Tools/prepare-road-surfaces.py
python3 Tools/prepare-traffic-roads.py
python3 Tools/prepare-street-names.py
node Tools/sync-city-pois.mjs
node Tools/prepare-city-pois.mjs
node Tools/prepare-district-map.mjs
python3 Tools/verify-data.py
python3 Tools/archive-licenses.py
```
Les données préparées restent dans ExternalData/Marseille, hors Assets et hors Git. Ce choix empêche Unity de les empaqueter dans le .data initial. Le serveur expose ce répertoire comme StreamingAssets/Marseille ; conserver manifest.json, sources.json et LICENSE.txt.

## Générer Unity Web
Le prefab du voilier communautaire est fourni avec ses matériaux et maillages. Pour le régénérer après modification du FBX : `unity command eval --project-path "$PWD" -- --code 'return HistoricSloopBaker.Bake();' --timeout 60000`. Le build référence automatiquement ce prefab.

Après une modification C# externe, rafraîchir les Assets et attendre la recompilation avant de construire (un simple statut de job terminé ne signifie pas que le build a réussi).

Ouvrir ce projet avec Unity 6000.6.5f1 (URP et module Web) ; Pipeline permet de créer la scène et lancer le build depuis le CLI. Le projet tutoriel n'est pas modifié.
```
unity command eval 'UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "refresh";' --project-path "$PWD" --json
unity command recompile_status --project-path "$PWD" --json
# Attendre status=completed et failed=false avant la commande suivante.
unity command run_script --file AgentScripts/BuildWeb.cs --entry BuildWeb.Run --timeout_ms 3600000 --detach --project-path "$PWD" --json
unity job status ID_RETOURNE --project-path "$PWD" --json
```
Attendre state=completed **et result.success=true**, puis vérifier Builds/Web/build-report.json. Exécuter `node Tools/stamp-web.mjs` après chaque build pour versionner le cache ; `npm start` et l’export de release le font aussi. L'ID est celui imprimé par la première commande. Le build est produit par GabianBuild.BuildWeb, qui enregistre la scène, les matériaux et les PlayerSettings. Pour l'intégration continue, sans éditeur ouvert :
```
unity build "$PWD" --target WebGL --execute-method GabianBuild.BuildWeb --output-path Builds/Web --log-file Logs/web-build.log
```
Une licence Unity valide et le module Web doivent déjà être disponibles sur la machine ; aucun secret de licence n'est committé. Unity n'est pas requis sur le serveur hébergeant les fichiers finis.

## Jouer localement
```
npm start
```
http://localhost:4184 — contrôle clavier/tactile et interface française. Pour téléphone sur le même réseau, utiliser l'adresse LAN de la machine et le port 4184. HTTPS est requis pour PWA et certaines fonctions de plein écran/orientation. Aucun téléphone physique n'a encore été testé.

## Préparer une release distincte
```
python3 Tools/export-web.py
cd Builds/Release
node Tools/serve.mjs
```
La release contient moteur, données, crédits, serveur et sommes SHA-256. Ce paquet est volumineux, même si les téléchargements joueurs sont progressifs. Ne pas mettre les centaines de Mo de géodata en Git sans stratégie de distribution/LFS.

## Cloudflare (gratuit)
Worker à assets statiques `gabian-style-unity` (wrangler.jsonc) : https://gabian-style-unity.gabian-style-unity-web.workers.dev. Gratuit, sans veille ni quota de bande passante sur les assets ; limites : 25 Mio par fichier, 20 000 fichiers.
```
npm run build:pages   # dist/ = Builds/Web + StreamingAssets/Marseille
npx wrangler login   # connexion OAuth, ou token de déploiement fourni par environnement
npx wrangler deploy
```
Cloudflare ignore un Content-Encoding stocké : les .gz Unity sont découpés en morceaux bruts (< 20 Mio) puis décompressés par le navigateur (dist/pages-boot.js, DecompressionStream). Seuls les fichiers modifiés sont renvoyés.

Domaine gabian-style.fr (DNS actuellement chez OVH, apex en A 216.24.57.1 et www en CNAME vers Render) :
1. Cloudflare → Add a domain → gabian-style.fr → offre Free. Vérifier que les MX OVH (mx1/mx2/mx3.mail.ovh.net) et le TXT SPF sont importés, sinon les recréer.
2. OVH → Domaines → gabian-style.fr → Serveurs DNS → remplacer ns111/dns111.ovh.net par les deux serveurs donnés par Cloudflare. Propagation : jusqu'à 24 h.
3. Une fois la zone active : Workers → gabian-style-unity → Settings → Domains & Routes → Add Custom Domain → gabian-style.fr, puis www.gabian-style.fr. Les anciens enregistrements A/CNAME vers Render doivent être supprimés s'ils bloquent l'ajout.
4. Retour arrière : supprimer les Custom Domains et recréer A 216.24.57.1 et CNAME www → gabian-style.onrender.com.

## Render et backend existant
Créer un service de **staging distinct**, Node 24, commande `node Tools/serve.mjs`, PORT fourni par Render. Distribuer le bundle de release comme artefact de déploiement (image/contenu statique ou stockage d'objets), pas comme cache temporaire du backend. Le service doit contenir Builds/Web et ExternalData/Marseille avant démarrage.
Le serveur fourni sert correctement WASM (`application/wasm`) et `.gz` avec `Content-Encoding: gzip`, bloque les traversées de chemin et conserve les dates/crédits. HTTP/HTTPS et compression se terminent normalement chez Render. Pas de headers COOP/COEP obligatoires pour ce build mono-thread ; WebGPU n'est pas exigé.
Les API Marseille du backend existant peuvent rester sur Render ; le prototype Unity utilise des missions locales vers les lieux IGN et ne dépend pas encore de leur endpoint mission/adresses. Raccorder les futures requêtes via proxy même origine `/api/marseille` ou CORS limité au domaine de staging. Ne pas mettre des tokens Unity/IGN dans le navigateur.
Pour réutiliser ultérieurement le service actuel : une route isolée `/unity/` doit servir ce bundle, avec ces types MIME/headers gzip et StreamingAssets correctement résolus sous ce préfixe. Le serveur source actuel n'a pas été modifié, ni le domaine gabian-style.fr. Les quotas de bande passante, le sommeil du service Render gratuit et les budgets cache navigateur restent à surveiller.

## Avant le remplacement du site
Tester un iPhone/Safari et un Android/Chrome réels, transitions de secteurs, mer/terre/ponts, collisions et reprise, toutes les fonctions restant à porter, sauvegardes et chargement réseau lent. Le remplacement de production nécessite cette validation et une décision explicite ; aucun déploiement n'est effectué par les scripts fournis.

Publication du 10 octobre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `f979ee19-78b5-49b4-97a9-68932a9a70c6`, cache `d3e5e2369e6cc1da`. Build réussi et accès HTTP vérifié. Aucun test de jeu exécuté. Le domaine gabian-style.fr sert encore le jeu précédent ; aucune modification DNS effectuée.

Nouvelle publication du 10 octobre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `30da3332-cd69-4850-9bc5-3ad010766672`, cache `b9df2238b9a6d23c`. Eau des ports et gestes tactiles ; fichiers publics vérifiés identiques au build. Aucun test de jeu exécuté.

Publication du 11 octobre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `a0189f78-5dbb-4b12-82e6-d0e5c575f417`, cache `41ffe975876b0a26`. Protection du piéton contre le passage sous le terrain. Build réussi, fichiers publics vérifiés ; aucun test de jeu exécuté.

Publication du 11 octobre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `a10cb8fa-680a-4598-928f-2b6c217f6cc7`, cache `0b09c363463f6e7f`. Texture maritime et petite houle des ports. Build réussi, fichiers publics vérifiés ; aucun test de jeu exécuté.

Publication du 11 octobre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `0a68efad-29da-43bd-93bb-a7c3cf2f1b31`, cache `38de2a84913c03e8`. Plongeurs côtiers, football, tennis et ambiance du Vélodrome. Build réussi et fichiers publics vérifiés identiques ; aucun test de jeu exécuté.

Publication du 11 octobre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `422cb642-137d-4001-9c2e-7bd03dabf4bd`, cache `5aadcde05b863825`. Avion Saint-Exupéry, moteurs marins avec nitro, trim et relevage, embarquement, pontons et corrections des déplacements/graffitis. Fichiers publics vérifiés identiques au build. Jeu public lancé dans Chromium : 12 secteurs chargés, sélection et pilotage de l’avion, gaz à 50 %, pause et vue cockpit validés ; aucune erreur JavaScript. Avertissements Unity préexistants sur des maillages d’arbres non accessibles. Voir `Docs/cloudflare-deployment-results.json`. Aucun changement DNS.

Publication du 11 octobre 2026 : version `c4381d92-43ff-4f9f-b19c-12ca700e221d`, cache `a10ee0343e61cf87`. Pilotage tactile de l’avion par glissement, gaz accessibles directement, commandes principales des véhicules visibles en paysage. 40 combinaisons véhicule/viewport vérifiées sans boutons hors écran ou recouverts. Jeu Cloudflare testé avec gestes tactiles CDP dans Chromium mobile émulé : virage, montée, retour au neutre au relâchement et annulation, gaz à 45 %, bouton volets ; aucune erreur JavaScript. Fichiers publics identiques au build. Aucun téléphone physique testé, aucun changement DNS. Voir `Docs/touch-controls-validation.json`.

Publication du 11 octobre 2026 : version `e1f07ade-8190-4f7a-96e1-dc1c08b0a8ce`, cache `fc42e445d9499de1`. Bonne Mère fournie importée avec LOD, dimensions et orientation recalées sur les données IGN ; pont transbordeur avec ascenseur nord, passerelles, escaliers et nacelle ; avion au sol à Borély. Build Web réussi (66 424 165 octets, 135,69 s), 49 tests Unity réussis et 40 cas de disposition tactile vérifiés. Interactions dans le moteur Web local : décollage tactile, sortie/remontée, ascenseur ; site public : chargement du monument et départ avion arrêté, aucune erreur JavaScript. Fichiers publics identiques au build. Aucun téléphone physique testé, aucun changement DNS.

Publication du 11 octobre 2026 : version `84318897-bad0-4a3a-ad9c-a5aa9dda2259`, cache `7688f179329a7110`. Paliers des deux escaliers raccordés aux passerelles du transbordeur ; 6 tests de déplacement réussis. Rendu maritime continu entre les ports et le large (54 masques côtiers), sans ancienne orthophoto de mer aux limites. Message « Fais ton tour de Marseille » supprimé. Build Web réussi ; lancement local Chromium, rendu visuel et absence de l’encart vérifiés sans erreur JavaScript. Fichiers publics et masque maritime vérifiés identiques au bundle. Aucun changement DNS.

Publication multijoueur du 11 octobre 2026 : Worker `3eb3f0bd-d9c6-4c40-90d2-3c283e0e3d58`, salons Durable Objects de huit joueurs, invitations par QR/lien/code. Voir `multijoueur.md` et les rapports `multiplayer-*-results.json`.

Correctif sélecteurs tactiles : publication `de135787-fa2c-4bde-8161-1b563994347a`, cache `f4d26b81ec32408e`. Le clic d’ouverture conserve le focus du select ; le panneau des commandes passe devant les indicateurs en paysage.

Publication du 12 octobre 2026 : version `0ad78da4-bb5d-425b-848d-c8d37a38ea82`. Orthophotos maritimes rétablies dans les secteurs couverts ; shader de mer utilisé en arrière-plan. Build Web réussi (69 076 016 octets). Publication confirmée par Wrangler uniquement, sans lancement du jeu ni vérification navigateur. Les bateaux photographiés restent présents dans les images originales ; les bateaux 3D sont conservés.

Publication du 16 novembre 2026 : https://gabian-style-unity.gabian-style-unity-web.workers.dev — version `4c18d98d-2817-4148-a030-c30f89ebb00c`, cache `e0a023bcee34f834`. Sons ElevenLabs ajoutés (soirée du port, martinets, altitude, 8 sons ponctuels) ; fichiers publics vérifiés identiques au build. Aucun test de jeu exécuté.

Republication du 16 novembre 2026 : version `cfd78e99-4950-4333-850d-d9f922069bc8`, cache `6eac315956bf66c8`. Morceaux ramenés de 20 à 4 Mio, chacun retenté jusqu'à 4 fois (transferts HTTP/3 coupés vers 10 Mio constatés), clé de cache dépendante de `Tools/build-pages.mjs`. Sur le poste de développement, « Failed to fetch » venait aussi du disque plein (Chrome refuse les gros blobs) : tous les morceaux arrivent, le démarrage reste à vérifier une fois de l'espace libéré.

Republication du 16 novembre 2026 (2) : version `b848e0f0-e125-4716-9d4b-6c4f82bf5a1f`, cache `174fa40fa00d64bb`, servie aussi sur gabian-style.fr. Plafond mémoire WebGL relevé à 2 Go (plantage `abortOnCannotGrowMemory` à 1 Go). `GabianAmbience` charge les sons à la demande (`Resources.LoadAsync`) au lieu des ~70 clips (~470 Mo décodés) au démarrage, et libère couches et humeurs musicales inutilisées. Compilation vérifiée ; fluidité et absence de plantage à confirmer en jeu.

Republication du 17 novembre 2026 : version `b1e53971-051d-4d58-acd0-b891f6abe846`, cache `ef5a4fb1cbfe013b`, servie sur gabian-style.fr. Préchauffage des shaders pendant l'écran titre, sélection des bateaux/arbres/lampadaires allégée ; mesure locale sur 40 s de vol : gel maximal 2,9 s → 0,8 s, images > 100 ms 37 → 22. Détails et pistes restantes : `Docs/suivi-saccades-2026-11-16.md`. Build normal sans symboles (`GabianBuild.ProfileSymbols` réservé à `GabianProfileBuild`).
