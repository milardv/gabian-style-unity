# 04 — Réseau : données et présence des joueurs

[Sommaire](README.md) · [Mode d’emploi multijoueur](../multijoueur.md).

## Deux flux indépendants

Le flux HTTP(S) distribue le moteur Unity, ses ressources et `StreamingAssets/Marseille`. Le flux WebSocket transmet les états des joueurs d’un salon. Une connexion WebSocket fonctionnelle ne prouve pas que tous les secteurs géographiques sont disponibles.

`MarseilleWorld.Fetch` utilise UnityWebRequest. Les chargements d’un secteur enchaînent relief, image, masque éventuel, bâtiments détaillés et arbres. La version examinée renseigne `Error` et abandonne la ressource en cas d’échec ; elle ne définit pas de timeout applicatif ni de politique explicite de retry. Les protections du jeu JavaScript historique ne sont pas automatiquement celles de ce port Unity.

Le chargeur Cloudflare télécharge les fragments gzip Unity, les assemble et les décompresse via `DecompressionStream`. Cette étape augmente la mémoire transitoire. Le cache du template est versionné par `stamp-web.mjs` ; vérifier son comportement effectif après publication. Le jeu n’est pas garanti intégralement hors ligne : les secteurs jamais téléchargés restent indisponibles.

## Multijoueur actuel

| Point | Fonctionnement observé |
|---|---|
| Capacité | 8 joueurs par salon |
| Durée | expiration à 24 h, stockage et alarme dans le Worker |
| Transport | WebSocket local via ws ; WSS sur Cloudflare |
| Serveur | un Durable Object `MarseilleRoom` par salon |
| Fréquence client | échantillon toutes les 0,1 s, soit environ 10 Hz |
| Affichage Unity | interpolation exponentielle position/rotation ; recalage direct au premier état ou au-delà de 80 m |
| Protocole | véhicules/poses autorisés, bornes numériques, message texte limité à 2048 caractères, filtrage à 70 ms côté Room |
| Identité | identité attachée à la connexion ; pseudo nettoyé et limité |
| Invitation | QR, lien ou code ; aucun service QR externe |

Le serveur valide la forme et les bornes d’un état, **pas la plausibilité physique du déplacement**. Le client possède son mouvement. Les copies distantes ont leurs colliders désactivés : les joueurs se voient, mais ne partagent pas une simulation de collision.

Trafic ambiant, missions, scores, graffitis et mécanismes du décor restent locaux. « Rejoindre » prépare le secteur de l’ami puis transporte le joueur en gabian ; ce n’est pas une synchronisation de la carte entière.

## Coûts et défaillances

Avec N joueurs, fréquence f et taille moyenne S, le relais d’états complet coûte approximativement `N × (N − 1) × f × S` octets/s sortants, hors enveloppes et protocole. Exemple purement estimatif : N=8, f=10, S=400 donne 224 000 octets/s, environ 219 Kio/s. Mesurer S sur les vrais messages avant de dimensionner.

Prévoir des essais de réseau lent, coupure/reconnexion, expiration, salon plein, changement de véhicule, message invalide et versions client incompatibles. Le quota du Worker/Durable Object est distinct de la distribution des assets : un hébergement statique gratuit ne garantit pas un multijoueur sans limite de coût.

## Évolutions proposées

- HTTP : timeout borné, retries limités avec backoff pour réseau/408/429/5xx, pas pour 400 ou données invalides ; préserver le dernier support jouable pendant l’échec.
- Monde partagé : identifiants stables des objets, version du protocole et des données, propriétaire d’un véhicule et journal d’événements.
- Compétition ou collisions communes : autorité serveur, validation des commandes, snapshots horodatés, interpolation et réconciliation. Relayer des positions ne suffit pas.
- Exploitation : métriques de reconnexion, taille des messages, erreurs, occupation des salons et quotas ; éviter d’enregistrer inutilement pseudonymes et positions.

Sources locales : `Tools/multiplayer-room.mjs`, `multiplayer-worker.mjs`, `Assets/Gabian/Scripts/GabianMultiplayer.cs`, `Assets/WebGLTemplates/Gabian/multiplayer.js`. [Cloudflare — WebSocket avec hibernation](https://developers.cloudflare.com/durable-objects/examples/websocket-hibernation-server/) et [facturation des assets](https://developers.cloudflare.com/workers/static-assets/billing-and-limitations/).
