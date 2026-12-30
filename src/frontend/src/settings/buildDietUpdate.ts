import type { Settings } from '../api/Settings'
import type { SettingsUpdate } from '../api/SettingsUpdate'

export function buildDietUpdate(saved: Settings, diet: string): SettingsUpdate {
  return {
    baseTerms: saved.baseTerms,
    diet: diet || null,
    mealie: saved.mealie && {
      url: saved.mealie.url,
      allowUntrustedCertificates: saved.mealie.allowUntrustedCertificates,
    },
  }
}
