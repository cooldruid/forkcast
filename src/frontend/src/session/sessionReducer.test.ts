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

function swiping(...cards: Card[]): Session {
  return { ...initialSession, phase: 'swiping', cards }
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

  test('sessionReducer_ShowMeWithTilesAnswer_AppendsItAndBackRemovesIt', () => {
    // Arrange
    const session: Session = { ...initialSession, answers: [{ questionId: 'main/legumes', value: 'yes' }] }
    const tilesAnswer = { questionId: 'main/legumes/options', value: 'yes' as const, picks: ['lentils'] }

    // Act
    const shown = sessionReducer(session, {
      type: 'showMe',
      positiveIngredients: [],
      negativeIngredients: [],
      tilesAnswer,
    })
    const returned = sessionReducer(sessionReducer(shown, { type: 'back' }), { type: 'back' })

    // Assert
    expect(shown.answers).toEqual([...session.answers, tilesAnswer])
    expect(returned.answers).toEqual(session.answers)
  })

  test('sessionReducer_FetchMore_KeepsAnswersSeenAndLikedAndClearsError', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'results', liked: [card(1)], seenUrls: [card(1).url], error: 'Oops' }

    // Act
    const next = sessionReducer(session, { type: 'fetchMore' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'fetching', fetchingFrom: 'results', error: null })
  })

  test('sessionReducer_BatchWithCards_StartsSwipingWithoutMarkingSeenAndIncrementsRound', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'fetching', seenUrls: [card(1).url], position: 1, round: 2 }

    // Act
    const next = sessionReducer(session, { type: 'batchLoaded', batch: { cards: [card(2)] } })

    // Assert
    expect(next.phase).toBe('swiping')
    expect(next.position).toBe(0)
    expect(next.round).toBe(3)
    expect(next.seenUrls).toEqual([card(1).url])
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
    const session: Session = {
      ...initialSession,
      phase: 'fetching',
      fetchingFrom: 'results',
      liked: [card(1)],
      seenUrls: [card(1).url],
    }

    // Act
    const next = sessionReducer(session, { type: 'batchFailed', message: 'Search is down' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'results', error: 'Search is down' })
  })

  test('sessionReducer_BackOnFirstQuestion_ChangesNothing', () => {
    // Arrange
    const session = initialSession

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next).toEqual(initialSession)
  })

  test('sessionReducer_BackWhileFetching_ReturnsToWhereTheSearchStarted', () => {
    // Arrange
    const fromQuiz: Session = { ...initialSession, phase: 'fetching', fetchingFrom: 'quiz' }
    const fromPicks: Session = { ...initialSession, phase: 'fetching', fetchingFrom: 'results', liked: [card(1)] }

    // Act
    const backToQuiz = sessionReducer(fromQuiz, { type: 'back' })
    const backToPicks = sessionReducer(fromPicks, { type: 'back' })

    // Assert
    expect(backToQuiz).toEqual({ ...fromQuiz, phase: 'quiz' })
    expect(backToPicks).toEqual({ ...fromPicks, phase: 'results' })
  })

  test('sessionReducer_BackOnSecondRecipe_ReturnsToThePreviousOne', () => {
    // Arrange
    const first = swiping(card(1), card(2))
    const session = sessionReducer(first, { type: 'swipe', url: card(1).url, liked: false })

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next).toEqual(first)
  })

  test('sessionReducer_BackOnFirstRecipeOfBatch_ReturnsToQuizKeepingAnswers', () => {
    // Arrange
    const session: Session = {
      ...swiping(card(2), card(3)),
      answers: [{ questionId: 'warm', value: 'yes' }],
      round: 2,
      liked: [card(1)],
      feedback: [{ selections: card(1).selections, liked: true }],
      seenUrls: [card(1).url],
    }

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'quiz', round: 1, cards: [] })
  })

  test('sessionReducer_BackOnPicksOpenedEarly_ReturnsToTheSameRecipe', () => {
    // Arrange
    const swiped = sessionReducer(swiping(card(1), card(2)), { type: 'swipe', url: card(1).url, liked: true })
    const session = sessionReducer(swiped, { type: 'seePicks' })

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(session.phase).toBe('results')
    expect(next).toEqual(swiped)
  })

  test('sessionReducer_BackOnPicksAfterLastRecipe_ReturnsToTheLastRecipe', () => {
    // Arrange
    const last = swiping(card(1))
    const session = sessionReducer(last, { type: 'swipe', url: card(1).url, liked: true })

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(session.phase).toBe('results')
    expect(next).toEqual(last)
  })

  test('sessionReducer_BackAfterEmptyBatch_ReturnsToQuizKeepingAnswersAndPicks', () => {
    // Arrange
    const session: Session = {
      ...initialSession,
      phase: 'results',
      answers: [{ questionId: 'warm', value: 'yes' }],
      round: 2,
      liked: [card(1)],
      seenUrls: [card(1).url],
    }

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next).toEqual({ ...session, phase: 'quiz' })
  })

  test('sessionReducer_BackAfterLike_RemovesLikeFeedbackAndSeenUrl', () => {
    // Arrange
    const session = sessionReducer(swiping(card(1), card(2)), { type: 'swipe', url: card(1).url, liked: true })

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next.liked).toEqual([])
    expect(next.feedback).toEqual([])
    expect(next.seenUrls).toEqual([])
  })

  test('sessionReducer_BackAfterSkip_KeepsEarlierLikes', () => {
    // Arrange
    const liked = sessionReducer(swiping(card(1), card(2), card(3)), { type: 'swipe', url: card(1).url, liked: true })
    const session = sessionReducer(liked, { type: 'swipe', url: card(2).url, liked: false })

    // Act
    const next = sessionReducer(session, { type: 'back' })

    // Assert
    expect(next).toEqual(liked)
  })

  test('sessionReducer_SwipeForAnotherCard_ChangesNothing', () => {
    // Arrange
    const session = swiping(card(1), card(2))

    // Act
    const next = sessionReducer(session, { type: 'swipe', url: card(2).url, liked: true })

    // Assert
    expect(next).toBe(session)
  })

  test('sessionReducer_SeePicksWithoutLikes_ChangesNothing', () => {
    // Arrange
    const session = swiping(card(1), card(2))

    // Act
    const next = sessionReducer(session, { type: 'seePicks' })

    // Assert
    expect(next).toBe(session)
  })

  test('sessionReducer_BatchFailed_ReturnsToWhereTheSearchStarted', () => {
    // Arrange
    const afterEarlierSwipes: Session = { ...initialSession, seenUrls: [card(1).url] }
    const fromQuiz = sessionReducer(afterEarlierSwipes, {
      type: 'showMe',
      positiveIngredients: [],
      negativeIngredients: [],
    })
    const fromPicks = sessionReducer({ ...initialSession, phase: 'results' }, { type: 'fetchMore' })

    // Act
    const failedFromQuiz = sessionReducer(fromQuiz, { type: 'batchFailed', message: 'Search is down' })
    const failedFromPicks = sessionReducer(fromPicks, { type: 'batchFailed', message: 'Search is down' })

    // Assert
    expect(failedFromQuiz.phase).toBe('quiz')
    expect(failedFromPicks.phase).toBe('results')
  })

  test('sessionReducer_ShowMeAfterFetchMore_ReturnsToTheQuiz', () => {
    // Arrange
    const fetchingMore = sessionReducer({ ...initialSession, phase: 'results' }, { type: 'fetchMore' })
    const swipingMore = sessionReducer(fetchingMore, { type: 'batchLoaded', batch: { cards: [card(1)] } })
    const backInQuiz = sessionReducer(swipingMore, { type: 'back' })
    const session = sessionReducer(backInQuiz, { type: 'showMe', positiveIngredients: [], negativeIngredients: [] })

    // Act
    const failed = sessionReducer(session, { type: 'batchFailed', message: 'Search is down' })
    const cancelled = sessionReducer(session, { type: 'back' })

    // Assert
    expect(failed.phase).toBe('quiz')
    expect(cancelled.phase).toBe('quiz')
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
    const session: Session = { ...initialSession, phase: 'swiping', cards: [card(1), card(2)] }

    // Act
    const next = sessionReducer(session, { type: 'swipe', url: card(1).url, liked: true })

    // Assert
    expect(next.liked).toEqual([card(1)])
    expect(next.feedback).toEqual([{ selections: { main: 'main1' }, liked: true }])
    expect(next.seenUrls).toEqual([card(1).url])
    expect(next.position).toBe(1)
    expect(next.phase).toBe('swiping')
  })

  test('sessionReducer_SwipeLeftOnLastCard_GoesToResultsAndRecordsSkip', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'swiping', cards: [card(1), card(2)], position: 1 }

    // Act
    const next = sessionReducer(session, { type: 'swipe', url: card(2).url, liked: false })

    // Assert
    expect(next.liked).toEqual([])
    expect(next.feedback).toEqual([{ selections: { main: 'main2' }, liked: false }])
    expect(next.phase).toBe('results')
  })

  test('sessionReducer_SwipeOutsideSwiping_ChangesNothing', () => {
    // Arrange
    const session: Session = { ...initialSession, phase: 'results', cards: [card(1)], position: 1 }

    // Act
    const next = sessionReducer(session, { type: 'swipe', url: card(1).url, liked: true })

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
