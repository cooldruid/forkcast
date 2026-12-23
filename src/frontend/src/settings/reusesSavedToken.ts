import type { MealieSettings } from '../api/MealieSettings'
import { matchesSavedUrl } from './matchesSavedUrl'

export function reusesSavedToken(
  url: string,
  allowUntrustedCertificates: boolean,
  saved: MealieSettings | null,
): boolean {
  return (
    saved !== null &&
    saved.hasToken &&
    matchesSavedUrl(url, saved.url) &&
    (saved.allowUntrustedCertificates || !allowUntrustedCertificates)
  )
}
