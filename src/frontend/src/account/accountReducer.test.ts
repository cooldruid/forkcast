import { describe, expect, test } from 'vitest'
import type { AccountState } from './AccountState'
import { accountReducer, initialAccountState } from './accountReducer'
import { getScreen } from './getScreen'

const running: AccountState = { check: 'done', setupRequired: false, userName: 'vasil', appStarted: true, logins: 0 }

describe('accountReducer', () => {
  test('accountReducer_LoggedInSession_StartsTheApp', () => {
    // Arrange
    const session = { setupRequired: false, userName: 'vasil' }

    // Act
    const next = accountReducer(initialAccountState, { type: 'sessionLoaded', session })

    // Assert
    expect(next).toEqual(running)
  })

  test('accountReducer_LoginRequiredWhileRunning_KeepsTheAppStartedAndShowsLogin', () => {
    // Arrange
    const state = running

    // Act
    const next = accountReducer(state, { type: 'loginRequired' })

    // Assert
    expect(next.appStarted).toBe(true)
    expect(getScreen(next)).toBe('login')
  })

  test('accountReducer_LoggingInAgain_CountsTheLogin', () => {
    // Arrange
    const state: AccountState = { ...running, userName: null }
    const session = { setupRequired: false, userName: 'vasil' }

    // Act
    const next = accountReducer(state, { type: 'sessionLoaded', session })

    // Assert
    expect(next).toEqual({ ...running, logins: 1 })
  })

  test('accountReducer_LoggedOut_DropsTheApp', () => {
    // Arrange
    const state = running

    // Act
    const next = accountReducer(state, { type: 'loggedOut' })

    // Assert
    expect(next.appStarted).toBe(false)
    expect(getScreen(next)).toBe('login')
  })
})
