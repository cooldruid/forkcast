import type { AnswerValue } from './AnswerValue'

export interface QuizAnswer {
  questionId: string
  value: AnswerValue
  picks?: string[]
}
