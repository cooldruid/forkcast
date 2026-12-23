import type { SettingsUpdate } from '../api/SettingsUpdate'
import { buildMealieUpdate } from './buildMealieUpdate'
import { parseBaseTerms } from './parseBaseTerms'

export function buildSettingsUpdate(baseTerms: string, url: string, token: string): SettingsUpdate {
  return { baseTerms: parseBaseTerms(baseTerms), mealie: buildMealieUpdate(url, token) }
}
