import type { Batch } from '../api/Batch'
import type { QuizAnswer } from '../api/QuizAnswer'

export type SessionAction =
  | { type: 'answer'; answer: QuizAnswer }
  | { type: 'back' }
  | { type: 'ingredientsChanged'; positiveIngredients: string[]; negativeIngredients: string[] }
  | { type: 'showMe'; positiveIngredients: string[]; negativeIngredients: string[]; tilesAnswer?: QuizAnswer }
  | { type: 'fetchMore' }
  | { type: 'batchLoaded'; batch: Batch }
  | { type: 'batchFailed'; message: string }
  | { type: 'errorRaised'; message: string }
  | { type: 'errorDismissed' }
  | { type: 'swipe'; url: string; liked: boolean }
  | { type: 'seePicks' }
  | { type: 'startOver'; seed: number }
