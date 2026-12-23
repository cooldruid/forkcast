import type { MealieUpdate } from '../api/MealieUpdate'
import { UserError } from '../errors/UserError'

export function buildMealieUpdate(
  url: string,
  token: string,
  allowUntrustedCertificates: boolean,
): MealieUpdate | null {
  const trimmedUrl = url.trim()
  const trimmedToken = token.trim()

  if (!trimmedUrl) {
    if (trimmedToken) {
      throw new UserError('Enter the Mealie URL, or clear the API token.')
    }
    return null
  }

  return trimmedToken
    ? { url: trimmedUrl, token: trimmedToken, allowUntrustedCertificates }
    : { url: trimmedUrl, allowUntrustedCertificates }
}
