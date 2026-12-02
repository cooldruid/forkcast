import { useCallback, useEffect, useReducer, useRef } from 'react'
import type { Answers } from '../api/Answers'
import { fetchBatch } from '../api/client'
import { toMessage } from '../errors/toMessage'
import { initialSession, sessionReducer } from './sessionReducer'

export function useSession() {
  const [session, dispatch] = useReducer(sessionReducer, initialSession)
  const request = useRef<AbortController | null>(null)

  useEffect(() => () => request.current?.abort(), [])

  async function load(answers: Answers, seenUrls: string[]) {
    request.current?.abort()
    const controller = new AbortController()
    request.current = controller

    try {
      const batch = await fetchBatch(answers, seenUrls, controller.signal)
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
    submit(answers: Answers) {
      dispatch({ type: 'submit', answers })
      void load(answers, [])
    },
    fetchMore() {
      dispatch({ type: 'fetchMore' })
      void load(session.answers, session.seenUrls)
    },
    swipe(liked: boolean) {
      dispatch({ type: 'swipe', liked })
    },
    startOver() {
      request.current?.abort()
      dispatch({ type: 'startOver' })
    },
  }
}
