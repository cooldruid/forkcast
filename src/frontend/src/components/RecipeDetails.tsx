import type { Card } from '../api/Card'
import { formatTime } from '../session/formatTime'

interface RecipeDetailsProps {
  card: Card
}

export function RecipeDetails({ card }: RecipeDetailsProps) {
  return (
    <span className="details">
      {card.totalMinutes !== null && <span>{formatTime(card.totalMinutes)}</span>}
      <span>{card.source}</span>
    </span>
  )
}
