# Pont transbordeur de Marseille

Restitution procédurale de l’état avec ascenseur (1907), à l’entrée du Vieux-Port entre Saint-Jean et le Pharo. Sélectionner « Pont transbordeur » dans les destinations arrive à pied devant l’ascenseur nord. E ou le bouton contextuel appelle la cabine, monte ou descend. Deux passerelles praticables relient les tours ; les escaliers permettent de redescendre au sud. La nacelle suspendue embarque des piétons au niveau des quais et les transporte réellement avec son déplacement. Portes et barrières sont animées. Mistral supérieur à 90 km/h : départ automatique suspendu (réglage de jeu).

## Sources historiques

- [AFGC, notice et fonds documentaires](https://www.afgc.asso.fr/history-heritage/le-pont-transbordeur-de-marseille-1903-1905/).
- [Le Génie Civil, 24 février 1906, article de G. Leinekugelle Le Cocq](https://www.afgc.asso.fr/app/uploads/2024/08/TransbordeurMarseille_LeGC-n17-19060224.pdf) : tours en treillis de 86,625 m, entraxe 165 m, passage sous poutre 50,08 m, deux poutres espacées de 8 m, travée articulée parabolique centrale de 34,60 m. Nacelle de 10 × 12 m, chaussée centrale de 8 m et trottoirs latéraux de 2 m, suspension à 30 câbles, chariot électrique sous les poutres. Plateformes et ancrages arrière représentés.
- [Musées de Marseille, Regards anonymes, photographies et description de Paul Masson (1922)](https://www.afgc.asso.fr/app/uploads/2024/08/TransbordeurMarseille_ExtraitRegardAnonyme.pdf) : treuil côté sud, câble sans fin, passerelles hautes et escaliers en spirale, pavillon de la buvette au nord. L’ascenseur électrique n’existait que dans la tour nord, ajouté en 1907 ; 250 marches dans chaque tour.
- [Photographie Séeberger de la nacelle](https://commons.wikimedia.org/wiki/File:Marseille_Pont_Transbordeur_nacelle.jpg) : auvents sur les côtés, voie centrale ouverte, cabine surélevée du conducteur, suspentes obliques.
- [Métropole Aix-Marseille-Provence, publication historique](https://fr.linkedin.com/posts/m%C3%A9tropole-aix-marseille-provence_unjourenprovence-marseille-marseille-activity-7273985167742914560-dA9A) : traversée de 90 secondes par temps calme.

## Limites de la restitution

Dimensions principales issues de l’article original ; implantation recalée approximativement sur les quais modernes de la scène, pas sur un relevé géomètre. Repère nord x=−645 m, z=175 m ; rive sud à 165 m avec décalage est de 22 m. Teinte, sections secondaires, pavillons, cabine et disposition détaillée des escaliers interprétés d’après les photos. Vitesse de l’ascenseur (2 m/s), temps d’embarquement et accélération de la nacelle sont adaptés au jeu. La durée de mouvement de la nacelle est de 90 secondes, hors fermeture des barrières.

Géométrie originale regroupée en quelques maillages et matériaux, créée une fois par session ; aucune photographie d’archive utilisée comme texture. Colliders de marche distincts du treillis décoratif, compatible avec les surfaces au-dessus de l’eau.

## Sortie des escaliers — correction du 11 octobre 2026

La dernière marche rejoint un quart de tour horizontal et un palier extérieur contournant le montant du pylône. Une ouverture dans le garde-corps relie ce palier à la passerelle ; les marches descendantes restent accessibles. Tests avec CharacterController réel : montée des dernières marches et sortie sur la passerelle dans les deux tours, descente complète au quai, ascenseur, traversée haute et nacelle (6/6 réussis ; `Docs/transbordeur-stair-tests.json`).
