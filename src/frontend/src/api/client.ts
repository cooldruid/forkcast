import { GENERIC_MESSAGE } from '../errors/toMessage'
import { UserError } from '../errors/UserError'
import type { Answers } from './Answers'
import type { Batch } from './Batch'
import type { ProblemDetails } from './ProblemDetails'
import type { Question } from './Question'

const MAX_SEEN_URLS = 1000

export async function fetchQuestions(signal: AbortSignal): Promise<Question[]> {
  return request('/api/questions', { signal })
}

export async function fetchBatch(answers: Answers, seenUrls: string[], signal: AbortSignal): Promise<Batch> {
  return request('/api/batch', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ...answers, seenUrls: seenUrls.slice(-MAX_SEEN_URLS) }),
    signal,
  })
}

async function request<T>(url: string, init: RequestInit): Promise<T> {
  const response = await send(url, init)
  if (!response.ok) {
    throw new UserError(await readProblem(response))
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
