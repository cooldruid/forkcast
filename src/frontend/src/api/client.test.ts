import { afterEach, describe, expect, test, vi } from 'vitest'
import { GENERIC_MESSAGE } from '../errors/toMessage'
import { UserError } from '../errors/UserError'
import { fetchBatch } from './client'

const answers = { selections: {}, positiveIngredients: [], negativeIngredients: [] }

function callFetchBatch() {
  return fetchBatch(answers, [], new AbortController().signal)
}

afterEach(() => vi.unstubAllGlobals())

describe('client', () => {
  test('fetchBatch_RequestFailsWithProblem_ThrowsItsDetail', async () => {
    // Arrange
    vi.stubGlobal('fetch', async () =>
      new Response(JSON.stringify({ detail: 'Search is down' }), { status: 503, headers: { 'Content-Type': 'application/problem+json' } }))

    // Act
    const error = await callFetchBatch().catch((reason: unknown) => reason)

    // Assert
    expect(error).toEqual(new UserError('Search is down'))
  })

  test('fetchBatch_RequestFailsWithoutProblem_ThrowsGenericMessage', async () => {
    // Arrange
    vi.stubGlobal('fetch', async () => new Response('<html>', { status: 502, headers: { 'Content-Type': 'text/html' } }))

    // Act
    const error = await callFetchBatch().catch((reason: unknown) => reason)

    // Assert
    expect(error).toEqual(new UserError(GENERIC_MESSAGE))
  })

  test('fetchBatch_ServerUnreachable_ThrowsConnectionMessage', async () => {
    // Arrange
    vi.stubGlobal('fetch', async () => Promise.reject(new TypeError('refused')))

    // Act
    const error = await callFetchBatch().catch((reason: unknown) => reason)

    // Assert
    expect(error).toEqual(new UserError("Can't reach the server. Check your connection and try again."))
  })
})
