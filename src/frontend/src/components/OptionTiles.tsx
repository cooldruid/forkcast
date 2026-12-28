import type { AnswerOption } from '../api/AnswerOption'
import { Icon } from './Icon'

interface OptionTilesProps {
  options: AnswerOption[]
  tappedIds: string[]
  labelledBy: string
  disabled: boolean
  onToggle: (id: string) => void
}

export function OptionTiles({ options, tappedIds, labelledBy, disabled, onToggle }: OptionTilesProps) {
  return (
    <div className="tiles" role="group" aria-labelledby={labelledBy}>
      {options.map((option) => {
        const tapped = tappedIds.includes(option.id)
        return (
          <button
            key={option.id}
            type="button"
            aria-pressed={tapped}
            disabled={disabled}
            onClick={() => onToggle(option.id)}
          >
            <Icon name={tapped ? 'check' : 'plus'} />
            <span>{option.label}</span>
          </button>
        )
      })}
    </div>
  )
}
