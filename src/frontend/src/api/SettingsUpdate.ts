import type { MealieUpdate } from './MealieUpdate'

export interface SettingsUpdate {
  baseTerms: string[]
  diet: string | null
  mealie: MealieUpdate | null
}
