import { A, LINKS } from '../data.js'

export default function Footer() {
  return (
    <footer className="band torn">
      <div className="wrap">
        <div>
          <a className="brand" href="#top"><img src={A + 'img/logo.webp'} alt="" />Course d'Origami</a>
          <p>Projet pédagogique BUT MMI · jeu pour borne d'arcade</p>
        </div>
        <div className="links">
          <a href={LINKS.play} target="_blank" rel="noopener">Jouer</a>
          <a href={LINKS.sparkly} target="_blank" rel="noopener">Page Sparkly</a>
          <a href={LINKS.sparkly + '/devlog'} target="_blank" rel="noopener">Devlogs</a>
        </div>
      </div>
    </footer>
  )
}
