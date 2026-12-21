import { describe, expect, test } from 'vitest'
import type { Card } from '../api/Card'
import type { Session } from './Session'
import { createSession, sessionReducer } from './sessionReducer'

const initialSession = createSession(42)

function card(number: number): Card {
  return {
    title: `Dish ${number}`,
    url: `https://example.com/${number}`,
    imageUrl: null,
    totalMinutes: null,
    source: 'example.com',
    selections: { main: `main${number}` },
  }
}

describe('sessionReducer', () => {
  test('sessionReducer_Answer_AppendsIt', () => {
    // Arrange
    const session: Session = { ...initialSession, answers: [{ questionId: 'warm', value: 'yes' }] }

    // Act
    const next = sessionReducer(session, { type: 'answer', answer: { questionId: 'main:tofu', value: 'dontKnow' } })

    // Assert
    expect(next.answers).toEqual([
      { questionId: 'warm', value: 'yes' },
      { questionId: 'main:tofu', value: 'dontKnow' },
    ])
  })

  test('sessionReducer_Back_PopsTheLastAnswer', () => {
    // Arrange
    const session: Session = {
      ...initialSession,
      answers: [
        { questionId: 'warm', value: 'yes' },
        { questionId: 'spicy', value: 'no' },
      ],
    }

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next.answers).toEqual([{ questionId: 'warm', value: 'yes' }])
  })

  test('sessionReducer_IngredientsChanged_StoresBothLists', () => {
    // Arrange
    const session = initialSession

    // Act
    const next = sessionReducer(session, {
      type: 'ingredientsChanged',
      positiveIngredients: ['spinach'],
      negativeIngredients: ['celery'],
    })

    // Assert
    expect(next).toEqual({ ...initialSession, positiveIngredients: ['spinach'], negativeIngredients: ['celery'] })
  })

  test('sessionReducer_ShowMe_StartsFetchingWithIngredientsAndClearsError', () => {
    // Arrange
    const session: Session = { ...initialSession, answers: [{ questionId: 'warm', value: 'yes' }], error: 'Oops' }

    // Act
    const next = sessionReducer(session, { type: 'showMe', positiveIngredients: ['spinach'], negativeIngredients: [] })

    // Assert
    expect(next).toEqual({ ...session, phase: 'fetching', positiveIngredients: ['spinach'], error: null })
  })

  test('sessionReducer_FetchMore_KeepsAnswersSeenAndLikedAndClearsError', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'results', liked: [card(1)], seenUrls: [card(1).url], error: 'Oops' }

    // Act
    const next = sessionReducer(session, { type: 'fetchMore' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'fetching', error: null })
  })

  test('sessionReducer_BatchWithCards_StartsSwipingAddsSeenUrlsAndIncrementsRound', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching', seenUrls: [card(1).url], position: 1, round: 2 }

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [card(2)] } })

    // Assert
    expect(next.phase).toBe('swiping')
    expect(next.position).toBe(0)
    expect(next.round).toBe(3)
    expect(next.seenUrls).toEqual([card(1).url, card(2).url])
  })

  test('sessionReducer_EmptyBatch_GoesToResults', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching' }

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [] } })

    // Assert
    expect(next.phase).toBe('results')
  })

  test('sessionReducer_FirstBatchFailed_ReturnsToQuizWithAnswersAndError', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching', answers: [{ questionId: 'warm', value: 'yes' }] }

    // Act
    const next = sessionReducer(session, { type: 'batchFailed', message: 'Search is down' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'quiz', error: 'Search is down' })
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

  test('sessionReducer_SwipeRight_LikesCardRecordsFeedbackAndAdvances', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'swiping', cards: [card(1), card(2)], seenUrls: [card(1).url, card(2).url] }

    // Act
    const next = sessionReducer(session, { type: 'swipe', liked: true })

    // Assert
    expect(next.liked).toEqual([card(1)])
    expect(next.feedback).toEqual([{ selections: { main: 'main1' }, liked: true }])
    expect(next.position).toBe(1)
    expect(next.phase).toBe('swiping')
  })

  test('sessionReducer_SwipeLeftOnLastCard_GoesToResultsAndRecordsSkip', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'swiping', cards: [card(1), card(2)], position: 1 }

    // Act
    const next = sessionReducer(session, { type: 'swipe', liked: false })

    // Assert
    expect(next.liked).toEqual([])
    expect(next.feedback).toEqual([{ selections: { main: 'main2' }, liked: false }])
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

  test('sessionReducer_StartOver_ClearsEverythingWithNewSeed', () => {
    // Arrange
    const session: Session = {
      ...initialSession,
      phase: 'results',
      answers: [{ questionId: 'warm', value: 'yes' }],
      positiveIngredients: ['spinach'],
      feedback: [{ selections: {}, liked: true }],
      round: 3,
      liked: [card(1)],
      seenUrls: [card(1).url],
    }

    // Act
    const next = sessionReducer(session, { type: 'startOver', seed: 7 })

    // Assert
    expect(next).toEqual(createSession(7))
    expect(next.seed).not.toBe(session.seed)
  })
})
