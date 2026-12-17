// Chemins des assets (fonctionne aussi quand le site est servi depuis un sous-dossier)
export const A = import.meta.env.BASE_URL + 'assets/'
export const ORI = A + 'origamis/'

export const LINKS = {
  play: 'https://leocharlet.github.io/course-origami-unity/',
  sparkly: 'https://sparkly.lbalocchi.fr/p/course-d-origami',
  youtube: 'https://youtu.be/27lrpAwGoN0',
}

// Trailer : identifiant YouTube, ou laisser vide et mettre un fichier dans mp4 (ex. A + 'trailer.mp4')
export const TRAILER = { youtube: '27lrpAwGoN0', mp4: '' }

export const FORMS = [
  { id: 'grenouille', name: 'La grenouille', short: 'grenouille', text: 'Elle saute par-dessus les obstacles. Aplatie, elle passe sous les débris.', poses: ['attente', 'saut', 'atterrissage', 'aplatie', 'touche'] },
  { id: 'avion', name: "L'avion", short: 'avion', text: "Il plane sur les courants d'air, monte, descend et s'incline pour éviter les obstacles.", poses: ['vol-plane', 'montee', 'descente', 'inclinaison', 'touche'] },
  { id: 'bateau', name: 'Le bateau', short: 'bateau', text: "Il traverse les rapides à la pagaie, tant qu'il ne prend pas l'eau.", poses: ['flotte', 'pagaie', 'rempli-d-eau', 'coule'] },
  { id: 'renard', name: 'Le renard', short: 'renard', text: 'Il court vite sur la terre ferme, saute, esquive en haut ou en bas, et lutte contre le vent.', poses: ['course', 'saut', 'esquive-haut', 'esquive-bas', 'vent', 'touche'] },
]

export const POSE_LABELS = {
  'vol-plane': 'Vol plané', montee: 'Montée', descente: 'Descente', inclinaison: 'Inclinaison', touche: 'Touché',
  attente: 'Attente', saut: 'Saut', atterrissage: 'Atterrissage', aplatie: 'Aplatie',
  flotte: 'Flotte', pagaie: 'Pagaie', 'rempli-d-eau': "Rempli d'eau", coule: 'Coule',
  course: 'Course', 'esquive-haut': 'Esquive haute', 'esquive-bas': 'Esquive basse', vent: 'Vent',
}

export const RUNNERS = [
  { id: 'J1', label: 'Joueur 1', cls: 'c1' },
  { id: 'J2', label: 'Joueur 2', cls: 'c2' },
  { id: 'BOT', label: 'BOT', cls: 'c3' },
]

export const DAMAGES = [
  { id: 'brule', label: 'Brûlé' },
  { id: 'dechire', label: 'Déchiré' },
  { id: 'detrempe', label: 'Détrempé' },
]

export const POSTS = [
  { n: 6, date: '2026-12-03', when: '3 décembre 2026', title: 'Trailer et la suite', text: 'Le trailer est en ligne. Prochaine étape : porter le projet sous Unity et le tester sur la vraie borne (joystick, boutons, écran), avec une nouvelle liste de corrections prioritaires.' },
  { n: 5, date: '2026-11-27', when: '27 novembre 2026', title: 'Personnages en origami', text: 'Chaque forme a plusieurs poses : la grenouille au repos, en plein saut, aplatie pour esquiver les débris, ou touchée. Orange pour J1, bleu pour J2, gris pour le BOT.' },
]

export const GALLERY = [
  { src: 'devlog5-1.webp', alt: 'Avion en papier orange', cap: "L'avion, joueur 1", r: '-1deg' },
  { src: 'devlog5-2.webp', alt: 'Recherche de personnage en origami', cap: 'Recherches de personnages', r: '1deg' },
  { src: 'devlog5-3.webp', alt: 'Recherche de personnage en origami', cap: 'Recherches de personnages', r: '-.5deg' },
  { src: 'devlog5-4.webp', alt: 'Renard bleu touché', cap: 'Le renard du joueur 2, touché', r: '1.2deg' },
]

