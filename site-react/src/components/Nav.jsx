import { A, LINKS } from '../data.js'

const items = [
  ['#trailer', 'Trailer'], ['#jeu', 'Le jeu'], ['#formes', 'Origamis'],
  ['#biomes', 'Biomes'], ['#modes', 'Modes'], ['#classement', 'Classement'], ['#avis', 'Avis'], ['#equipe', 'Équipe'],
]

export default function Nav() {
  return (
    <nav aria-label="Navigation principale">
      <div className="wrap">
        <a className="brand" href="#top"><img src={A + 'img/logo.webp'} alt="" />Course d'Origami</a>
        <ul>
          {items.map(([href, label]) => <li key={href}><a href={href}>{label}</a></li>)}
        </ul>
        <a className="btn" href={LINKS.play} target="_blank" rel="noopener">Jouer</a>
      </div>
    </nav>
  )
}
