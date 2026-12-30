import { useEffect, useState } from 'react'
import type { RefObject } from 'react'
import type { Settings } from '../api/Settings'
import { fetchSettings } from '../api/client'
import { LoginRequiredError } from '../errors/LoginRequiredError'
import { loadAfterSave } from '../settings/loadAfterSave'
import { LoadingScreen } from './LoadingScreen'
import { MessageScreen } from './MessageScreen'
import { SettingsForm } from './SettingsForm'

interface SettingsScreenProps {
  runningSave: RefObject<Promise<unknown> | null>
  logins: number
  heading: RefObject<HTMLHeadingElement | null>
  onClose: () => void
  onSaved: (settings: Settings) => void
  onError: (error: unknown) => void
}

export function SettingsScreen({ runningSave, logins, heading, onClose, onSaved, onError }: SettingsScreenProps) {
  const [attempt, setAttempt] = useState(0)
  const [loaded, setLoaded] = useState<{ attempt: number; settings: Settings | null; needsLogin?: boolean } | null>(
    null,
  )
  const [seenLogins, setSeenLogins] = useState(logins)
  if (seenLogins !== logins) {
    setSeenLogins(logins)
    if (loaded?.needsLogin) {
      setAttempt(attempt + 1)
    }
  }

  useEffect(() => {
    window.scrollTo(0, 0)
    heading.current?.focus()
  }, [heading])

  useEffect(() => {
    const controller = new AbortController()
    loadAfterSave(runningSave.current, fetchSettings, controller.signal)
      .then((settings) => setLoaded({ attempt, settings }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoaded({ attempt, settings: null, needsLogin: error instanceof LoginRequiredError })
          onError(error)
        }
      })
    return () => controller.abort()
  }, [attempt, runningSave, onError])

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
    return (
      <SettingsForm
        settings={loaded.settings}
        onClose={onClose}
        onSaveStarted={(save) => (runningSave.current = save)}
        onSaved={onSaved}
        onError={onError}
      />
    )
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
