# Jouer entre amis

Ouvrir « À plusieurs », saisir un pseudo puis créer un salon. Partager le QR code ou le lien, ou transmettre le code à six caractères. Chaque salon accueille huit joueurs et expire après 24 heures. Un lien d'invitation préremplit le code ; le joueur choisit son pseudo avant de rejoindre. « Rejoindre » dans la liste rapproche le joueur de son ami, en gabian.

En local, les téléphones doivent partager le réseau du serveur. Le QR code utilise alors son adresse réseau. Le site Cloudflare permet les invitations à distance.

Les positions, personnages, véhicules et leurs animations sont transmis par WebSocket, dix fois par seconde, avec interpolation côté Unity. Les connexions interrompues sont reprises automatiquement. Les salons sont isolés, les données validées, la capacité contrôlée et l'identité attachée à la connexion. Le panneau de salon suspend uniquement le personnage local.

Ce premier mode partage la présence des joueurs et leurs véhicules. Le trafic ambiant, les scores, missions, graffitis et mécanismes du décor restent propres à chaque partie. Il n'arbitre pas les collisions ni la propriété des véhicules entre joueurs.

## Maintenance

- `npm run build:multiplayer` régénère le script du template Unity après modification de `multiplayer.js`.
- `npm run test:multiplayer` vérifie les salons et les connexions locales réelles.
- Après compilation WebGL, `npm run build:pages` prépare les fichiers Cloudflare ; `npm run deploy` publie le Worker et sa classe Durable Object `MarseilleRoom`.
- `Tools/serve.mjs` utilise le même protocole en local avec `ws`.

Le QR code est généré dans le navigateur, sans service externe. Sources : [WebSockets avec hibernation Cloudflare](https://developers.cloudflare.com/durable-objects/examples/websocket-hibernation-server/), [routage des fichiers statiques](https://developers.cloudflare.com/workers/static-assets/routing/worker-script/), [node-qrcode](https://github.com/soldair/node-qrcode), [ws](https://github.com/websockets/ws).
