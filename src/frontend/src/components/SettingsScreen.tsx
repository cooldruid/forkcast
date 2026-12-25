import { useEffect, useRef, useState } from 'react'
import type { Settings } from '../api/Settings'
import { fetchSettings } from '../api/client'
import { LoadingScreen } from './LoadingScreen'
import { MessageScreen } from './MessageScreen'
import { SettingsForm } from './SettingsForm'

interface SettingsScreenProps {
  onClose: () => void
  onSaved: () => void
  onError: (error: unknown) => void
}

export function SettingsScreen({ onClose, onSaved, onError }: SettingsScreenProps) {
  const [attempt, setAttempt] = useState(0)
  const [loaded, setLoaded] = useState<{ attempt: number; settings: Settings | null } | null>(null)
  const heading = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    window.scrollTo(0, 0)
    heading.current?.focus()
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    fetchSettings(controller.signal)
      .then((settings) => setLoaded({ attempt, settings }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoaded({ attempt, settings: null })
          onError(error)
        }
      })
    return () => controller.abort()
  }, [attempt, onError])

  function content() {
    if (loaded?.attempt !== attempt) {
      return <LoadingScreen text="Loading…" />
    }
    if (!loaded.settings) {
      return (
        <MessageScreen title="Settings unavailable" text="The settings could not be loaded.">
          <button type="button" className="primary" onClick={() => setAttempt(attempt + 1)}>
            Try again
          </button>
          <button type="button" className="secondary" onClick={onClose}>
            Cancel
          </button>
        </MessageScreen>
      )
    }
    return <SettingsForm settings={loaded.settings} onClose={onClose} onSaved={onSaved} onError={onError} />
  }

  return (
    <main className="settings">
      <h1 ref={heading} tabIndex={-1}>
        Settings
      </h1>
      {content()}
    </main>
  )
}
