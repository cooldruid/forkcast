import { describe, expect, test } from 'vitest'
import type { MealieSettings } from '../api/MealieSettings'
import { reusesSavedToken } from './reusesSavedToken'

const saved: MealieSettings = { url: 'https://mealie.lan/', hasToken: true, allowUntrustedCertificates: false }

describe('reusesSavedToken', () => {
  test('reusesSavedToken_TurningUntrustedCertificatesOn_ReturnsFalse', () => {
    // Arrange
    const allow = true

    // Act
    const reuses = reusesSavedToken(saved.url, allow, saved)

    // Assert
    expect(reuses).toBe(false)
  })

  test.each([
    [false, false],
    [true, true],
    [true, false],
  ])('reusesSavedToken_SavedAs%sNowAs%s_ReturnsTrue', (wasAllowed, allow) => {
    // Arrange
    const connection = { ...saved, allowUntrustedCertificates: wasAllowed }

    // Act
    const reuses = reusesSavedToken(saved.url, allow, connection)

    // Assert
    expect(reuses).toBe(true)
  })

  test('reusesSavedToken_AnotherUrl_ReturnsFalse', () => {
    // Arrange
    const url = 'https://other.lan'

    // Act
    const reuses = reusesSavedToken(url, false, saved)

    // Assert
    expect(reuses).toBe(false)
  })

  test('reusesSavedToken_NoSavedConnection_ReturnsFalse', () => {
    // Arrange
    const connection = null

    // Act
    const reuses = reusesSavedToken(saved.url, false, connection)

    // Assert
    expect(reuses).toBe(false)
  })
})
