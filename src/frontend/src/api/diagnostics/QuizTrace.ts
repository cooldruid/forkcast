import type { BeliefTrace } from './BeliefTrace'
import type { QuestionTrace } from './QuestionTrace'

export interface QuizTrace {
  answerCount: number
  maxQuestions: number
  stopMass: number
  minGain: number
  stopReason: 'maxQuestions' | 'confident' | 'noInformativeQuestion' | null
  belief: BeliefTrace
  questions: QuestionTrace[]
}
