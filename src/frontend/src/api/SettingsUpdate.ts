import type { MealieUpdate } from './MealieUpdate'

export interface SettingsUpdate {
  baseTerms: string[]
  mealie: MealieUpdate | null
}
