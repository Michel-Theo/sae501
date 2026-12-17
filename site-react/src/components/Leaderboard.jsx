import { useEffect, useState } from 'react'
import { ORI } from '../data.js'
import { loadScores } from '../leaderboard.js'

const PODIUM_ORDER = [1, 0, 2] // 2e, 1er, 3e
const PODIUM_SPRITE = ['avion/J1/avion_vol-plane', 'renard/J1/renard_course', 'grenouille/J1/grenouille_saut']
const NOTICE = {
  sample: "Scores d'exemple : le classement sera bientôt relié à la borne.",
  pending: "Le jeu n'est pas encore installé sur la borne : en attendant, voici des scores d'exemple.",
  error: "La borne ne répond pas pour le moment : en attendant, voici des scores d'exemple.",
}
const date = d => d ? d.toLocaleDateString('fr-FR', { day: 'numeric', month: 'short' }) : ''

export default function Leaderboard() {
  const [state, setState] = useState({ status: 'loading', rows: [] })

  useEffect(() => {
    const ctrl = new AbortController()
    loadScores(ctrl.signal).then(setState).catch(() => {})
    return () => ctrl.abort()
  }, [])

  const list = state.rows.slice(0, 10)
  const podium = list.slice(0, 3)
  const rest = list.slice(3)

  return (
    <section className="band board torn" id="classement">
      <div className="wrap">
        <h2>Classement</h2>
        <p className="lead">Les meilleurs temps de la borne d'arcade MMI. Un seul score par joueur : son meilleur.</p>

        {NOTICE[state.status] && <p className="sample">{NOTICE[state.status]}</p>}
        {state.status === 'loading' && <p className="empty">Chargement du classement…</p>}
        {state.status === 'ok' && list.length === 0 && <p className="empty">Aucun score sur la borne pour l'instant. À toi d'ouvrir le bal !</p>}

        {podium.length > 0 && (
          <ol className="podium">
            {PODIUM_ORDER.filter(i => podium[i]).map(i => {
              const s = podium[i]
              return (
                <li key={s.id} className={`p${i + 1}`}>
                  <img src={`${ORI}${PODIUM_SPRITE[i]}.svg`} alt="" />
                  <span className="rank">{i + 1}</span>
                  <b className="name">{s.name}</b>
                  <span className="res">{s.result}</span>
                  <span className="meta">{date(s.date)}</span>
                </li>
              )
            })}
          </ol>
        )}

        {rest.length > 0 && (
          <table className="scores">
            <thead><tr><th>Rang</th><th>Joueur</th><th>Score</th><th className="opt">Date</th></tr></thead>
            <tbody>
              {rest.map((s, k) => (
                <tr key={s.id}>
                  <td>{k + 4}</td>
                  <td><b>{s.name}</b></td>
                  <td className="num">{s.result}</td>
                  <td className="opt">{date(s.date)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </section>
  )
}
