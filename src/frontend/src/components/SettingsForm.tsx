import { useState } from 'react'
import type { FormEvent } from 'react'
import type { Settings } from '../api/Settings'
import { saveSettings } from '../api/client'
import { buildSettingsUpdate } from '../settings/buildSettingsUpdate'
import { MealieFields } from './MealieFields'

interface SettingsFormProps {
  settings: Settings
  onClose: () => void
  onError: (error: unknown) => void
}

export function SettingsForm({ settings, onClose, onError }: SettingsFormProps) {
  const [baseTerms, setBaseTerms] = useState(settings.baseTerms.join(', '))
  const [url, setUrl] = useState(settings.mealie?.url ?? '')
  const [token, setToken] = useState('')
  const [allowUntrustedCertificates, setAllowUntrustedCertificates] = useState(
    settings.mealie?.allowUntrustedCertificates ?? false,
  )
  const [saving, setSaving] = useState(false)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (saving) {
      return
    }
    setSaving(true)
    try {
      const update = buildSettingsUpdate(baseTerms, url, token, allowUntrustedCertificates)
      await saveSettings(update, new AbortController().signal)
      onClose()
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
      <div className="actions">
        <button type="submit" className="primary" disabled={saving}>
          {saving ? 'Saving…' : 'Save'}
        </button>
        <button type="button" className="secondary" disabled={saving} onClick={onClose}>
          Cancel
        </button>
      </div>
    </form>
  )
}
