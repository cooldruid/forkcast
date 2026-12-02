const MAX_INGREDIENTS = 20
const MAX_INGREDIENT_LENGTH = 50

export function parseIngredients(text: string): string[] {
  const ingredients = text
    .split(/[,\n]/)
    .map((ingredient) => ingredient.trim().slice(0, MAX_INGREDIENT_LENGTH))
    .filter((ingredient) => ingredient.length > 0)

  return [...new Set(ingredients)].slice(0, MAX_INGREDIENTS)
}
