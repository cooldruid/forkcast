import type { Card } from '../api/Card'
import { Icon } from './Icon'
import { SwipeCard } from './SwipeCard'

interface SwipeScreenProps {
  cards: Card[]
  position: number
  likedCount: number
  paused: boolean
  onSwipe: (url: string, liked: boolean) => void
  onSeePicks: () => void
}

export function SwipeScreen({ cards, position, likedCount, paused, onSwipe, onSeePicks }: SwipeScreenProps) {
  return (
    <div className="swipe">
      <div className="top-row">
        <span aria-live="polite">
          {position + 1} of {cards.length}
        </span>
        {likedCount > 0 && (
          <button type="button" className="text-button" onClick={onSeePicks}>
            {likedCount === 1 ? 'See my pick' : `See my ${likedCount} picks`} <Icon name="arrowRight" />
          </button>
        )}
      </div>
      <SwipeCard card={cards[position]} next={cards[position + 1]} paused={paused} onSwipe={onSwipe} />
    </div>
  )
}
