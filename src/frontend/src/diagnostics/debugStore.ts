import { useSyncExternalStore } from 'react'
import type { BatchTrace } from '../api/diagnostics/BatchTrace'
import type { QuizTrace } from '../api/diagnostics/QuizTrace'
import type { DebugState } from './DebugState'

const EMPTY: DebugState = { quiz: null, batch: null, latest: null }

let state = EMPTY
const listeners = new Set<() => void>()

export function publishQuizTrace(trace: QuizTrace) {
  update({ ...state, quiz: trace, latest: 'quiz' })
}

export function publishBatchTrace(trace: BatchTrace) {
  update({ ...state, batch: trace, latest: 'batch' })
}

export function clearDebugState() {
  update(EMPTY)
}

export function getDebugState(): DebugState {
  return state
}

export function useDebugState(): DebugState {
  return useSyncExternalStore(subscribe, getDebugState)
}

function update(next: DebugState) {
  state = next
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}
