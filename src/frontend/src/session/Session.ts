import type { Card } from '../api/Card'
import type { QuizAnswer } from '../api/QuizAnswer'
import type { SwipeFeedback } from '../api/SwipeFeedback'
import type { Phase } from './Phase'

export interface Session {
  phase: Phase
  fetchingFrom: 'quiz' | 'results'
  answers: QuizAnswer[]
  positiveIngredients: string[]
  negativeIngredients: string[]
  feedback: SwipeFeedback[]
  seed: number
  round: number
  seenUrls: string[]
  cards: Card[]
  position: number
  liked: Card[]
  error: string | null
}
