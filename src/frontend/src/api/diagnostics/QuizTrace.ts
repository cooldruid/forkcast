import type { BeliefTrace } from './BeliefTrace'
import type { QuestionTrace } from './QuestionTrace'

export interface QuizTrace {
  answerCount: number
  maxQuestions: number
  traitCount: number
  maxTraitQuestions: number
  questionsAfterYes: number
  minGain: number
  stopReason: 'maxQuestions' | 'settled' | null
  questionKind: 'trait' | 'option' | 'alwaysAsk' | 'tiles' | null
  dimension: string | null
  belief: BeliefTrace
  questions: QuestionTrace[]
}
