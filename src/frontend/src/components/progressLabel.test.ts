import { describe, expect, it } from 'vitest'
import { getProgressLabel } from './progressLabel'

describe('getProgressLabel', () => {
  it.each([
    [0, 'Still guessing'],
    [0.24, 'Still guessing'],
    [0.25, 'Getting warmer'],
    [0.74, 'Getting warmer'],
    [0.75, 'Almost there'],
    [1, 'Almost there'],
  ])('getProgressLabel_%s_Returns%s', (progress, expected) => {
    // Arrange
    const value = progress

    // Act
    const label = getProgressLabel(value)

    // Assert
    expect(label).toBe(expected)
  })
})
