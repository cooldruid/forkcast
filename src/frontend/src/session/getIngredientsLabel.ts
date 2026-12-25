export function getIngredientsLabel(count: number): string {
  if (count === 0) {
    return 'Ingredients in mind?'
  }

  return count === 1 ? '1 ingredient set' : `${count} ingredients set`
}
