import type { AskedQuestion } from './AskedQuestion'
import type { QuizTrace } from './diagnostics/QuizTrace'

export interface QuizStep {
  question: AskedQuestion | null
  progress: number
  debug?: QuizTrace
}
