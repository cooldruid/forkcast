import { useEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import type { Settings } from '../api/Settings'
import { saveSettings } from '../api/client'
import { buildSettingsUpdate } from '../settings/buildSettingsUpdate'
import { MealieFields } from './MealieFields'

interface SettingsFormProps {
  settings: Settings
  onClose: () => void
  onSaveStarted: (save: Promise<unknown>) => void
  onSaved: () => void
  onError: (error: unknown) => void
}

export function SettingsForm({ settings, onClose, onSaveStarted, onSaved, onError }: SettingsFormProps) {
  const [baseTerms, setBaseTerms] = useState(settings.baseTerms.join(', '))
  const [url, setUrl] = useState(settings.mealie?.url ?? '')
  const [token, setToken] = useState('')
  const [allowUntrustedCertificates, setAllowUntrustedCertificates] = useState(
    settings.mealie?.allowUntrustedCertificates ?? false,
  )
  const [saving, setSaving] = useState(false)
  const shown = useRef(true)

  useEffect(() => {
    shown.current = true
    return () => {
      shown.current = false
    }
  }, [])

  async function save(event: FormEvent) {
    event.preventDefault()
    if (saving) {
      return
    }
    setSaving(true)
    try {
      const update = buildSettingsUpdate(baseTerms, url, token, allowUntrustedCertificates)
      const request = saveSettings(update, new AbortController().signal)
      onSaveStarted(request)
      await request
      onSaved()
      if (shown.current) {
        onClose()
      }
    } catch (error) {
      setSaving(false)
      onError(error)
    }
  }

  return (
    <form className="settings-form" noValidate onSubmit={(event) => void save(event)}>
      <fieldset className="settings-fields" disabled={saving}>
        <label className="text-field">
          <span>Base search terms</span>
          <input
            value={baseTerms}
            onChange={(event) => setBaseTerms(event.target.value)}
            placeholder="vegan, gluten free"
            autoComplete="off"
          />
          <small>Added to every recipe search, separated by commas. Applies from the next search.</small>
        </label>
        <MealieFields
          url={url}
          token={token}
          allowUntrustedCertificates={allowUntrustedCertificates}
          saved={settings.mealie}
          onUrlChange={setUrl}
          onTokenChange={setToken}
          onAllowUntrustedCertificatesChange={setAllowUntrustedCertificates}
          onError={onError}
        />
      </fieldset>
      <div className="bar">
        <div className="bar-actions">
          <button type="button" className="secondary" disabled={saving} onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="primary" disabled={saving}>
            {saving ? 'Saving…' : 'Save'}
          </button>
        </div>
      </div>
    </form>
  )
}
