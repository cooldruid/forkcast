import { describe, expect, test } from 'vitest'
import { parseIngredients } from './parseIngredients'

describe('parseIngredients', () => {
  test('parseIngredients_CommaSeparatedText_SplitsAndTrims', () => {
    // Arrange
    const text = ' spinach, red  onion ,,\ncoconut milk'

    // Act
    const ingredients = parseIngredients(text)

    // Assert
    expect(ingredients).toEqual(['spinach', 'red  onion', 'coconut milk'])
  })

  test('parseIngredients_BlankText_ReturnsEmpty', () => {
    // Arrange
    const text = ' , '

    // Act
    const ingredients = parseIngredients(text)

    // Assert
    expect(ingredients).toEqual([])
  })

  test('parseIngredients_RepeatedIngredient_KeepsOne', () => {
    // Arrange
    const text = 'spinach, spinach'

    // Act
    const ingredients = parseIngredients(text)

    // Assert
    expect(ingredients).toEqual(['spinach'])
  })

  test('parseIngredients_TooManyOrTooLong_StaysWithinApiLimits', () => {
    // Arrange
    const text = Array.from({ length: 30 }, (_, i) => `${i}${'x'.repeat(60)}`).join(',')

    // Act
    const ingredients = parseIngredients(text)

    // Assert
    expect(ingredients).toHaveLength(20)
    expect(Math.max(...ingredients.map((i) => i.length))).toBe(50)
  })
})
