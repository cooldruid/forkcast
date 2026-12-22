import { publishBatchTrace, publishQuizTrace } from '../diagnostics/debugStore'
import { GENERIC_MESSAGE } from '../errors/toMessage'
import { UserError } from '../errors/UserError'
import type { Batch } from './Batch'
import type { Evidence } from './Evidence'
import type { ProblemDetails } from './ProblemDetails'
import type { QuizStep } from './QuizStep'
import type { SwipeFeedback } from './SwipeFeedback'

const MAX_SEEN_URLS = 1000
const MAX_FEEDBACK = 500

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

async function post<T>(url: string, body: unknown, signal: AbortSignal): Promise<T> {
  return request(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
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
