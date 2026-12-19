export interface Card {
  title: string
  url: string
  imageUrl: string | null
  totalMinutes: number | null
  source: string
  selections: Record<string, string>
}
