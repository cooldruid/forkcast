import { describe, expect, test } from 'vitest'
import { getTilesAnswer } from './getTilesAnswer'

const OPTIONS = [
  { id: 'lentils', label: 'Lentils' },
  { id: 'beans', label: 'Beans' },
]

describe('getTilesAnswer', () => {
  test('getTilesAnswer_NothingTapped_OffersAnyWithoutPicks', () => {
    // Arrange
    const tapped: string[] = []

    // Act
    const answer = getTilesAnswer(OPTIONS, tapped)

    // Assert
    expect(answer).toStrictEqual({ label: 'Any of these' })
  })

  test('getTilesAnswer_TappedOutOfOrder_PicksInScreenOrder', () => {
    // Arrange
    const tapped = ['beans', 'lentils']

    // Act
    const answer = getTilesAnswer(OPTIONS, tapped)

    // Assert
    expect(answer).toStrictEqual({ label: 'Done', picks: ['lentils', 'beans'] })
  })

  test('getTilesAnswer_TappedNoLongerShown_OffersAny', () => {
    // Arrange
    const tapped = ['tofu']

    // Act
    const answer = getTilesAnswer(OPTIONS, tapped)

    // Assert
    expect(answer).toStrictEqual({ label: 'Any of these' })
  })
})
