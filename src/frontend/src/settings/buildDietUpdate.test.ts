import { describe, expect, test } from 'vitest'
import type { Settings } from '../api/Settings'
import { buildDietUpdate } from './buildDietUpdate'

const saved: Settings = {
  baseTerms: ['quick'],
  diet: 'vegan',
  mealie: { url: 'http://mealie.lan/', hasToken: true, allowUntrustedCertificates: true },
}

describe('buildDietUpdate', () => {
  test('buildDietUpdate_SavedConnectionAndTerms_KeepsThem', () => {
    // Arrange
    const diet = 'vegetarian'

    // Act
    const update = buildDietUpdate(saved, diet)

    // Assert
    expect(update).toStrictEqual({
      baseTerms: ['quick'],
      diet: 'vegetarian',
      mealie: { url: 'http://mealie.lan/', allowUntrustedCertificates: true },
    })
  })

  test('buildDietUpdate_NoDietAndNoConnection_SendsNulls', () => {
    // Arrange
    const settings = { ...saved, mealie: null }

    // Act
    const update = buildDietUpdate(settings, '')

    // Assert
    expect(update).toStrictEqual({ baseTerms: ['quick'], diet: null, mealie: null })
  })
})
