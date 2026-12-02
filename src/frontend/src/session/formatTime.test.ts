import { describe, expect, test } from 'vitest'
import { formatTime } from './formatTime'

describe('formatTime', () => {
  test.each([
    [5, '5 min'],
    [60, '1 h'],
    [95, '1 h 35 min'],
  ])('formatTime_%iMinutes_Returns%s', (minutes, expected) => {
    // Arrange
    const totalMinutes = minutes

    // Act
    const text = formatTime(totalMinutes)

    // Assert
    expect(text).toBe(expected)
  })
})
