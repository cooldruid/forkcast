import type { QuestionOption } from './QuestionOption'

export interface Question {
  id: string
  text: string
  options: QuestionOption[]
}
