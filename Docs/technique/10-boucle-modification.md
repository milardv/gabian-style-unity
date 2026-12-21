# Boucle de modification courte

## Choisir le plus petit parcours

| Changement | Parcours utile |
|---|---|
| Contrôleur ou logique Unity | Script C# + références directes → Assets Refresh/recompilation → test EditMode filtré si pertinent → build Web seulement pour valider le rendu intégré |
| Interface ou comportement Web | `Assets/WebGLTemplates/Gabian/` → inspection des fichiers servis → `node Tools/stamp-web.mjs` → navigateur local |
| Scène, prefab, matériau ou shader | Ressource ciblée → import/recompilation Unity → scène ou test de rendu concerné |
| Données géographiques | Script producteur précis + provenance → régénérer uniquement son artefact → `Tools/verify-data.py` si le manifeste ou les sources changent |
| Multijoueur ou agents | Modules `Tools/multiplayer-*.mjs` ou `Tools/agents-*.mjs` → test Node correspondant ; test Unity seulement si le moteur a changé |

## Unity incrémental

Le CLI `unity` pilote l’éditeur déjà ouvert. Depuis la racine du projet :

```sh
unity command eval 'UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "refresh";' --project-path "$PWD" --json
unity command recompile_status --project-path "$PWD" --json
```

Attendre `status=completed` et `failed=false`. Pour une régression ciblée, utiliser `unity test . --mode EditMode --filter 'NomDuTest'` ; ne lancer toute la suite que si l’impact est transversal.

Pour contrôler un changement C# dans le WebGL, construire ensuite avec `AgentWebBuild.Build` (voir `Docs/agents-ia.md`) ou `GabianBuild.BuildWeb`. Contrôler le rapport dans `Builds/Web/build-report.json`, versionner le cache avec `node Tools/stamp-web.mjs`, puis ouvrir `npm start` sur le port 4184. Le build et le serveur ne remplacent pas un parcours de jeu.

## Réduire le contexte et préserver le travail local

- Restreindre `rg`, `git diff` et les comptes rendus aux chemins du comportement touché ; exclure explicitement les sorties volumineuses.
- Suivre les appels dans un seul sens : entrée utilisateur → contrôleur → service/simulation → présentation. Ne lire les autres systèmes que lorsqu’une référence le prouve nécessaire.
- Les scripts `prepare-*` et `sync-*` ne sont pas des étapes de démarrage : ne les exécuter que si leur donnée source a changé.
- Le dépôt peut contenir des changements locaux sans rapport avec la tâche. Ne pas les inclure dans le patch, les restaurer, ni les résumer comme faisant partie de la modification.

## Limite des preuves

La compilation vérifie le code et la génération d’artefacts. Un test ciblé vérifie le comportement couvert. Le lancement WebGL vérifie l’intégration ; le contrôle navigateur vérifie l’interface ; seule une session de jeu valide les déplacements, collisions et performances en situation.
