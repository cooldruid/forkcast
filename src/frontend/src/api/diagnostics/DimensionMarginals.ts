import type { OptionProbability } from './OptionProbability'

export interface DimensionMarginals {
  dimension: string
  options: OptionProbability[]
}
