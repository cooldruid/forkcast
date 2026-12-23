import type { MealieSettings } from './MealieSettings'

export interface Settings {
  baseTerms: string[]
  mealie: MealieSettings | null
}
