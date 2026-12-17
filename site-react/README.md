# Course d'Origami — site de présentation

Site vitrine du jeu, en React + Vite.

## Commandes

```bash
npm install      # une seule fois
npm run dev      # serveur de dev avec rechargement à chaud (http://localhost:5173)
npm run build    # génère le site final dans dist/
npm run preview  # sert dist/ pour vérifier le build
```

Pour mettre en ligne : copier le **contenu** de `dist/` sur l'hébergement (VPS, GitHub Pages…).
Le build utilise des chemins relatifs (`base: './'`), il marche donc aussi dans un sous-dossier.

## Le vrai jeu dans le site

Le header et les fenêtres des biomes affichent **le vrai jeu**, copié dans `public/game/` et joué en direct par deux bots
(composant `src/components/GameView.jsx`, une iframe qui ne tourne que lorsqu'elle est visible).

Pour récupérer la dernière version du jeu :

```bash
npm run sync-game
```

Le script `scripts/sync-game.mjs` clone https://github.com/leocharlet/course-origami, copie `index.html` et `assets/`,
puis ajoute un petit mode vitrine (`?vitrine` : course entre deux bots, sans menu ni son, relancée en boucle ;
`?biome=fire|water|wind` : la course commence par ce biome). Si le jeu change trop, le script s'arrête et indique
quel morceau du patch ne s'applique plus.

## Où modifier quoi

- `src/data.js` : tous les textes et données (liens, trailer, formes et poses, devlogs, galerie, feuille de route, équipe).
  - Trailer : `TRAILER.youtube` (identifiant de la vidéo) ou `TRAILER.mp4` (fichier mis dans `public/assets/`).
- `src/components/` : un composant par section (`Hero`, `Trailer`, `HowItWorks`, `Forms`, `Biomes`, `Modes`, `Devlog`, `Team`, `Footer`).
- `src/index.css` : tout le style.
- `public/assets/` : images (`img/`) et SVG des origamis (`origamis/<forme>/<J1|J2|BOT|degats>/`).
- `public/game/` : copie du jeu (ne pas modifier à la main, utiliser `npm run sync-game`).

## Installation

    npm install
    npm run sync-game   # copie le vrai jeu dans public/game/ (pas versionné)
    npm run dev

## Mise en ligne

Le site est en ligne sur https://mmi24e13.mmi-troyes.fr/origami/ (VPS, dossier `~/public_html/origami/`).
Pour publier une nouvelle version : `npm run deploy` (build puis envoi en ssh, compte `mmi24e13`, clé ssh requise).

## Classement

Relié à l'API du serveur Anatidae de la borne (`src/leaderboard.js`). Copier `.env.example` en `.env` et y mettre
l'adresse du serveur (`VITE_ANATIDAE_URL`) et le dossier du jeu (`VITE_ANATIDAE_GAME`), puis rebuild.
Tant que le jeu n'est pas sur la borne, l'encart affiche des scores d'exemple.

## Avis des joueurs

Section « Vos avis » : `src/components/Reviews.jsx`, enregistrés par `public/api/avis.php` sur le VPS
(données dans `~/public_html/origami/api/data/avis.json`, dossier interdit au web et inscriptible par `www-data`).
En dev, Vite redirige `/api` vers le VPS : un avis posté en local est donc publié en ligne.

Page admin pour supprimer les avis : https://mmi24e13.mmi-troyes.fr/origami/admin/ (non liée depuis le site, non indexée),
connexion avec la clé de modération (`~/public_html/origami/api/config.php`, sur le serveur seulement).
Tant qu'aucun vrai avis n'est publié, le site affiche des avis d'exemple signalés comme tels (`EXEMPLES` dans Reviews.jsx).

Ou en ligne de commande :

    curl -X POST -H "Content-Type: application/json" \
      -d '{"action":"supprimer","id":"ID_DE_L_AVIS","cle":"LA_CLE"}' \
      https://mmi24e13.mmi-troyes.fr/origami/api/avis.php

L'id de chaque avis est visible dans https://mmi24e13.mmi-troyes.fr/origami/api/avis.php
