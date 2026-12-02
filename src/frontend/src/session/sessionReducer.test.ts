import { describe, expect, test } from 'vitest'
import type { Card } from '../api/Card'
import type { Session } from './Session'
import { initialSession, sessionReducer } from './sessionReducer'

function card(number: number): Card {
  return {
    title: `Dish ${number}`,
    url: `https://example.com/${number}`,
    imageUrl: null,
    totalMinutes: null,
    source: 'example.com',
  }
}

describe('sessionReducer', () => {
  test('sessionReducer_SubmitAfterEarlierRound_ResetsSessionAndKeepsAnswers', () => {
    // Arrange
    const session: Session = { ...initialSession, liked: [card(1)], seenUrls: [card(1).url] }
    const answers = { ...initialSession.answers, selections: { main: 'tofu' } }

    // Act
    const next = sessionReducer(session, { type: 'submit', answers })

    // Assert
    expect(next).toEqual({ ...initialSession, phase: 'fetching', answers })
  })

  test('sessionReducer_FetchMore_KeepsAnswersSeenAndLikedAndClearsError', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'results', liked: [card(1)], seenUrls: [card(1).url], error: 'Oops' }

    // Act
    const next = sessionReducer(session, { type: 'fetchMore' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'fetching', error: null })
  })

  test('sessionReducer_BatchWithCards_StartsSwipingAndAddsSeenUrls', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching', seenUrls: [card(1).url], position: 1 }

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [card(2)], randomPicks: [] } })

    // Assert
    expect(next.phase).toBe('swiping')
    expect(next.position).toBe(0)
    expect(next.seenUrls).toEqual([card(1).url, card(2).url])
  })

  test('sessionReducer_BatchWithRandomPicks_KeepsThemAsAnswers', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching' }
    const randomPicks = [{ questionId: 'main', optionId: 'tofu', label: 'Tofu' }]

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [card(1)], randomPicks } })

    // Assert
    expect(next.answers.selections).toEqual({ main: 'tofu' })
    expect(next.randomPicks).toEqual(randomPicks)
  })

  test('sessionReducer_LaterBatchWithoutPicks_KeepsEarlierPicks', () => {
    // Arrange
    const randomPicks = [{ questionId: 'main', optionId: 'tofu', label: 'Tofu' }]
    const session: Session = { ...initialSession, phase: 'fetching', randomPicks }

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [card(1)], randomPicks: [] } })

    // Assert
    expect(next.randomPicks).toEqual(randomPicks)
  })

  test('sessionReducer_EmptyBatch_GoesToResults', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching' }

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [], randomPicks: [] } })

    // Assert
    expect(next.phase).toBe('results')
  })

  test('sessionReducer_FirstBatchFailed_ReturnsToQuestionsWithAnswersAndError', () => {
    // Arrange
    const answers = { ...initialSession.answers, selections: { main: 'tofu' } }
    const session: Session = { ...initialSession, phase: 'fetching', answers }

    // Act
    const next = sessionReducer(session, { type: 'batchFailed', message: 'Search is down' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'questions', error: 'Search is down' })
  })

  test('sessionReducer_LaterBatchFailed_ReturnsToResultsWithLikesAndError', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching', liked: [card(1)], seenUrls: [card(1).url] }

    // Act
    const next = sessionReducer(session, { type: 'batchFailed', message: 'Search is down' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'results', error: 'Search is down' })
  })

  test('sessionReducer_ErrorRaised_KeepsPhaseAndSetsError', () => {
    // Arrange
    const session = initialSession

    // Act
    const next = sessionReducer(session, { type: 'errorRaised', message: 'Oops' })

    // Assert
    expect(next).toEqual({ ...initialSession, error: 'Oops' })
  })

  test('sessionReducer_ErrorDismissed_ClearsError', () => {
    // Arrange
    const session: Session = { ...initialSession, error: 'Oops' }

    // Act
    const next = sessionReducer(session, { type: 'errorDismissed' })

    // Assert
    expect(next).toEqual(initialSession)
  })

  test('sessionReducer_SwipeRight_LikesCardAndAdvances', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'swiping', cards: [card(1), card(2)], seenUrls: [card(1).url, card(2).url] }

    // Act
    const next = sessionReducer(session, { type: 'swipe', liked: true })

    // Assert
    expect(next.liked).toEqual([card(1)])
    expect(next.position).toBe(1)
    expect(next.phase).toBe('swiping')
  })

  test('sessionReducer_SwipeLeftOnLastCard_GoesToResultsWithoutLike', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'swiping', cards: [card(1), card(2)], position: 1 }

    // Act
    const next = sessionReducer(session, { type: 'swipe', liked: false })

    // Assert
    expect(next.liked).toEqual([])
    expect(next.phase).toBe('results')
  })

  test('sessionReducer_SwipeOutsideSwiping_ChangesNothing', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'results', cards: [card(1)], position: 1 }

    // Act
    const next = sessionReducer(session, { type: 'swipe', liked: true })

    // Assert
    expect(next).toBe(session)
  })

  test('sessionReducer_StartOver_ResetsEverything', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'results', liked: [card(1)], seenUrls: [card(1).url] }

    // Act
    const next = sessionReducer(session, { type: 'startOver' })

    // Assert
    expect(next).toEqual(initialSession)
  })
})
