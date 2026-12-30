import { useCallback, useEffect, useReducer, useState } from 'react'
import type { SessionResponse } from '../api/SessionResponse'
import { fetchSession, logOut } from '../api/client'
import { clearDebugState } from '../diagnostics/debugStore'
import { accountReducer, initialAccountState } from './accountReducer'
import { endSession } from './endSession'
import { subscribeToLoginRequired } from './loginRequired'

export function useAccount(onError: (error: unknown) => void) {
  const [state, dispatch] = useReducer(accountReducer, initialAccountState)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => subscribeToLoginRequired(() => dispatch({ type: 'loginRequired' })), [])

  useEffect(() => {
    const controller = new AbortController()
    fetchSession(controller.signal)
      .then((session) => dispatch({ type: 'sessionLoaded', session }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          dispatch({ type: 'sessionFailed' })
          onError(error)
        }
      })
    return () => controller.abort()
  }, [attempt, onError])

  const reload = useCallback(() => {
    dispatch({ type: 'sessionRequested' })
    setAttempt((count) => count + 1)
  }, [])

  const loggedIn = useCallback((session: SessionResponse) => dispatch({ type: 'sessionLoaded', session }), [])

  const logOutAndForget = useCallback(async () => {
    await endSession(() => logOut(new AbortController().signal))
    clearDebugState()
    dispatch({ type: 'loggedOut' })
  }, [])

  return { state, reload, loggedIn, logOut: logOutAndForget }
}
