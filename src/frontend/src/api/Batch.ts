import type { Card } from './Card'
import type { BatchTrace } from './diagnostics/BatchTrace'

export interface Batch {
  cards: Card[]
  debug?: BatchTrace
}
