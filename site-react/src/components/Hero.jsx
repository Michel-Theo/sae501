import { LINKS } from '../data.js'
import GameView from './GameView.jsx'

export default function Hero() {
  return (
    <header className="hero" id="top">
      {/* la course du vrai jeu, cadrée sur la menace et le joueur 1 (x = 360 sur 1280) */}
      <GameView mode="solo" focusX={0.33} label="Course d'Origami : une course entre deux bots dans le vrai jeu" />
      <div className="hero-shade" aria-hidden="true" />
      <div className="title">
        <p className="tagline">Jeu de course arcade · 1 ou 2 joueurs · 3 à 5 minutes</p>
        <h1>Course d'Origami</h1>
        <p className="lead">Choisis la bonne forme, transforme-toi et échappe à la lave, au tsunami puis à la tornade.</p>
        <div className="cta">
          <a className="btn" href={LINKS.play} target="_blank" rel="noopener">▶ Jouer maintenant</a>
          <a className="btn alt" href="#trailer">Voir le trailer</a>
        </div>
      </div>
    </header>
  )
}
