import type { MealieStatus } from '../mealie/MealieStatus'

const LABELS: Record<MealieStatus, string> = {
  adding: 'Adding…',
  added: 'Added to Mealie',
  alreadyInMealie: 'Already in Mealie',
}

interface AddToMealieButtonProps {
  status: MealieStatus | undefined
  onAdd: () => void
}

export function AddToMealieButton({ status, onAdd }: AddToMealieButtonProps) {
  return (
    <div className="add-to-mealie" aria-live="polite">
      <button type="button" className="secondary" aria-disabled={status !== undefined} onClick={status ? undefined : onAdd}>
        {status ? LABELS[status] : 'Add to Mealie'}
      </button>
    </div>
  )
}
