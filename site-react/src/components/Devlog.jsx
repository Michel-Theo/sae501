import { useRef } from 'react'
import { A, GALLERY, LINKS, POSTS, ROADMAP } from '../data.js'

function Gallery() {
  const ref = useRef(null)
  const step = dir => {
    const el = ref.current
    el.scrollBy({ left: dir * (el.firstElementChild.offsetWidth + 18), behavior: 'smooth' })
  }
  const onKey = e => {
    if (e.key === 'ArrowLeft') step(-1)
    if (e.key === 'ArrowRight') step(1)
  }

  return (
    <>
      <div className="gallery" ref={ref} tabIndex={0} onKeyDown={onKey}>
        {GALLERY.map(g => (
          <figure key={g.src} style={{ '--r': g.r }}>
            <img src={A + 'img/' + g.src} alt={g.alt} loading="lazy" />
            <figcaption>{g.cap}</figcaption>
          </figure>
        ))}
      </div>
      <div className="gnav">
        <button type="button" aria-label="Image précédente" onClick={() => step(-1)}>←</button>
        <button type="button" aria-label="Image suivante" onClick={() => step(1)}>→</button>
      </div>
    </>
  )
}

export default function Devlog() {
  return (
    <section className="band news torn" id="devlog">
      <div className="wrap">
        <h2>Journal de bord</h2>
        <div className="posts">
          {POSTS.map(p => (
            <article className="post" key={p.n}>
              <time dateTime={p.date}>{p.when} · devlog n°{p.n}</time>
              <h3>{p.title}</h3>
              <p>{p.text}</p>
              <a href={`${LINKS.sparkly}/devlog/${p.n}`} target="_blank" rel="noopener">Lire sur Sparkly</a>
            </article>
          ))}
        </div>
        <Gallery />
        <h3 style={{ marginTop: 30 }}>Feuille de route</h3>
        <ol className="road">
          {ROADMAP.map(r => (
            <li key={r.what} className={r.state}><span>{r.when}</span>{r.what}</li>
          ))}
        </ol>
      </div>
    </section>
  )
}
