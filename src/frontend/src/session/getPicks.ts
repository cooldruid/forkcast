import type { AnswerOption } from '../api/AnswerOption'

export function getPicks(options: AnswerOption[], tappedIds: string[]): string[] {
  return options.filter((option) => tappedIds.includes(option.id)).map((option) => option.id)
}
