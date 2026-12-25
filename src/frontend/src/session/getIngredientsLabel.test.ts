import { describe, expect, test } from 'vitest'
import { getIngredientsLabel } from './getIngredientsLabel'

describe('getIngredientsLabel', () => {
  test('getIngredientsLabel_NoIngredients_AsksForThem', () => {
    // Arrange
    const count = 0

    // Act
    const label = getIngredientsLabel(count)

    // Assert
    expect(label).toBe('Ingredients in mind?')
  })

  test('getIngredientsLabel_OneIngredient_UsesSingular', () => {
    // Arrange
    const count = 1

    // Act
    const label = getIngredientsLabel(count)

    // Assert
    expect(label).toBe('1 ingredient set')
  })

  test('getIngredientsLabel_SeveralIngredients_CountsThem', () => {
    // Arrange
    const count = 3

    // Act
    const label = getIngredientsLabel(count)

    // Assert
    expect(label).toBe('3 ingredients set')
  })
})
