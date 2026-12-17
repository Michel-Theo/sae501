import { useState } from 'react'
import { DAMAGES, FORMS, ORI, POSE_LABELS, RUNNERS } from '../data.js'

export default function Forms() {
  const [formIndex, setFormIndex] = useState(0)
  const [runner, setRunner] = useState('J1')
  const [pose, setPose] = useState(FORMS[0].poses[0])
  const [damage, setDamage] = useState('')

  const form = FORMS[formIndex]
  const src = damage
    ? `${ORI}${form.id}/degats/${form.id}_${damage}.svg`
    : `${ORI}${form.id}/${runner}/${form.id}_${pose}.svg`
  const stateLabel = damage ? DAMAGES.find(d => d.id === damage).label : POSE_LABELS[pose]

  const pickForm = i => { setFormIndex(i); setPose(FORMS[i].poses[0]); setDamage('') }
  const pickRunner = id => { setRunner(id); setDamage('') }
  const pickPose = p => { setPose(p); setDamage('') }

  return (
    <section className="band forms torn" id="formes">
      <div className="wrap">
        <h2>Quatre formes, un seul morceau de papier</h2>
        <p className="lead">Chaque origami a plusieurs poses, une par situation de jeu, pour être lisible d'un coup d'œil en pleine panique. En écran scindé, chaque coureur a sa couleur de papier.</p>
        <div className="lab">
          <div>
            <div className="tabs" role="tablist">
              {FORMS.map((f, i) => (
                <button key={f.id} type="button" className="tab" role="tab" aria-selected={i === formIndex} onClick={() => pickForm(i)}>
                  <img src={`${ORI}${f.id}/J1/${f.id}_${f.poses[0]}.svg`} alt="" />{f.short}
                </button>
              ))}
            </div>
            <h3>{form.name}</h3>
            <p>{form.text}</p>

            <p className="small">Coureur</p>
            <div className="row">
              {RUNNERS.map(r => (
                <button key={r.id} type="button" className={`chip ${r.cls}`} aria-pressed={!damage && runner === r.id} onClick={() => pickRunner(r.id)}>{r.label}</button>
              ))}
            </div>

            <p className="small">Poses</p>
            <div className="row">
              {form.poses.map(p => (
                <button key={p} type="button" className="chip" aria-pressed={!damage && pose === p} onClick={() => pickPose(p)}>{POSE_LABELS[p]}</button>
              ))}
            </div>

            <p className="small">Dégâts</p>
            <div className="row">
              {DAMAGES.map(d => (
                <button key={d.id} type="button" className="chip" aria-pressed={damage === d.id} onClick={() => setDamage(d.id)}>{d.label}</button>
              ))}
            </div>
          </div>

          <div className="stage">
            <span className="tag">{damage ? 'Dégâts' : RUNNERS.find(r => r.id === runner).label}</span>
            {/* la clé change à chaque image : l'animation "pop" rejoue */}
            <img key={src} className="pop" src={src} alt={`${form.name}, ${stateLabel.toLowerCase()}`} />
          </div>
        </div>
      </div>
    </section>
  )
}
