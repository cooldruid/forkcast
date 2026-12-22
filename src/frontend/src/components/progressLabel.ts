export function getProgressLabel(progress: number): string {
  if (progress < 0.25) {
    return 'Still guessing'
  }

  return progress < 0.75 ? 'Getting warmer' : 'Almost there'
}
