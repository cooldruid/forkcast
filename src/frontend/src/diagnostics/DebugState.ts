import type { BatchTrace } from '../api/diagnostics/BatchTrace'
import type { QuizTrace } from '../api/diagnostics/QuizTrace'

export interface DebugState {
  quiz: QuizTrace | null
  batch: BatchTrace | null
  latest: 'quiz' | 'batch' | null
}
