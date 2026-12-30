import { useState } from 'react'
import type { Settings } from '../api/Settings'
import type { SettingsUpdate } from '../api/SettingsUpdate'
import { buildConnectUpdate } from '../settings/buildConnectUpdate'
import { EntryForm } from './EntryForm'
import { MealieFields } from './MealieFields'

interface MealieStepProps {
  settings: Settings
  saving: boolean
  onSave: (update: SettingsUpdate) => void
  onSkip: () => void
  onError: (error: unknown) => void
}

export function MealieStep({ settings, saving, onSave, onSkip, onError }: MealieStepProps) {
  const [url, setUrl] = useState(settings.mealie?.url ?? '')
  const [token, setToken] = useState('')
  const [allowUntrustedCertificates, setAllowUntrustedCertificates] = useState(
    settings.mealie?.allowUntrustedCertificates ?? false,
  )

  function connect() {
    try {
      onSave(buildConnectUpdate(settings, url, token, allowUntrustedCertificates))
    } catch (error) {
      onError(error)
    }
  }

  return (
    <EntryForm
      step={3}
      title="Do you use Mealie?"
      compact
      wideIntro="Forkcast can save the recipes you like to your Mealie. You can also do this later in the settings."
      disabled={saving}
      onSubmit={connect}
      actions={
        <div className="entry-pair">
          <button type="button" className="paper big" disabled={saving} onClick={onSkip}>
            Skip
          </button>
          <button type="submit" className="primary big" disabled={saving}>
            Connect
          </button>
        </div>
      }
    >
      <MealieFields
        url={url}
        token={token}
        allowUntrustedCertificates={allowUntrustedCertificates}
        saved={settings.mealie}
        urlHelp={`"localhost" means the Forkcast container, so use the computer's network address, or http://mealie:9000 on the same Docker network.`}
        onUrlChange={setUrl}
        onTokenChange={setToken}
        onAllowUntrustedCertificatesChange={setAllowUntrustedCertificates}
        onError={onError}
      />
    </EntryForm>
  )
}
