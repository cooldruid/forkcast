export interface CandidateTrace {
  title: string
  url: string
  query: string | null
  outcome: 'selected' | 'rejected' | 'dropped'
  reason: string | null
  score: number
  matched: Record<string, string>
}
