import type { Answers } from '../api/Answers'
import type { Batch } from '../api/Batch'

export type SessionAction =
  | { type: 'submit'; answers: Answers }
  | { type: 'fetchMore' }
  | { type: 'batchLoaded'; batch: Batch }
  | { type: 'batchFailed'; message: string }
  | { type: 'errorRaised'; message: string }
  | { type: 'errorDismissed' }
  | { type: 'swipe'; liked: boolean }
  | { type: 'startOver' }
