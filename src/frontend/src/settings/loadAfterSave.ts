export async function loadAfterSave<T>(
  save: Promise<unknown> | null,
  load: (signal: AbortSignal) => Promise<T>,
  signal: AbortSignal,
): Promise<T> {
  await Promise.allSettled([save])
  signal.throwIfAborted()
  return load(signal)
}
