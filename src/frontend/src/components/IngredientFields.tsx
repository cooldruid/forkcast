interface IngredientFieldsProps {
  positive: string
  negative: string
  onPositiveChange: (text: string) => void
  onNegativeChange: (text: string) => void
  onCommit: () => void
}

export function IngredientFields({
  positive,
  negative,
  onPositiveChange,
  onNegativeChange,
  onCommit,
}: IngredientFieldsProps) {
  return (
    <div className="ingredients">
      <label className="text-field">
        <span>Ingredients you want</span>
        <input
          value={positive}
          onChange={(event) => onPositiveChange(event.target.value)}
          onBlur={onCommit}
          placeholder="spinach, coconut milk"
          autoComplete="off"
        />
      </label>
      <label className="text-field">
        <span>Ingredients you'd rather skip</span>
        <input
          value={negative}
          onChange={(event) => onNegativeChange(event.target.value)}
          onBlur={onCommit}
          placeholder="onion, celery"
          autoComplete="off"
        />
        <small>A preference only. Always check the recipe if you have an allergy.</small>
      </label>
    </div>
  )
}
