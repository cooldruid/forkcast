import { useCallback, useEffect, useReducer, useState } from 'react'
import type { Settings } from '../api/Settings'
import { addRecipeToMealie, fetchSettings } from '../api/client'
import { initialMealieState, mealieReducer } from './mealieReducer'

export function useMealie(settingsOpen: boolean, logins: number, onError: (error: unknown) => void) {
  const [state, dispatch] = useReducer(mealieReducer, initialMealieState)
  const [diet, setDiet] = useState<string | null>()
  const [saves, setSaves] = useState(0)

  useEffect(() => {
    if (settingsOpen) {
      return
    }
    const controller = new AbortController()
    fetchSettings(controller.signal)
      .then((settings) => {
        dispatch({ type: 'settingsLoaded', address: settings.mealie?.url ?? null })
        setDiet(settings.diet)
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          dispatch({ type: 'settingsFailed' })
          onError(error)
        }
      })
    return () => controller.abort()
  }, [settingsOpen, saves, logins, onError])

  async function add(recipeUrl: string) {
    const { generation } = state
    dispatch({ type: 'addStarted', recipeUrl })
    try {
      const { alreadyInMealie } = await addRecipeToMealie(recipeUrl, new AbortController().signal)
      dispatch({ type: 'addSucceeded', recipeUrl, generation, alreadyInMealie })
    } catch (error) {
      dispatch({ type: 'addFailed', recipeUrl, generation })
      onError(error)
    }
  }

  const reload = useCallback((saved: Settings) => {
    setDiet(saved.diet)
    setSaves((count) => count + 1)
  }, [])

  const forgetResults = useCallback(() => dispatch({ type: 'startedOver' }), [])

  return {
    connected: state.connected,
    statuses: state.statuses,
    diet,
    add,
    reload,
    forgetResults,
  }
}
