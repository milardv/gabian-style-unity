# Build et hébergement web de prévisualisation

## Préparer les données
Depuis gabian-style-unity, avec Node >=24 et Python 3 + Pillow :
```
python3 Tools/prepare-data.py --source ../gabian-style
node Tools/prepare-buildings.mjs ../gabian-style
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

## Render et backend existant
Créer un service de **staging distinct**, Node 24, commande `node Tools/serve.mjs`, PORT fourni par Render. Distribuer le bundle de release comme artefact de déploiement (image/contenu statique ou stockage d'objets), pas comme cache temporaire du backend. Le service doit contenir Builds/Web et ExternalData/Marseille avant démarrage.
Le serveur fourni sert correctement WASM (`application/wasm`) et `.gz` avec `Content-Encoding: gzip`, bloque les traversées de chemin et conserve les dates/crédits. HTTP/HTTPS et compression se terminent normalement chez Render. Pas de headers COOP/COEP obligatoires pour ce build mono-thread ; WebGPU n'est pas exigé.
Les API Marseille du backend existant peuvent rester sur Render ; le prototype Unity utilise des missions locales vers les lieux IGN et ne dépend pas encore de leur endpoint mission/adresses. Raccorder les futures requêtes via proxy même origine `/api/marseille` ou CORS limité au domaine de staging. Ne pas mettre des tokens Unity/IGN dans le navigateur.
Pour réutiliser ultérieurement le service actuel : une route isolée `/unity/` doit servir ce bundle, avec ces types MIME/headers gzip et StreamingAssets correctement résolus sous ce préfixe. Le serveur source actuel n'a pas été modifié, ni le domaine gabian-style.fr. Les quotas de bande passante, le sommeil du service Render gratuit et les budgets cache navigateur restent à surveiller.

## Avant le remplacement du site
Tester un iPhone/Safari et un Android/Chrome réels, transitions de secteurs, mer/terre/ponts, collisions et reprise, toutes les fonctions restant à porter, sauvegardes et chargement réseau lent. Le remplacement de production nécessite cette validation et une décision explicite ; aucun déploiement n'est effectué par les scripts fournis.
