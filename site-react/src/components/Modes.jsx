import { useState } from 'react'
import { ORI } from '../data.js'
import { Heart } from './HowItWorks.jsx'

function Lives() {
  const [lives, setLives] = useState(3)
  const panic = lives === 1

  return (
    <div className={`lives${panic ? ' panic' : ''}`}>
      <div className="hearts">
        {[0, 1, 2].map(i => (
          <span key={i} className={i >= lives ? 'off' : ''}><Heart /></span>
        ))}
      </div>
      <div>
        <h3>Quand il ne reste qu'une vie</h3>
        <p>Le cœur bat, la musique accélère et l'écran tremble légèrement jusqu'au prochain checkpoint.</p>
        <button className="btn alt" type="button" onClick={() => setLives(panic ? 3 : lives - 1)}>
          {panic ? 'Atteindre le checkpoint' : 'Perdre une vie'}
        </button>
      </div>
    </div>
  )
}

export default function Modes() {
  return (
    <section className="band modes torn" id="modes">
      <div className="wrap">
        <h2>Seul contre le BOT, ou à deux sur la borne</h2>
        <div className="duo">
          <div className="mode">
            <div className="split" style={{ gridTemplateColumns: '1fr' }}>
              <div><img src={ORI + 'renard/BOT/renard_course.svg'} alt="Renard gris du BOT" style={{ width: '30%' }} /></div>
            </div>
            <h3>Solo contre le BOT</h3>
            <p>Affronte un adversaire contrôlé par le jeu, en papier gris, sur tout le parcours.</p>
          </div>
          <div className="mode">
            <div className="split">
              <div><img src={ORI + 'avion/J1/avion_vol-plane.svg'} alt="Avion orange du joueur 1" /></div>
              <div><img src={ORI + 'avion/J2/avion_vol-plane.svg'} alt="Avion bleu du joueur 2" /></div>
            </div>
            <h3>Deux joueurs, écran scindé</h3>
            <p>Sur la même borne, joueur 1 en orange et joueur 2 en bleu. Le premier à franchir la ligne d'arrivée gagne.</p>
          </div>
        </div>
        <Lives />
      </div>
    </section>
  )
}
