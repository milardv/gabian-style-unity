# Compagnons IA : stratégie et actions locales

## Démarrer

Construire le WebGL puis lancer `npm start` et ouvrir **http://localhost:4184** → **Agents IA**. Les agents restent des personnages humains ; ils peuvent monter dans les véhicules présents. Leur compagnie appartient à la partie locale, sans synchronisation entre salons multijoueurs.

Le moteur utilise **Codex local**, installé et connecté via `codex login`. Aucune clé API supplémentaire. Les modèles sont découverts auprès de Codex ; leur accès effectif est vérifié lors du premier tour. **Actualiser la connexion** recharge le catalogue. L’authentification reste sur le serveur local et n’est jamais envoyée au navigateur.

Choisir 1 à 12 personnages, prénom, personnalité, objectif, modèle et seuil individuel de tokens. Les fiches sont conservées dans le navigateur. Donner un objectif individuel pendant la partie ou un **Objectif commun** à toute la compagnie. Une nouvelle consigne annule l’ancienne stratégie en cours et vide les ordres locaux.

## Qui décide quoi ?

La partie envoie au modèle des instructions de jeu et un petit état JSON : objectif, personnalité, éventuelle tâche proposée par un compagnon, position, activité/résultat, capacités, jusqu’à 8 lieux, 8 véhicules, 6 personnes, 3 paroles reçues et 5 souvenirs courts. Les objectifs et intentions de 5 compagnons visibles permettent de répartir les tâches. Aucune image ou carte 3D n’est fournie. Les sessions Codex sont isolées de la configuration utilisateur et des projets, outils externes désactivés. Un schéma JSON contraint la réponse. Le contexte interne de Codex reste néanmoins ajouté par le service : son coût fixe ne disparaît pas.

Le modèle renvoie jusqu’à **6 ordres** et éventuellement une réplique et deux propositions de tâches. Chaque ordre porte une action, une cible visible, une durée de 1 à 60 secondes et une direction de manœuvre entre -1 et 1. Le moteur conserve la file, exécute les ordres, vérifie les prérequis et remonte les échecs. Il ne demande pas au modèle de calculer les virages ou les images intermédiaires.

| À pied | Véhicules |
| --- | --- |
| Explorer, rejoindre un lieu, suivre, marcher, courir | Approcher et monter dans un véhicule observé et libre |
| Sauter, graffer un mur devant soi | Conduire, accélérer avec nitro, freiner, reculer |
| Nager après une sortie à l’eau | Déraper en voiture/Vespa, roue arrière en TIER |
| Utiliser un ascenseur ou la nacelle du transbordeur à proximité | Piloter un bateau ; rouler, tenter un décollage ou un atterrissage en avion |
| Parler, attendre | S’arrêter puis descendre à un emplacement libre |

Les voitures utilisent `CarPhysics`, les deux-roues `VehicleModels`/`TierWheelie`, les bateaux `MarineFleet`/`MotorBoatPhysics`, les avions `AircraftPhysics`, et les piétons `FootController`. Les véhicules sont réservés à un seul conducteur : joueur et agents ne peuvent pas les piloter simultanément. Les TIER/Vespa empruntées sont retirées de leur flotte, puis rendues à leur nouvelle position. Les agents ne font pas apparaître de véhicule sur demande.

L’exploration piétonne avance par essais locaux de 8 m, chemins limités à 16 m. Le moteur gère les obstacles et la marche sans IA. En conduite, il ajuste la direction vers une cible connue et freine devant un obstacle. Un blocage persistant interrompt la file et est remonté au stratège. Une séquence vide contenant seulement une réplique conserve le déplacement. Une dernière instruction `explore` ou `wait` reste active jusqu’à un nouvel événement ou une consigne, évitant une boucle de rappels.

## Collaboration et conversations

Les paroles sont entendues à 35 m et apparaissent dans les bulles et le journal. Les réponses entre PNJ respectent un repos de deux minutes ; une intervention du joueur reste prioritaire. Une proposition de tâche est affichée dans le journal et la fiche du destinataire, puis incluse dans sa prochaine décision. Elle **ne remplace pas son objectif personnel** : il peut l’accepter, la concilier ou la refuser. Les propositions sont limitées pour éviter les boucles de délégation.

La stratégie visible dans chaque fiche montre les actions demandées ; l’activité indique le retour du moteur. Une intention ou une proposition ne prouve pas un accomplissement. Les arrivées et obstacles proviennent du jeu.

## Consommation et arrêt

