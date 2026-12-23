import { useEffect, useRef, useState } from 'react'
import { MotionConfig } from 'motion/react'
import { DebugPanel } from './components/diagnostics/DebugPanel'
import { LoadingScreen } from './components/LoadingScreen'
import { QuizScreen } from './components/QuizScreen'
import { ResultsScreen } from './components/ResultsScreen'
import { SettingsScreen } from './components/SettingsScreen'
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
    startOver,
    raiseError,
    dismissError,
  } = useSession()

  const [settingsOpen, setSettingsOpen] = useState(false)
  const settingsButton = useRef<HTMLButtonElement>(null)
  const openedFrom = useRef<{ phase: Phase; scrollY: number } | null>(null)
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
    settingsButton.current?.focus({ preventScroll: true })
  }, [settingsOpen, session.phase])

  function openSettings() {
    openedFrom.current = { phase: session.phase, scrollY: window.scrollY }
    setSettingsOpen(true)
  }

  function restart() {
    mealie.forgetResults()
    startOver()
  }

  return (
    <MotionConfig reducedMotion="user">
      <header className="app-header">
        <span className="brand">Forkcast</span>
        <div className="header-actions">
          {!settingsOpen && (session.phase !== 'quiz' || session.answers.length > 0) && (
            <button type="button" className="link-button" onClick={restart}>
              Start over
            </button>
          )}
          <button
            ref={settingsButton}
            type="button"
            className="link-button"
            hidden={settingsOpen}
            onClick={openSettings}
          >
            Settings
          </button>
        </div>
      </header>
      {settingsOpen && <SettingsScreen onClose={() => setSettingsOpen(false)} onError={raiseError} />}
      <main hidden={settingsOpen} inert={settingsOpen}>
        {session.phase === 'quiz' && (
          <QuizScreen
            key={session.seed}
            answers={session.answers}
            positiveIngredients={session.positiveIngredients}
            negativeIngredients={session.negativeIngredients}
            seed={session.seed}
            paused={settingsOpen}
            onAnswer={answer}
            onBack={back}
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
            paused={settingsOpen}
            onSwipe={swipe}
          />
        )}
        {session.phase === 'results' && (
          <ResultsScreen session={session} mealie={mealie} onMore={fetchMore} onStartOver={restart} />
        )}
      </main>
      {session.error && <Snackbar message={session.error} onDismiss={dismissError} />}
      <DebugPanel />
    </MotionConfig>
  )
}
