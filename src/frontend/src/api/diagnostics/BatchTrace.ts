import type { BeliefTrace } from './BeliefTrace'
import type { CandidateTrace } from './CandidateTrace'
import type { QueryTrace } from './QueryTrace'

export interface BatchTrace {
  belief: BeliefTrace
  queries: QueryTrace[]
  candidates: CandidateTrace[]
}
