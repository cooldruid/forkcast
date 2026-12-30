import { describe, expect, test } from 'vitest'
import type { Settings } from '../api/Settings'
import { UserError } from '../errors/UserError'
import { buildConnectUpdate } from './buildConnectUpdate'

const saved: Settings = {
  baseTerms: ['quick'],
  diet: 'vegan',
  mealie: { url: 'http://mealie.lan/', hasToken: true, allowUntrustedCertificates: false },
}

describe('buildConnectUpdate', () => {
  test('buildConnectUpdate_UrlAndToken_KeepsTermsAndDiet', () => {
    // Arrange
    const url = ' http://other.lan '

    // Act
    const update = buildConnectUpdate(saved, url, 'secret', false)

    // Assert
    expect(update).toStrictEqual({
      baseTerms: ['quick'],
      diet: 'vegan',
      mealie: { url: 'http://other.lan', token: 'secret', allowUntrustedCertificates: false },
    })
  })

  test('buildConnectUpdate_EmptyUrl_ThrowsInsteadOfRemovingTheConnection', () => {
    // Arrange
    const url = '  '

    // Act
    const build = () => buildConnectUpdate(saved, url, '', false)

    // Assert
    expect(build).toThrow(new UserError('Enter the Mealie URL, or skip this step.'))
  })
})
