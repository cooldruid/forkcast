import { reportLoginRequired } from '../account/loginRequired'
import { publishBatchTrace, publishQuizTrace } from '../diagnostics/debugStore'
import { AccountExistsError } from '../errors/AccountExistsError'
import { LoginRequiredError } from '../errors/LoginRequiredError'
import { GENERIC_MESSAGE } from '../errors/toMessage'
import { UserError } from '../errors/UserError'
import type { AddRecipeResult } from './AddRecipeResult'
import type { Batch } from './Batch'
import type { Credentials } from './Credentials'
import type { Evidence } from './Evidence'
import type { MealieTestResult } from './MealieTestResult'
import type { MealieUpdate } from './MealieUpdate'
import type { ProblemDetails } from './ProblemDetails'
import type { QuizStep } from './QuizStep'
import type { SessionResponse } from './SessionResponse'
import type { Settings } from './Settings'
import type { SettingsUpdate } from './SettingsUpdate'
import type { SwipeFeedback } from './SwipeFeedback'

const MAX_SEEN_URLS = 1000
const MAX_FEEDBACK = 500

export async function fetchSession(signal: AbortSignal): Promise<SessionResponse> {
  return request('/api/session', { signal })
}

export async function createAccount(credentials: Credentials, signal: AbortSignal): Promise<SessionResponse> {
  const response = await send('/api/setup', jsonPost(credentials, signal))
  if (response.status === 409) {
    throw new AccountExistsError(await readProblem(response))
  }
  return read(response)
}

export async function logIn(credentials: Credentials, signal: AbortSignal): Promise<SessionResponse> {
  return read(await send('/api/session', jsonPost(credentials, signal)))
}

export async function logOut(signal: AbortSignal): Promise<void> {
  const response = await send('/api/session', { method: 'DELETE', signal })
  if (response.status === 401) {
    throw new LoginRequiredError(await readProblem(response))
  }
  return read(response)
}

export async function fetchNextQuestion(evidence: Evidence, seed: number, signal: AbortSignal): Promise<QuizStep> {
  const step = await post<QuizStep>('/api/quiz/next', { ...evidence, seed }, signal)
  if (step.debug) {
    publishQuizTrace(step.debug)
  }
  return step
}

export async function fetchBatch(
  evidence: Evidence,
  feedback: SwipeFeedback[],
  seenUrls: string[],
  seed: number,
  round: number,
  signal: AbortSignal,
): Promise<Batch> {
  const batch = await post<Batch>(
    '/api/batch',
    {
      ...evidence,
      feedback: feedback.slice(-MAX_FEEDBACK),
      seenUrls: seenUrls.slice(-MAX_SEEN_URLS),
      seed,
      round,
    },
    signal,
  )
  if (batch.debug) {
    publishBatchTrace(batch.debug)
  }
  return batch
}

export async function fetchSettings(signal: AbortSignal): Promise<Settings> {
  return request('/api/settings', { signal })
}

export async function saveSettings(update: SettingsUpdate, signal: AbortSignal): Promise<Settings> {
  return request('/api/settings', {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(update),
    signal,
  })
}

export async function testMealieConnection(connection: MealieUpdate, signal: AbortSignal): Promise<MealieTestResult> {
  return post('/api/settings/mealie/test', connection, signal)
}

export async function addRecipeToMealie(url: string, signal: AbortSignal): Promise<AddRecipeResult> {
  return post('/api/mealie/recipes', { url }, signal)
}

async function post<T>(url: string, body: unknown, signal: AbortSignal): Promise<T> {
  return request(url, jsonPost(body, signal))
}

function jsonPost(body: unknown, signal: AbortSignal): RequestInit {
  return {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
    signal,
  }
}

async function request<T>(url: string, init: RequestInit): Promise<T> {
  const response = await send(url, init)
  if (response.status === 401) {
    const detail = await readProblem(response)
    reportLoginRequired()
    throw new LoginRequiredError(detail)
  }
  return read(response)
}

async function read<T>(response: Response): Promise<T> {
  if (!response.ok) {
    throw new UserError(await readProblem(response))
  }
  if (response.status === 204) {
    return undefined as T
  }
  return (await response.json()) as T
}

async function send(url: string, init: RequestInit): Promise<Response> {
  try {
    return await fetch(url, init)
  } catch (error) {
    throw new UserError("Can't reach the server. Check your connection and try again.", { cause: error })
  }
}

async function readProblem(response: Response): Promise<string> {
  if (!response.headers.get('Content-Type')?.includes('application/problem+json')) {
    return GENERIC_MESSAGE
  }
  const problem = (await response.json()) as ProblemDetails
  return problem.detail ?? GENERIC_MESSAGE
}
