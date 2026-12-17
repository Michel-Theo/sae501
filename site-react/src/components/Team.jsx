import { TEAM } from '../data.js'

const initials = name => name.split(' ').map(w => w[0]).join('')

export default function Team() {
  return (
    <section className="band team torn" id="equipe">
      <div className="wrap">
        <h2>L'équipe</h2>
        <p className="lead">Six étudiant·es en BUT MMI, un projet de groupe pour la borne d'arcade.</p>
        <div className="people">
          {TEAM.map(p => (
            <a className="person" key={p.slug} href={`https://sparkly.lbalocchi.fr/u/${p.slug}`} target="_blank" rel="noopener">
              <span className="av" style={{ background: p.color }}>{initials(p.name)}</span>
              <span><b>{p.name}</b><span>{p.role}</span></span>
            </a>
          ))}
        </div>
      </div>
    </section>
  )
}
