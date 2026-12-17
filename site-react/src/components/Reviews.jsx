import { useEffect, useId, useState } from 'react'
import { ORI } from '../data.js'

// Avis des joueurs, stockés sur le VPS par public/api/avis.php (en dev, Vite redirige /api vers le VPS).
const API = import.meta.env.BASE_URL + 'api/avis.php'
const PAGE = 6
const NOTE_LABELS = ['', 'Bof', 'Pas mal', 'Bien', 'Très bien', 'Génial !']
const SPRITES = ['grenouille/J1/grenouille_saut', 'avion/J1/avion_vol-plane', 'bateau/J1/bateau_flotte', 'renard/J1/renard_course',
  'grenouille/J2/grenouille_saut', 'avion/J2/avion_vol-plane', 'bateau/J2/bateau_flotte', 'renard/J2/renard_course']
const spriteFor = id => SPRITES[[...id].reduce((h, c) => h + c.charCodeAt(0), 0) % SPRITES.length]
const date = d => new Date(d).toLocaleDateString('fr-FR', { day: 'numeric', month: 'long', year: 'numeric' })
const EMPTY = { nom: '', note: 0, texte: '', site: '' }

// Avis d'exemple, affichés (avec un bandeau « Exemples ») tant qu'aucun vrai avis n'a été publié.
// Ils ne sont pas enregistrés sur le serveur et disparaissent dès le premier vrai avis.
const EXEMPLES = [
  ['Exemple-renard', 5, "Le passage du volcan au tsunami en bateau, c'est le meilleur moment du jeu. On a enchaîné cinq parties à deux sans s'arrêter.", 6],
  ['Exemple-avion', 4, "Le couloir de vent en avion est super dur au début, mais une fois qu'on a compris le souffle ça passe. J'aurais aimé un biome de plus !", 5],
  ['Exemple-grenouille', 5, "Les origamis sont trop mignons et le décor en papier est magnifique sur la borne.", 4],
  ['Exemple-bateau', 3, "Sympa mais la tornade m'a eu à chaque fois. Le mode à deux en écran scindé est vraiment fun.", 3],
  ['Exemple-papier', 4, "Simple à comprendre, un joystick et un bouton suffisent. Parfait pour une partie rapide entre deux cours.", 2],
  ['Exemple-tsunami', 5, "Quand il ne reste qu'une vie et que l'écran tremble, la pression monte. Très bonne idée !", 1],
].map(([nom, note, texte, jours], i) => ({ id: 'exemple' + i, nom, note, texte, date: new Date(Date.UTC(2026, 11, 11 - jours * 2, 14)).toISOString(), exemple: true }))

function Stars({ n, size = 18 }) {
  return (
    <span className="stars" style={{ '--s': size + 'px' }} role="img" aria-label={`${n} sur 5`}>
      {[1, 2, 3, 4, 5].map(i => <i key={i} className={i <= Math.round(n) ? 'on' : ''} />)}
    </span>
  )
}

function ReviewForm({ onAdded }) {
  const id = useId()
  const [form, setForm] = useState(EMPTY)
  const [hover, setHover] = useState(0)
  const [state, setState] = useState({ status: 'idle', message: '' })
  const set = (k, v) => setForm(f => ({ ...f, [k]: v }))

  async function submit(e) {
    e.preventDefault()
    if (!form.note) return setState({ status: 'error', message: 'Choisis une note de 1 à 5 étoiles.' })
    setState({ status: 'sending', message: '' })
    try {
      const res = await fetch(API, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(form) })
      const json = await res.json().catch(() => ({}))
      if (!res.ok) return setState({ status: 'error', message: json.erreur || "L'avis n'a pas pu être envoyé. Réessaie dans un moment." })
      if (json.avis) onAdded(json.avis)
      setForm(EMPTY)
      setState({ status: 'sent', message: 'Merci ! Ton avis est publié.' })
    } catch {
      setState({ status: 'error', message: "Impossible de joindre le serveur. Vérifie ta connexion et réessaie." })
    }
  }

  const shown = hover || form.note
  return (
    <form className="review-form" onSubmit={submit}>
      <h3>Donne ton avis</h3>
      <fieldset className="star-input" onMouseLeave={() => setHover(0)}>
        <legend>Ta note</legend>
        <div className="star-row">
          {[1, 2, 3, 4, 5].map(n => (
            <label key={n} className={n <= shown ? 'on' : ''} onMouseEnter={() => setHover(n)}>
              <input type="radio" name={id + 'note'} value={n} checked={form.note === n} onChange={() => set('note', n)} />
              <span className="sr">{n} étoile{n > 1 ? 's' : ''} : {NOTE_LABELS[n]}</span>
            </label>
          ))}
          <span className="star-word" aria-hidden="true">{NOTE_LABELS[shown]}</span>
        </div>
      </fieldset>
      <label className="field">
        <span>Pseudo</span>
        <input value={form.nom} onChange={e => set('nom', e.target.value)} required minLength={2} maxLength={24} autoComplete="nickname" placeholder="Ex. : ORI" />
      </label>
      <label className="field">
        <span>Ton avis <small>{form.texte.length}/600</small></span>
        <textarea value={form.texte} onChange={e => set('texte', e.target.value)} required minLength={10} maxLength={600} rows={4}
          placeholder="Qu'as-tu pensé du jeu ? Ta forme préférée, le biome le plus dur…" />
      </label>
      {/* champ piège pour les robots : invisible pour les humains */}
      <label className="trap" aria-hidden="true">Site web<input tabIndex={-1} autoComplete="off" value={form.site} onChange={e => set('site', e.target.value)} /></label>
      <button className="btn" type="submit" disabled={state.status === 'sending'}>{state.status === 'sending' ? 'Envoi…' : 'Publier mon avis'}</button>
      <p className={`form-msg ${state.status}`} role="status" aria-live="polite">{state.message}</p>
      <p className="form-note">Ton avis est publié tout de suite avec ton pseudo. Pas de liens, et reste correct : l'équipe peut supprimer les messages déplacés.</p>
    </form>
  )
}

