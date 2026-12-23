import { describe, expect, test } from 'vitest'
import { matchesSavedUrl } from './matchesSavedUrl'

describe('matchesSavedUrl', () => {
  test('matchesSavedUrl_SameAddressWrittenDifferently_ReturnsTrue', () => {
    // Arrange
    const typed = ' HTTP://Mealie.lan:80/recipes '

    // Act
    const matches = matchesSavedUrl(typed, 'http://mealie.lan/recipes/')

    // Assert
    expect(matches).toBe(true)
  })

  test('matchesSavedUrl_AnotherPort_ReturnsFalse', () => {
    // Arrange
    const typed = 'http://mealie.lan:9001'

    // Act
    const matches = matchesSavedUrl(typed, 'http://mealie.lan:9000/')

    // Assert
    expect(matches).toBe(false)
  })

  test('matchesSavedUrl_IncompleteUrl_ReturnsFalse', () => {
    // Arrange
    const typed = 'mealie'

    // Act
    const matches = matchesSavedUrl(typed, 'http://mealie/')

    // Assert
    expect(matches).toBe(false)
  })

  test('matchesSavedUrl_SavedUrlTheBrowserRejects_ReturnsFalse', () => {
    // Arrange
    const saved = 'http://192.168.1.300:9000/'

    // Act
    const matches = matchesSavedUrl('http://192.168.1.30:9000', saved)

    // Assert
    expect(matches).toBe(false)
  })
})
