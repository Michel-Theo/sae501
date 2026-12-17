# Course d'Origami · projet Unity

Jeu de course arcade pour la borne MMI (toolkit Anatidae), en écran partagé pour 2 joueurs.
Unity **6000.3.23f1**, pipeline intégré, cible **WebGL**.

- Version jouable en ligne : https://leocharlet.github.io/course-origami-unity/
- Le build WebGL n'est pas versionné ici (dossier `Builds/` ignoré) : on le régénère avec Unity (voir plus bas).

## Organisation

| Dossier | Contenu |
| --- | --- |
| `Assets/Scripts/` | Le jeu : `Main.cs` (boucle, menus, entrées de la borne, tutoriel), `Logic.cs` (règles, épreuves, bots), `Render.cs` (dessin de la course), `Gfx.cs` (rendu 2D), `Synth.cs` (sons), `Ui.cs` / `UiData.cs` (écrans de la créa) |
| `Assets/Editor/` | `OrigamiSetup.cs` (build WebGL), `OrigamiSim.cs` (simulation des bots et tests), `OrigamiImport.cs` (réglages d'import des images) |
| `Assets/Resources/ui/` | Écrans et boutons de l'équipe créa, rendus en PNG |
| `Assets/Resources/jeu/` | Éléments de jeu de la créa : rochers, flamme, lave, boule de feu, sol d'eau, cascade, tsunami, confettis… |
| `Assets/Resources/img/` | Personnages (atlas), décors des 3 biomes, obstacles |
| `Assets/Anatidae/` | Toolkit de la borne (scores, saisie du nom) |
| `ProjectSettings/InputManager.asset` | Axes et boutons de la borne (P1_B1 … P2_B6, P1_Start, Coin) |

## Commandes de la borne

Panneau de chaque joueur (voir `panneau-borne.png`) : le joystick, puis 2 rangées de 3 boutons.

```
              B4  B5  B6        ACTION   grenouille  avion
 joystick                  →
              B1  B2  B3        ACTION   bateau      renard
```

- Colonne de gauche (B1 / B4) : **ACTION** (sauter, monter, pagayer…) et valider dans les menus.
- Carré de droite : les **4 formes**.
- START : pause. B2 ou Échap : retour dans les menus.
- Au clavier : J1 = 1-4 (formes), Espace (action), ZQSD ; J2 = U I O P, Entrée, flèches.

## Construire et tester

Depuis le dossier du projet, Unity fermé :

```
unity run --no-tail --timeout 3000 --log-file build.log . -- -buildTarget WebGL -executeMethod OrigamiSetup.BuildWebGL
unity run --no-tail --timeout 3000 --log-file sim.log . -- -executeMethod OrigamiSim.Bots
```

Le build sort dans `Builds/CourseOrigami/` (index.html, Build/, info.json, thumbnail.png) : c'est ce dossier qu'on copie sur la borne.

Raccourcis de test dans l'adresse du build : `#mg=riviere` (ou un autre nom d'épreuve) lance une course à cette épreuve, `#fin=victoire` (ou `brule`, `detrempe`, `dechire`) ouvre un écran de fin.
