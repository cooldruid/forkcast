import type { QuizAnswer } from './QuizAnswer'

export interface Evidence {
  answers: QuizAnswer[]
  positiveIngredients: string[]
  negativeIngredients: string[]
}
