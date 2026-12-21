export function formatPercent(value: number): string {
  return `${(value * 100).toFixed(1)}%`
}

export function formatNumber(value: number): string {
  return value.toFixed(3)
}

export function formatQuery(key: string): string {
  return key.split('|').join(' + ')
}

export function formatSelections(selections: Record<string, string>): string {
  const entries = Object.entries(selections)
  return entries.length > 0 ? entries.map(([dimension, option]) => `${dimension}:${option}`).join(' + ') : '(none)'
}
