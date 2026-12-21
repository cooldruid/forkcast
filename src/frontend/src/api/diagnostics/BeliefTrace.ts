import type { DimensionMarginals } from './DimensionMarginals'
import type { QueryMass } from './QueryMass'
import type { WeightedHypothesis } from './WeightedHypothesis'

export interface BeliefTrace {
  hypothesisCount: number
  entropy: number
  coveredMass: number
  confidentQueries: QueryMass[]
  topQueries: QueryMass[]
  topHypotheses: WeightedHypothesis[]
  marginals: DimensionMarginals[]
}
