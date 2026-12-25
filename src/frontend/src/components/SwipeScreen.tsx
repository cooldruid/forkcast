import type { Card } from '../api/Card'
import { RecipeImage } from './RecipeImage'
import { SwipeCard } from './SwipeCard'

interface SwipeScreenProps {
  cards: Card[]
  position: number
  paused: boolean
  onSwipe: (url: string, liked: boolean) => void
}

export function SwipeScreen({ cards, position, paused, onSwipe }: SwipeScreenProps) {
  const next = cards[position + 1]

  return (
    <div className="swipe">
      <p className="progress" aria-live="polite">
        {position + 1} of {cards.length}
      </p>
      <div className="deck">
        {next && (
          <div key={`next-${next.url}`} className="card next" aria-hidden="true">
            <RecipeImage url={next.imageUrl} />
            <div className="card-text">
              <h2>{next.title}</h2>
            </div>
          </div>
        )}
        <SwipeCard key={cards[position].url} card={cards[position]} paused={paused} onSwipe={onSwipe} />
      </div>
    </div>
  )
}
