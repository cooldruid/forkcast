import { describe, expect, test } from 'vitest'
import { LoginRequiredError } from '../errors/LoginRequiredError'
import { UserError } from '../errors/UserError'
import { endSession } from './endSession'

describe('endSession', () => {
  test('endSession_AlreadyLoggedOut_Succeeds', async () => {
    // Arrange
    const logOut = () => Promise.reject(new LoginRequiredError('Please log in to continue.'))

    // Act
    const result = endSession(logOut)

    // Assert
    await expect(result).resolves.toBeUndefined()
  })

  test('endSession_AnotherFailure_Throws', async () => {
    // Arrange
    const logOut = () => Promise.reject(new UserError('Server is down'))

    // Act
    const result = endSession(logOut)

    // Assert
    await expect(result).rejects.toThrow('Server is down')
  })
})
