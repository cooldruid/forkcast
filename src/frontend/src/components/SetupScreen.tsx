import { useEffect, useState } from 'react'
import type { Settings } from '../api/Settings'
import type { SettingsUpdate } from '../api/SettingsUpdate'
import { fetchSettings, saveSettings } from '../api/client'
import { AccountStep } from './AccountStep'
import { AppHeader } from './AppHeader'
import { DietStep } from './DietStep'
import { LoadingScreen } from './LoadingScreen'
import { MealieStep } from './MealieStep'
import { MessageScreen } from './MessageScreen'

interface SetupScreenProps {
  onDone: () => void
  onError: (error: unknown) => void
}

export function SetupScreen({ onDone, onError }: SetupScreenProps) {
  const [step, setStep] = useState<'account' | 'diet' | 'mealie'>('account')
  const [attempt, setAttempt] = useState(0)
  const [loaded, setLoaded] = useState<{ attempt: number; settings: Settings | null } | null>(null)
  const [saving, setSaving] = useState(false)
  const created = step !== 'account'

  useEffect(() => {
    if (!created) {
      return
    }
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
  }, [created, attempt, onError])

  async function save(update: SettingsUpdate, next: () => void) {
    setSaving(true)
    try {
      const settings = await saveSettings(update, new AbortController().signal)
      setLoaded({ attempt, settings })
      setSaving(false)
      next()
    } catch (error) {
      setSaving(false)
      onError(error)
    }
  }

  function content() {
    if (step === 'account') {
      return <AccountStep onCreated={() => setStep('diet')} onAccountExists={onDone} onError={onError} />
    }
    if (loaded?.attempt !== attempt) {
      return <LoadingScreen text="Loading…" />
    }
    const { settings } = loaded
    if (!settings) {
      return (
        <MessageScreen title="Settings unavailable" text="The settings could not be loaded.">
          <button type="button" className="primary" onClick={() => setAttempt(attempt + 1)}>
            Try again
          </button>
          <button type="button" className="secondary" onClick={onDone}>
            Skip
          </button>
        </MessageScreen>
      )
    }
    return step === 'diet' ? (
      <DietStep settings={settings} saving={saving} onSave={(update) => void save(update, () => setStep('mealie'))} />
    ) : (
      <MealieStep
        settings={settings}
        saving={saving}
        onSave={(update) => void save(update, onDone)}
        onSkip={onDone}
        onError={onError}
      />
    )
  }

  return (
    <div className="app">
      <AppHeader onBack={step === 'mealie' && !saving ? () => setStep('diet') : undefined} />
      <main>{content()}</main>
    </div>
  )
}
