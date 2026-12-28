import type { AnswerOption } from '../api/AnswerOption'

export function getTilesAnswer(options: AnswerOption[], tappedIds: string[]): { label: string; picks?: string[] } {
  const picks = options.filter((option) => tappedIds.includes(option.id)).map((option) => option.id)
  return picks.length > 0 ? { label: 'Done', picks } : { label: 'Any of these' }
}
