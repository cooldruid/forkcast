import { describe, expect, test } from 'vitest'
import { parseBaseTerms } from './parseBaseTerms'

describe('parseBaseTerms', () => {
  test('parseBaseTerms_CommaSeparatedText_SplitsAndTrims', () => {
    // Arrange
    const text = ' vegan, gluten free ,\nquick'

    // Act
    const terms = parseBaseTerms(text)

    // Assert
    expect(terms).toEqual(['vegan', 'gluten free', 'quick'])
  })

  test('parseBaseTerms_BlankParts_AreLeftOut', () => {
    // Arrange
    const text = ' , ,'

    // Act
    const terms = parseBaseTerms(text)

    // Assert
    expect(terms).toEqual([])
  })

  test('parseBaseTerms_RepeatedTermInAnotherCase_KeepsTheFirst', () => {
    // Arrange
    const text = 'Vegan, vegan, VEGAN'

    // Act
    const terms = parseBaseTerms(text)

    // Assert
    expect(terms).toEqual(['Vegan'])
  })

  test('parseBaseTerms_MoreThanTheServerAllows_KeepsThemForTheServerToReject', () => {
    // Arrange
    const text = Array.from({ length: 11 }, (_, index) => `${index}${'x'.repeat(60)}`).join(',')

    // Act
    const terms = parseBaseTerms(text)

    // Assert
    expect(terms.join(',')).toBe(text)
  })
})
