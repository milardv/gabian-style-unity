# 09 — Préparation, mise en production et validation

[Sommaire](README.md) · Procédure détaillée : [build-hebergement.md](../build-hebergement.md).

## Situation connue et portée

Le dépôt documente une prévisualisation à `https://gabian-style-unity.gabian-style-unity-web.workers.dev`, avec publications le 11 octobre 2026. `wrangler.jsonc` configure les assets et le Worker multijoueur `MarseilleRoom`. Ce dossier reprend les rapports locaux ; il ne confirme pas la version actuellement servie, l’état DNS ou les quotas du compte par une nouvelle inspection de production.

Le domaine historique et son remplacement restent un sujet distinct. Cette rédaction n’effectue aucun build, déploiement ou changement DNS.

## Chaîne de release

1. **Figer les entrées** : version du code, Unity 6000.6.5f1/module Web/licence, installation Node via lockfile, dépendances Python des scripts nécessaires, version et empreintes des données et modèles.
2. **Préparer** les géodata, meshes et dérivés ; vérifier fichiers, secteurs, dimensions, crédits et licences. Archiver les sources hors runtime.
3. **Construire Unity Web** après rafraîchissement/recompilation ; contrôler le succès effectif et `Builds/Web/build-report.json`.
4. **Assembler `dist`** : moteur, `StreamingAssets/Marseille`, crédits, cache versionné et fragments gzip. Régénérer le script multijoueur si sa source a changé.
5. **Vérifier localement** les interactions touchées, le chargement réseau, le multijoueur et les liens de crédits.
6. **Publier une version isolée**, vérifier les fichiers publics et lancer le jeu sur l’URL cible.
7. **Observer** erreurs/latence/mémoire et conserver la release précédente pour retour arrière.

Commandes de préparation existantes, depuis la racine du projet :

```bash
python3 Tools/prepare-data.py --source ../gabian-style
node Tools/prepare-buildings.mjs ../gabian-style
python3 Tools/verify-data.py
python3 Tools/archive-licenses.py
```

Ce minimum ne régénère pas automatiquement chaque dérivé de végétation, trafic, ports, eau et sports. Consulter le script de la famille modifiée et ses entrées avant de le lancer ; toute régénération du relief peut nécessiter de refaire les masques et placements.

Après un build Unity Web réussi :

```bash
npm run build:multiplayer
npm run test:multiplayer
npm run build:pages
npm start
```

`npm start` sert le build local sur 4184 ; il ne publie pas `dist` sur Cloudflare. `npm run preview` utilise Wrangler pour prévisualiser le Worker. La publication autorisée se fait par `npm run deploy`. Les commandes exactes Unity et l’export alternatif `Tools/export-web.py` sont conservés dans [la procédure existante](../build-hebergement.md).

## Hébergement et fichiers

Cloudflare Workers Static Assets impose notamment **25 Mio maximum par fichier**. `build-pages.mjs` coupe les gzip Unity en morceaux de **20 Mio** et ajoute le chargeur navigateur. Conserver le mapping des fragments et tous les morceaux de la même release ; publier uniquement un index nouveau face à d’anciens fragments peut casser le démarrage.

En hébergement Node alternatif, `Tools/serve.mjs` gère les types MIME et gzip ; WASM doit être servi comme `application/wasm`. HTTPS permet le fonctionnement web attendu de la PWA et des salons distants. Le build examiné est mono-thread : aucune exigence générale de COOP/COEP ne doit être ajoutée sans changement technique justifié.

Les assets statiques et l’exécution Worker/Durable Objects ont des conditions de facturation distinctes. Suivre nombre de fichiers, volume de release, requêtes backend, connexions et quotas. Ne pas considérer « gratuit » comme une capacité infinie.

Sources officielles : [limites Workers](https://developers.cloudflare.com/workers/platform/limits/), [facturation des assets](https://developers.cloudflare.com/workers/static-assets/billing-and-limitations/). Les offres peuvent évoluer.

## Validation proportionnée

| Domaine | Preuve attendue |
|---|---|
| Build | rapport réussi et absence d’erreur de compilation |
| Données | manifeste cohérent, fichiers présents, provenance/licences et empreintes |
| Chargement | démarrage à froid, réseau lent, ressource absente, transition near/far, reprise |
| Conduite | freinage, pente, virage, collision, réception et changement de mode |
| Interactions | embarquement, pontons, escaliers, ascenseur, sortie praticable |
| Vie locale | trafic sans blocage prolongé, bateaux hors terres, limites d’acteurs |
| Multijoueur | plusieurs clients réels, capacité, coupure, reconnexion, invitation et isolation |
| Mobile | iPhone/Safari et Android/Chrome physiques, paysage, chauffe et session prolongée |
| Publication | URLs et empreintes correctes, cache versionné, crédits accessibles, lancement public |

Les rapports dans `Docs/*results.json` et `*validation.json` apportent des preuves datées et de portée variable. Un test de disposition HTML ne valide pas la physique Unity ; une vérification HTTP ne valide pas la fluidité ; l’émulation mobile ne valide pas le GPU ni la mémoire d’un téléphone.

## Retour arrière et maintenance

Conserver bundle complet, version Worker et code compatibles avec la classe Durable Object. Le rollback des assets n’annule pas automatiquement une migration de stockage : maintenir la compatibilité ou définir une migration de réparation. Revenir à une version connue, invalider/versionner son cache puis vérifier moteur, données et salon.

Ajouter à terme un identifiant de release visible, une version de protocole/données et des métriques de chargement. Éviter tokens dans le navigateur et journaux contenant inutilement pseudonymes/positions. La CI doit disposer d’artefacts géographiques explicites ; un cache local implicite de `../gabian-style` ne suffit pas à reproduire une release.
