import { useEffect, useRef, useState } from 'react'
import { subscribeToLoginRequired } from '../account/loginRequired'
import type { SessionResponse } from '../api/SessionResponse'
import { AppHeader } from './AppHeader'
import { DebugPanel } from './diagnostics/DebugPanel'
import { LoadingScreen } from './LoadingScreen'
import { LoginScreen } from './LoginScreen'
import { QuizScreen } from './QuizScreen'
import { ResultsScreen } from './ResultsScreen'
import { SettingsScreen } from './SettingsScreen'
import { SideMenu } from './SideMenu'
import { Snackbar } from './Snackbar'
import { SwipeScreen } from './SwipeScreen'
import { useMealie } from '../mealie/useMealie'
import type { Phase } from '../session/Phase'
import { useSession } from '../session/useSession'

interface MainAppProps {
  loginRequired: boolean
  logins: number
  onLoggedIn: (session: SessionResponse) => void
  onLogOut: () => Promise<void>
}

export function MainApp({ loginRequired, logins, onLoggedIn, onLogOut }: MainAppProps) {
  const {
    session,
    answer,
    back,
    changeIngredients,
    showMe,
    fetchMore,
    swipe,
    seePicks,
    startOver,
    raiseError,
    dismissError,
  } = useSession()

  const [settingsOpen, setSettingsOpen] = useState(false)
  const [menuOpen, setMenuOpen] = useState(false)
  const [ingredientsOpen, setIngredientsOpen] = useState(false)
  const menuButton = useRef<HTMLButtonElement>(null)
  const openedFrom = useRef<{ phase: Phase; scrollY: number } | null>(null)
  const runningSave = useRef<Promise<unknown> | null>(null)
  const mealie = useMealie(settingsOpen, logins, raiseError)
  const app = useRef<HTMLDivElement>(null)
  const settingsHeading = useRef<HTMLHeadingElement>(null)
  const loggedOutFrom = useRef<{ phase: Phase; scrollY: number } | null>(null)

  useEffect(
    () =>
      subscribeToLoginRequired(() => {
        if (app.current && !app.current.hidden) {
          loggedOutFrom.current = { phase: session.phase, scrollY: window.scrollY }
        }
      }),
    [session.phase],
  )

  if (loginRequired && (menuOpen || ingredientsOpen)) {
    setMenuOpen(false)
    setIngredientsOpen(false)
  }

  useEffect(() => {
    const from = loggedOutFrom.current
    if (loginRequired || !from) {
      return
    }
    loggedOutFrom.current = null
    window.scrollTo(0, from.phase === session.phase ? from.scrollY : 0)
    const target = settingsOpen ? settingsHeading : menuButton
    target.current?.focus({ preventScroll: true })
  }, [loginRequired, settingsOpen, session.phase])

  useEffect(() => {
    if (!openedFrom.current) {
      window.scrollTo(0, 0)
    }
  }, [session.phase])

  useEffect(() => {
    const from = openedFrom.current
    if (settingsOpen || !from) {
      return
    }
    openedFrom.current = null
    window.scrollTo(0, from.phase === session.phase ? from.scrollY : 0)
    menuButton.current?.focus({ preventScroll: true })
  }, [settingsOpen, session.phase])

  const canGoBack = settingsOpen || session.phase !== 'quiz' || session.answers.length > 0

  function goBack() {
    if (settingsOpen) {
      setSettingsOpen(false)
    } else {
      back()
    }
  }

  function openMenu() {
    menuButton.current?.focus({ preventScroll: true })
    setMenuOpen(true)
  }

  function openSettings() {
    openedFrom.current = { phase: session.phase, scrollY: window.scrollY }
    setMenuOpen(false)
    setSettingsOpen(true)
  }

  function logOut() {
    setMenuOpen(false)
    onLogOut().catch(raiseError)
  }

  function loggedIn(session: SessionResponse) {
    dismissError()
    onLoggedIn(session)
  }

  function restart() {
    mealie.forgetResults()
    startOver()
  }

  return (
    <>
      <div
        ref={app}
        className="app"
        data-ground={settingsOpen && !loginRequired ? 'blue' : undefined}
        hidden={loginRequired}
        inert={loginRequired}
      >
        <AppHeader
          menuButton={menuButton}
          onBack={canGoBack ? goBack : undefined}
          onMenu={settingsOpen ? undefined : openMenu}
        />
        {settingsOpen && (
          <SettingsScreen
            runningSave={runningSave}
            logins={logins}
            heading={settingsHeading}
            onClose={() => setSettingsOpen(false)}
            onSaved={mealie.reload}
            onError={raiseError}
          />
        )}
        <main hidden={settingsOpen} inert={settingsOpen}>
          {session.phase === 'quiz' && (
            <QuizScreen
              key={session.seed}
              answers={session.answers}
              positiveIngredients={session.positiveIngredients}
              negativeIngredients={session.negativeIngredients}
              seed={session.seed}
              diet={mealie.diet}
              paused={loginRequired || settingsOpen || menuOpen || ingredientsOpen}
              logins={logins}
              ingredientsOpen={ingredientsOpen}
              onIngredientsOpenChange={setIngredientsOpen}
              onAnswer={answer}
              onIngredientsChanged={changeIngredients}
              onShowMe={showMe}
              onError={raiseError}
            />
          )}
          {session.phase === 'fetching' && <LoadingScreen text="Finding recipes…" />}
          {session.phase === 'swiping' && (
            <SwipeScreen
              cards={session.cards}
              position={session.position}
              likedCount={session.liked.length}
              paused={loginRequired || settingsOpen || menuOpen}
              onSwipe={swipe}
              onSeePicks={seePicks}
            />
          )}
          {session.phase === 'results' && (
            <ResultsScreen session={session} mealie={mealie} onMore={fetchMore} onStartOver={restart} />
          )}
        </main>
      </div>
      {loginRequired && <LoginScreen onLoggedIn={loggedIn} onError={raiseError} />}
      {menuOpen && <SideMenu onClose={() => setMenuOpen(false)} onSettings={openSettings} onLogOut={logOut} />}
      {session.error && !menuOpen && !ingredientsOpen && <Snackbar message={session.error} onDismiss={dismissError} />}
      {!loginRequired && <DebugPanel />}
    </>
  )
}
