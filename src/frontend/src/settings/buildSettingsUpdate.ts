import type { SettingsUpdate } from '../api/SettingsUpdate'
import { buildMealieUpdate } from './buildMealieUpdate'
import { parseBaseTerms } from './parseBaseTerms'

export function buildSettingsUpdate(
  baseTerms: string,
  diet: string,
  url: string,
  token: string,
  allowUntrustedCertificates: boolean,
): SettingsUpdate {
  return {
    baseTerms: parseBaseTerms(baseTerms),
    diet: diet || null,
    mealie: buildMealieUpdate(url, token, allowUntrustedCertificates),
  }
}
