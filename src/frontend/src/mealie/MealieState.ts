import type { MealieStatus } from './MealieStatus'

export interface MealieState {
  address: string | null
  connected: boolean
  generation: number
  statuses: Partial<Record<string, MealieStatus>>
}
