import { describe, expect, test, vi } from 'vitest'
import { loadAfterSave } from './loadAfterSave'

const flush = () => new Promise((resolve) => setTimeout(resolve, 0))

function pendingSave() {
  let resolve!: () => void
  let reject!: (error: Error) => void
  const promise = new Promise<void>((onResolve, onReject) => {
    resolve = onResolve
    reject = onReject
  })
  return { promise, resolve, reject }
}

describe('loadAfterSave', () => {
  test('loadAfterSave_NoSaveRunning_Loads', async () => {
    // Arrange
    const load = vi.fn(() => Promise.resolve('loaded'))

    // Act
    const result = await loadAfterSave(null, load, new AbortController().signal)

    // Assert
    expect(result).toBe('loaded')
  })

  test('loadAfterSave_RunningSaveSucceeds_LoadsOnlyAfterwards', async () => {
    // Arrange
    const save = pendingSave()
    let stored = 'old'
    const load = vi.fn(() => Promise.resolve(stored))

    // Act
    const loading = loadAfterSave(save.promise, load, new AbortController().signal)
    await flush()
    const callsWhileSaving = load.mock.calls.length
    stored = 'new'
    save.resolve()
    const result = await loading

    // Assert
    expect(callsWhileSaving).toBe(0)
    expect(result).toBe('new')
  })

  test('loadAfterSave_RunningSaveFails_LoadsOnlyAfterwards', async () => {
    // Arrange
    const save = pendingSave()
    const load = vi.fn(() => Promise.resolve('loaded'))

    // Act
    const loading = loadAfterSave(save.promise, load, new AbortController().signal)
    await flush()
    const callsWhileSaving = load.mock.calls.length
    save.reject(new Error('save failed'))
    const result = await loading

    // Assert
    expect(callsWhileSaving).toBe(0)
    expect(result).toBe('loaded')
  })

  test('loadAfterSave_ClosedWhileWaiting_DoesNotLoad', async () => {
    // Arrange
    const save = pendingSave()
    const load = vi.fn(() => Promise.resolve('loaded'))
    const controller = new AbortController()

    // Act
    const loading = loadAfterSave(save.promise, load, controller.signal)
    controller.abort()
    save.resolve()
    const outcome = await loading.catch((error: unknown) => error)

    // Assert
    expect(outcome).toBe(controller.signal.reason)
    expect(load).not.toHaveBeenCalled()
  })
})
