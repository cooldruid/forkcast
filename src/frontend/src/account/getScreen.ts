import type { AccountScreen } from './AccountScreen'
import type { AccountState } from './AccountState'

export function getScreen({ check, setupRequired, userName }: AccountState): AccountScreen {
  if (check !== 'done') {
    return check
  }
  if (setupRequired) {
    return 'setup'
  }
  return userName === null ? 'login' : 'app'
}
