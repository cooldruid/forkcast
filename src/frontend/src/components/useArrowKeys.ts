import { useEffect } from 'react'

export function useArrowKeys(enabled: boolean, onLeft: () => void, onRight: () => void) {
  useEffect(() => {
    function handleKey(event: KeyboardEvent) {
      if (!enabled || event.repeat || hasModifier(event) || isTextField(event.target)) {
        return
      }
      if (event.key === 'ArrowLeft') {
        onLeft()
      } else if (event.key === 'ArrowRight') {
        onRight()
      }
    }
    window.addEventListener('keydown', handleKey)
    return () => window.removeEventListener('keydown', handleKey)
  })
}

function hasModifier(event: KeyboardEvent): boolean {
  return event.altKey || event.ctrlKey || event.metaKey || event.shiftKey
}

function isTextField(target: EventTarget | null): boolean {
  return target instanceof HTMLElement && (target.isContentEditable || target.matches('input, textarea, select'))
}
