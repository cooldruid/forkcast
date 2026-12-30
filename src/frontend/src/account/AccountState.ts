export interface AccountState {
  check: 'loading' | 'failed' | 'done'
  setupRequired: boolean
  userName: string | null
  appStarted: boolean
  logins: number
}
