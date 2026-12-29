import type { AnswerOption } from './AnswerOption'

export interface AskedQuestion {
  id: string
  text: string
  options?: AnswerOption[]
}
