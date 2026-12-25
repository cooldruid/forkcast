import { describe, expect, it } from 'vitest'
import type { Card } from '../api/Card'
import type { QuizAnswer } from '../api/QuizAnswer'
import { getGround } from './getGround'
import { createSession } from './sessionReducer'

const answer: QuizAnswer = { questionId: 'warm', value: 'yes' }
const card: Card = {
  url: 'https://example.com/stew',
  title: 'Stew',
  imageUrl: null,
  source: 'Example',
  totalMinutes: null,
  selections: {},
}

describe('getGround', () => {
  it('getGround_QuizAfterNoAnswers_ReturnsPeach', () => {
    // Arrange
    const session = { ...createSession(1), answers: Array<QuizAnswer>(0).fill(answer) }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('peach')
  })

  it('getGround_QuizAfterOneAnswer_ReturnsCoral', () => {
    // Arrange
    const session = { ...createSession(1), answers: Array<QuizAnswer>(1).fill(answer) }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('coral')
  })

  it('getGround_QuizAfterTwoAnswers_ReturnsYellow', () => {
    // Arrange
    const session = { ...createSession(1), answers: Array<QuizAnswer>(2).fill(answer) }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('yellow')
  })

  it('getGround_QuizAfterThreeAnswers_ReturnsPink', () => {
    // Arrange
    const session = { ...createSession(1), answers: Array<QuizAnswer>(3).fill(answer) }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('pink')
  })

  it('getGround_QuizAfterFourAnswers_ReturnsBlue', () => {
    // Arrange
    const session = { ...createSession(1), answers: Array<QuizAnswer>(4).fill(answer) }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('blue')
  })

  it('getGround_SixthQuestion_StartsOverAtPeach', () => {
    // Arrange
    const session = { ...createSession(1), answers: Array<QuizAnswer>(5).fill(answer) }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('peach')
  })

  it('getGround_Fetching_ReturnsPink', () => {
    // Arrange
    const session = { ...createSession(1), phase: 'fetching' as const }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('pink')
  })

  it('getGround_Swiping_ReturnsPink', () => {
    // Arrange
    const session = { ...createSession(1), phase: 'swiping' as const, cards: [card] }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('pink')
  })

  it('getGround_ResultsWithPicks_ReturnsYellow', () => {
    // Arrange
    const session = { ...createSession(1), phase: 'results' as const, liked: [card] }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('yellow')
  })

  it('getGround_ResultsWithoutPicks_ReturnsPeach', () => {
    // Arrange
    const session = { ...createSession(1), phase: 'results' as const }

    // Act
    const ground = getGround(session)

    // Assert
    expect(ground).toBe('peach')
  })
})
