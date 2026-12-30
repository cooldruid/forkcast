import type { SessionResponse } from '../api/SessionResponse'

export type AccountAction =
  | { type: 'sessionRequested' }
  | { type: 'sessionLoaded'; session: SessionResponse }
  | { type: 'sessionFailed' }
  | { type: 'loginRequired' }
  | { type: 'loggedOut' }
