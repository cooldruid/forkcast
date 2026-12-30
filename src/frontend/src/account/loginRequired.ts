const listeners = new Set<() => void>()

export function reportLoginRequired() {
  listeners.forEach((listener) => listener())
}

export function subscribeToLoginRequired(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}
