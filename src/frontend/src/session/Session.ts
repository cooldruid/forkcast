import type { Answers } from '../api/Answers'
import type { Card } from '../api/Card'
import type { RandomPick } from '../api/RandomPick'
import type { Phase } from './Phase'

export interface Session {
  phase: Phase
  answers: Answers
  randomPicks: RandomPick[]
  seenUrls: string[]
  cards: Card[]
  position: number
  liked: Card[]
  error: string | null
}
