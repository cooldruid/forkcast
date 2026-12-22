import type { OptionProbability } from './OptionProbability'

export interface DimensionMarginals {
  dimension: string
  shortlistMass: number
  isRelevance: boolean
  isSettled: boolean
  questionsAsked: number
  options: OptionProbability[]
}
