import { afterEach, describe, expect, test, vi } from 'vitest'
import { subscribeToLoginRequired } from '../account/loginRequired'
import { clearDebugState, getDebugState } from '../diagnostics/debugStore'
import { AccountExistsError } from '../errors/AccountExistsError'
import { LoginRequiredError } from '../errors/LoginRequiredError'
import { GENERIC_MESSAGE } from '../errors/toMessage'
import { UserError } from '../errors/UserError'
import {
  addRecipeToMealie,
  createAccount,
  fetchBatch,
  fetchNextQuestion,
  fetchSettings,
  logIn,
  logOut,
  saveSettings,
  testMealieConnection,
} from './client'
import type { BatchTrace } from './diagnostics/BatchTrace'
import type { QuizTrace } from './diagnostics/QuizTrace'

const evidence = { answers: [], positiveIngredients: [], negativeIngredients: [] }

function callFetchBatch() {
  return fetchBatch(evidence, [], [], 1, 0, new AbortController().signal)
}

afterEach(() => {
  vi.unstubAllGlobals()
  clearDebugState()
})

function respondWith(body: unknown) {
  vi.stubGlobal('fetch', async () =>
    new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } }))
}

function respondWithProblem(status: number, detail: string) {
  vi.stubGlobal('fetch', async () =>
    new Response(JSON.stringify({ detail }), { status, headers: { 'Content-Type': 'application/problem+json' } }))
}

const credentials = { userName: 'vasil', password: 'long enough' }

