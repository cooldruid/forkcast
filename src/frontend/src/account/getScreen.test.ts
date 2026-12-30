import { describe, expect, test } from 'vitest'
import type { AccountState } from './AccountState'
import { initialAccountState } from './accountReducer'
import { getScreen } from './getScreen'

const done: AccountState = { ...initialAccountState, check: 'done' }

describe('getScreen', () => {
  test.each(['loading', 'failed'] as const)('getScreen_SessionCheck%s_ShowsIt', (check) => {
    // Arrange
    const state = { ...initialAccountState, check }

    // Act
    const screen = getScreen(state)

    // Assert
    expect(screen).toBe(check)
  })

  test('getScreen_NoAccount_ShowsSetup', () => {
    // Arrange
    const state = { ...done, setupRequired: true }

    // Act
    const screen = getScreen(state)

    // Assert
    expect(screen).toBe('setup')
  })

  test('getScreen_NotLoggedIn_ShowsLogin', () => {
    // Arrange
    const state = done

    // Act
    const screen = getScreen(state)

    // Assert
    expect(screen).toBe('login')
  })

  test('getScreen_LoggedIn_ShowsTheApp', () => {
    // Arrange
    const state = { ...done, userName: 'vasil' }

    // Act
    const screen = getScreen(state)

    // Assert
    expect(screen).toBe('app')
  })
})