export default function Reviews() {
  const [data, setData] = useState({ status: 'loading', avis: [] })
  const [count, setCount] = useState(PAGE)

  useEffect(() => {
    const ctrl = new AbortController()
    fetch(API, { signal: ctrl.signal })
      .then(r => (r.ok ? r.json() : Promise.reject(r.status)))
      .then(json => setData({ status: 'ok', avis: json.avis || [] }))
      .catch(e => e?.name !== 'AbortError' && setData({ status: 'error', avis: [] }))
    return () => ctrl.abort()
  }, [])

  // pas encore de vrai avis : on montre les exemples
  const exemples = data.status !== 'loading' && data.avis.length === 0
  const avis = exemples ? EXEMPLES : data.avis
  const total = avis.length
  const moyenne = total ? avis.reduce((s, a) => s + a.note, 0) / total : 0
  const parNote = [5, 4, 3, 2, 1].map(n => [n, avis.filter(a => a.note === n).length])
  const added = a => { setData(d => ({ status: 'ok', avis: [a, ...d.avis] })); setCount(c => Math.max(c, PAGE)) }

  return (
    <section className="band avis torn" id="avis">
      <div className="wrap">
        <h2>Vos avis</h2>
        <p className="lead">Tu as joué à Course d'Origami sur la borne ou en ligne ? Dis-nous ce que tu en as pensé.</p>

        <div className="avis-grid">
          <div>
            {exemples && (
              <p className="sample">
                {data.status === 'error' ? 'Les avis ne sont pas disponibles pour le moment. ' : 'Aucun avis pour l\'instant : sois le premier ! '}
                En attendant, voici des avis d'exemple.
              </p>
            )}
            {total > 0 && (
              <div className={`avis-summary${exemples ? ' is-sample' : ''}`}>
                <div className="avg"><b>{moyenne.toLocaleString('fr-FR', { maximumFractionDigits: 1 })}</b><span>/5</span></div>
                <div><Stars n={moyenne} size={24} /><p>{total} avis</p></div>
                <ul className="dist" aria-label="Répartition des notes">
                  {parNote.map(([n, c]) => (
                    <li key={n}><span>{n}★</span><i style={{ '--w': (c / total) * 100 + '%' }} /><span>{c}</span></li>
                  ))}
                </ul>
              </div>
            )}

            {data.status === 'loading' && <p className="empty">Chargement des avis…</p>}

            <ul className="avis-list">
              {avis.slice(0, count).map(a => (
                <li key={a.id} className={`avis-card${a.exemple ? ' is-sample' : ''}`}>
                  {a.exemple && <span className="tag">Exemple</span>}
                  <img src={`${ORI}${spriteFor(a.id)}.svg`} alt="" />
                  <div className="avis-head"><b>{a.nom}</b><Stars n={a.note} /></div>
                  <p>{a.texte}</p>
                  <time dateTime={a.date}>{date(a.date)}</time>
                </li>
              ))}
            </ul>
            {total > count && <button className="btn alt more" type="button" onClick={() => setCount(c => c + PAGE)}>Voir plus d'avis ({total - count})</button>}
          </div>

          <ReviewForm onAdded={added} />
        </div>
      </div>
    </section>
  )
}
