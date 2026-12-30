import { LoginRequiredError } from '../errors/LoginRequiredError'

export async function endSession(logOut: () => Promise<void>): Promise<void> {
  try {
    await logOut()
  } catch (error) {
    if (!(error instanceof LoginRequiredError)) {
      throw error
    }
  }
}
