import { BIOMES, ORI } from '../data.js'
import GameView from './GameView.jsx'

// identifiant du biome dans le jeu et couleur de fond, prise dans la palette du jeu (constante BIOME) :
// ciel du volcan, bleu des vagues, gris-vert de la tornade (bien distincts l'un de l'autre)
const GAME = { volcan: ['fire', '#f45e33'], tsunami: ['water', '#0b59a6'], tornade: ['wind', '#46524f'] }
const FORM_NAMES = { avion: 'Avion', grenouille: 'Grenouille', renard: 'Renard', bateau: 'Bateau' }
const FIRST_POSE = { avion: 'vol-plane', grenouille: 'saut', renard: 'course', bateau: 'pagaie' }
const sprite = form => `${ORI}${form}/J1/${form}_${FIRST_POSE[form]}.svg`

export default function Biomes() {
  return (
    <div id="biomes">
      <section className="band biomes-intro torn">
        <div className="wrap">
          <h2>Trois biomes, neuf épreuves</h2>
          <p className="lead">L'ordre des biomes est tiré au hasard à chaque partie. Chaque biome enchaîne trois épreuves de 5 à 7 secondes, et chacune exige une forme, annoncée à l'écran. Avec la mauvaise forme, on ralentit, on coule ou on tombe, et la menace, toujours visible à gauche de l'écran, regagne du terrain.</p>
        </div>
      </section>

      {BIOMES.map((b, i) => (
        <section key={b.id} className="band biome torn" style={{ background: GAME[b.id][1] }}>
          <div className="wrap">
            <div>
              <p className="kicker">Biome {i + 1} · {b.element}</p>
              <h2>{b.name}</h2>
              <p>{b.text}</p>
              <ul className="trials">
                {b.trials.map(tr => (
                  <li key={tr.name}>
                    <img src={sprite(tr.form)} alt={FORM_NAMES[tr.form]} />
                    <div><b>{tr.name} <em>· {FORM_NAMES[tr.form]}</em></b><span>{tr.how}</span></div>
                  </li>
                ))}
              </ul>
              <p className="trans"><b>{b.transition.to}</b>{b.transition.text}</p>
            </div>
            <figure className="window">
              <GameView mode="decor" biome={GAME[b.id][0]} label={`Décor du biome ${b.name.toLowerCase()} dans le jeu`} />
              <figcaption>Le décor du jeu</figcaption>
            </figure>
          </div>
        </section>
      ))}
    </div>
  )
}
