import { UserError } from './UserError'

export const GENERIC_MESSAGE = 'Something went wrong. Please try again.'

export function toMessage(error: unknown): string {
  return error instanceof UserError ? error.message : GENERIC_MESSAGE
}
