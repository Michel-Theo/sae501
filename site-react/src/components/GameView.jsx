import { useEffect, useRef, useState } from 'react'

const GAME = import.meta.env.BASE_URL + 'game/index.html'

// Le vrai jeu (public/game, voir scripts/sync-game.mjs) en mode vitrine, dans une iframe.
//   mode="course" : course entre deux bots, écran scindé complet (16:9)
//   mode="solo"   : course entre deux bots, seulement la vue du joueur 1, sans interface
//   mode="decor"  : l'écran titre animé du jeu (le parcours qui défile, sans joueurs)
// En solo et décor, la vue (1280×352) est agrandie pour couvrir tout le conteneur ;
// focusX = abscisse de la vue (0 à 1) à garder au centre.
// biome = 'fire' | 'water' | 'wind' : commence par ce biome (et boucle dessus en mode décor).
// L'iframe n'est chargée que lorsqu'elle est visible, pour ne pas faire tourner plusieurs jeux à la fois.
export default function GameView({ mode = 'course', biome, focusX = 0.5, className = '', label }) {
  const ref = useRef(null)
  const [visible, setVisible] = useState(false)

  useEffect(() => {
    const observer = new IntersectionObserver(([entry]) => setVisible(entry.isIntersecting), { rootMargin: '200px' })
    observer.observe(ref.current)
    return () => observer.disconnect()
  }, [])

  const flag = { course: '', solo: '&solo', decor: '&fond' }[mode]
  const src = `${GAME}?vitrine${flag}${biome ? '&biome=' + biome : ''}`
  const cover = mode !== 'course'
  return (
    <div ref={ref} className={`game-view ${cover ? 'cover' : 'split'} ${className}`} style={cover ? { '--fx': focusX } : undefined}>
      {visible && <iframe src={src} title={label || "Course d'Origami, démo du jeu"} tabIndex={-1} />}
    </div>
  )
}
