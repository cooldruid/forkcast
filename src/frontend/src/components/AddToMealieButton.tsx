import type { MealieStatus } from '../mealie/MealieStatus'
import { Icon } from './Icon'

const LABELS: Record<MealieStatus, string> = {
  adding: 'Adding…',
  added: 'In Mealie',
  alreadyInMealie: 'In Mealie',
}

interface AddToMealieButtonProps {
  status: MealieStatus | undefined
  onAdd: () => void
}

export function AddToMealieButton({ status, onAdd }: AddToMealieButtonProps) {
  const done = status === 'added' || status === 'alreadyInMealie'

  return (
    <div aria-live="polite">
      <button
        type="button"
        className={done ? 'button done' : 'button paper'}
        aria-label={status ? undefined : 'Add to Mealie'}
        aria-disabled={status !== undefined}
        onClick={status ? undefined : onAdd}
      >
        {!status && <Icon name="plus" />}
        {done && <Icon name="check" />}
        {status ? LABELS[status] : 'Mealie'}
      </button>
    </div>
  )
}
