import { useEffect } from 'react'

const VISIBLE_MS = 10_000

interface SnackbarProps {
  message: string
  onDismiss: () => void
}

export function Snackbar({ message, onDismiss }: SnackbarProps) {
  useEffect(() => {
    const timer = setTimeout(onDismiss, VISIBLE_MS)
    return () => clearTimeout(timer)
  }, [message, onDismiss])

  return (
    <div className="snackbar" role="alert">
      <span>{message}</span>
      <button type="button" onClick={onDismiss}>
        Dismiss
      </button>
    </div>
  )
}
