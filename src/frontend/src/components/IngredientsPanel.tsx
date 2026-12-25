import { Modal } from './Modal'

interface IngredientsPanelProps {
  positive: string
  negative: string
  onPositiveChange: (text: string) => void
  onNegativeChange: (text: string) => void
  onClose: () => void
}

export function IngredientsPanel({
  positive,
  negative,
  onPositiveChange,
  onNegativeChange,
  onClose,
}: IngredientsPanelProps) {
  return (
    <Modal label="Ingredients in mind?" className="ingredients-panel" onClose={onClose}>
      <form
        className="ingredients"
        onSubmit={(event) => {
          event.preventDefault()
          onClose()
        }}
      >
        <h2>Ingredients in mind?</h2>
        <label className="text-field">
          <span>Ingredients you want</span>
          <input
            value={positive}
            onChange={(event) => onPositiveChange(event.target.value)}
            placeholder="spinach, coconut milk"
            autoComplete="off"
          />
        </label>
        <label className="text-field">
          <span>Ingredients you'd rather skip</span>
          <input
            value={negative}
            onChange={(event) => onNegativeChange(event.target.value)}
            placeholder="onion, celery"
            autoComplete="off"
          />
          <small>A preference only. Always check the recipe if you have an allergy.</small>
        </label>
        <button type="submit" className="primary">
          Done
        </button>
      </form>
    </Modal>
  )
}
