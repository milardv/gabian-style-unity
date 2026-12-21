# Dossier technique — Gabian Style Unity

État du dépôt examiné le **11 octobre 2026**. Ce dossier explique les difficultés, les mécanismes existants et les évolutions utiles. Les valeurs « proposées » sont des objectifs à mesurer, pas des performances constatées. Les documents de suivi conservent les résultats historiques ; aucune nouvelle exécution du jeu ni publication n’a été faite pour rédiger ce dossier.

## Parcours de lecture

| Document | Question traitée |
|---|---|
| [01 — Architecture et technologies](01-architecture-technologies.md) | Quels composants font fonctionner le projet ? |
| [02 — Données, LiDAR et LAZ](02-donnees-lidar-laz.md) | D’où vient Marseille et comment devient-elle un décor Unity ? |
| [03 — Précision et fluidité](03-precision-fluidite.md) | Où investir le détail, la mémoire et le temps de calcul ? |
| [04 — Réseau et multijoueur](04-reseau-multijoueur.md) | Que télécharge-t-on et que partagent les joueurs ? |
| [05 — Droits des ressources](05-droits-ressources.md) | Quels éléments sont redistribuables, sous quelles conditions ? |
| [06 — Physique des véhicules](06-physique-vehicules.md) | Quelles règles donnent une conduite crédible ? |
| [07 — Interactions et collisions](07-interactions-collisions.md) | Comment les objets, le joueur et le décor se rencontrent-ils ? |
| [08 — Vie et navigation](08-vie-navigation.md) | Comment circulent les bateaux, voitures et trottinettes ? |
| [09 — Production et validation](09-production-validation.md) | Comment préparer, publier, vérifier et revenir en arrière ? |

## Difficultés prioritaires

1. **Continuité du sol** : passer d’un secteur grossier à un secteur fin change les hauteurs supportant les véhicules ; les routes et ponts exigent des surfaces de contact cohérentes.
2. **Mémoire du navigateur** : téléchargement compressé, buffers de décompression, tableaux CPU, textures GPU et colliders peuvent coexister. La taille du fichier ne suffit pas à prédire l’OOM.
3. **Navigation crédible** : les graphes géographiques n’encodent pas toute la signalisation ; le littoral ne renseigne pas le tirant d’eau. Les mouvements restent fictifs.
4. **Droits incomplets** : plusieurs modèles fournis n’ont pas de licence identifiée. Leur présence dans le dépôt ne prouve pas le droit de les distribuer.
5. **Multijoueur limité à la présence** : chaque client simule sa partie ; la propriété des véhicules et les collisions communes demanderaient une autorité serveur.
6. **Validation mobile** : les rapports locaux ne remplacent pas une session prolongée sur téléphone réel.

Références de suivi : [état du portage](../etat-portage.md), [licences détaillées](../licences-sources.md), [build et hébergement](../build-hebergement.md), [validation](../validation.md).
