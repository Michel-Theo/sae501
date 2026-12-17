export function Heart() {
  return (
    <svg viewBox="0 0 56 56">
      <path d="M28 48 8 28a11 11 0 0 1 20-14 11 11 0 0 1 20 14Z" fill="#d9482b" />
      <path d="M28 48 8 28a11 11 0 0 1 20-14Z" fill="#ef6b4a" />
    </svg>
  )
}

const steps = [
  {
    r: '-1deg', title: 'Choisis la bonne forme',
    text: 'Grenouille, avion, bateau ou renard : chaque obstacle demande la forme adaptée. Le bon pli au bon moment fait toute la différence.',
    icon: <svg viewBox="0 0 56 56"><polygon points="28,4 52,28 28,52 4,28" fill="#e8622c" /><polygon points="28,4 52,28 28,28" fill="#f19e7c" /><polygon points="4,28 28,52 28,28" fill="#be5024" /></svg>,
  },
  {
    r: '.8deg', title: 'Des checkpoints',
    text: 'Chaque mini-jeu validé sert de checkpoint. Entre deux biomes, une transition animée de 5 secondes montre les commandes du prochain mini-jeu.',
    icon: <svg viewBox="0 0 56 56"><polygon points="8,48 28,8 48,48" fill="#2f7fd8" /><polygon points="28,8 48,48 28,40" fill="#1f548f" /><rect x="25" y="20" width="6" height="14" fill="#fff" /><rect x="25" y="37" width="6" height="5" fill="#fff" /></svg>,
  },
  {
    r: '-.6deg', title: 'Trois vies',
    text: "Chaque joueur a 3 vies. À la dernière, le cœur bat, la musique accélère et l'écran tremble jusqu'au prochain checkpoint.",
    icon: <Heart />,
  },
]

export default function HowItWorks() {
  return (
    <section className="band how torn" id="jeu">
      <div className="wrap">
        <h2>Une course, une chaîne de mini-jeux</h2>
        <p className="lead">Un jeu de réflexes frénétique : seul contre un BOT ou à deux sur la borne, tu manies le joystick et les boutons pour transformer ton origami et le faire avancer. Chaque partie dure de 3 à 5 minutes, rythmée par les mini-jeux jusqu'à la ligne d'arrivée.</p>
        <div className="steps">
          {steps.map(s => (
            <div className="step" key={s.title} style={{ '--r': s.r }}>
              {s.icon}
              <h3>{s.title}</h3>
              <p>{s.text}</p>
            </div>
          ))}
        </div>
      </div>
    </section>
  )
}