export const ROADMAP = [
  { when: 'Novembre · terminé', what: 'Conception', state: 'done' },
  { when: 'Novembre · terminé', what: 'Prototypage', state: 'done' },
  { when: 'Nov. – déc. · en cours', what: 'Développement', state: 'now' },
  { when: 'Décembre · en cours', what: 'Tests et ajustements', state: 'now' },
  { when: 'Décembre · en cours', what: 'Intégration complète', state: 'now' },
  { when: 'Janvier 2027 · à venir', what: 'Validation et déploiement', state: '' },
]

export const TEAM = [
  { name: 'Alexandra Nguyen', role: 'Cheffe de projet', slug: 'alexandra-nguyen', color: '#e8622c' },
  { name: 'Theo Michel', role: 'Développement', slug: 'theo-michel', color: '#2f7fd8' },
  { name: 'Leo Charlet', role: 'Développement', slug: 'leo-charlet', color: '#1f548f' },
  { name: 'Evan Zivic', role: 'Créa / Com', slug: 'evan-zivic', color: '#d9482b' },
  { name: 'Celia Laut', role: 'Créa / Com', slug: 'celia-laut', color: '#6f7c8c' },
  { name: 'Lison Gely', role: 'Créa / Com', slug: 'lison-gely', color: '#be5024' },
]

// Biomes et épreuves (d'après le README du jeu) : chaque épreuve exige une forme.
export const BIOMES = [
  {
    id: 'volcan', name: 'Le volcan', element: 'le feu', menace: 'La lave',
    text: "La lave poursuit les joueurs : le sol s'effondre, les rivières de lave montent et le ciel crache des boules de feu.",
    transition: { to: 'Vers le tsunami', text: "L'origami saute d'une falaise en avion, atterrit sur un nénuphar… et un tsunami apparaît." },
    trials: [
      { name: 'Gouffre de lave', form: 'avion', how: "Maintenir l'action pour monter : l'air chaud porte l'avion au-dessus des jets et sous les coulées." },
      { name: 'Rivière de lave', form: 'grenouille', how: "Sauter en rythme sur 4 pierres qui s'enfoncent de plus en plus vite." },
      { name: 'Pluie de feu', form: 'renard', how: 'Joystick haut / bas pour changer de couloir et éviter les impacts annoncés.' },
    ],
  },
  {
    id: 'tsunami', name: 'Le tsunami', element: "l'eau", menace: 'La vague géante',
    text: 'Une vague géante menace de ramollir le papier et de le faire couler.',
    transition: { to: 'Vers la tornade', text: "L'origami surfe la vague en bateau et se fait propulser vers des hauteurs venteuses." },
    trials: [
      { name: 'Tourbillon', form: 'bateau', how: "Marteler l'action pour pagayer et sortir du tourbillon." },
      { name: 'Nénuphars', form: 'grenouille', how: 'Viser un nénuphar sec au joystick, puis sauter avant qu’il ne coule.' },
      { name: 'Paquets de mer', form: 'bateau', how: 'Secouer le joystick gauche / droite pour écoper.' },
    ],
  },
  {
    id: 'tornade', name: 'La tornade', element: 'le vent', menace: 'La tornade',
    text: "Des rafales violentes dévient les trajectoires : il faut s'accrocher jusqu'au bout.",
    transition: { to: 'Transition finale', text: "Le personnage est éjecté de la tornade et atterrit au fond d'un canyon." },
    trials: [
      { name: 'Couloir de vent', form: 'avion', how: 'Joystick haut / bas pour voler ; les anneaux d’air rechargent le souffle.' },
      { name: 'Crête étroite', form: 'renard', how: "Marteler l'action pour tenir pendant les rafales." },
      { name: 'Débris rasants', form: 'grenouille', how: 'Maintenir pour s’aplatir sous les débris, relâcher pour sauter.' },
    ],
  },
]
