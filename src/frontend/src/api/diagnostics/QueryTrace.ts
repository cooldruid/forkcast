export interface QueryTrace {
  text: string
  selections: Record<string, string>
  weight: number
  isFallback: boolean
  isSearched: boolean
  found: number
  valid: number
  selected: number
}
