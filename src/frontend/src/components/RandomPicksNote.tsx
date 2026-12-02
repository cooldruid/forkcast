import type { RandomPick } from '../api/RandomPick'

interface RandomPicksNoteProps {
  picks: RandomPick[]
}

export function RandomPicksNote({ picks }: RandomPicksNoteProps) {
  if (picks.length === 0) {
    return null
  }

  return (
    <p className="picks">
      You weren't sure, so we picked at random: <strong>{picks.map((pick) => pick.label).join(', ')}</strong>
    </p>
  )
}