Un seul appel est actif à la fois par compagnie. Le délai autonome minimal est de 45 secondes par défaut. Les gestes d’une file ne déclenchent aucun appel intermédiaire. Une fin de séquence, un échec, un message ou une nouvelle consigne peut relancer une décision. Un point de situation durant une marche prolongée est autorisé après trois minutes et au moins 15 m de progrès. Les mémoires et les paroles sont bornées ; chaque appel repart d’un contexte court, sans historique croissant.

Le compteur additionne les usages réels retournés par Codex, entrée et sortie ; cache et raisonnement sont des sous-ensembles. L’actualisation suit les notifications d’usage reçues, interrogées chaque seconde par le navigateur. Le nombre d’appels et la distance sont également affichés. Le coût fixe observé précédemment, autour de 6 000 tokens par décision, subsiste avec Codex local. Le gain repose sur les appels évités : jusqu’à six actions en un tour, aucune décision par geste, attentes/explorations prolongées locales et contexte de jeu borné. Aucun pourcentage de réduction n’est garanti.

Les seuils interrompent les agents après réception de l’usage : ils ne sont pas des plafonds stricts et l’appel en cours peut les dépasser. Une annulation peut ne pas retourner son usage final ; **≥** indique alors le minimum confirmé. L’arrêt global reste visible hors du panneau ; les déplacements et la requête sont interrompus. Un onglet masqué ou une absence d’observation de plus de 12 secondes arrête la compagnie.

## Limites et vérification

Le monde reste chargé autour du joueur : navigation locale et agents dans un rayon d’environ 150 m, attente si le joueur s’éloigne. Il ne s’agit pas d’une autonomie persistante à l’échelle de Marseille. La conduite et le pilotage sont expérimentaux : pas de garantie de parcours routier complet, d’atterrissage autonome, de navigation des tunnels, escaliers, pontons ou intérieurs. Les capacités du catalogue ne couvrent pas les changements globaux réservés au joueur (téléportation, heure, changement de secteur, mode gabian) ni une progression de missions indépendante par PNJ.

Tests : `npm run test:agents` couvre le schéma, usage, annulation, budgets, objectifs, file d’ordres et propositions de tâches. `npm run test:multiplayer` couvre les salons existants. `AgentMovementTests` vérifie la continuité marche/parole, la file, l’annulation, l’exclusivité d’un véhicule et l’arrêt de sa puissance. Les tests serveur emploient une connexion simulée ; un essai Codex réel distinct est nécessaire pour vérifier le modèle et son usage.

Validation du 17 octobre 2026 : 22 tests Node et 5 tests Unity réussis. Le [test de protocole réel](agents-strategy-protocol.json), avec observations synthétiques, a produit en un appel Luna cinq ordres (monter, conduire, nitro, freiner, attendre) et une tâche transmise à Nina : **6 806 tokens**. Il prouve la stratégie structurée et la proposition de tâche, pas l’exécution physique. Les [essais intermédiaires](agents-strategy-validation.json) ont révélé les erreurs de cibles et de schéma corrigées ; ils sont distingués de la mesure finale.

Dans le [parcours WebGL réel](agents-strategy-browser.json), des ordres déterministes ont fait courir un agent à 5,8 m/s, sauter, puis fait monter un agent dans une Vespa, conduire avec nitro, freiner et descendre. Aucun modèle n’a été appelé dans ce parcours moteur ; aucun compteur de tokens simulé n’y est présenté comme une mesure. Pas d’erreur JavaScript. Le rendu utilisait SwiftShader avec résolution réduite : cela ne prouve ni la fluidité sur matériel réel ni une exploration prolongée. Voiture, bateau, avion et transbordeur ne sont pas tous validés par ce parcours.

Les résultats `agents-browser-results.json` et `agents-experiment-*.json` décrivent les versions précédentes via Codex ; ils ne prouvent pas l’exécution des nouvelles séquences de conduite.

Pour reconstruire uniquement le WebGL, sans régénérer la scène ni les modèles :

```sh
/home/valm/Unity/Hub/Editor/6000.6.5f1/Editor/Unity \
  -batchmode -nographics -quit -projectPath "$PWD" -buildTarget WebGL \
  -executeMethod AgentWebBuild.Build -logFile /tmp/gabian-agents-build.log
```

Architecture : `Tools/agents-codex.mjs` (protocole Codex local, isolation et annulation), `agents-world.mjs` (vocabulaire et schéma), `agents-session.mjs` (stratégie, mémoire, collaboration, compteurs), `agents-local.mjs` (API locale et sessions), `GabianAgents.cs` et `GabianAgentMotor.cs` (corps, observation, file et contrôleurs).

Référence : [Codex App Server](https://learn.chatgpt.com/docs/app-server).
