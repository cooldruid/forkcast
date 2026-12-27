import type { MealieSettings } from './MealieSettings'

export interface Settings {
  baseTerms: string[]
  diet: string | null
  mealie: MealieSettings | null
}
