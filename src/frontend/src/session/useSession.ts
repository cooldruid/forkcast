import { useCallback, useEffect, useReducer, useRef } from 'react'
import type { AnswerValue } from '../api/AnswerValue'
import type { QuizAnswer } from '../api/QuizAnswer'
import { fetchBatch } from '../api/client'
import { toMessage } from '../errors/toMessage'
import type { Session } from './Session'
import { randomSeed } from './randomSeed'
import { createSession, sessionReducer } from './sessionReducer'

export function useSession() {
  const [session, dispatch] = useReducer(sessionReducer, undefined, () => createSession(randomSeed()))
  const request = useRef<AbortController | null>(null)

  useEffect(() => () => request.current?.abort(), [])

  async function load(current: Session) {
    request.current?.abort()
    const controller = new AbortController()
    request.current = controller

    try {
      const evidence = {
        answers: current.answers,
        positiveIngredients: current.positiveIngredients,
        negativeIngredients: current.negativeIngredients,
      }
      const batch = await fetchBatch(
        evidence,
        current.feedback,
        current.seenUrls,
        current.seed,
        current.round,
        controller.signal,
      )
      if (!controller.signal.aborted) {
        dispatch({ type: 'batchLoaded', batch })
      }
    } catch (error) {
      if (!controller.signal.aborted) {
        dispatch({ type: 'batchFailed', message: toMessage(error) })
      }
    }
  }

  const raiseError = useCallback((error: unknown) => {
    dispatch({ type: 'errorRaised', message: toMessage(error) })
  }, [])

  const dismissError = useCallback(() => dispatch({ type: 'errorDismissed' }), [])

  return {
    session,
    raiseError,
    dismissError,
    answer(questionId: string, value: AnswerValue, picks?: string[]) {
      dispatch({ type: 'answer', answer: { questionId, value, picks } })
    },
    back() {
      request.current?.abort()
      dispatch({ type: 'back' })
    },
    changeIngredients(positiveIngredients: string[], negativeIngredients: string[]) {
      dispatch({ type: 'ingredientsChanged', positiveIngredients, negativeIngredients })
    },
    showMe(positiveIngredients: string[], negativeIngredients: string[], tilesAnswer?: QuizAnswer) {
      const action = { type: 'showMe', positiveIngredients, negativeIngredients, tilesAnswer } as const
      dispatch(action)
      void load(sessionReducer(session, action))
    },
    fetchMore() {
      dispatch({ type: 'fetchMore' })
      void load(session)
    },
    swipe(url: string, liked: boolean) {
      dispatch({ type: 'swipe', url, liked })
    },
    seePicks() {
      dispatch({ type: 'seePicks' })
    },
    startOver() {
      request.current?.abort()
      dispatch({ type: 'startOver', seed: randomSeed() })
    },
  }
}
