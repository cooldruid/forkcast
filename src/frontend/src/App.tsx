import { useCallback, useState } from 'react'
import { MotionConfig } from 'motion/react'
import { getScreen } from './account/getScreen'
import { useAccount } from './account/useAccount'
import type { SessionResponse } from './api/SessionResponse'
import { AppHeader } from './components/AppHeader'
import { LoadingScreen } from './components/LoadingScreen'
import { LoginScreen } from './components/LoginScreen'
import { MainApp } from './components/MainApp'
import { MessageScreen } from './components/MessageScreen'
import { SetupScreen } from './components/SetupScreen'
import { Snackbar } from './components/Snackbar'
import { toMessage } from './errors/toMessage'

export default function App() {
  const [error, setError] = useState<string | null>(null)
  const raiseError = useCallback((raised: unknown) => setError(toMessage(raised)), [])
  const dismissError = useCallback(() => setError(null), [])
  const account = useAccount(raiseError)
  const screen = getScreen(account.state)

  function loggedIn(session: SessionResponse) {
    dismissError()
    account.loggedIn(session)
  }

  async function logOut() {
    await account.logOut()
    dismissError()
  }

  function retry() {
    dismissError()
    account.reload()
  }

  function content() {
    if (account.state.appStarted) {
      return (
        <MainApp
          loginRequired={screen === 'login'}
          logins={account.state.logins}
          onLoggedIn={loggedIn}
          onLogOut={logOut}
        />
      )
    }
    return (
      <>
        {screen === 'login' && <LoginScreen onLoggedIn={loggedIn} onError={raiseError} />}
        {screen === 'setup' && <SetupScreen onDone={account.reload} onError={raiseError} />}
        {(screen === 'loading' || screen === 'failed') && (
          <div className="app">
            <AppHeader />
            <main>
              {screen === 'loading' ? (
                <LoadingScreen text="Loading…" />
              ) : (
                <MessageScreen title="Forkcast unavailable" text="The app could not be loaded.">
                  <button type="button" className="primary" onClick={retry}>
                    Try again
                  </button>
                </MessageScreen>
              )}
            </main>
          </div>
        )}
        {error && <Snackbar message={error} onDismiss={dismissError} />}
      </>
    )
  }

  return <MotionConfig reducedMotion="user">{content()}</MotionConfig>
}
