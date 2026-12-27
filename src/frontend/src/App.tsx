import { useEffect, useRef, useState } from 'react'
import { MotionConfig } from 'motion/react'
import { AppHeader } from './components/AppHeader'
import { DebugPanel } from './components/diagnostics/DebugPanel'
import { LoadingScreen } from './components/LoadingScreen'
import { QuizScreen } from './components/QuizScreen'
import { ResultsScreen } from './components/ResultsScreen'
import { SettingsScreen } from './components/SettingsScreen'
import { SideMenu } from './components/SideMenu'
import { Snackbar } from './components/Snackbar'
import { SwipeScreen } from './components/SwipeScreen'
import { useMealie } from './mealie/useMealie'
import type { Phase } from './session/Phase'
import { useSession } from './session/useSession'

export default function App() {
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
  const mealie = useMealie(settingsOpen, raiseError)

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

  function restart() {
    mealie.forgetResults()
    startOver()
  }

  return (
    <MotionConfig reducedMotion="user">
      <div className="app" data-ground={settingsOpen ? 'blue' : undefined}>
        <AppHeader
          menuButton={menuButton}
          onBack={canGoBack ? goBack : undefined}
          onMenu={settingsOpen ? undefined : openMenu}
        />
        {settingsOpen && (
          <SettingsScreen
            runningSave={runningSave}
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
              paused={settingsOpen || menuOpen || ingredientsOpen}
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
              paused={settingsOpen || menuOpen}
              onSwipe={swipe}
              onSeePicks={seePicks}
            />
          )}
          {session.phase === 'results' && (
            <ResultsScreen session={session} mealie={mealie} onMore={fetchMore} onStartOver={restart} />
          )}
        </main>
      </div>
      {menuOpen && <SideMenu onClose={() => setMenuOpen(false)} onSettings={openSettings} />}
      {session.error && !menuOpen && !ingredientsOpen && <Snackbar message={session.error} onDismiss={dismissError} />}
      <DebugPanel />
    </MotionConfig>
  )
}
