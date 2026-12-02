import type { Card } from './Card'
import type { RandomPick } from './RandomPick'

export interface Batch {
  cards: Card[]
  randomPicks: RandomPick[]
}
