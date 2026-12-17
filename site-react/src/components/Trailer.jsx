import { useState } from 'react'
import { LINKS, ORI, TRAILER } from '../data.js'

function Player() {
  const [videoReady, setVideoReady] = useState(false)

  if (TRAILER.youtube) {
    return (
      <iframe
        src={`https://www.youtube-nocookie.com/embed/${encodeURIComponent(TRAILER.youtube)}`}
        title="Trailer de Course d'Origami"
        allow="autoplay; encrypted-media; picture-in-picture"
        allowFullScreen
      />
    )
  }
  return (
    <>
      {TRAILER.mp4 && (
        <video src={TRAILER.mp4} controls preload="metadata" playsInline hidden={!videoReady} onLoadedMetadata={() => setVideoReady(true)} />
      )}
      {!videoReady && (
        <div className="soon">
          <div>
            <img src={ORI + 'grenouille/J1/grenouille_saut.svg'} alt="" />
            <b>Le trailer arrive ici</b>
            <p>En attendant, il est sur <a href={LINKS.youtube} target="_blank" rel="noopener">YouTube</a>.</p>
          </div>
        </div>
      )}
    </>
  )
}

export default function Trailer() {
  return (
    <section className="band trailer torn" id="trailer">
      <div className="wrap grid">
        <div>
          <h2>Le trailer</h2>
          <p className="lead">40 secondes pour découvrir le monde du jeu : trois biomes, quatre formes d'origami, le mode deux joueurs en écran scindé et la panique qui monte quand le danger se rapproche.</p>
          <div className="cta" style={{ justifyContent: 'flex-start' }}>
            <a className="btn" href={LINKS.play} target="_blank" rel="noopener">Essayer le jeu</a>
            <a className="btn alt" href={LINKS.youtube} target="_blank" rel="noopener">Voir sur YouTube</a>
          </div>
        </div>
        <div className="screen"><Player /></div>
      </div>
    </section>
  )
}
