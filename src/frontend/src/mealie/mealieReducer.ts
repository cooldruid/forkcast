import type { MealieAction } from './MealieAction'
import type { MealieState } from './MealieState'

export const initialMealieState: MealieState = { address: null, connected: false, generation: 0, statuses: {} }

export function mealieReducer(state: MealieState, action: MealieAction): MealieState {
  switch (action.type) {
    case 'settingsLoaded': {
      const { address } = action
      const connected = address !== null
      return address === state.address
        ? { ...state, connected }
        : { address, connected, generation: state.generation + 1, statuses: {} }
    }

    case 'settingsFailed':
      return { ...state, connected: false }

    case 'addStarted':
      return { ...state, statuses: { ...state.statuses, [action.recipeUrl]: 'adding' } }

    case 'addSucceeded':
      if (action.generation !== state.generation) {
        return state
      }
      return {
        ...state,
        statuses: { ...state.statuses, [action.recipeUrl]: action.alreadyInMealie ? 'alreadyInMealie' : 'added' },
      }

    case 'addFailed':
      if (action.generation !== state.generation) {
        return state
      }
      return { ...state, statuses: { ...state.statuses, [action.recipeUrl]: undefined } }

    case 'startedOver':
      return {
        ...state,
        statuses: Object.fromEntries(Object.entries(state.statuses).filter(([, status]) => status === 'adding')),
      }
  }
}
