import { describe, expect, test } from 'vitest'
import { getPicks } from './getPicks'

const OPTIONS = [
  { id: 'lentils', label: 'Lentils' },
  { id: 'beans', label: 'Beans' },
]

describe('getPicks', () => {
  test.each([
    ['NothingTapped', 'Nothing', [], []],
    ['TappedOutOfOrder', 'ScreenOrder', ['beans', 'lentils'], ['lentils', 'beans']],
    ['TappedNoLongerShown', 'OnlyShown', ['tofu', 'beans'], ['beans']],
  ])('getPicks_%s_Returns%s', (_input, _expected, tapped, expected) => {
    // Arrange
    const tappedIds: string[] = tapped

    // Act
    const picks = getPicks(OPTIONS, tappedIds)

    // Assert
    expect(picks).toEqual(expected)
  })
})
