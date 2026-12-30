import type { Settings } from '../api/Settings'
import type { SettingsUpdate } from '../api/SettingsUpdate'
import { UserError } from '../errors/UserError'
import { buildMealieUpdate } from './buildMealieUpdate'

export function buildConnectUpdate(
  saved: Settings,
  url: string,
  token: string,
  allowUntrustedCertificates: boolean,
): SettingsUpdate {
  if (!url.trim()) {
    throw new UserError('Enter the Mealie URL, or skip this step.')
  }
  return {
    baseTerms: saved.baseTerms,
    diet: saved.diet,
    mealie: buildMealieUpdate(url, token, allowUntrustedCertificates),
  }
}
