# Boucle de modification Gabian Style Unity

- Commencer par identifier la scène, le comportement et le fichier concernés. Lire uniquement ce script, ses références directes et le contrôle associé ; ne pas parcourir `Library/`, `Builds/`, `ExternalData/` ni tous les rapports.
- L’état Git contient souvent des changements locaux préexistants. Ne jamais réinitialiser, nettoyer ou reformater le dépôt entier. Pour cadrer le travail, demander `git status --short -- <chemins concernés>` et inspecter uniquement le diff de ces chemins.
- Tracer les données avant de modifier le jeu : `Tools/prepare-*.py|mjs` produit des ressources ; les bakers dans `AgentScripts/` les importent dans Unity ; les contrôleurs sont dans `Assets/Gabian/Scripts/` ; l’interface Web est dans `Assets/WebGLTemplates/Gabian/`.
- Après une modification C#, utiliser l’éditeur Unity déjà ouvert : rafraîchir les Assets, attendre `recompile_status` terminé sans échec, puis lancer seulement le test EditMode concerné si la demande le justifie. Lire les résultats ciblés avant d’élargir la validation.
- Ne pas reconstruire la ville, les modèles, les données ou tout le WebGL pour une modification isolée. Un changement HTML/CSS/JS du template peut être vérifié sur le build existant après `node Tools/stamp-web.mjs` ; un changement C# visible en jeu requiert le build WebGL ciblé `AgentWebBuild.Build` ou `GabianBuild.BuildWeb`.
- Ne lancer ni build Linux, préparation géographique, déploiement, ni test coûteux sans lien direct avec le changement demandé.
- À la fin, rapporter le comportement changé et la vérification réellement exécutée. Ne pas présenter compilation, HTTP 200 ou test simulé comme preuve de jouabilité réelle.

Pour la carte des chemins et les commandes précises, voir [la boucle de modification](Docs/technique/10-boucle-modification.md).