describe('client', () => {
  test('fetchSettings_NotLoggedIn_ReportsThatALoginIsNeeded', async () => {
    // Arrange
    respondWithProblem(401, 'Please log in to continue.')
    const listener = vi.fn()
    const unsubscribe = subscribeToLoginRequired(listener)

    // Act
    const error = await fetchSettings(new AbortController().signal).catch((reason: unknown) => reason)
    unsubscribe()

    // Assert
    expect(listener).toHaveBeenCalledOnce()
    expect(error).toBeInstanceOf(LoginRequiredError)
    expect(error).toHaveProperty('message', 'Please log in to continue.')
  })

  test('logIn_WrongPassword_ThrowsItsDetailWithoutReportingALogin', async () => {
    // Arrange
    respondWithProblem(401, "That username or password isn't right.")
    const listener = vi.fn()
    const unsubscribe = subscribeToLoginRequired(listener)

    // Act
    const error = await logIn(credentials, new AbortController().signal).catch((reason: unknown) => reason)
    unsubscribe()

    // Assert
    expect(listener).not.toHaveBeenCalled()
    expect(error).toEqual(new UserError("That username or password isn't right."))
    expect(error).not.toBeInstanceOf(LoginRequiredError)
  })

  test('createAccount_AccountExists_ThrowsAccountExists', async () => {
    // Arrange
    respondWithProblem(409, 'An account already exists. Log in instead.')

    // Act
    const error = await createAccount(credentials, new AbortController().signal).catch((reason: unknown) => reason)

    // Assert
    expect(error).toBeInstanceOf(AccountExistsError)
    expect(error).toHaveProperty('message', 'An account already exists. Log in instead.')
  })

  test('logOut_NoContent_Resolves', async () => {
    // Arrange
    let method: string | undefined
    vi.stubGlobal('fetch', async (_url: string, init: RequestInit) => {
      method = init.method
      return new Response(null, { status: 204 })
    })

    // Act
    const result = await logOut(new AbortController().signal)

    // Assert
    expect(method).toBe('DELETE')
    expect(result).toBeUndefined()
  })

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

  test('fetchBatch_EvidenceFeedbackAndPaging_PostsThemCappedInTheBody', async () => {
    // Arrange
    let body: unknown = null
    vi.stubGlobal('fetch', async (_url: string, init: RequestInit) => {
      body = JSON.parse(init.body as string)
      return new Response(JSON.stringify({ cards: [] }), { status: 200 })
    })
    const answered = { ...evidence, answers: [{ questionId: 'warm', value: 'yes' as const }], negativeIngredients: ['celery'] }
    const feedback = Array.from({ length: 501 }, (_, index) => ({ selections: { main: `m${index}` }, liked: true }))

    // Act
    await fetchBatch(answered, feedback, ['https://a.com/1'], 123, 2, new AbortController().signal)

    // Assert
    expect(body).toEqual({
      ...answered,
      feedback: feedback.slice(1),
      seenUrls: ['https://a.com/1'],
      seed: 123,
      round: 2,
    })
  })

  test('fetchNextQuestion_EvidenceAndSeed_PostsThemToTheQuizEndpoint', async () => {
    // Arrange
    let url = ''
    let body: unknown = null
    vi.stubGlobal('fetch', async (requestUrl: string, init: RequestInit) => {
      url = requestUrl
      body = JSON.parse(init.body as string)
      return new Response(JSON.stringify({ question: null, progress: 1 }), { status: 200 })
    })

    // Act
    const step = await fetchNextQuestion(evidence, 123, new AbortController().signal)

    // Assert
    expect(url).toBe('/api/quiz/next')
    expect(body).toEqual({ ...evidence, seed: 123 })
    expect(step).toEqual({ question: null, progress: 1 })
  })

  test('fetchNextQuestion_ResponseWithDebug_PublishesTheQuizTrace', async () => {
    // Arrange
    const trace = { answerCount: 0, stopReason: null } as unknown as QuizTrace
    respondWith({ question: null, progress: 1, debug: trace })

    // Act
    await fetchNextQuestion(evidence, 1, new AbortController().signal)

    // Assert
    expect(getDebugState()).toEqual({ quiz: trace, batch: null, latest: 'quiz' })
  })

  test('fetchBatch_ResponseWithDebug_PublishesTheBatchTrace', async () => {
    // Arrange
    const trace = { queries: [], candidates: [] } as unknown as BatchTrace
    respondWith({ cards: [], debug: trace })

    // Act
    await callFetchBatch()

    // Assert
    expect(getDebugState()).toEqual({ quiz: null, batch: trace, latest: 'batch' })
  })

  test('fetchBatch_ResponseWithoutDebug_PublishesNothing', async () => {
    // Arrange
    respondWith({ cards: [] })

    // Act
    await callFetchBatch()

    // Assert
    expect(getDebugState().latest).toBeNull()
  })

  test('fetchSettings_SavedSettings_ReturnsThem', async () => {
    // Arrange
    const settings = {
      baseTerms: ['vegan'],
      mealie: { url: 'http://mealie.lan:9000/', hasToken: true, allowUntrustedCertificates: false },
    }
    let url = ''
    vi.stubGlobal('fetch', async (requestUrl: string) => {
      url = requestUrl
      return new Response(JSON.stringify(settings), { status: 200 })
    })

    // Act
    const loaded = await fetchSettings(new AbortController().signal)

    // Assert
    expect(url).toBe('/api/settings')
    expect(loaded).toEqual(settings)
  })

  test('saveSettings_RemovedConnection_PutsBothFields', async () => {
    // Arrange
    let url = ''
    let method: string | undefined
    let body: unknown = null
    vi.stubGlobal('fetch', async (requestUrl: string, init: RequestInit) => {
      url = requestUrl
      method = init.method
      body = JSON.parse(init.body as string)
      return new Response(JSON.stringify({ baseTerms: [], mealie: null }), { status: 200 })
    })

    // Act
    await saveSettings({ baseTerms: [], diet: null, mealie: null }, new AbortController().signal)

    // Assert
    expect(url).toBe('/api/settings')
    expect(method).toBe('PUT')
    expect(body).toEqual({ baseTerms: [], diet: null, mealie: null })
  })

  test('testMealieConnection_ValidConnection_ReturnsUserName', async () => {
    // Arrange
    let url = ''
    let body: unknown = null
    vi.stubGlobal('fetch', async (requestUrl: string, init: RequestInit) => {
      url = requestUrl
      body = JSON.parse(init.body as string)
      return new Response(JSON.stringify({ userName: 'vasil' }), { status: 200 })
    })

    // Act
    const result = await testMealieConnection(
      { url: 'http://mealie.lan', allowUntrustedCertificates: true },
      new AbortController().signal,
    )

    // Assert
    expect(url).toBe('/api/settings/mealie/test')
    expect(body).toEqual({ url: 'http://mealie.lan', allowUntrustedCertificates: true })
    expect(result).toEqual({ userName: 'vasil' })
  })

  test('testMealieConnection_RejectedToken_ThrowsServerMessage', async () => {
    // Arrange
    vi.stubGlobal('fetch', async () =>
      new Response(JSON.stringify({ detail: "Mealie didn't accept the API token." }), {
        status: 422,
        headers: { 'Content-Type': 'application/problem+json' },
      }))

    // Act
    const error = await testMealieConnection(
      { url: 'http://mealie.lan', token: 'x', allowUntrustedCertificates: false },
      new AbortController().signal,
    )
      .catch((reason: unknown) => reason)

    // Assert
    expect(error).toEqual(new UserError("Mealie didn't accept the API token."))
  })

  test('addRecipeToMealie_RecipeAddress_PostsItAndReturnsTheResult', async () => {
    // Arrange
    let url = ''
    let body: unknown = null
    vi.stubGlobal('fetch', async (requestUrl: string, init: RequestInit) => {
      url = requestUrl
      body = JSON.parse(init.body as string)
      return new Response(JSON.stringify({ alreadyInMealie: true }), { status: 200 })
    })

    // Act
    const result = await addRecipeToMealie('https://example.com/stew', new AbortController().signal)

    // Assert
    expect(url).toBe('/api/mealie/recipes')
    expect(body).toEqual({ url: 'https://example.com/stew' })
    expect(result).toEqual({ alreadyInMealie: true })
  })

  test('addRecipeToMealie_ImportFails_ThrowsServerMessage', async () => {
    // Arrange
    vi.stubGlobal('fetch', async () =>
      new Response(JSON.stringify({ detail: "Mealie couldn't import this recipe from its site." }), {
        status: 422,
        headers: { 'Content-Type': 'application/problem+json' },
      }))

    // Act
    const error = await addRecipeToMealie('https://example.com/stew', new AbortController().signal)
      .catch((reason: unknown) => reason)

    // Assert
    expect(error).toEqual(new UserError("Mealie couldn't import this recipe from its site."))
  })
})
