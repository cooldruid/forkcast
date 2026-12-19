import type { AskedQuestion } from './AskedQuestion'

export interface QuizStep {
  question: AskedQuestion | null
  progress: number
}
