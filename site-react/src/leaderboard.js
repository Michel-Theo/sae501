// Classement relié à l'API du serveur Anatidae (la borne d'arcade MMI).
//   GET {serveur}/api/?game={dossier}       → { highscores: [{ name, score, timestamp }] }
//   GET {serveur}/{dossier}/info.json        → config.scoreType ("time" | "distance" | "score"), scoreSort, scoreUnit
// Le serveur garde un seul score par nom (le meilleur). Un score est un entier ; pour "time", ce sont des secondes.
//
// Réglages : fichier .env à la racine de site-react (voir .env.example), ou pour tester sans rebuild :
//   http://localhost:5173/?anatidae=http://localhost:3000&jeu=pong
const params = new URLSearchParams(location.search)
export const SERVER = (params.get('anatidae') || import.meta.env.VITE_ANATIDAE_URL || '').replace(/\/+$/, '')
export const GAME = params.get('jeu') || import.meta.env.VITE_ANATIDAE_GAME || 'course-origami'

// Réglages par défaut tant que le info.json du jeu n'est pas lisible : une course, le meilleur temps gagne.
const DEFAULT_CONFIG = { scoreType: 'time', scoreSort: 'asc', scoreUnit: '' }

// Scores d'exemple, au format Anatidae, affichés tant que le jeu n'est pas sur le serveur.
const SAMPLE = [['ORI', 201], ['KIR', 214], ['FOX', 219], ['ZOE', 236], ['MAX', 248], ['NEO', 263], ['LOU', 275], ['JAD', 288], ['PAP', 301], ['TOM', 322]]
  .map(([name, score], i) => ({ name, score, timestamp: Date.UTC(2026, 11, 4 - i, 15) }))

const two = n => (n < 10 ? '0' : '') + n
export function formatScore(score, { scoreType, scoreUnit }) {
  if (scoreType === 'time') {
    const s = Math.round(score), h = Math.floor(s / 3600), m = Math.floor(s / 60) % 60
    return (h ? h + ':' + two(m) : m) + ':' + two(s % 60)
  }
  if (scoreType === 'distance') return score.toLocaleString('fr-FR') + ' ' + (scoreUnit || 'm')
  return score.toLocaleString('fr-FR')
}

const normalize = (list, config) => list
  .filter(h => h && typeof h.score === 'number')
  .map((h, i) => ({ id: (h.name || '?') + i, name: h.name || '???', score: h.score, date: h.timestamp ? new Date(h.timestamp) : null, result: formatScore(h.score, config) }))
  .sort((a, b) => (config.scoreSort === 'asc' ? a.score - b.score : b.score - a.score))

// status : 'sample' (pas de serveur réglé), 'pending' (le jeu n'est pas encore sur le serveur),
//          'ok' (vrais scores), 'error' (serveur injoignable)
export async function loadScores(signal) {
  if (!SERVER) return { status: 'sample', rows: normalize(SAMPLE, DEFAULT_CONFIG) }
  const game = encodeURIComponent(GAME)
  let res
  try {
    res = await fetch(`${SERVER}/api/?game=${game}`, { signal })
  } catch (e) {
    if (e.name === 'AbortError') throw e
    return { status: 'error', rows: normalize(SAMPLE, DEFAULT_CONFIG) }
  }
  if (res.status === 404) return { status: 'pending', rows: normalize(SAMPLE, DEFAULT_CONFIG) }
  if (!res.ok) return { status: 'error', rows: normalize(SAMPLE, DEFAULT_CONFIG) }
  const json = await res.json()
  const info = await fetch(`${SERVER}/${game}/info.json`, { signal }).then(r => (r.ok ? r.json() : {})).catch(() => ({}))
  const config = { ...DEFAULT_CONFIG, ...(info.config || {}) }
  const list = Array.isArray(json) ? json : json.highscores || []
  return { status: 'ok', rows: normalize(list, config), title: info.name }
}
