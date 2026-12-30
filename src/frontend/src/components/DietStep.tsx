import { useId, useState } from 'react'
import type { Settings } from '../api/Settings'
import type { SettingsUpdate } from '../api/SettingsUpdate'
import { buildDietUpdate } from '../settings/buildDietUpdate'
import { DIET_NOTICE } from '../settings/dietNotice'
import { DIETS } from '../settings/diets'
import { EntryForm } from './EntryForm'
import { OptionTiles } from './OptionTiles'

interface DietStepProps {
  settings: Settings
  saving: boolean
  onSave: (update: SettingsUpdate) => void
}

export function DietStep({ settings, saving, onSave }: DietStepProps) {
  const [diet, setDiet] = useState(settings.diet ?? '')
  const titleId = useId()

  return (
    <EntryForm
      step={2}
      title="Do you follow a diet?"
      titleId={titleId}
      disabled={saving}
      onSubmit={() => onSave(buildDietUpdate(settings, diet))}
      actions={
        <button type="submit" className="primary big" disabled={saving}>
          Next
        </button>
      }
    >
      <OptionTiles options={DIETS} tappedIds={[diet]} labelledBy={titleId} disabled={saving} onToggle={setDiet} />
      <small>{DIET_NOTICE}</small>
    </EntryForm>
  )
}
