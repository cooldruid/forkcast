import type { AccountAction } from './AccountAction'
import type { AccountState } from './AccountState'

export const initialAccountState: AccountState = {
  check: 'loading',
  setupRequired: false,
  userName: null,
  appStarted: false,
  logins: 0,
}

export function accountReducer(state: AccountState, action: AccountAction): AccountState {
  switch (action.type) {
    case 'sessionRequested':
      return { ...state, check: 'loading' }

    case 'sessionLoaded': {
      const { setupRequired, userName } = action.session
      const loggedIn = !setupRequired && userName !== null
      const loggedInAgain = loggedIn && state.appStarted && state.userName === null
      return {
        check: 'done',
        setupRequired,
        userName,
        appStarted: state.appStarted || loggedIn,
        logins: loggedInAgain ? state.logins + 1 : state.logins,
      }
    }

    case 'sessionFailed':
      return { ...state, check: 'failed' }

    case 'loginRequired':
      return { ...state, check: 'done', setupRequired: false, userName: null }

    case 'loggedOut':
      return { ...initialAccountState, check: 'done' }
  }
}
