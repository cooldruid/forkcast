import { describe, expect, test } from 'vitest'
import { UserError } from '../errors/UserError'
import { buildSettingsUpdate } from './buildSettingsUpdate'

describe('buildSettingsUpdate', () => {
  test('buildSettingsUpdate_UrlAndToken_SendsBothTrimmed', () => {
    // Arrange
    const url = ' http://mealie.lan '

    // Act
    const update = buildSettingsUpdate('quick', 'vegan', url, ' secret ', true)

    // Assert
    expect(update).toEqual({
      baseTerms: ['quick'],
      diet: 'vegan',
      mealie: { url: 'http://mealie.lan', token: 'secret', allowUntrustedCertificates: true },
    })
  })

  test('buildSettingsUpdate_EmptyToken_LeavesItOut', () => {
    // Arrange
    const token = ''

    // Act
    const update = buildSettingsUpdate('', '', 'http://mealie.lan', token, false)

    // Assert
    expect(update.mealie).toStrictEqual({ url: 'http://mealie.lan', allowUntrustedCertificates: false })
  })

  test('buildSettingsUpdate_EmptyUrlAndToken_RemovesTheConnection', () => {
    // Arrange
    const url = '  '

    // Act
    const update = buildSettingsUpdate('', '', url, '', true)

    // Assert
    expect(update).toStrictEqual({ baseTerms: [], diet: null, mealie: null })
  })

  test('buildSettingsUpdate_TokenWithoutUrl_Throws', () => {
    // Arrange
    const token = 'secret'

    // Act
    const build = () => buildSettingsUpdate('', '', '', token, false)

    // Assert
    expect(build).toThrow(new UserError('Enter the Mealie URL, or clear the API token.'))
  })
})
