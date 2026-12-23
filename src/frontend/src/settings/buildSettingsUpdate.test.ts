import { describe, expect, test } from 'vitest'
import { UserError } from '../errors/UserError'
import { buildSettingsUpdate } from './buildSettingsUpdate'

describe('buildSettingsUpdate', () => {
  test('buildSettingsUpdate_UrlAndToken_SendsBothTrimmed', () => {
    // Arrange
    const url = ' http://mealie.lan '

    // Act
    const update = buildSettingsUpdate('vegan', url, ' secret ')

    // Assert
    expect(update).toEqual({ baseTerms: ['vegan'], mealie: { url: 'http://mealie.lan', token: 'secret' } })
  })

  test('buildSettingsUpdate_EmptyToken_LeavesItOut', () => {
    // Arrange
    const token = ''

    // Act
    const update = buildSettingsUpdate('', 'http://mealie.lan', token)

    // Assert
    expect(update.mealie).toStrictEqual({ url: 'http://mealie.lan' })
  })

  test('buildSettingsUpdate_EmptyUrlAndToken_RemovesTheConnection', () => {
    // Arrange
    const url = '  '

    // Act
    const update = buildSettingsUpdate('', url, '')

    // Assert
    expect(update).toStrictEqual({ baseTerms: [], mealie: null })
  })

  test('buildSettingsUpdate_TokenWithoutUrl_Throws', () => {
    // Arrange
    const token = 'secret'

    // Act
    const build = () => buildSettingsUpdate('', '', token)

    // Assert
    expect(build).toThrow(new UserError('Enter the Mealie URL, or clear the API token.'))
  })
})
